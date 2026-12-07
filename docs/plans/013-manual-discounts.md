# 013 — Manual (Ad-hoc) Discounts

**Status:** Approved  
**Priority:** High  
**Created:** 2026-05-26

## Context

ბიზნესს სჭირდება ჯავშანზე ფასდაკლების მონიშვნა **კოდის გარეშე**:
- სეზონური (25 დეკემბერი, შობა) — წინასწარ კოდის გენერაცია არ უნდა
- VIP კლიენტი ან მეგობრის ფასდაკლება — ad-hoc გადაწყვეტილება
- შეცდომის შესწორება რედაქტირების დროს

ფასდაკლება უნდა მუშაობდეს 3 ადგილას: **შექმნა**, **რედაქტირება**, **გადახდის მონიშვნა**.

## Approach

### Data Model — Option A: Extend AppointmentDiscount

`AppointmentDiscount` ცხრილში:
```csharp
public class AppointmentDiscount : BaseEntity {
    public int AppointmentId { get; set; }
    public int? DiscountCodeId { get; set; }           // CHANGED: nullable
    public DiscountType Type { get; set; }              // NEW: Percentage / Fixed (from existing enum)
    public decimal Value { get; set; }                  // NEW: original % or ₾
    public decimal DiscountAmount { get; set; }
    public string? Reason { get; set; }                 // NEW: nullable, max 200
    public DateTime AppliedAt { get; set; }

    public Appointment Appointment { get; set; } = null!;
    public DiscountCode? DiscountCode { get; set; }     // CHANGED: nullable
}
```

**Source determination:**
- `DiscountCodeId != null` → code-based (existing flow)
- `DiscountCodeId == null` → manual (new flow, requires Reason or accepts null)

**Reports:**
- Group by `DiscountCodeId IS NULL` (manual vs code)
- Group by `Reason` for manual breakdown
- Existing reports → add "ფასდაკლების ტიპი" filter

### Application Layer

**New methods on `IDiscountService`:**
```csharp
Task<AppointmentDiscount> ApplyManualAsync(int appointmentId, DiscountType type, decimal value, string? reason);
Task RemoveAsync(int appointmentId);  // ცარიელად დაბრუნება
```

**`IAppointmentService` ცვლილებები:**
- `UpdateAppointmentAsync`: გადასცეს discount info (type, value, reason, code) → ხელახლა apply
- `CreateAppointmentAsync`: ახალი optional ManualDiscount property `CreateAppointmentRequest`-ში

**`AppointmentDetailDto` დამატება:**
```csharp
public string? DiscountReason { get; set; }       // NEW
public string? DiscountSource { get; set; }       // NEW: "Code" / "Manual"
public DiscountType? DiscountType { get; set; }   // NEW
public decimal? DiscountValue { get; set; }       // NEW: original %/₾
```

### Persistence — Migration

`AddManualDiscountSupport`:
- Alter `AppointmentDiscount`:
  - `DiscountCodeId` → nullable (drop required constraint)
  - ADD `Type` (nvarchar(20))
  - ADD `Value` (decimal(10,2))
  - ADD `Reason` (nvarchar(200), nullable)
- Update FK: still Restrict, but now nullable
- Backfill existing rows: copy `DiscountCode.Type` & `DiscountCode.Value` into new columns

### API — Controller

**`AppointmentsController`** ცვლილებები:
- `POST /api/appointments` — body-ში ახალი field `manualDiscount?: { type, value, reason }`
- `PUT /api/appointments/{id}` — იგივე
- `POST /api/appointments/{id}/discount` — ცალკე endpoint manual discount-ის apply/remove-ისთვის (Payment flow)
- `DELETE /api/appointments/{id}/discount` — discount-ის წაშლა

### Reports — `ReportsController`

ახალი endpoint:
```
GET /api/reports/discounts?startDate=&endDate=
→ { 
    totalDiscountAmount,
    codeBasedAmount, codeBasedCount,
    manualAmount, manualCount,
    byReason: [{reason, count, totalAmount}, ...]
  }
```

## Key Files

### Backend (modified)
- `Domain/Entities/AppointmentDiscount.cs` — nullable FK + Type, Value, Reason
- `Application/DTOs/Appointments/AppointmentDtos.cs` — ManualDiscountDto + DetailDto fields
- `Application/DTOs/Discounts/DiscountDtos.cs` — ApplyManualRequest
- `Application/Services/DiscountService.cs` — ApplyManualAsync, RemoveAsync
- `Application/Services/AppointmentService.cs` — handle manual discount in create/update
- `Api/Controllers/AppointmentsController.cs` — discount endpoints
- `Api/Controllers/ReportsController.cs` — discount report endpoint
- `Persistence/TenantDbContext.cs` — model config update
- Migration: `AddManualDiscountSupport`

### Backend (new DTOs)
- `Application/DTOs/Reports/DiscountReportDto.cs`

## Verification

1. `dotnet build` — clean
2. Migration applies + backfills existing AppointmentDiscount rows correctly
3. `POST /api/appointments` with `manualDiscount: {type:"Percentage", value:25, reason:"შობა"}` → შეიქმნება ad-hoc discount
4. `PUT /api/appointments/{id}` — დაუმატე ან წაშალე manual discount
5. `POST /api/appointments/{id}/discount` (Payment flow) — manual discount apply existing appointment-ზე
6. `GET /api/reports/discounts` — manual vs code breakdown ჩანს
7. ვერ შეიყვანო `code` და `manualDiscount` ერთად (validation error)
