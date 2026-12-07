namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Reviews;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Models;
using Javshani.Domain.Entities;
using Javshani.Persistence;
using Javshani.Common.Tenancy;

public class ReviewService : IReviewService
{
    private readonly TenantDbContext _db;
    private readonly ISmsService _smsService;
    private readonly ISmsQueueService _smsQueueService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ReviewService> _logger;
    private readonly ITenantContext _tenant;

    public ReviewService(
        TenantDbContext db,
        ISmsService smsService,
        ISmsQueueService smsQueueService,
        IConfiguration configuration,
        ILogger<ReviewService> logger,
        ITenantContext tenant)
    {
        _db = db;
        _smsService = smsService;
        _smsQueueService = smsQueueService;
        _configuration = configuration;
        _logger = logger;
        _tenant = tenant;
    }

    public async Task CreateAndNotifyAsync(int appointmentId)
    {
        var review = await _db.Review
            .FirstOrDefaultAsync(r => r.AppointmentId == appointmentId);

        if (review is null)
        {
            review = new Review
            {
                AppointmentId = appointmentId,
                Token = Guid.NewGuid().ToString("N"),
                IsSubmitted = false,
                CreatedAt = DateTime.UtcNow
            };
            _db.Review.Add(review);
            await _db.SaveChangesAsync();
        }

        if (!await _smsQueueService.IsSmsEnabledAsync())
        {
            _logger.LogInformation(
                "შეფასების SMS გამოტოვდა — SMS გათიშულია (ჯავშანი {AppointmentId})", appointmentId);
            return;
        }

        var appointment = await _db.Appointment.AsNoTracking()
            .Include(a => a.Client)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment?.Client is null)
        {
            _logger.LogWarning(
                "შეფასების SMS გამოტოვდა — ჯავშანი/კლიენტი ვერ მოიძებნა ({AppointmentId})", appointmentId);
            return;
        }

        var phone = appointment.Client.Phone?.Trim();
        if (string.IsNullOrWhiteSpace(phone))
        {
            _logger.LogWarning(
                "შეფასების SMS გამოტოვდა — კლიენტის ტელეფონი ცარიელია (ჯავშანი {AppointmentId})", appointmentId);
            return;
        }

        var settings = await _db.Setting.AsNoTracking()
            .Where(s => s.Key == "sms.template.review" || s.Key == "sms.clinicName")
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        var clinicName = settings.GetValueOrDefault("sms.clinicName") ?? string.Empty;
        var template = settings.GetValueOrDefault("sms.template.review")
            ?? "{clientFirstName}, თქვენი ვიზიტი დასრულდა. გთხოვთ შეგვაფასოთ, ეს ჩვენთვის ძალიან მნიშვნელოვანია: {link}";

        // შეფასების ბმული ორგანიზაციის საკუთარ საიტზე უნდა გაიხსნას
        var publicUrl = (_tenant.Current?.Branding.PublicUrl ?? _configuration["App:PublicUrl"] ?? string.Empty).TrimEnd('/');
        var link = $"{publicUrl}/review/{review.Token}";

        var message = template
            .Replace("{clinicName}", clinicName)
            .Replace("{clientFirstName}", appointment.Client.FirstName ?? string.Empty)
            .Replace("{link}", link);

        await _smsService.SendSmsAsync(phone, message);
        _logger.LogInformation("შეფასების SMS გაიგზავნა (ჯავშანი {AppointmentId})", appointmentId);
    }

    public async Task<PublicReviewDto> GetByTokenAsync(string token)
    {
        var review = await _db.Review.AsNoTracking()
            .Include(r => r.Appointment).ThenInclude(a => a.Client)
            .Include(r => r.Appointment).ThenInclude(a => a.Service)
            .Include(r => r.Appointment).ThenInclude(a => a.Specialist)
            .FirstOrDefaultAsync(r => r.Token == token)
            ?? throw new NotFoundException("შეფასება ვერ მოიძებნა");

        var clinicName = await _db.Setting.AsNoTracking()
            .Where(s => s.Key == "sms.clinicName")
            .Select(s => s.Value)
            .FirstOrDefaultAsync() ?? string.Empty;

        var appointment = review.Appointment;
        var specialistName = appointment.Specialist != null
            ? $"{appointment.Specialist.FirstName} {appointment.Specialist.LastName}".Trim()
            : string.Empty;

        return new PublicReviewDto(
            clinicName,
            appointment.Client.FirstName,
            appointment.Service.Name,
            specialistName,
            appointment.StartTime,
            review.IsSubmitted,
            review.Rating,
            review.Comment);
    }

    public async Task<bool> SubmitAsync(string token, SubmitReviewRequest request)
    {
        if (request.Rating < 1 || request.Rating > 5)
            throw new ValidationException("rating", "შეფასება უნდა იყოს 1-დან 5-მდე");

        var review = await _db.Review
            .FirstOrDefaultAsync(r => r.Token == token)
            ?? throw new NotFoundException("შეფასება ვერ მოიძებნა");

        if (review.IsSubmitted)
            throw new ConflictException("შეფასება უკვე გაგზავნილია");

        var comment = request.Comment?.Trim();
        if (comment is { Length: > 1000 })
            comment = comment[..1000];

        review.Rating = request.Rating;
        review.Comment = comment;
        review.IsSubmitted = true;
        review.SubmittedAt = DateTime.UtcNow;
        review.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<PagedResult<AdminReviewDto>> GetSubmittedAsync(ReviewFilterRequest filter)
    {
        var query = _db.Review.AsNoTracking().Where(r => r.IsSubmitted);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.SubmittedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(r => new AdminReviewDto(
                r.Id,
                r.AppointmentId,
                r.Appointment.Client.FirstName + " " + r.Appointment.Client.LastName,
                r.Appointment.Service.Name,
                r.Rating!.Value,
                r.Comment,
                r.SubmittedAt!.Value))
            .ToListAsync();

        return new PagedResult<AdminReviewDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }
}
