namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Appointments;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Models;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class AppointmentService : IAppointmentService
{
    private readonly TenantDbContext _db;
    private readonly ISmsReminderEnqueuer _reminderEnqueuer;
    private readonly ILogger<AppointmentService> _logger;
    private readonly IDiscountService _discountService;
    private readonly IReviewService _reviewService;
    private readonly IAppointmentNotificationService _notificationService;

    public AppointmentService(
        TenantDbContext db,
        ISmsReminderEnqueuer reminderEnqueuer,
        ILogger<AppointmentService> logger,
        IDiscountService discountService,
        IReviewService reviewService,
        IAppointmentNotificationService notificationService)
    {
        _db = db;
        _reminderEnqueuer = reminderEnqueuer;
        _logger = logger;
        _discountService = discountService;
        _reviewService = reviewService;
        _notificationService = notificationService;
    }

    public async Task<PagedResult<AppointmentDto>> GetAppointmentsAsync(AppointmentFilterRequest filter)
    {
        var query = _db.Appointment.AsNoTracking().AsQueryable();

        if (filter.StartDate.HasValue)
            query = query.Where(a => a.StartTime >= filter.StartDate.Value);
        if (filter.EndDate.HasValue)
        {
            var endExclusive = filter.EndDate.Value.Date.AddDays(1);
            query = query.Where(a => a.StartTime < endExclusive);
        }
        if (filter.ClientId.HasValue)
            query = query.Where(a => a.ClientId == filter.ClientId.Value);
        if (filter.SpecialistId.HasValue)
            query = query.Where(a => a.SpecialistId == filter.SpecialistId.Value);
        if (filter.ServiceId.HasValue)
            query = query.Where(a =>
                a.ServiceId == filter.ServiceId.Value ||
                a.AppointmentServices.Any(aps => aps.ServiceId == filter.ServiceId.Value));

        if (!string.IsNullOrWhiteSpace(filter.Status)
            && Enum.TryParse<AppointmentStatus>(filter.Status, true, out var status))
        {
            query = query.Where(a => a.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.PaymentMethod))
        {
            if (string.Equals(filter.PaymentMethod, "UNPAID", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(a => a.PaymentMethod == null);
            }
            else if (Enum.TryParse<PaymentMethod>(filter.PaymentMethod, true, out var pm))
            {
                query = query.Where(a => a.PaymentMethod == pm);
            }
        }

        var totalCount = await query.CountAsync();

        // Sorting: default is StartTime desc (newest scheduled first). Supported fields:
        // "startTime" | "createdAt" (case-insensitive); direction "asc" | "desc".
        var sortField = (filter.SortBy ?? "startTime").Trim().ToLowerInvariant();
        var descending = !string.Equals(filter.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        query = sortField switch
        {
            "createdat" => descending
                ? query.OrderByDescending(a => a.CreatedAt)
                : query.OrderBy(a => a.CreatedAt),
            _ => descending
                ? query.OrderByDescending(a => a.StartTime)
                : query.OrderBy(a => a.StartTime),
        };

        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(a => new AppointmentDto
            {
                Id = a.Id,
                ClientId = a.ClientId,
                ClientName = a.Client.FirstName + " " + a.Client.LastName,
                ServiceId = a.ServiceId,
                ServiceName = a.Service.Name,
                SpecialistId = a.SpecialistId,
                SpecialistName = a.Specialist != null ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim() : null,
                SpecialistColor = a.Specialist != null ? a.Specialist.Color : null,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                IsEndTimeAuto = a.IsEndTimeAuto,
                Status = a.Status.ToString(),
                Notes = a.Notes,
                PaymentMethod = a.PaymentMethod.HasValue ? a.PaymentMethod.Value.ToString().ToUpper() : null,
                PaymentAmount = a.PaymentAmount,
                PaidAt = a.PaidAt,
                CreatedAt = a.CreatedAt,
                TotalPrice = a.AppointmentServices.Any() ? a.AppointmentServices.Sum(s => s.Price) : a.Service.Price,
                DiscountAmount = a.Discount != null ? a.Discount.DiscountAmount : (decimal?)null,
                FinalPrice = (a.AppointmentServices.Any() ? a.AppointmentServices.Sum(s => s.Price) : a.Service.Price)
                             - (a.Discount != null ? a.Discount.DiscountAmount : 0m),
                CommissionRate = a.Specialist != null ? a.Specialist.CommissionRate : (decimal?)null
            })
            .ToListAsync();

        return new PagedResult<AppointmentDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<AppointmentDetailDto> GetAppointmentByIdAsync(int id)
    {
        var appointment = await _db.Appointment.AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AppointmentDetailDto
            {
                Id = a.Id,
                ClientId = a.ClientId,
                ClientFirstName = a.Client.FirstName,
                ClientLastName = a.Client.LastName,
                ClientPhone = a.Client.Phone,
                ServiceId = a.ServiceId,
                ServiceName = a.Service.Name,
                ServiceDuration = a.Service.Duration,
                ServicePrice = a.Service.Price,
                SpecialistId = a.SpecialistId,
                SpecialistName = a.Specialist != null ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim() : null,
                SpecialistColor = a.Specialist != null ? a.Specialist.Color : null,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                IsEndTimeAuto = a.IsEndTimeAuto,
                Status = a.Status.ToString(),
                Notes = a.Notes,
                PaymentMethod = a.PaymentMethod.HasValue ? a.PaymentMethod.Value.ToString().ToUpper() : null,
                PaymentAmount = a.PaymentAmount,
                PaidAt = a.PaidAt,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt,
                TotalPrice = a.AppointmentServices.Any() ? a.AppointmentServices.Sum(s => s.Price) : a.Service.Price,
                DiscountAmount = a.Discount != null ? a.Discount.DiscountAmount : null,
                FinalPrice = (a.AppointmentServices.Any() ? a.AppointmentServices.Sum(s => s.Price) : a.Service.Price)
                             - (a.Discount != null ? a.Discount.DiscountAmount : 0m),
                CommissionRate = a.Specialist != null ? a.Specialist.CommissionRate : (decimal?)null,
                DiscountCode = a.Discount != null && a.Discount.DiscountCode != null ? a.Discount.DiscountCode.Code : null,
                DiscountSource = a.Discount != null
                    ? (a.Discount.DiscountCodeId.HasValue ? "Code" : "Manual")
                    : null,
                DiscountType = a.Discount != null ? a.Discount.Type.ToString() : null,
                DiscountValue = a.Discount != null ? a.Discount.Value : null,
                DiscountReason = a.Discount != null ? a.Discount.Reason : null
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("ჯავშანი", id);

        appointment.Reminders = await _db.SmsReminder.AsNoTracking()
            .Where(r => r.AppointmentId == id)
            .OrderBy(r => r.ScheduledAt)
            .Select(r => new SmsReminderDto
            {
                Id = r.Id,
                Type = r.Type.ToString(),
                ScheduledAt = r.ScheduledAt,
                Status = r.Status.ToString(),
                SentAt = r.SentAt
            })
            .ToListAsync();

        appointment.Services = await _db.AppointmentService.AsNoTracking()
            .Where(s => s.AppointmentId == id)
            .OrderBy(s => s.SortOrder)
            .Select(s => new AppointmentServiceDto
            {
                Id = s.Id,
                ServiceId = s.ServiceId,
                ServiceName = s.Service.Name,
                ServiceDescription = s.Service.Description,
                Price = s.Price,
                Duration = s.Duration,
                SortOrder = s.SortOrder,
                Products = s.Products
                    .OrderBy(p => p.Id)
                    .Select(p => new AppointmentServiceProductDto
                    {
                        Id = p.Id,
                        ProductId = p.ProductId,
                        ProductName = p.Product.Name,
                        Unit = p.Product.Unit,
                        Quantity = p.Quantity,
                        UnitPrice = p.UnitPrice
                    })
                    .ToList()
            })
            .ToListAsync();

        return appointment;
    }

    public async Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentRequest request, int changedByUserId = 0, string changedByName = "")
    {
        var client = await _db.Client.FindAsync(request.ClientId)
            ?? throw new NotFoundException("კლიენტი", request.ClientId);

        var serviceInputs = request.Services ?? [];
        int primaryServiceId;
        int totalDuration;

        if (serviceInputs.Count > 0)
        {
            primaryServiceId = serviceInputs[0].ServiceId;
            totalDuration = 0;
            foreach (var si in serviceInputs)
            {
                var svc = await _db.Service.FindAsync(si.ServiceId)
                    ?? throw new NotFoundException("სერვისი", si.ServiceId);
                totalDuration += svc.Duration;
            }
        }
        else if (request.ServiceId.HasValue)
        {
            primaryServiceId = request.ServiceId.Value;
            var service = await _db.Service.FindAsync(primaryServiceId)
                ?? throw new NotFoundException("სერვისი", primaryServiceId);
            totalDuration = service.Duration;
        }
        else
        {
            throw new ValidationException("serviceId", "სერვისი სავალდებულოა");
        }

        var endTime = request.EndTime ?? request.StartTime.AddMinutes(totalDuration);

        if (endTime <= request.StartTime)
            throw new ValidationException("endTime", "დასრულების დრო უნდა იყოს დაწყების დროის შემდეგ");

        var conflictQuery = _db.Appointment.Where(a =>
            a.Status == AppointmentStatus.Scheduled &&
            a.StartTime < endTime &&
            a.EndTime > request.StartTime);

        if (request.SpecialistId.HasValue)
            conflictQuery = conflictQuery.Where(a => a.SpecialistId == request.SpecialistId.Value);

        if (await conflictQuery.AnyAsync())
            throw new ConflictException("არჩეულ დროს უკვე არსებობს ჯავშანი");

        var requestedServiceIds = serviceInputs.Count > 0
            ? serviceInputs.Select(si => si.ServiceId).ToList()
            : new List<int> { primaryServiceId };

        await ValidateSpecialistAppointmentAsync(request.SpecialistId, request.StartTime, requestedServiceIds);

        var serviceConflict = await _db.AppointmentService
            .Where(aps =>
                aps.Appointment.Status == AppointmentStatus.Scheduled &&
                aps.Appointment.StartTime < endTime &&
                aps.Appointment.EndTime > request.StartTime &&
                requestedServiceIds.Contains(aps.ServiceId))
            .Select(aps => aps.Service.Name)
            .FirstOrDefaultAsync();

        if (serviceConflict is not null)
            throw new ConflictException($"არჩეულ დროს უკვე დაჯავშნულია სერვისი: {serviceConflict}");

        var clientCrossConflict = await _db.Appointment.AnyAsync(a =>
            a.Status == AppointmentStatus.Scheduled &&
            a.ClientId == request.ClientId &&
            a.SpecialistId != request.SpecialistId &&
            a.StartTime < endTime &&
            a.EndTime > request.StartTime);

        if (clientCrossConflict)
            throw new ConflictException("პაციენტი აღნიშნულ დროს ჩაწერილია სხვა სპეციალისტთან");

        var appointment = new Appointment
        {
            ClientId = request.ClientId,
            ServiceId = primaryServiceId,
            SpecialistId = request.SpecialistId,
            StartTime = request.StartTime,
            EndTime = endTime,
            IsEndTimeAuto = !request.EndTime.HasValue,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };

        _db.Appointment.Add(appointment);
        await _db.SaveChangesAsync();

        if (serviceInputs.Count > 0)
        {
            var sortOrder = 0;
            foreach (var si in serviceInputs)
            {
                var svc = (await _db.Service.FindAsync(si.ServiceId))!;
                var aptService = new AppointmentServiceEntity
                {
                    AppointmentId = appointment.Id,
                    ServiceId = si.ServiceId,
                    Price = svc.Price,
                    Duration = svc.Duration,
                    SortOrder = sortOrder++
                };
                _db.AppointmentService.Add(aptService);
                await _db.SaveChangesAsync();

                if (si.Products is { Count: > 0 })
                {
                    foreach (var pi in si.Products)
                    {
                        var product = await _db.Product.FindAsync(pi.ProductId)
                            ?? throw new NotFoundException("პროდუქტი", pi.ProductId);

                        _db.AppointmentServiceProduct.Add(new AppointmentServiceProduct
                        {
                            AppointmentServiceId = aptService.Id,
                            ProductId = pi.ProductId,
                            Quantity = pi.Quantity,
                            UnitPrice = product.Price
                        });
                    }
                    await _db.SaveChangesAsync();
                }
            }
        }
        else
        {
            var svc = (await _db.Service.FindAsync(primaryServiceId))!;
            _db.AppointmentService.Add(new AppointmentServiceEntity
            {
                AppointmentId = appointment.Id,
                ServiceId = primaryServiceId,
                Price = svc.Price,
                Duration = svc.Duration,
                SortOrder = 0
            });
            await _db.SaveChangesAsync();
        }

        _logger.LogInformation("ჯავშანი შეიქმნა: {AppointmentId}", appointment.Id);

        // Apply discount (code-based OR manual, mutually exclusive)
        if (!string.IsNullOrWhiteSpace(request.DiscountCode) || request.ManualDiscount != null)
        {
            if (!string.IsNullOrWhiteSpace(request.DiscountCode) && request.ManualDiscount != null)
                throw new ValidationException("discount", "ერთდროულად კოდით და ხელით ფასდაკლების გამოყენება შეუძლებელია");

            var totalPrice = await _db.AppointmentService
                .Where(s => s.AppointmentId == appointment.Id)
                .SumAsync(s => s.Price);

            if (!string.IsNullOrWhiteSpace(request.DiscountCode))
            {
                await _discountService.ApplyAsync(request.DiscountCode, appointment.Id, totalPrice, changedByUserId, changedByName);
            }
            else if (request.ManualDiscount != null)
            {
                await _discountService.ApplyManualAsync(
                    appointment.Id,
                    new DTOs.Discounts.ManualDiscountDto(
                        request.ManualDiscount.Type,
                        request.ManualDiscount.Value,
                        request.ManualDiscount.Reason),
                    totalPrice,
                    changedByUserId,
                    changedByName);
            }
        }

        try
        {
            await _reminderEnqueuer.EnqueueForAppointmentAsync(appointment.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMS reminders enqueue ჩავარდა (ჯავშანი {AppointmentId}) — ჯავშანი წარმატებით შეიქმნა", appointment.Id);
        }

        try
        {
            await _notificationService.SendCreatedAsync(appointment.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ჯავშნის დადასტურების SMS ჩავარდა (ჯავშანი {AppointmentId}) — ჯავშანი წარმატებით შეიქმნა", appointment.Id);
        }

        var primaryService = (await _db.Service.FindAsync(primaryServiceId))!;
        Specialist? specialist = null;
        if (request.SpecialistId.HasValue)
            specialist = await _db.Specialist.FindAsync(request.SpecialistId.Value);

        var createdServicesTotal = await _db.AppointmentService.AsNoTracking()
            .Where(s => s.AppointmentId == appointment.Id)
            .SumAsync(s => s.Price);
        var createdTotalPrice = createdServicesTotal > 0 ? createdServicesTotal : primaryService.Price;
        var createdDiscount = await _db.AppointmentDiscount.AsNoTracking()
            .Where(d => d.AppointmentId == appointment.Id)
            .Select(d => (decimal?)d.DiscountAmount)
            .FirstOrDefaultAsync();

        return new AppointmentDto
        {
            Id = appointment.Id, ClientId = appointment.ClientId,
            ClientName = $"{client.FirstName} {client.LastName}",
            ServiceId = appointment.ServiceId, ServiceName = primaryService.Name,
            SpecialistId = appointment.SpecialistId, SpecialistName = specialist != null ? $"{specialist.FirstName} {specialist.LastName}".Trim() : null,
            SpecialistColor = specialist?.Color,
            StartTime = appointment.StartTime, EndTime = appointment.EndTime,
            Status = appointment.Status.ToString(), Notes = appointment.Notes,
            CreatedAt = appointment.CreatedAt,
            TotalPrice = createdTotalPrice,
            DiscountAmount = createdDiscount,
            FinalPrice = createdTotalPrice - (createdDiscount ?? 0m),
            CommissionRate = specialist != null ? specialist.CommissionRate : (decimal?)null
        };
    }

    public async Task<AppointmentDto> UpdateAppointmentAsync(int id, UpdateAppointmentRequest request, int changedByUserId = 0, string changedByName = "", bool isSuperAdmin = false)
    {
        var appointment = await _db.Appointment
            .Include(a => a.Client)
            .Include(a => a.Service)
            .Include(a => a.Specialist)
            .FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new NotFoundException("ჯავშანი", id);

        var batchId = Guid.NewGuid();
        var changes = new List<AppointmentHistory>();

        void RecordChange(string field, string? oldVal, string? newVal)
        {
            if (oldVal == newVal) return;
            changes.Add(new AppointmentHistory
            {
                AppointmentId = id,
                BatchId = batchId,
                FieldName = field,
                OldValue = oldVal,
                NewValue = newVal,
                ChangedByUserId = changedByUserId,
                ChangedByName = changedByName,
                ChangedAt = DateTime.UtcNow
            });
        }

        var statusBecameTerminal = false;
        var statusReactivated = false;
        var becameCompleted = false;
        if (request.Status is not null && Enum.TryParse<AppointmentStatus>(request.Status, true, out var status))
        {
            var previousStatus = appointment.Status;
            if (previousStatus != status)
            {
                if ((status == AppointmentStatus.Completed || status == AppointmentStatus.NoShow)
                    && !isSuperAdmin && appointment.StartTime > DateTime.UtcNow)
                    throw new ValidationException("status", "ღილაკი ჯავშნის დროის დადგომამდე ხელმისაწვდომი არ არის");

                if (previousStatus == AppointmentStatus.Completed && await IsSubmittedToEhrAsync(id))
                    throw new ConflictException("ვიზიტი EHR-ში გადაცემულია, ამიტომ სტატუსი ვერ შეიცვლება");

                RecordChange("Status", previousStatus.ToString(), status.ToString());
                appointment.Status = status;

                if (status == AppointmentStatus.Completed && previousStatus != AppointmentStatus.Completed)
                {
                    await DecreaseProductStockAsync(id);
                    becameCompleted = true;
                }
                else if (previousStatus == AppointmentStatus.Completed && status != AppointmentStatus.Completed)
                    await RestoreProductStockAsync(id);

                if (status is AppointmentStatus.Cancelled
                              or AppointmentStatus.NoShow
                              or AppointmentStatus.Completed)
                    statusBecameTerminal = true;
                else if (status == AppointmentStatus.Scheduled && previousStatus != AppointmentStatus.Scheduled)
                    statusReactivated = true;
            }
        }

        if (request.PaymentMethod is not null)
        {
            if (!isSuperAdmin)
                throw new ValidationException("paymentMethod", "გადახდის მეთოდის ცვლილების უფლება არ გაქვთ");

            if (Enum.TryParse<PaymentMethod>(request.PaymentMethod, true, out var pm))
            {
                var oldPm = appointment.PaymentMethod?.ToString();
                if (oldPm != pm.ToString())
                    RecordChange("PaymentMethod", oldPm, pm.ToString());

                appointment.PaymentMethod = pm;
                appointment.PaidAt = DateTime.UtcNow;

                var aptServices = await _db.AppointmentService
                    .Where(s => s.AppointmentId == id)
                    .ToListAsync();
                var grossTotal = aptServices.Count > 0
                    ? aptServices.Sum(s => s.Price)
                    : appointment.Service.Price;

                // Subtract any active discount (code-based or manual) from payment amount
                var existingDiscount = await _db.AppointmentDiscount
                    .AsNoTracking()
                    .FirstOrDefaultAsync(ad => ad.AppointmentId == id);
                var discountAmount = existingDiscount?.DiscountAmount ?? 0m;
                appointment.PaymentAmount = Math.Max(0, grossTotal - discountAmount);
            }
        }

        if (request.Notes is not null && request.Notes != appointment.Notes)
        {
            var oldNotes = appointment.Notes?.Length > 200 ? appointment.Notes[..200] : appointment.Notes;
            var newNotes = request.Notes.Length > 200 ? request.Notes[..200] : request.Notes;
            RecordChange("Notes", oldNotes, newNotes);
            appointment.Notes = request.Notes;
        }

        if (request.SpecialistId.HasValue && request.SpecialistId.Value != appointment.SpecialistId)
        {
            var oldSpecName = appointment.Specialist != null ? $"{appointment.Specialist.FirstName} {appointment.Specialist.LastName}".Trim() : null;
            var newSpec = await _db.Specialist.FindAsync(request.SpecialistId.Value);
            var newSpecName = newSpec != null ? $"{newSpec.FirstName} {newSpec.LastName}".Trim() : null;
            RecordChange("Specialist", oldSpecName, newSpecName);
            appointment.SpecialistId = request.SpecialistId.Value;
        }

        // Track StartTime change for auto-recompute or manual shift logic below.
        var startTimeChanged = false;
        var oldStartTime = appointment.StartTime;
        if (request.StartTime.HasValue && request.StartTime.Value != appointment.StartTime)
        {
            RecordChange("StartTime", appointment.StartTime.ToString("yyyy-MM-dd HH:mm"), request.StartTime.Value.ToString("yyyy-MM-dd HH:mm"));
            appointment.StartTime = request.StartTime.Value;
            startTimeChanged = true;
        }

        if (request.ServiceId.HasValue && request.ServiceId.Value != appointment.ServiceId && request.Services is not { Count: > 0 })
        {
            appointment.ServiceId = request.ServiceId.Value;
        }

        // Persist updated services list (does NOT touch EndTime here; recompute happens at the end).
        var servicesChanged = false;
        var newTotalDuration = 0;
        if (request.Services is { Count: > 0 })
        {
            var oldServices = await _db.AppointmentService
                .Include(s => s.Service)
                .Where(s => s.AppointmentId == id)
                .OrderBy(s => s.SortOrder)
                .ToListAsync();

            var oldServiceNames = string.Join(", ", oldServices.Select(s => s.Service.Name));
            var newServiceNames = new List<string>();

            _db.AppointmentService.RemoveRange(oldServices);

            var sortOrder = 0;
            foreach (var si in request.Services)
            {
                var svc = await _db.Service.FindAsync(si.ServiceId)
                    ?? throw new NotFoundException("სერვისი", si.ServiceId);
                newServiceNames.Add(svc.Name);
                newTotalDuration += svc.Duration;

                _db.AppointmentService.Add(new AppointmentServiceEntity
                {
                    AppointmentId = id,
                    ServiceId = si.ServiceId,
                    Price = svc.Price,
                    Duration = svc.Duration,
                    SortOrder = sortOrder++
                });
            }

            var newNames = string.Join(", ", newServiceNames);
            if (oldServiceNames != newNames)
            {
                RecordChange("Services", oldServiceNames, newNames);
                servicesChanged = true;
            }

            appointment.ServiceId = request.Services[0].ServiceId;

            if (appointment.PaymentMethod is not null && request.PaymentMethod is not null)
            {
                var newAmount = request.Services.Sum(si =>
                    _db.Service.Local.FirstOrDefault(s => s.Id == si.ServiceId)?.Price
                    ?? _db.Service.AsNoTracking().First(s => s.Id == si.ServiceId).Price);
                appointment.PaymentAmount = newAmount;
            }
        }

        // EndTime resolution — honours client-supplied EndTime / IsEndTimeAuto authority rules.
        // 1) Explicit EndTime in request wins; flips flag to manual.
        // 2) IsEndTimeAuto=true reset signal triggers recompute using current Σduration.
        // 3) Auto + (start or services changed) → recompute from Σduration.
        // 4) Manual + StartTime changed → shift EndTime by the same delta (preserve duration).
        // 5) Manual + Services changed (no other signal) → keep EndTime unchanged.
        if (request.EndTime.HasValue && request.EndTime.Value != appointment.EndTime)
        {
            RecordChange("EndTime", appointment.EndTime.ToString("yyyy-MM-dd HH:mm"), request.EndTime.Value.ToString("yyyy-MM-dd HH:mm"));
            appointment.EndTime = request.EndTime.Value;
            appointment.IsEndTimeAuto = false;
        }
        else if (request.IsEndTimeAuto == true)
        {
            var totalDuration = servicesChanged ? newTotalDuration : await ComputeTotalDurationAsync(appointment);
            appointment.EndTime = appointment.StartTime.AddMinutes(totalDuration);
            appointment.IsEndTimeAuto = true;
        }
        else if (appointment.IsEndTimeAuto && (startTimeChanged || servicesChanged))
        {
            var totalDuration = servicesChanged ? newTotalDuration : await ComputeTotalDurationAsync(appointment);
            appointment.EndTime = appointment.StartTime.AddMinutes(totalDuration);
        }
        else if (!appointment.IsEndTimeAuto && startTimeChanged)
        {
            var delta = appointment.StartTime - oldStartTime;
            appointment.EndTime = appointment.EndTime + delta;
        }

        if (request.IsEndTimeAuto == false && appointment.IsEndTimeAuto)
        {
            appointment.IsEndTimeAuto = false;
        }

        if (appointment.EndTime <= appointment.StartTime)
            throw new ValidationException("endTime", "დასრულების დრო უნდა იყოს დაწყების დროის შემდეგ");

        if (appointment.Status == AppointmentStatus.Scheduled
            && (request.StartTime.HasValue || request.EndTime.HasValue || request.Services is { Count: > 0 } || request.ServiceId.HasValue))
        {
            var currentServiceIds = request.Services is { Count: > 0 }
                ? request.Services.Select(si => si.ServiceId).ToList()
                : new List<int> { appointment.ServiceId };

            var serviceConflict = await _db.AppointmentService
                .Where(aps =>
                    aps.AppointmentId != id &&
                    aps.Appointment.Status == AppointmentStatus.Scheduled &&
                    aps.Appointment.StartTime < appointment.EndTime &&
                    aps.Appointment.EndTime > appointment.StartTime &&
                    currentServiceIds.Contains(aps.ServiceId))
                .Select(aps => aps.Service.Name)
                .FirstOrDefaultAsync();

            if (serviceConflict is not null)
                throw new ConflictException($"არჩეულ დროს უკვე დაჯავშნულია სერვისი: {serviceConflict}");
        }

        if (appointment.SpecialistId.HasValue && appointment.Status == AppointmentStatus.Scheduled)
        {
            var finalServiceIds = request.Services is { Count: > 0 }
                ? request.Services.Select(si => si.ServiceId).ToList()
                : await _db.AppointmentService.AsNoTracking()
                    .Where(s => s.AppointmentId == id)
                    .Select(s => s.ServiceId)
                    .ToListAsync();

            if (finalServiceIds.Count == 0)
                finalServiceIds = new List<int> { appointment.ServiceId };

            await ValidateSpecialistAppointmentAsync(appointment.SpecialistId, appointment.StartTime, finalServiceIds);
        }

        appointment.UpdatedAt = DateTime.UtcNow;

        if (changes.Count > 0)
            _db.AppointmentHistory.AddRange(changes);

        await _db.SaveChangesAsync();

        try
        {
            if (statusBecameTerminal)
            {
                await _reminderEnqueuer.CancelPendingForAppointmentAsync(id);
            }
            else if (statusReactivated)
            {
                await _reminderEnqueuer.EnqueueForAppointmentAsync(id);
            }
            else if (startTimeChanged && appointment.Status == AppointmentStatus.Scheduled)
            {
                await _reminderEnqueuer.CancelPendingForAppointmentAsync(id);
                await _reminderEnqueuer.EnqueueForAppointmentAsync(id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SMS reminders ცვლილება ჩავარდა (ჯავშანი {AppointmentId}) — ჯავშანი წარმატებით განახლდა", id);
        }

        if (becameCompleted)
        {
            try
            {
                await _reviewService.CreateAndNotifyAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "შეფასების შექმნა/SMS ჩავარდა (ჯავშანი {AppointmentId}) — ჯავშანი წარმატებით განახლდა", id);
            }
        }

        // Apply / update / remove discount on this appointment.
        // Both ADMIN and SUPERADMIN can manage discounts on appointments.
        if (request.RemoveDiscount)
        {
            await _discountService.RemoveAsync(id, changedByUserId, changedByName);
        }
        else if (!string.IsNullOrWhiteSpace(request.DiscountCode) && request.ManualDiscount != null)
        {
            throw new ValidationException("discount", "ერთდროულად კოდით და ხელით ფასდაკლების გამოყენება შეუძლებელია");
        }
        else if (!string.IsNullOrWhiteSpace(request.DiscountCode))
        {
            var totalPrice = await _db.AppointmentService
                .Where(s => s.AppointmentId == id)
                .SumAsync(s => s.Price);
            await _discountService.ApplyAsync(request.DiscountCode, id, totalPrice, changedByUserId, changedByName);
        }
        else if (request.ManualDiscount != null)
        {
            var totalPrice = await _db.AppointmentService
                .Where(s => s.AppointmentId == id)
                .SumAsync(s => s.Price);
            await _discountService.ApplyManualAsync(
                id,
                new DTOs.Discounts.ManualDiscountDto(
                    request.ManualDiscount.Type,
                    request.ManualDiscount.Value,
                    request.ManualDiscount.Reason),
                totalPrice,
                changedByUserId,
                changedByName);
        }

        if (request.SpecialistId.HasValue)
            await _db.Entry(appointment).Reference(a => a.Specialist).LoadAsync();

        await _db.Entry(appointment).Reference(a => a.Service).LoadAsync();

        var updatedServicesTotal = await _db.AppointmentService.AsNoTracking()
            .Where(s => s.AppointmentId == appointment.Id)
            .SumAsync(s => s.Price);
        var updatedTotalPrice = updatedServicesTotal > 0 ? updatedServicesTotal : appointment.Service.Price;
        var updatedDiscount = await _db.AppointmentDiscount.AsNoTracking()
            .Where(d => d.AppointmentId == appointment.Id)
            .Select(d => (decimal?)d.DiscountAmount)
            .FirstOrDefaultAsync();

        return new AppointmentDto
        {
            Id = appointment.Id, ClientId = appointment.ClientId,
            ClientName = $"{appointment.Client.FirstName} {appointment.Client.LastName}",
            ServiceId = appointment.ServiceId, ServiceName = appointment.Service.Name,
            SpecialistId = appointment.SpecialistId, SpecialistName = appointment.Specialist != null ? $"{appointment.Specialist.FirstName} {appointment.Specialist.LastName}".Trim() : null,
            SpecialistColor = appointment.Specialist?.Color,
            StartTime = appointment.StartTime, EndTime = appointment.EndTime,
            Status = appointment.Status.ToString(), Notes = appointment.Notes,
            PaymentMethod = appointment.PaymentMethod?.ToString()?.ToUpperInvariant(),
            PaymentAmount = appointment.PaymentAmount, PaidAt = appointment.PaidAt,
            CreatedAt = appointment.CreatedAt,
            TotalPrice = updatedTotalPrice,
            DiscountAmount = updatedDiscount,
            FinalPrice = updatedTotalPrice - (updatedDiscount ?? 0m),
            CommissionRate = appointment.Specialist != null ? appointment.Specialist.CommissionRate : (decimal?)null
        };
    }

    public async Task<List<AppointmentHistoryDto>> GetAppointmentHistoryAsync(int appointmentId)
    {
        return await _db.AppointmentHistory.AsNoTracking()
            .Where(h => h.AppointmentId == appointmentId)
            .OrderByDescending(h => h.ChangedAt)
            .ThenByDescending(h => h.Id)
            .Select(h => new AppointmentHistoryDto
            {
                Id = h.Id,
                AppointmentId = h.AppointmentId,
                BatchId = h.BatchId,
                FieldName = h.FieldName,
                OldValue = h.OldValue,
                NewValue = h.NewValue,
                ChangedByUserId = h.ChangedByUserId,
                ChangedByName = h.ChangedByName,
                ChangedAt = h.ChangedAt
            })
            .ToListAsync();
    }

    private Task<bool> IsSubmittedToEhrAsync(int appointmentId)
        => _db.VisitRecord.AnyAsync(r => r.AppointmentId == appointmentId && r.Status == VisitRecordStatus.Submitted);

    public async Task DeleteAppointmentAsync(int id, int userId, string userName)
    {
        var appointment = await _db.Appointment.FindAsync(id)
            ?? throw new NotFoundException("ჯავშანი", id);

        if (await IsSubmittedToEhrAsync(id))
            throw new ConflictException("ვიზიტი EHR-ში გადაცემულია, ამიტომ ვერ წაიშლება");

        // სამედიცინო ჩანაწერი ჯავშანთან ერთად იშლება, ამიტომ წაშლა ჟურნალში რჩება.
        if (await _db.VisitRecord.AnyAsync(r => r.AppointmentId == id))
        {
            _db.VisitRecordAccessLog.Add(new VisitRecordAccessLog
            {
                Action = VisitRecordAction.Deleted,
                UserId = userId == 0 ? null : userId,
                UserName = userName,
                AppointmentId = id,
                ClientId = appointment.ClientId,
                CreatedAt = DateTime.UtcNow
            });
        }

        _db.Appointment.Remove(appointment);
        await _db.SaveChangesAsync();
    }

    public async Task<List<AppointmentDto>> GetByDateRangeAsync(DateTime startDate, DateTime endDate, int? specialistId = null, string? status = null)
    {
        var startDay = startDate.Date;
        var endDay = endDate.Date;

        var query = _db.Appointment.AsNoTracking()
            .Where(a => a.StartTime.Date >= startDay && a.StartTime.Date <= endDay);

        if (!string.IsNullOrWhiteSpace(status)
            && Enum.TryParse<AppointmentStatus>(status, true, out var st))
        {
            query = query.Where(a => a.Status == st);
        }

        if (specialistId.HasValue)
            query = query.Where(a => a.SpecialistId == specialistId.Value);

        return await query
            .OrderBy(a => a.StartTime)
            .Select(a => new AppointmentDto
            {
                Id = a.Id,
                ClientId = a.ClientId,
                ClientName = a.Client.FirstName + " " + a.Client.LastName,
                ServiceId = a.ServiceId,
                ServiceName = a.Service.Name,
                SpecialistId = a.SpecialistId,
                SpecialistName = a.Specialist != null ? (a.Specialist.FirstName + " " + a.Specialist.LastName).Trim() : null,
                SpecialistColor = a.Specialist != null ? a.Specialist.Color : null,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                IsEndTimeAuto = a.IsEndTimeAuto,
                Status = a.Status.ToString(),
                Notes = a.Notes,
                PaymentMethod = a.PaymentMethod.HasValue ? a.PaymentMethod.Value.ToString().ToUpper() : null,
                PaymentAmount = a.PaymentAmount,
                PaidAt = a.PaidAt,
                CreatedAt = a.CreatedAt,
                TotalPrice = a.AppointmentServices.Any() ? a.AppointmentServices.Sum(s => s.Price) : a.Service.Price,
                DiscountAmount = a.Discount != null ? a.Discount.DiscountAmount : (decimal?)null,
                FinalPrice = (a.AppointmentServices.Any() ? a.AppointmentServices.Sum(s => s.Price) : a.Service.Price)
                             - (a.Discount != null ? a.Discount.DiscountAmount : 0m),
                CommissionRate = a.Specialist != null ? a.Specialist.CommissionRate : (decimal?)null
            })
            .ToListAsync();
    }

    private async Task ValidateSpecialistAppointmentAsync(int? specialistId, DateTime startTime, IEnumerable<int> serviceIds)
    {
        if (!specialistId.HasValue) return;

        var specialist = await _db.Specialist.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == specialistId.Value);
        if (specialist is null)
            throw new NotFoundException("სპეციალისტი", specialistId.Value);

        var date = startTime.Date;
        var isWorkingDate = await _db.SpecialistWorkingDate.AsNoTracking()
            .AnyAsync(d => d.SpecialistId == specialistId.Value && d.Date == date);

        if (!isWorkingDate)
            throw new ValidationException("specialistId", $"სპეციალისტი {specialist.FirstName} {specialist.LastName} ამ დღეს არ მუშაობს");

        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0) return;

        var assigned = await _db.SpecialistService.AsNoTracking()
            .Where(ss => ss.SpecialistId == specialistId.Value)
            .Select(ss => ss.ServiceId)
            .ToListAsync();

        var missing = ids.Except(assigned).ToList();
        if (missing.Count > 0)
        {
            var name = await _db.Service.AsNoTracking()
                .Where(s => s.Id == missing[0])
                .Select(s => s.Name)
                .FirstOrDefaultAsync() ?? $"#{missing[0]}";
            throw new ValidationException("specialistId", $"სპეციალისტი {specialist.FirstName} {specialist.LastName} არ აკეთებს სერვისს: {name}");
        }
    }

    private async Task<int> ComputeTotalDurationAsync(Appointment appointment)
    {
        var aptServices = await _db.AppointmentService.AsNoTracking()
            .Where(s => s.AppointmentId == appointment.Id)
            .ToListAsync();

        if (aptServices.Count > 0)
            return aptServices.Sum(s => s.Duration);

        return appointment.Service?.Duration
            ?? (await _db.Service.FindAsync(appointment.ServiceId))?.Duration
            ?? 0;
    }

    private async Task DecreaseProductStockAsync(int appointmentId)
    {
        var appointmentProducts = await _db.AppointmentServiceProduct
            .Include(asp => asp.Product)
            .Include(asp => asp.AppointmentService)
            .Where(asp => asp.AppointmentService.AppointmentId == appointmentId)
            .ToListAsync();

        foreach (var asp in appointmentProducts)
        {
            asp.Product.StockQuantity -= asp.Quantity;
            if (asp.Product.StockQuantity < 0) asp.Product.StockQuantity = 0;
            asp.Product.UpdatedAt = DateTime.UtcNow;
        }

        if (appointmentProducts.Count > 0)
        {
            await _db.SaveChangesAsync();
            _logger.LogInformation("მარაგი შემცირდა ჯავშნის დასრულების შედეგად: {AppointmentId}", appointmentId);
        }
    }

    private async Task RestoreProductStockAsync(int appointmentId)
    {
        var appointmentProducts = await _db.AppointmentServiceProduct
            .Include(asp => asp.Product)
            .Include(asp => asp.AppointmentService)
            .Where(asp => asp.AppointmentService.AppointmentId == appointmentId)
            .ToListAsync();

        foreach (var asp in appointmentProducts)
        {
            asp.Product.StockQuantity += asp.Quantity;
            asp.Product.UpdatedAt = DateTime.UtcNow;
        }

        if (appointmentProducts.Count > 0)
        {
            await _db.SaveChangesAsync();
            _logger.LogInformation("მარაგი დაბრუნდა ჯავშნის სტატუსის ცვლილების შედეგად: {AppointmentId}", appointmentId);
        }
    }
}
