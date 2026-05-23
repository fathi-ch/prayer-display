using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Data.Entities;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqliteScheduleSource : ICsvScheduleSource
{
    private readonly PrayerDisplayDbContext _db;
    private readonly DummyCsvScheduleSource _fallback = new();

    public SqliteScheduleSource(PrayerDisplayDbContext db) => _db = db;

    public async Task<DailyEntry> GetPrayersByDateAsync(DateOnly date, CancellationToken ct = default)
    {
        var dateStr = date.ToString("yyyy-MM-dd");

        var entity = await _db.DailyEntries
            .AsNoTracking()
            .Include(e => e.PrayerTimes)
            .Include(e => e.SpecialTimes)
            .FirstOrDefaultAsync(e => e.Date == dateStr, ct);

        return entity is null
            ? await _fallback.GetPrayersByDateAsync(date, ct)
            : Map(entity);
    }

    private static DailyEntry Map(DailyEntryEntity e)
    {
        var date = DateOnly.ParseExact(e.Date, "yyyy-MM-dd");

        var prayers = e.PrayerTimes
            .Select(p => new Prayer((PrayerName)p.PrayerName, TimeOnly.ParseExact(p.AdhanTime, "HH:mm")))
            .OrderBy(p => p.Adhan)
            .ToList()
            .AsReadOnly();

        var specials = e.SpecialTimes
            .Select(s => new SpecialTimeEntry((SpecialTime)s.Type, TimeOnly.ParseExact(s.Time, "HH:mm")))
            .ToList()
            .AsReadOnly();

        return new DailyEntry(date, prayers, specials);
    }
}
