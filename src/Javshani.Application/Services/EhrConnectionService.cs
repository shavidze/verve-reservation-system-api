namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.EhrConnection;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class EhrConnectionService : IEhrConnectionService
{
    private readonly TenantDbContext _db;
    private readonly IEhrClient _ehrClient;
    private readonly ISecretProtector _protector;
    private readonly ILogger<EhrConnectionService> _logger;

    public EhrConnectionService(
        TenantDbContext db, IEhrClient ehrClient, ISecretProtector protector, ILogger<EhrConnectionService> logger)
    {
        _db = db;
        _ehrClient = ehrClient;
        _protector = protector;
        _logger = logger;
    }

    public async Task<EhrConnectionDto> GetAsync()
        => ToDto(await _db.EhrConnection.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync());

    public async Task<EhrConnectionDto> SaveAsync(SaveEhrConnectionRequest request, string userName)
    {
        var ehrUser = request.UserName?.Trim();
        if (string.IsNullOrEmpty(ehrUser))
            throw new ValidationException("userName", "მომხმარებელი სავალდებულოა");
        if (ehrUser.Length > 100)
            throw new ValidationException("userName", "მომხმარებელი ძალიან გრძელია");
        if (request.Password is { Length: > 200 })
            throw new ValidationException("password", "პაროლი ძალიან გრძელია");

        var connection = await _db.EhrConnection.OrderBy(c => c.Id).FirstOrDefaultAsync();
        if (string.IsNullOrEmpty(request.Password) && connection?.UserName != ehrUser)
            throw new ValidationException("password", "პაროლი სავალდებულოა");

        if (connection is null)
        {
            connection = new EhrConnection { CreatedAt = DateTime.UtcNow };
            _db.EhrConnection.Add(connection);
        }

        connection.UserName = ehrUser;
        if (!string.IsNullOrEmpty(request.Password))
            connection.ProtectedPassword = _protector.Protect(request.Password);
        connection.UpdatedAt = DateTime.UtcNow;
        connection.UpdatedByName = userName;
        await _db.SaveChangesAsync();

        _logger.LogInformation("EHR connection updated");
        return ToDto(connection);
    }

    public async Task<List<Dictionary<string, string>>> GetClassificationListAsync()
    {
        var (user, password) = await GetCredentialsAsync();
        return await _ehrClient.GetClassificationListAsync(user, password);
    }

    public async Task<List<Dictionary<string, string>>> GetClassificationAsync(int classId)
    {
        var (user, password) = await GetCredentialsAsync();
        return await _ehrClient.GetClassificationAsync(user, password, classId);
    }

    private async Task<(string User, string Password)> GetCredentialsAsync()
    {
        var connection = await _db.EhrConnection.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync()
            ?? throw new ConflictException("ჯერ EHR-ის მომხმარებელი და პაროლი შეინახეთ");
        var password = _protector.Unprotect(connection.ProtectedPassword)
            ?? throw new ConflictException("შენახული პაროლი ვეღარ იკითხება. ჩაწერეთ თავიდან");
        return (connection.UserName, password);
    }

    private static EhrConnectionDto ToDto(EhrConnection? c)
        => c is null
            ? new EhrConnectionDto(null, false, null, null)
            : new EhrConnectionDto(c.UserName, true, c.UpdatedAt, c.UpdatedByName);
}
