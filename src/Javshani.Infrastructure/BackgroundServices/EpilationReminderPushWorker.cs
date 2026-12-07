namespace Javshani.Infrastructure.BackgroundServices;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Javshani.Application.Interfaces;
using Javshani.Common.Tenancy;
using Javshani.Common.Time;
using Javshani.Persistence;

// Runs once a day at 10:00 Tbilisi. If there are clients due for their repeat
// epilation tomorrow, sends one push notification to every subscribed device
// so operators know to open the call list.
public class EpilationReminderPushWorker : BackgroundService
{
    private static readonly TimeSpan TargetTimeOfDayTbilisi = new(10, 0, 0);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EpilationReminderPushWorker> _logger;

    public EpilationReminderPushWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<EpilationReminderPushWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "EpilationReminderPushWorker გაეშვა (target: {Target} Tbilisi)", TargetTimeOfDayTbilisi);

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = ComputeDelayUntilNextRun();
            _logger.LogInformation(
                "შემდეგი ეპილაციის push: {NextRunUtc} UTC (გასვლა {Delay})",
                DateTime.UtcNow.Add(delay), delay);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                await TenantScopes.ForEachTenantAsync(
                    _scopeFactory, _logger, (scope, _) => SendAsync(scope, stoppingToken),
                    requiredModule: ModuleKeys.Recall, ct: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "EpilationReminderPushWorker tick ჩავარდა");
            }
        }

        _logger.LogInformation("EpilationReminderPushWorker გაჩერდა");
    }

    private static TimeSpan ComputeDelayUntilNextRun()
    {
        var nowTbilisi = TimeZoneHelper.ToTbilisi(DateTime.UtcNow);
        var todayTarget = nowTbilisi.Date.Add(TargetTimeOfDayTbilisi);
        var nextRunTbilisi = nowTbilisi <= todayTarget ? todayTarget : todayTarget.AddDays(1);
        var delay = TimeZoneHelper.ToUtc(nextRunTbilisi) - DateTime.UtcNow;
        return delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
    }

    private async Task SendAsync(IServiceScope scope, CancellationToken ct)
    {
        var reminders = scope.ServiceProvider.GetRequiredService<IEpilationReminderService>();
        var push = scope.ServiceProvider.GetRequiredService<IPushNotificationService>();

        var due = await reminders.GetDueAsync();
        if (due.Count == 0)
        {
            _logger.LogInformation("ეპილაციის push: დასარეკი კლიენტი არ არის");
            return;
        }

        var sent = await push.SendToAllAsync(
            "ეპილაციის ზარები",
            $"დღეს {due.Count} კლიენტს უნდა დაურეკოთ — ხვალ ეპილაციაზე მოსასვლელია",
            "/epilation-reminders",
            ct);

        _logger.LogInformation("ეპილაციის push: clients={Count} devices={Sent}", due.Count, sent);
    }
}
