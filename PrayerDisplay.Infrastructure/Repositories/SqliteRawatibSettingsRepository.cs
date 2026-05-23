using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqliteRawatibSettingsRepository : IRawatibSettingsRepository
{
    private readonly PrayerDisplayDbContext _db;
    public SqliteRawatibSettingsRepository(PrayerDisplayDbContext db) => _db = db;

    public async Task<IReadOnlyList<RawatibSetting>> GetAllAsync(CancellationToken ct = default) =>
        await _db.RawatibSettings
            .AsNoTracking()
            .OrderBy(r => r.PrayerName)
            .Select(r => new RawatibSetting((PrayerName)r.PrayerName, r.BeforeRakat, r.AfterRakat))
            .ToListAsync(ct);

    public async Task<RawatibSetting?> GetAsync(PrayerName prayer, CancellationToken ct = default)
    {
        var entity = await _db.RawatibSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.PrayerName == (int)prayer, ct);
        return entity is null ? null : new RawatibSetting(prayer, entity.BeforeRakat, entity.AfterRakat);
    }

    public async Task SetAsync(PrayerName prayer, int beforeRakat, int afterRakat, CancellationToken ct = default)
    {
        if (beforeRakat is not (0 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(beforeRakat));
        if (afterRakat  is not (0 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(afterRakat));
        await _db.RawatibSettings
            .Where(r => r.PrayerName == (int)prayer)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.BeforeRakat, beforeRakat)
                .SetProperty(r => r.AfterRakat,  afterRakat), ct);
    }
}
