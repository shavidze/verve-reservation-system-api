# 012 — Discount Codes

**Status:** Completed  
**Priority:** High  
**Created:** 2026-05-25

## Context
სუპერადმინს სჭირდება ფასდაკლების კოდების გენერირება/მართვის ინსტრუმენტი.

## Approach
- Domain: `DiscountCode`, `AppointmentDiscount` entities, `DiscountType` enum
- Application: `IDiscountService`, `DiscountService`, `DiscountDtos`
- Persistence: DbContext + `AddDiscountCodes` migration
- API: `DiscountsController` (SUPERADMIN-gated), `AppointmentService` patched

## Key Files
- `Domain/Entities/DiscountCode.cs`, `AppointmentDiscount.cs` (new)
- `Domain/Enums/DiscountType.cs` (new)
- `Application/Services/DiscountService.cs` (new)
- `Api/Controllers/DiscountsController.cs` (new)
- `Application/DTOs/Appointments/AppointmentDtos.cs` (DiscountCode field)
- `Application/Services/AppointmentService.cs` (ApplyAsync call)
- `Persistence/TenantDbContext.cs` (DbSets + ModelConfig)
- Migration: `AddDiscountCodes`

## Verification
1. `dotnet build` — 0 errors
2. Migration applied successfully
3. POST /api/discounts → კოდი შეიქმნება
4. POST /api/discounts/validate → discount amount ბრუნდება
5. POST /api/appointments with discountCode → AppointmentDiscount ჩაიწერება
