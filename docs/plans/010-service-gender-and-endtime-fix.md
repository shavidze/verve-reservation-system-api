# 010 — Service Gender + EndTime Authority Fix

**Status:** Approved (UI/UX iter v3, 10.0/10)
**Priority:** High
**Created:** 2026-05-16

## Context

ფრონტენდის გეგმის backend პორცია. სრული გეგმა: `tline-reservation/docs/plans/012-service-gender-and-endtime-fix.md`.

ორი backend ცვლილება:
1. `Service.Gender` enum (Unisex/Female/Male) — ეპილაციის ფასების სქესის მიხედვით გამიჯვნა
2. `Appointment.IsEndTimeAuto` + EndTime authority წესების ფიქსი — bug: end time გადაიწერებოდა duration-ით ფრონტიდან მიწოდებული მნიშვნელობის მაგივრად

## Approach

### Service.Gender
- ახალი enum `Gender { Unisex=0, Female=1, Male=2 }` Domain/Enums/-ში
- `Service.Gender` (default `Unisex`)
- DTO: `ServiceDto.Gender`, `CreateServiceRequest.Gender?`, `UpdateServiceRequest.Gender?`
- JSON: `JsonStringEnumConverter` (wire `"unisex" | "female" | "male"`)

### Appointment.IsEndTimeAuto
- Entity bool default `true`
- DTO ემატება `IsEndTimeAuto`
- Create:
  - If `request.EndTime != null` → store as-is, `IsEndTimeAuto = false`
  - Else → `EndTime = StartTime + Σduration`, `IsEndTimeAuto = true`
- Update recompute matrix:

| trigger | IsEndTimeAuto (current) | action |
|---|---|---|
| services change | true | recompute |
| services change | false | keep |
| StartTime change | true | recompute |
| StartTime change | false | shift by delta |
| request.EndTime provided | * | use as-is, flag→false |
| request.IsEndTimeAuto=true (reset) | * | recompute, flag→true |

## Migration

```sql
ALTER TABLE Service ADD Gender INT NOT NULL DEFAULT 0;
CREATE INDEX IX_Service_Gender ON Service(Gender);

ALTER TABLE Appointment ADD IsEndTimeAuto BIT NOT NULL DEFAULT 1;
UPDATE Appointment SET IsEndTimeAuto = CASE
  WHEN DATEDIFF(MINUTE, StartTime, EndTime) = (
    SELECT ISNULL(SUM(s.Duration), 0)
    FROM AppointmentService aps
    JOIN Service s ON s.Id = aps.ServiceId
    WHERE aps.AppointmentId = Appointment.Id
  ) THEN 1 ELSE 0 END;
```

Rollback: `DROP COLUMN` ორივესთვის.

## Key Files

- `src/Javshani.Domain/Enums/Gender.cs` — NEW
- `src/Javshani.Domain/Entities/Service.cs` — add `Gender`
- `src/Javshani.Domain/Entities/Appointment.cs` — add `IsEndTimeAuto`
- `src/Javshani.Application/DTOs/Services/ServiceDtos.cs` — Gender ველი
- `src/Javshani.Application/DTOs/Appointments/AppointmentDtos.cs` — IsEndTimeAuto
- `src/Javshani.Application/Services/ServiceService.cs` — Gender CRUD
- `src/Javshani.Application/Services/AppointmentService.cs` — EndTime authority logic (Create line 164+, Update line 408+)
- `src/Javshani.Persistence/TenantDbContext.cs` — ModelBuilder index
- `src/Javshani.Persistence/Migrations/` — new migration

## Out of scope (deferred)
- ETag/RowVersion concurrent edit
- Working-hours validation
- Long doctorName toast truncation

## Verification

1. POST /api/services with `gender=female` → persisted, GET returns `"gender":"female"`
2. GET /api/services with old data → returns `"gender":"unisex"` for legacy rows
3. POST /api/appointments with `endTime=...` → stored verbatim, `isEndTimeAuto=false`
4. POST without `endTime` → computed, `isEndTimeAuto=true`
5. PUT /api/appointments/{id} change StartTime, no endTime in request, IsEndTimeAuto=false → EndTime shifts by delta (NOT recomputed via duration)
6. PUT with `isEndTimeAuto=true` (reset) → EndTime recomputes from Σduration
7. `dotnet build` clean
