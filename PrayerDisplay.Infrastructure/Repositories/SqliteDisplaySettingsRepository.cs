using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Infrastructure.Data;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqliteDisplaySettingsRepository : IDisplaySettingsRepository
{
    private readonly PrayerDisplayDbContext _db;
    private const string AdhanKey = "AdhanDurationMinutes";

    public SqliteDisplaySettingsRepository(PrayerDisplayDbContext db) => _db = db;

    public async Task<int> GetAdhanDurationMinutesAsync(CancellationToken ct = default)
    {
        var setting = await _db.DisplaySettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == AdhanKey, ct);
        return setting is not null && int.TryParse(setting.Value, out var v) ? v : 5;
    }

    public async Task SetAdhanDurationMinutesAsync(int minutes, CancellationToken ct = default)
    {
        var clamped = Math.Clamp(minutes, 1, 15);
        await _db.DisplaySettings
            .Where(s => s.Key == AdhanKey)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Value, clamped.ToString()), ct);
    }
}
