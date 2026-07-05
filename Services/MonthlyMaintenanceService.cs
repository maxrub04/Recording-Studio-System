using Microsoft.EntityFrameworkCore;
using RecordingStudioSystem.Data;

namespace RecordingStudioSystem.Services;

public class MonthlyMaintenanceService : BackgroundService
{

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MonthlyMaintenanceService> _logger;

    public MonthlyMaintenanceService(IServiceScopeFactory scopeFactory, ILogger<MonthlyMaintenanceService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.Now;
            var nextMonthStart = new DateTime(now.Year, now.Month, 1).AddMonths(1);

            try
            {
                await Task.Delay(nextMonthStart - now, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            
            var previous = DateTime.Now.AddMonths(-1);
            await CalculateAllAsync(previous.Month, previous.Year, stoppingToken);
        }
    }

    public async Task CalculateAllAsync(int month, int year, CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var equipment = await db.Equipment
            .Include(e => e.MaintenanceHistory)
            .ToListAsync(ct);

        foreach (var e in equipment)
        {
            var cost = e.MonthlyMaintenanceCost(month, year);
            _logger.LogInformation(
                "Monthly maintenance {Month}/{Year} — {Equipment}: {Cost}",
                month, year, e.Name, cost);
        }
    }
}
