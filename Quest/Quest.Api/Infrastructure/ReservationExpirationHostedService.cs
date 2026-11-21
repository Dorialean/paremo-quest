using Microsoft.Extensions.Options;
using Quest.Domain.Services;

namespace Quest.Api.Infrastructure;

/// <summary>Периодически истекает просроченные брони и возвращает единицы в остаток дня.</summary>
public sealed class ReservationExpirationHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReservationExpirationHostedService> _logger;
    private readonly TimeSpan _interval;

    public ReservationExpirationHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<ReservationExpirationHostedService> logger,
        IOptions<ReservationExpirationOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _interval = options.Value.CheckInterval;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();
                var expired = await reservationService.ExpireStaleReservationsAsync(stoppingToken);
                if (expired > 0)
                {
                    _logger.LogInformation("Expired {Count} stale reservations.", expired);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to expire stale reservations.");
            }
        }
    }
}

public sealed class ReservationExpirationOptions
{
    public const string SectionName = "ReservationExpiration";

    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);
}