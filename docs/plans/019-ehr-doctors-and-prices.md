# EHR doctor data and procedure prices

**Status:** Completed
**Priority:** High
**Created:** 2026-12-28

## Context

`SendPlannedAmbulatory` identifies the doctor by personal number and birth date and carries a price
for each procedure. Javshani stored neither. The Azure server cannot reach the EHR service yet
(see `018-ehr-connection.md`), so this covers the part of step 2 that needs no connection.

## Approach

- `Specialist.PersonalNumber` (unique when set) and `BirthDate`. They are returned only by
  `/api/visit-records/doctors` (SUPERADMIN), never by the specialist endpoints. Opening the list and
  saving a doctor are written to the access log, without the number.
- `VisitRecordProcedure.Price`, prefilled from the booking and editable in the visit form. A booked
  price of 0 means the service has no price yet, so it is left empty. Discounts are not subtracted.
- Neither is required for the manual flow (marking a visit as entered in the portal). The send step
  must check both before it calls the service.

## Key Files

- Create: migration `AddEhrDoctorIdentityAndPrices`
- Modify: `Specialist.cs`, `VisitRecordProcedure.cs`, `VisitRecordAccessLog.cs`,
  `VisitRecordAction.cs`, `VisitRecordService.cs`, `VisitRecordsController.cs`, `VisitRecordDtos.cs`
- Frontend: "ექიმები" tab on `/ehr`, price field in the visit form

## Verification

Invalid number or date gives 422, a duplicate number 409, ADMIN 403, module off 404. The number must
not appear in specialist responses, the access log or server logs. Negative prices and prices with
more than two decimals are rejected.
