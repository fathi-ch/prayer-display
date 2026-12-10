using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Data.Entities;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqliteDisplaySettingsRepository : IDisplaySettingsRepository
{
    private readonly PrayerDisplayDbContext _db;
    private const string AdhanKey           = "AdhanDurationMinutes";
    private const string SleepEnabledKey    = "SleepEnabled";
    private const string SleepAfterIshaKey  = "SleepAfterIshaMinutes";
    private const string WakeBeforeFajrKey  = "WakeBeforeFajrMinutes";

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

    public async Task<SleepSettings> GetSleepSettingsAsync(CancellationToken ct = default)
    {
        var values = await _db.DisplaySettings
            .AsNoTracking()
            .Where(s => s.Key == SleepEnabledKey || s.Key == SleepAfterIshaKey || s.Key == WakeBeforeFajrKey)
            .ToDictionaryAsync(s => s.Key, s => s.Value, ct);

        var d = SleepSettings.Default;
        return new SleepSettings(
            values.TryGetValue(SleepEnabledKey,   out var e) && bool.TryParse(e, out var enabled) ? enabled : d.Enabled,
            values.TryGetValue(SleepAfterIshaKey, out var a) && int.TryParse(a, out var after)    ? after   : d.AfterIshaMinutes,
            values.TryGetValue(WakeBeforeFajrKey, out var b) && int.TryParse(b, out var before)   ? before  : d.BeforeFajrMinutes);
    }

    // Sleep keys are not seeded, so existing databases get them on first save.
    public async Task SetSleepSettingsAsync(SleepSettings settings, CancellationToken ct = default)
    {
        var s = settings.Clamped();
        await UpsertAsync(SleepEnabledKey,   s.Enabled.ToString(),           ct);
        await UpsertAsync(SleepAfterIshaKey, s.AfterIshaMinutes.ToString(),  ct);
        await UpsertAsync(WakeBeforeFajrKey, s.BeforeFajrMinutes.ToString(), ct);
        await _db.SaveChangesAsync(ct);
    }

    private async Task UpsertAsync(string key, string value, CancellationToken ct)
    {
        var row = await _db.DisplaySettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (row is null) _db.DisplaySettings.Add(new DisplaySettingEntity { Key = key, Value = value });
        else             row.Value = value;
    }
}
