# 015 — სპეციალისტის საკომისიო პროცენტი

**Status**: Completed
**Priority**: Medium
**Created**: 2026-07-16

## Context
სპეციალისტს უნდა მიეთითოს საკომისიო პროცენტი (რამდენ პროცენტში ზის პროცედურის
ღირებულებაზე). გადახდების სიაში უნდა ჩანდეს რამდენი მიაქვს სპეციალისტს
თავდაპირველი თანხის მიხედვით და ფასდაკლების გათვალისწინებით.

## Approach
- `Specialist`-ს ემატება ერთი `CommissionRate` (decimal %, 0–100) — ერთი განაკვეთი სპეციალისტზე.
- გადახდების სიაში (`UnpaidAppointmentDto`) გამოითვლება ორი წილი:
  - `SpecialistShareGross` = round(TotalPrice × Rate / 100, 2)
  - `SpecialistShareNet`   = round(FinalPrice × Rate / 100, 2), სადაც FinalPrice = TotalPrice − DiscountAmount
- სპეციალისტის გარეშე ჯავშანზე წილები `null`.

## Key Files
- `Domain/Entities/Specialist.cs` — `CommissionRate`
- `Persistence/TenantDbContext.cs` — `decimal(5,2)`
- `Persistence/Migrations/*` — ახალი მიგრაცია
- `Application/DTOs/Specialists/SpecialistDtos.cs` — DTO ველები
- `Application/DTOs/Payments/PaymentDtos.cs` — გამოთვლილი წილები
- `Application/Services/SpecialistServiceImpl.cs` — mapping + ვალიდაცია
- `Application/Services/PaymentService.cs` — გამოთვლა projection-ში

## Verification
- `dotnet build`
- POST/PUT specialist `commissionRate`-ით → GET ითვლის სწორად
- GET unpaid appointments → `specialistShareGross`/`specialistShareNet` სწორია ფასდაკლებით და მის გარეშე
