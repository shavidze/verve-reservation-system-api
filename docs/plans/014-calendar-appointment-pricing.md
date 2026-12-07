# 014 - Calendar Appointment Pricing Display

**Status:** Completed
**Priority:** Medium
**Created:** 2026-05-27

## Context

კალენდრის ბარათში (DayCalendar) ჯავშნის ფასი არ ჩანს. ადმინი ვერ ხედავს რა ჯდება ჯავშანი ცალკეული ბლოკის დახედვით — უწევს popover-ის გახსნა ან detail page-ის გადასვლა. დიდი მოცულობით კალენდრის გადახედვა — ფასების მონაცემები ცალკეული ბლოკში — საჭიროა მუშაობისთვის.

თუ ჯავშანს დარიცხული აქვს discount (manual ან code-based, უკვე implemented), ბარათში უნდა ჩანდეს ორი ფასი: discount-ის გარეშე (gross) და discount-ით (net).

## Approach

**Backend** (Javshani):
1. `AppointmentDto`-ში დაემატოს ორი ველი:
   - `TotalPrice` (decimal) — gross ფასი = `AppointmentService.Price`-ის ჯამი (fallback: legacy `Service.Price`)
   - `DiscountAmount` (decimal?) — discount ოდენობა, თუ ჯავშანს დარიცხული აქვს AppointmentDiscount; null სხვა შემთხვევაში
2. `AppointmentService.GetByDateRangeAsync` LINQ projection-ში დაითვალოს ეს ველები inline (join AppointmentService + Discount).
3. სხვა list-ენდფოინთები (`GetAllAsync`, `GetByClientIdAsync` და ა.შ.), რომელიც ბრუნებს `AppointmentDto`-ს — იგივე ცვლილებები გადანერგოს კონსისტენტურობისთვის.

**Frontend** (tline-reservation):
4. `src/lib/types.ts`-ში `Appointment` interface-ში დაემატოს `totalPrice: number` და `discountAmount: number | null`.
5. `DayCalendar.tsx`-ში `CalendarAppointment` interface-ში დაემატოს იგივე ველები.
6. `DayCalendar.tsx`-ის ბარათში დაემატოს ფასის ჩვენება:
   - Discount არ აქვს → `80 ₾`
   - Discount აქვს → `80 ₾ → 64 ₾` (ძველი ფასი ხაზგადახაზვით)
7. ფასი მხოლოდ density tier-ში `name-service` ან მეტი (height ≥ 50px) ჩანდეს, რომ მცირე ბლოკი არ გადაიტვირთოს.

## Key Files

**Modify:**
- `src/Javshani.Application/DTOs/Appointments/AppointmentDtos.cs` — add `TotalPrice` + `DiscountAmount` to `AppointmentDto`
- `src/Javshani.Application/Services/AppointmentService.cs` — update LINQ projections in `GetByDateRangeAsync` (+ other AppointmentDto list methods)
- `src/lib/types.ts` (frontend) — extend `Appointment` interface
- `src/components/calendar/DayCalendar.tsx` (frontend) — extend `CalendarAppointment` + render price block

**No new files.**

## Verification

1. Build: `dotnet build` + `npm run build` — no warnings/errors
2. Backend: `GET /api/appointments/calendar?startDate=...&endDate=...` returns `totalPrice` and `discountAmount` for each appointment
3. Frontend (manual):
   - Open day calendar with mixed appointments
   - Appointment without discount → shows total price only
   - Appointment with discount (e.g. ID 31 in dev DB) → shows `gross → net` with strikethrough
   - Very short blocks (< 50px height) → no price (kept clean)
4. Existing functionality unchanged: popover still opens, status badges still render
