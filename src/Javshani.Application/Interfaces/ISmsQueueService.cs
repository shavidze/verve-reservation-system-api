namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Sms;

public interface ISmsQueueService
{
    Task<SmsQueueStatusDto> GetQueueStatusAsync();
    Task<bool> IsSmsEnabledAsync();
    Task SetSmsEnabledAsync(bool enabled);
}
