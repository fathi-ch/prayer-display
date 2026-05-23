using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Data.Entities;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqlitePrayerOverrideRepository : IPrayerOverrideRepository
{
    private readonly PrayerDisplayDbContext _db;

    public SqlitePrayerOverrideRepository(PrayerDisplayDbContext db) => _db = db;

    public async Task<PrayerOverride?> GetAsync(DateOnly date, PrayerName prayer, CancellationToken ct = default)
    {
        var dateStr = date.ToString("yyyy-MM-dd");
        var entity = await _db.PrayerOverrides
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Date == dateStr && e.PrayerName == (int)prayer, ct);

        if (entity is null) return null;

        return new PrayerOverride(
            date,
            prayer,
            entity.AdhanOverride is null ? null : TimeOnly.ParseExact(entity.AdhanOverride, "HH:mm"),
            entity.IqamaOverride is null ? null : TimeOnly.ParseExact(entity.IqamaOverride, "HH:mm")
        );
    }

    public async Task SetAsync(PrayerOverride @override, CancellationToken ct = default)
    {
        var dateStr = @override.Date.ToString("yyyy-MM-dd");
        var entity = await _db.PrayerOverrides
            .FirstOrDefaultAsync(e => e.Date == dateStr && e.PrayerName == (int)@override.Prayer, ct);

        if (entity is null)
        {
            entity = new PrayerOverrideEntity { Date = dateStr, PrayerName = (int)@override.Prayer };
            _db.PrayerOverrides.Add(entity);
        }

        entity.AdhanOverride = @override.AdhanOverride?.ToString("HH:mm");
        entity.IqamaOverride = @override.IqamaOverride?.ToString("HH:mm");

        await _db.SaveChangesAsync(ct);
    }

    public async Task ClearAsync(DateOnly date, PrayerName prayer, CancellationToken ct = default)
    {
        var dateStr = date.ToString("yyyy-MM-dd");
        var entity = await _db.PrayerOverrides
            .FirstOrDefaultAsync(e => e.Date == dateStr && e.PrayerName == (int)prayer, ct);

        if (entity is not null)
        {
            _db.PrayerOverrides.Remove(entity);
            await _db.SaveChangesAsync(ct);
        }
    }
}
