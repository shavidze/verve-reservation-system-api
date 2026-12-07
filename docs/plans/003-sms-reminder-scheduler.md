# 003 — SMS Reminder Scheduler

- **Status:** Completed
- **Priority:** High
- **Created:** 2026-05-18
- **Completed:** 2026-05-19

---

## Context

`SmsReminder` entity, `MagtiSmsService.SendSmsAsync`, and the reminder enums already exist, but the scheduler that actually enqueues rows on appointment create, cancels them on reschedule/cancel, and dispatches them at the right moment is missing — `ProcessPendingRemindersAsync` and `GetQueueStatusAsync` are TODO stubs. This plan wires a single `BackgroundService` poller, an enqueue helper called from `AppointmentService`, configurable Georgian templates stored in `Setting`, and a kill switch so the clinic can fully operate without us redeploying for copy or outage handling. All times in DB stay UTC; conversion to Asia/Tbilisi happens only at the template-render boundary.

---

## Approach

### 1. Enqueue on appointment create

Add `SmsReminderEnqueuer` (Application layer) called at the **end** of `AppointmentService.CreateAppointmentAsync`, after `SaveChangesAsync` returns a known `appointment.Id`. The helper:

- Resolves `client.Phone` (skip enqueue + log warning if empty/invalid).
- Computes `dayBeforeUtc = appointment.StartTime.AddDays(-1)` and `hoursBeforeUtc = appointment.StartTime.AddHours(-2)`.
- Inserts a `SmsReminder` row per type **only if** `ScheduledAt > DateTime.UtcNow` (skip already-past reminders so we never spam clients about an appointment in the next hour).
- Renders `Message` at enqueue time using current `Setting` template + Tbilisi-converted time. (Storing the message means later template edits don't retroactively rewrite already-queued texts — safer.)
- `Status = Pending`, `RetryCount = 0`, `MaxRetries = 3`.
- Wrapped in a try/catch — a template render failure must **not** roll back the appointment; log error, return.

### 2. Reschedule / cancel

Hook into `AppointmentService.UpdateAppointmentAsync`:

- **StartTime changed** (existing `startTimeChanged` flag): cancel all `Pending` reminders for this appointment (`Status = Cancelled`, stamp `UpdatedAt`) and call the enqueuer again with the new `StartTime`. We do **not** edit existing rows in place — cancel + re-insert preserves audit trail and avoids races with a worker that may have just picked them up.
- **Status → Cancelled or NoShow**: cancel all `Pending` reminders (same Cancelled transition).
- **Status → Completed** before reminder fires: also cancel `Pending` reminders (no point reminding about a finished appointment).
- **Phone changed on Client**: out of scope here — handled by a separate Client edit flow if/when added.
- **Already `Queued` or `Sent`**: leave alone. Queued means the worker has it in-flight; touching the row risks double-send.

### 3. Background worker

Implement `SmsReminderWorker : BackgroundService` in `Javshani.Infrastructure/BackgroundServices/`. Register in `Program.cs` via `builder.Services.AddHostedService<SmsReminderWorker>()`.

- **Poll interval:** 60 seconds (`PeriodicTimer(TimeSpan.FromSeconds(60))`).
- **Scope:** creates a new DI scope per tick (`IServiceScopeFactory`) — the DbContext is scoped, the worker is singleton.
- **Stop token** respected at every await.

**Alternatives considered:**

| Option | Verdict |
|---|---|
| Hangfire / Quartz.NET | Overkill for two reminder types and ~dozens of appointments/day; adds a dashboard + storage we don't need. |
| SQL Agent job | Couples scheduling to ops, can't share C# template logic, harder to test. |
| Per-appointment `Task.Delay` | Lost on every process restart. Hard reject. |
| **Single polling `BackgroundService`** | **Chosen.** Simple, durable (state lives in DB), restart-safe, easy to log. |

### 4. Worker loop

Per tick:

1. Check kill switch (`Setting["sms.enabled"]`). If `false`, log once per N ticks and skip.
2. Query batch: `Pending` where `ScheduledAt <= DateTime.UtcNow`, order by `ScheduledAt`, take **50** (batch size — keeps a single tick bounded; with 60s cadence that's 50/min = plenty).
3. For each reminder, in a tracked transition:
   - Flip `Status = Queued`, `UpdatedAt = UtcNow`, `SaveChangesAsync` **before** the network call. This is the crash-idempotency anchor: if the process dies mid-send, the row stays `Queued` and the operator sees it stuck (rather than us re-sending a `Pending` row that may already have been delivered).
   - Call `ISmsService.SendSmsAsync(phone, message)`.
   - On success: `Status = Sent`, `SentAt = UtcNow`, store provider message ID in `TwilioSid` (column is reused for Magti's reference — rename in a later migration if it bothers us).
   - On `HttpRequestException` / transient: increment `RetryCount`. If `RetryCount < MaxRetries`, revert `Status = Pending` and set `ScheduledAt = UtcNow.AddMinutes(5 * RetryCount)` (linear backoff: 5/10/15 min). Else `Status = Failed`, store `ErrorMessage`.
   - On non-transient (4xx, validation): straight to `Failed` (no retry).
4. **Stuck-Queued recovery:** at the top of each tick, also flip any row that's been `Queued` for > 10 minutes back to `Pending` with `RetryCount++`. Covers the crash-mid-send case.

### 5. Templates

Stored in `Setting` table; admin edits via `SettingsController`. Seed on first run via migration or `Program.cs` ensure-step.

| Key | Default value (Georgian) | Length |
|---|---|---|
| `sms.template.dayBefore` | `Verve: ხვალ {time} გაქვთ ვიზიტი {specialist}-თან. ვახუშტის 10.` | ~60 chars |
| `sms.template.hoursBefore` | `Verve: დღეს {time} გაქვთ ვიზიტი {specialist}-თან. ვახუშტის 10.` | ~60 chars |
| `sms.enabled` | `true` | — |
| `sms.clinicName` | `Verve` | — |

**Placeholders** resolved at enqueue time: `{clientFirstName}`, `{time}` (Tbilisi `HH:mm`), `{date}` (Tbilisi `dd.MM`), `{service}` (concatenated service names if multiple, joined by `, `, truncated to 30 chars), `{specialist}` (or empty + grammar fixup if null), `{clinicName}`.

**70-char ceiling enforced** at render: log warning if rendered message exceeds 70 chars (UCS-2 boundary). Don't auto-truncate — the operator must shorten the template. The default templates above leave headroom for typical Georgian names.

### 6. GetQueueStatusAsync

Single LINQ query against `SmsReminder`. "Today" boundaries computed in Asia/Tbilisi calendar then converted to UTC:

```
tbilisiNow = TimeZoneHelper.ToTbilisi(DateTime.UtcNow)
todayStartTbilisi = tbilisiNow.Date            // 00:00 Tbilisi
todayEndTbilisi = todayStartTbilisi.AddDays(1) // 00:00 next day Tbilisi
todayStartUtc = TimeZoneHelper.ToUtc(todayStartTbilisi)
todayEndUtc = TimeZoneHelper.ToUtc(todayEndTbilisi)
```

- **PendingCount** — `Status == Pending` (regardless of ScheduledAt; this is "how many are sitting in the queue").
- **QueuedCount** — `Status == Queued` (in-flight; ideally near zero).
- **SentToday** — `Status == Sent AND SentAt >= todayStartUtc AND SentAt < todayEndUtc`.
- **FailedToday** — `Status == Failed AND UpdatedAt >= todayStartUtc AND UpdatedAt < todayEndUtc`.

### 7. Kill switch

Single setting `sms.enabled`. Read on every worker tick (cheap, table is tiny). When `false`:

- Worker skips the dispatch batch entirely.
- Enqueue helper **still inserts** Pending rows (so when re-enabled, queue catches up — assuming appointments are still in the future).
- `SmsController.GetStatus` surfaces the flag so admin UI can show a banner.

### 8. Observability

- Serilog: log on every state transition with `appointmentId`, `reminderId`, `phone` (masked: `+9955*****12`), `type`, `oldStatus`, `newStatus`. Use structured logging.
- Worker logs one summary line per tick at Information level (`processed=N, sent=X, failed=Y, retried=Z`) — keeps log volume sane.
- Endpoint `GET /api/sms/status` already exists in `SmsController` — wire it to the new `GetQueueStatusAsync` and add `Enabled: bool` to `SmsQueueStatusDto`.

---

## Key Files

### Create

| Path | Purpose |
|---|---|
| `src/Javshani.Infrastructure/BackgroundServices/SmsReminderWorker.cs` | The `BackgroundService` polling loop + stuck-queued recovery. |
| `src/Javshani.Application/Services/SmsReminderEnqueuer.cs` | Helper called by AppointmentService to insert Pending rows + cancel on reschedule/cancel. |
| `src/Javshani.Application/Interfaces/ISmsReminderEnqueuer.cs` | Interface for the above. |
| `src/Javshani.Application/Sms/SmsTemplateRenderer.cs` | Loads templates from `Setting`, resolves placeholders, converts UTC→Tbilisi, enforces 70-char warning. |
| `src/Javshani.Persistence/Migrations/<timestamp>_SeedSmsSettings.cs` | Seed default template/enabled keys into `Setting`. |

### Modify

| Path | Purpose |
|---|---|
| `src/Javshani.Application/Services/AppointmentService.cs` | Call enqueuer on Create; cancel + re-enqueue on StartTime change; cancel on Status→Cancelled/NoShow/Completed. |
| `src/Javshani.Infrastructure/Services/MagtiSmsService.cs` | Replace `ProcessPendingRemindersAsync` and `GetQueueStatusAsync` stubs with the real implementations (or delegate to worker + a `SmsQueryService`). |
| `src/Javshani.Application/DTOs/Sms/SmsDtos.cs` | Add `Enabled: bool` to `SmsQueueStatusDto`. |
| `src/Javshani.Api/Program.cs` | `AddHostedService<SmsReminderWorker>()`, register `ISmsReminderEnqueuer`, `SmsTemplateRenderer`. |
| `src/Javshani.Application/DependencyInjection.cs` | DI registrations for enqueuer + template renderer. |
| `src/Javshani.Infrastructure/DependencyInjection.cs` | Ensure `ISmsService` is registered as Scoped (worker creates its own scope per tick). |

### No change

`SmsReminder.cs`, `ReminderType.cs`, `ReminderStatus.cs`, `TenantDbContext.cs` (existing `(ScheduledAt, Status)` index already supports the worker query).

---

## Pseudocode

### Enqueue helper

```
EnqueueRemindersForAppointment(appointment, client):
    if client.Phone is blank or invalid:
        log warn; return
    now = UtcNow
    for (type, scheduledAt) in [
        (DayBefore,   appointment.StartTime.AddDays(-1)),
        (HoursBefore, appointment.StartTime.AddHours(-2))]:
        if scheduledAt <= now:
            log info "skipping <type> — already in the past"
            continue
        message = templateRenderer.Render(type, appointment, client)
        db.SmsReminder.Add(new SmsReminder {
            AppointmentId, Phone, Message, Type, ScheduledAt,
            Status = Pending, MaxRetries = 3, CreatedAt = now
        })
    db.SaveChangesAsync()

CancelPendingReminders(appointmentId):
    rows = db.SmsReminder.Where(r =>
        r.AppointmentId == appointmentId &&
        r.Status == Pending).ToList()
    foreach r in rows:
        r.Status = Cancelled
        r.UpdatedAt = UtcNow
    db.SaveChangesAsync()
```

### Worker loop

```
ExecuteAsync(stoppingToken):
    timer = new PeriodicTimer(60s)
    while await timer.WaitForNextTickAsync(stoppingToken):
        using scope = scopeFactory.CreateScope()
        db   = scope.Resolve<DbContext>()
        sms  = scope.Resolve<ISmsService>()
        try:
            if not await IsSmsEnabled(db):
                continue

            await RecoverStuckQueued(db)   // Queued > 10min -> Pending, RetryCount++

            batch = await db.SmsReminder
                .Where(r => r.Status == Pending && r.ScheduledAt <= UtcNow)
                .OrderBy(r => r.ScheduledAt)
                .Take(50)
                .ToListAsync()

            foreach r in batch:
                r.Status = Queued
                r.UpdatedAt = UtcNow
                await db.SaveChangesAsync()    // anchor before network

                try:
                    await sms.SendSmsAsync(r.Phone, r.Message)
                    r.Status = Sent
                    r.SentAt = UtcNow
                catch TransientException ex:
                    r.RetryCount++
                    if r.RetryCount < r.MaxRetries:
                        r.Status = Pending
                        r.ScheduledAt = UtcNow.AddMinutes(5 * r.RetryCount)
                    else:
                        r.Status = Failed
                        r.ErrorMessage = ex.Message
                catch Exception ex:
                    r.Status = Failed
                    r.ErrorMessage = ex.Message
                finally:
                    r.UpdatedAt = UtcNow
                    await db.SaveChangesAsync()

            log info "tick processed={N} sent={X} failed={Y} retried={Z}"
        catch Exception ex:
            log error ex "worker tick failed"   // never throw out of loop
```

---

## Status-transition table

| From | Event | To | Side effect |
|---|---|---|---|
| (none) | Enqueue helper inserts row | **Pending** | row created |
| Pending | StartTime past, worker picks it up | **Queued** | row saved before network call |
| Pending | Appointment rescheduled / cancelled / completed | **Cancelled** | not re-eligible; replacement row may be inserted |
| Queued | Provider success | **Sent** | `SentAt`, `TwilioSid` set |
| Queued | Transient failure, retries left | **Pending** | `RetryCount++`, `ScheduledAt` pushed by linear backoff |
| Queued | Transient failure, retries exhausted | **Failed** | `ErrorMessage` set |
| Queued | Non-transient (4xx) | **Failed** | `ErrorMessage` set |
| Queued | Stuck > 10 minutes (process crash) | **Pending** | `RetryCount++`, recovery on next tick |
| Sent / Failed / Cancelled | (terminal) | — | no further transitions |

---

## Open questions for PM

1. **Provider message-ID column.** `SmsReminder.TwilioSid` is named after Twilio but we ship with Magti. Reuse the column as-is for v1, or rename to `ProviderMessageId` now via migration? (Rename is cleaner but adds a migration nobody asked for.)
2. **Phone-number validation strictness.** If `client.Phone` doesn't match `+995XXXXXXXXX` shape, skip + log, or hard-fail at appointment create? (Plan assumes skip + log.)
3. **DST / clock changes.** Asia/Tbilisi has no DST today, but if Georgia ever reintroduces it, "1 day before" using `AddDays(-1)` could land on the wrong wall-clock hour. Acceptable for v1?
4. **`Completed` status reminders.** Plan cancels Pending reminders when staff marks the appointment Completed early. Confirm — or keep them firing for client confirmation?
5. **Retry backoff shape.** Linear 5/10/15 min vs exponential 5/15/45 min — preference?

---

## Verification

### Unit / manual

1. **Create appointment > 2 days out** → 2 `Pending` rows appear, correct `ScheduledAt` (`StartTime - 1d`, `StartTime - 2h`).
2. **Create appointment in 1 hour** → only `HoursBefore` row? No, both should be skipped (DayBefore is in past, HoursBefore is in past too if < 2h). Verify exactly one or zero rows per the math.
3. **Create appointment in 5 hours** → only `HoursBefore` row inserted; DayBefore skipped.
4. **Reschedule** an appointment whose Pending reminders exist → old rows flip to `Cancelled`, two new `Pending` rows appear with updated `ScheduledAt`.
5. **Cancel appointment** → all `Pending` reminders → `Cancelled`. `Queued/Sent/Failed` untouched.
6. **Worker tick with `sms.enabled = false`** → no rows transition; log line confirms skip.
7. **Worker tick with one Pending reminder due** → row flips `Pending → Queued → Sent`, `SentAt` populated, log shows transition.
8. **Force provider 500** (use a fake `ISmsService` in dev) → row goes `Queued → Pending` with `RetryCount=1`, next tick retries; after 3 failures → `Failed`.
9. **Kill the process** while a reminder is `Queued` → restart → after 10 min the stuck-recovery flips it back to `Pending`.
10. **GET `/api/sms/status`** at 23:50 Tbilisi → counts include today's Tbilisi-day rows; cross midnight Tbilisi → `SentToday` / `FailedToday` reset, `PendingCount` / `QueuedCount` stay accurate.
11. **Edit `sms.template.dayBefore` via SettingsController** → next enqueue uses new template; existing rows unchanged.
12. **Template rendering** → message <= 70 chars in normal cases; intentionally pad clinic name to trigger the >70 warning log.

### Smoke test against real Magti sandbox

Send to a single test number with a fresh appointment 3 minutes in the future (manually set `ScheduledAt = UtcNow.AddMinutes(1)`); confirm SMS arrives and row reaches `Sent`.
