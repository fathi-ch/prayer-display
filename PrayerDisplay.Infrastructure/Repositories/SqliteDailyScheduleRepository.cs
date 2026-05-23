using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Data.Entities;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqliteDailyScheduleRepository : IDailyScheduleRepository
{
    private readonly PrayerDisplayDbContext _db;

    public SqliteDailyScheduleRepository(PrayerDisplayDbContext db) => _db = db;

    public Task<bool> HasDataAsync(CancellationToken ct = default) =>
        _db.DailyEntries.AnyAsync(ct);

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.DailyEntries.CountAsync(ct);

    public async Task<DateOnly?> GetFirstDateAsync(CancellationToken ct = default)
    {
        var str = await _db.DailyEntries.OrderBy(e => e.Date).Select(e => e.Date).FirstOrDefaultAsync(ct);
        return str is null ? null : DateOnly.ParseExact(str, "yyyy-MM-dd");
    }

    public async Task<DateOnly?> GetLastDateAsync(CancellationToken ct = default)
    {
        var str = await _db.DailyEntries.OrderByDescending(e => e.Date).Select(e => e.Date).FirstOrDefaultAsync(ct);
        return str is null ? null : DateOnly.ParseExact(str, "yyyy-MM-dd");
    }

    public async Task LoadAsync(IEnumerable<DailyEntry> entries, CancellationToken ct = default)
    {
        // Replace the entire schedule atomically.
        // Delete children first to satisfy FK constraints before EF cascade takes effect.
        await _db.SpecialTimes.ExecuteDeleteAsync(ct);
        await _db.PrayerTimes.ExecuteDeleteAsync(ct);
        await _db.DailyEntries.ExecuteDeleteAsync(ct);

        foreach (var entry in entries)
        {
            var dateStr = entry.Date.ToString("yyyy-MM-dd");
            var entryEntity = new DailyEntryEntity { Date = dateStr };
            _db.DailyEntries.Add(entryEntity);

            foreach (var prayer in entry.Prayers)
            {
                _db.PrayerTimes.Add(new PrayerTimeEntity
                {
                    Date       = dateStr,
                    PrayerName = (int)prayer.PrayerName,
                    AdhanTime  = prayer.Adhan.ToString("HH:mm"),
                    Entry      = entryEntity,
                });
            }

            foreach (var special in entry.Specials)
            {
                _db.SpecialTimes.Add(new SpecialTimeEntity
                {
                    Date  = dateStr,
                    Type  = (int)special.Type,
                    Time  = special.Time.ToString("HH:mm"),
                    Entry = entryEntity,
                });
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task UpsertDayAsync(DailyEntry entry, CancellationToken ct = default)
    {
        var dateStr = entry.Date.ToString("yyyy-MM-dd");

        await _db.SpecialTimes.Where(s => s.Date == dateStr).ExecuteDeleteAsync(ct);
        await _db.PrayerTimes.Where(p => p.Date  == dateStr).ExecuteDeleteAsync(ct);
        await _db.DailyEntries.Where(e => e.Date  == dateStr).ExecuteDeleteAsync(ct);

        var entryEntity = new DailyEntryEntity { Date = dateStr };
        _db.DailyEntries.Add(entryEntity);

        foreach (var prayer in entry.Prayers)
        {
            _db.PrayerTimes.Add(new PrayerTimeEntity
            {
                Date       = dateStr,
                PrayerName = (int)prayer.PrayerName,
                AdhanTime  = prayer.Adhan.ToString("HH:mm"),
                Entry      = entryEntity,
            });
        }

        foreach (var special in entry.Specials)
        {
            _db.SpecialTimes.Add(new SpecialTimeEntity
            {
                Date  = dateStr,
                Type  = (int)special.Type,
                Time  = special.Time.ToString("HH:mm"),
                Entry = entryEntity,
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlySet<DateOnly>> GetLoadedDatesAsync(CancellationToken ct = default)
    {
        var strings = await _db.DailyEntries
            .AsNoTracking()
            .Select(e => e.Date)
            .ToListAsync(ct);
        return strings.Select(s => DateOnly.ParseExact(s, "yyyy-MM-dd")).ToHashSet();
    }

    public async Task<DailyEntry?> GetDayAsync(DateOnly date, CancellationToken ct = default)
    {
        var dateStr = date.ToString("yyyy-MM-dd");
        var entity  = await _db.DailyEntries
            .AsNoTracking()
            .Include(e => e.PrayerTimes)
            .Include(e => e.SpecialTimes)
            .FirstOrDefaultAsync(e => e.Date == dateStr, ct);

        if (entity is null) return null;

        var prayers = entity.PrayerTimes
            .Select(p => new Prayer((PrayerName)p.PrayerName, TimeOnly.ParseExact(p.AdhanTime, "HH:mm")))
            .ToList();
        var specials = entity.SpecialTimes
            .Select(s => new SpecialTimeEntry((SpecialTime)s.Type, TimeOnly.ParseExact(s.Time, "HH:mm")))
            .ToList();

        return new DailyEntry(date, prayers, specials);
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        await _db.SpecialTimes.ExecuteDeleteAsync(ct);
        await _db.PrayerTimes.ExecuteDeleteAsync(ct);
        await _db.DailyEntries.ExecuteDeleteAsync(ct);
    }
}
