namespace Javshani.Application.Interfaces;

public interface ISmsService
{
    Task SendSmsAsync(string phone, string message);
}
