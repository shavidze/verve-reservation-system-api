# Visit record access log

**Status:** Completed
**Priority:** High
**Created:** 2026-12-28

## Context

Direct sending to the Ministry's EHR needs technical documentation that is not public. Order 01-1/ნ,
article 12, also sets requirements for a clinic's own system, and these do not depend on that
documentation. One of them is a log of who opened or changed medical records, kept for 3 years.

## Approach

- `VisitRecordAccessLog`: action, user, appointment, client, time. No foreign keys, so deleting a
  booking or a user does not change the log. No personal numbers or diagnoses in it.
- A change and its log entry are saved in the same `SaveChanges`. A read is logged before the data
  is returned.
- Deleting a booking that has a record, or a client with a personal number or birth date, is logged too.
- The visit list no longer returns the diagnosis, so every view of one is logged against a patient.
- `GET /api/visit-records/access-log` (SUPERADMIN), paged, `changesOnly` filter. There is no
  endpoint that edits or deletes entries, and nothing purges them.
- Frontend: "ჟურნალი" tab on `/ehr`.

Not included: sending to EHR and a doctor role (waiting for the agency's documentation).

## Key Files

- Create: `Domain/Entities/VisitRecordAccessLog.cs`, `Domain/Enums/VisitRecordAction.cs`,
  migration `AddVisitRecordAccessLog`
- Modify: `VisitRecordService.cs`, `IVisitRecordService.cs`, `VisitRecordsController.cs`,
  `VisitRecordDtos.cs`, `TenantDbContext.cs`, and the delete methods in `AppointmentService.cs`
  and `ClientService.cs`

## Verification

Open, save, submit and reopen a visit, then check that each action is in the log once. A failed
save must leave no entry. An ADMIN must get 403 on the log.
