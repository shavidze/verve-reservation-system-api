---
paths:
  - "src/Javshani.Application/Sms/**/*.cs"
  - "src/Javshani.Application/Services/Sms*.cs"
  - "src/Javshani.Application/Services/AppointmentNotificationService.cs"
  - "src/Javshani.Infrastructure/**/*.cs"
  - "src/Javshani.Application/Tenancy/TenantProvisioner.cs"
---

# SMS and notifications

- Provider: smsoffice.ge through `ISmsService` -> `SmsOfficeSmsService` (config section `SmsOffice`).
  Always call `ISmsService.SendSmsAsync(phone, message)`; never call the provider directly.
- Sending is off unless the tenant's `sms.enabled` setting is `"true"` (`ISmsQueueService.IsSmsEnabledAsync`).
- Message text comes from per-tenant templates in the `Setting` table (`sms.template.created`,
  `sms.template.dayBefore`, `sms.template.hoursBefore`, `sms.template.dailySweep`, `sms.template.review`),
  rendered by `SmsTemplateRenderer`. Placeholders: `{clinicName}`, `{clientFirstName}`, `{date}`,
  `{time}`, `{services}`, `{service}`, `{specialty}`, `{specialist}` (and `{link}` for reviews).
  Default templates are seeded in `TenantProvisioner`. Do not hard-code business names or addresses.
- Times in messages are Tbilisi time (`TimeZoneHelper.ToTbilisi`).
- Georgian SMS use UCS-2: 70 characters per single SMS, 67 per part when split. Keep templates short;
  the renderer logs a warning above 70.
- Reminders (`SmsReminder`): `ISmsReminderEnqueuer.EnqueueForAppointmentAsync` creates the
  `HoursBefore` (2 h) reminder as `Pending`; `CancelPendingForAppointmentAsync` cancels pending ones when
  an appointment is cancelled or moved. Next-day reminders are sent by `NextDayReminderWorker`
  (daily 15:00 Tbilisi) and logged as `DayBefore` rows. Statuses: Pending, Queued, Sent, Failed, Cancelled.
- Background workers run per tenant via `TenantScopes.ForEachTenantAsync` and must be idempotent
  within a day.
- Web push (`IPushNotificationService`, `WebPushNotificationService`) notifies staff; same per-tenant rules.
