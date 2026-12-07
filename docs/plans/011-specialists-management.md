---
Status: Completed
Priority: High
Created: 2026-05-23
---

# 011 — Specialists Management + Working Days

## Context

Specialist-ის CRUD ფრონტიდან არ კეთდება (მხოლოდ `list` API არსებობს). სპეციალისტს არ შეუძლია სერვისების მიბმა Create/Update DTO-ში. არ არსებობს working-days კონფიგი. Appointment-ის შექმნისას არ ვალიდირდება სპეციალისტი ნამდვილად აკეთებს თუ არა არჩეულ სერვისს და მუშაობს თუ არა იმ დღეს.

## Approach

### Backend
1. `Specialist` entity-ში დაემატება `WorkingDays` (string, comma-separated, მაგ. `"MON,TUE,WED,THU,FRI"`, default workdays).
2. `CreateSpecialistRequest` / `UpdateSpecialistRequest`-ში დაემატება:
   - `List<int> ServiceIds`
   - `string WorkingDays`
3. `SpecialistDto` / `SpecialistDetailDto`-ში დაემატება `WorkingDays`.
4. `SpecialistServiceImpl`:
   - Create/Update: `ServiceIds` ჩაიწერება `SpecialistService` junction-ში (truncate + insert).
   - `DeleteSpecialistAsync(int id)`: გადაამოწმოს რომ appointment არ ჰქონდეს; თუ აქვს → `ConflictException`.
5. `SpecialistsController`: `DELETE /api/specialists/{id}` (SUPERADMIN).
6. `AppointmentService` (CreateAppointmentAsync + UpdateAppointmentAsync):
   - თუ `SpecialistId` მითითებულია:
     - ყველა არჩეული `ServiceId` უნდა იყოს `SpecialistService` junction-ში.
     - `StartTime.DayOfWeek` უნდა იყოს სპეციალისტის `WorkingDays`-ში.
   - violation → `ValidationException`.
7. Migration: `AddSpecialistWorkingDays`.

### Frontend
1. `src/lib/api.ts` `specialists`: დაემატება `get(id)`, `create(req)`, `update(id, req)`, `delete(id)`.
2. `src/lib/types.ts` `Specialist`: დაემატება `workingDays: string`, `services?: Service[]`.
3. ახალი page: `src/pages/SpecialistsPage.tsx`:
   - Cards list.
   - Create/Edit modal: Name, Specialty, Color, Services (checkboxes), Working Days (Mon-Sun checkboxes), IsActive, SortOrder.
   - Delete confirm.
4. Sidebar: დაემატება „სპეციალისტები" ლინკი.
5. App routing: `/specialists` → `SpecialistsPage`.
6. NewAppointmentPage: backend validation-ი დაბრუნდება toast-ით (UI flow უცვლელი).

## Key Files

**Backend (modify):**
- `src/Javshani.Domain/Entities/Specialist.cs`
- `src/Javshani.Application/DTOs/Specialists/SpecialistDtos.cs`
- `src/Javshani.Application/Interfaces/ISpecialistService.cs`
- `src/Javshani.Application/Services/SpecialistServiceImpl.cs`
- `src/Javshani.Api/Controllers/SpecialistsController.cs`
- `src/Javshani.Application/Services/AppointmentService.cs`
- `src/Javshani.Persistence/TenantDbContext.cs`

**Backend (create):**
- `src/Javshani.Persistence/Migrations/*_AddSpecialistWorkingDays.cs`

**Frontend (modify):**
- `tline-reservation/src/lib/api.ts`
- `tline-reservation/src/lib/types.ts`
- `tline-reservation/src/App.tsx`
- `tline-reservation/src/components/layout/Sidebar.tsx`

**Frontend (create):**
- `tline-reservation/src/pages/SpecialistsPage.tsx`

## Verification

1. `dotnet build` — warning-ის გარეშე.
2. `dotnet ef database update` — წარმატებული.
3. ფრონტი: `npm run dev` → `/specialists` გვერდი ხელმისაწვდომი SUPERADMIN-ისთვის.
4. Create სპეციალისტი → checkbox-ებით სერვისების და working days-ის შერჩევა → ჩაიწერება ბაზაში.
5. Appointment: შერჩე სპეციალისტი რომელიც არ აკეთებს არჩეულ სერვისს → 422 error toast.
6. Appointment: შერჩე სპეციალისტი + არ-სამუშაო დღე → 422 error toast.
