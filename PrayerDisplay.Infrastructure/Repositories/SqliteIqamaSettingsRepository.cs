using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Data.Entities;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqliteIqamaSettingsRepository : IIqamaSettingsRepository
{
    private readonly PrayerDisplayDbContext _db;

    public SqliteIqamaSettingsRepository(PrayerDisplayDbContext db) => _db = db;

    public async Task<IReadOnlyList<IqamaSetting>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _db.IqamaSettings.AsNoTracking().ToListAsync(ct);
        return entities
            .Select(e => new IqamaSetting((PrayerName)e.PrayerName, e.OffsetMinutes))
            .OrderBy(s => s.Prayer)
            .ToList()
            .AsReadOnly();
    }

    public async Task<int> GetOffsetMinutesAsync(PrayerName prayer, CancellationToken ct = default)
    {
        var entity = await _db.IqamaSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.PrayerName == (int)prayer, ct);
        return entity?.OffsetMinutes ?? 10;
    }

    public async Task SetOffsetMinutesAsync(PrayerName prayer, int offsetMinutes, CancellationToken ct = default)
    {
        if (offsetMinutes is < 1 or > 60)
            throw new ArgumentOutOfRangeException(nameof(offsetMinutes), "Iqama offset must be between 1 and 60 minutes.");

        var entity = await _db.IqamaSettings
            .FirstOrDefaultAsync(e => e.PrayerName == (int)prayer, ct);

        if (entity is null)
        {
            _db.IqamaSettings.Add(new IqamaSettingEntity { PrayerName = (int)prayer, OffsetMinutes = offsetMinutes });
        }
        else
        {
            entity.OffsetMinutes = offsetMinutes;
        }

        await _db.SaveChangesAsync(ct);
    }
}
