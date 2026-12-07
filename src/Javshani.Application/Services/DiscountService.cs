namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Javshani.Application.DTOs.Discounts;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class DiscountService : IDiscountService
{
    private readonly TenantDbContext _db;

    public DiscountService(TenantDbContext db)
    {
        _db = db;
    }

    public async Task<List<DiscountCodeDto>> GetAllAsync()
    {
        return await _db.DiscountCode
            .AsNoTracking()
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new DiscountCodeDto
            {
                Id = d.Id,
                Code = d.Code,
                Type = d.Type.ToString(),
                Value = d.Value,
                MaxUses = d.MaxUses,
                UsedCount = d.UsedCount,
                ExpiresAt = d.ExpiresAt,
                IsActive = d.IsActive,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<DiscountCodeDto> CreateAsync(CreateDiscountRequest request, int createdByUserId)
    {
        if (!Enum.TryParse<DiscountType>(request.Type, true, out var discountType))
            throw new ValidationException("type", "ტიპი უნდა იყოს Percentage ან Fixed");

        if (request.Value <= 0)
            throw new ValidationException("value", "მნიშვნელობა უნდა იყოს 0-ზე მეტი");

        if (discountType == DiscountType.Percentage && request.Value > 100)
            throw new ValidationException("value", "პროცენტი არ შეიძლება 100-ზე მეტი იყოს");

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? await GenerateUniqueCodeAsync()
            : request.Code.Trim().ToUpperInvariant();

        var exists = await _db.DiscountCode.AnyAsync(d => d.Code == code);
        if (exists)
            throw new ConflictException($"კოდი '{code}' უკვე არსებობს");

        var entity = new DiscountCode
        {
            Code = code,
            Type = discountType,
            Value = request.Value,
            MaxUses = request.MaxUses,
            ExpiresAt = request.ExpiresAt,
            IsActive = true,
            UsedCount = 0,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };

        _db.DiscountCode.Add(entity);
        await _db.SaveChangesAsync();

        return new DiscountCodeDto
        {
            Id = entity.Id,
            Code = entity.Code,
            Type = entity.Type.ToString(),
            Value = entity.Value,
            MaxUses = entity.MaxUses,
            UsedCount = entity.UsedCount,
            ExpiresAt = entity.ExpiresAt,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt
        };
    }

    public async Task DeactivateAsync(int id)
    {
        var entity = await _db.DiscountCode.FindAsync(id)
            ?? throw new NotFoundException("ფასდაკლების კოდი", id);

        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<ValidateDiscountResponse> ValidateAsync(ValidateDiscountRequest request)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var discount = await _db.DiscountCode
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Code == code);

        if (discount == null || !discount.IsActive)
            throw new ValidationException("code", "კოდი არასწორია ან გამორთულია");

        if (discount.ExpiresAt.HasValue && discount.ExpiresAt.Value < DateTime.UtcNow)
            throw new ValidationException("code", "კოდის ვადა გასულია");

        if (discount.MaxUses.HasValue && discount.UsedCount >= discount.MaxUses.Value)
            throw new ValidationException("code", "კოდის გამოყენების ლიმიტი ამოიწურა");

        var discountAmount = CalculateDiscount(discount.Type, discount.Value, request.TotalPrice);
        var finalPrice = Math.Max(0, request.TotalPrice - discountAmount);

        return new ValidateDiscountResponse(
            code,
            discount.Type.ToString(),
            discount.Value,
            discountAmount,
            finalPrice
        );
    }

    public async Task<AppointmentDiscount?> ApplyAsync(string code, int appointmentId, decimal totalPrice,
        int changedByUserId = 0, string changedByName = "")
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var discount = await _db.DiscountCode
            .FirstOrDefaultAsync(d => d.Code == normalizedCode);

        if (discount == null || !discount.IsActive)
            return null;

        if (discount.ExpiresAt.HasValue && discount.ExpiresAt.Value < DateTime.UtcNow)
            return null;

        if (discount.MaxUses.HasValue && discount.UsedCount >= discount.MaxUses.Value)
            return null;

        // Capture old discount BEFORE removing it (for audit)
        var oldSnapshot = await GetDiscountSnapshotAsync(appointmentId);

        // Remove any existing discount on this appointment first
        await RemoveAsync(appointmentId);

        var discountAmount = CalculateDiscount(discount.Type, discount.Value, totalPrice);

        var appointmentDiscount = new AppointmentDiscount
        {
            AppointmentId = appointmentId,
            DiscountCodeId = discount.Id,
            Type = discount.Type,
            Value = discount.Value,
            DiscountAmount = discountAmount,
            Reason = null,
            AppliedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        discount.UsedCount++;
        discount.UpdatedAt = DateTime.UtcNow;

        _db.AppointmentDiscount.Add(appointmentDiscount);

        var newSnapshot = FormatDiscount(discount.Type, discount.Value, discount.Code, null, discountAmount);
        AddDiscountHistory(appointmentId, oldSnapshot, newSnapshot, changedByUserId, changedByName);

        await _db.SaveChangesAsync();

        return appointmentDiscount;
    }

    public async Task<AppointmentDiscount> ApplyManualAsync(int appointmentId, ManualDiscountDto manual, decimal totalPrice,
        int changedByUserId = 0, string changedByName = "")
    {
        if (!Enum.TryParse<DiscountType>(manual.Type, true, out var discountType))
            throw new ValidationException("type", "ტიპი უნდა იყოს Percentage ან Fixed");

        if (manual.Value <= 0)
            throw new ValidationException("value", "მნიშვნელობა უნდა იყოს 0-ზე მეტი");

        if (discountType == DiscountType.Percentage && manual.Value > 100)
            throw new ValidationException("value", "პროცენტი არ შეიძლება 100-ზე მეტი იყოს");

        var appointmentExists = await _db.Appointment.AnyAsync(a => a.Id == appointmentId);
        if (!appointmentExists)
            throw new NotFoundException("ჯავშანი", appointmentId);

        // Capture old discount BEFORE removing it (for audit)
        var oldSnapshot = await GetDiscountSnapshotAsync(appointmentId);

        // Remove any existing discount on this appointment first
        await RemoveAsync(appointmentId);

        var discountAmount = CalculateDiscount(discountType, manual.Value, totalPrice);
        var trimmedReason = string.IsNullOrWhiteSpace(manual.Reason) ? null : manual.Reason.Trim();

        var appointmentDiscount = new AppointmentDiscount
        {
            AppointmentId = appointmentId,
            DiscountCodeId = null,
            Type = discountType,
            Value = manual.Value,
            DiscountAmount = discountAmount,
            Reason = trimmedReason,
            AppliedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        _db.AppointmentDiscount.Add(appointmentDiscount);

        var newSnapshot = FormatDiscount(discountType, manual.Value, null, trimmedReason, discountAmount);
        AddDiscountHistory(appointmentId, oldSnapshot, newSnapshot, changedByUserId, changedByName);

        await _db.SaveChangesAsync();

        return appointmentDiscount;
    }

    public async Task RemoveAsync(int appointmentId, int changedByUserId = 0, string changedByName = "")
    {
        var existing = await _db.AppointmentDiscount
            .Include(ad => ad.DiscountCode)
            .FirstOrDefaultAsync(ad => ad.AppointmentId == appointmentId);

        if (existing == null)
            return;

        // Snapshot for audit BEFORE removal
        var oldSnapshot = FormatDiscount(existing.Type, existing.Value, existing.DiscountCode?.Code, existing.Reason, existing.DiscountAmount);

        // If code-based, decrement the code's usage counter
        if (existing.DiscountCodeId.HasValue && existing.DiscountCode != null)
        {
            existing.DiscountCode.UsedCount = Math.Max(0, existing.DiscountCode.UsedCount - 1);
            existing.DiscountCode.UpdatedAt = DateTime.UtcNow;
        }

        _db.AppointmentDiscount.Remove(existing);

        // Only write history if this is a direct removal (caller supplied user context).
        // Internal calls (ApplyAsync/ApplyManualAsync re-applying) pass 0/"" and write their own combined entry.
        if (changedByUserId > 0 || !string.IsNullOrWhiteSpace(changedByName))
        {
            AddDiscountHistory(appointmentId, oldSnapshot, null, changedByUserId, changedByName);
        }

        await _db.SaveChangesAsync();
    }

    private async Task<string?> GetDiscountSnapshotAsync(int appointmentId)
    {
        var current = await _db.AppointmentDiscount
            .AsNoTracking()
            .Include(ad => ad.DiscountCode)
            .FirstOrDefaultAsync(ad => ad.AppointmentId == appointmentId);
        return current == null
            ? null
            : FormatDiscount(current.Type, current.Value, current.DiscountCode?.Code, current.Reason, current.DiscountAmount);
    }

    private static string FormatDiscount(DiscountType type, decimal value, string? code, string? reason, decimal amount)
    {
        var unit = type == DiscountType.Percentage ? "%" : "₾";
        var sb = $"{value}{unit}";
        if (!string.IsNullOrEmpty(code)) sb += $" [{code}]";
        if (!string.IsNullOrEmpty(reason)) sb += $" ({reason})";
        sb += $" → -{amount}₾";
        return sb;
    }

    private void AddDiscountHistory(int appointmentId, string? oldVal, string? newVal, int userId, string userName)
    {
        if (oldVal == newVal) return;
        _db.AppointmentHistory.Add(new AppointmentHistory
        {
            AppointmentId = appointmentId,
            BatchId = Guid.NewGuid(),
            FieldName = "Discount",
            OldValue = oldVal,
            NewValue = newVal,
            ChangedByUserId = userId,
            ChangedByName = userName,
            ChangedAt = DateTime.UtcNow
        });
    }

    public async Task<DiscountReportDto> GetReportAsync(DateTime startDate, DateTime endDate)
    {
        var rangeStart = startDate.Date;
        var rangeEnd = endDate.Date.AddDays(1);

        var discounts = await _db.AppointmentDiscount
            .AsNoTracking()
            .Where(ad => ad.AppliedAt >= rangeStart && ad.AppliedAt < rangeEnd)
            .ToListAsync();

        var codeBased = discounts.Where(d => d.DiscountCodeId.HasValue).ToList();
        var manual = discounts.Where(d => !d.DiscountCodeId.HasValue).ToList();

        var byReason = manual
            .GroupBy(d => string.IsNullOrWhiteSpace(d.Reason) ? null : d.Reason)
            .Select(g => new DiscountReasonBreakdown(g.Key, g.Count(), g.Sum(x => x.DiscountAmount)))
            .OrderByDescending(r => r.TotalAmount)
            .ToList();

        return new DiscountReportDto(
            TotalDiscountAmount: discounts.Sum(d => d.DiscountAmount),
            TotalDiscountCount: discounts.Count,
            CodeBasedAmount: codeBased.Sum(d => d.DiscountAmount),
            CodeBasedCount: codeBased.Count,
            ManualAmount: manual.Sum(d => d.DiscountAmount),
            ManualCount: manual.Count,
            ByReason: byReason
        );
    }

    private static decimal CalculateDiscount(DiscountType type, decimal value, decimal totalPrice)
    {
        return type == DiscountType.Percentage
            ? Math.Round(totalPrice * value / 100, 2)
            : Math.Min(value, totalPrice);
    }

    private async Task<string> GenerateUniqueCodeAsync()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var random = new Random();
        string code;
        do
        {
            code = new string(Enumerable.Range(0, 8).Select(_ => chars[random.Next(chars.Length)]).ToArray());
        }
        while (await _db.DiscountCode.AnyAsync(d => d.Code == code));
        return code;
    }
}
