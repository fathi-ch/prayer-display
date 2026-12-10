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

    public async Task<IReadOnlyList<DailyEntry>> GetAllAsync(CancellationToken ct = default)
    {
        var entities = await _db.DailyEntries
            .AsNoTracking()
            .Include(e => e.PrayerTimes)
            .Include(e => e.SpecialTimes)
            .OrderBy(e => e.Date)
            .ToListAsync(ct);

        return entities.Select(e => new DailyEntry(
            DateOnly.ParseExact(e.Date, "yyyy-MM-dd"),
            e.PrayerTimes.OrderBy(p => p.PrayerName)
                .Select(p => new Prayer((PrayerName)p.PrayerName, TimeOnly.ParseExact(p.AdhanTime, "HH:mm")))
                .ToList(),
            e.SpecialTimes
                .Select(t => new SpecialTimeEntry((SpecialTime)t.Type, TimeOnly.ParseExact(t.Time, "HH:mm")))
                .ToList()))
            .ToList();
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
        _db.ChangeTracker.Clear();   // the context lives for the whole Blazor circuit; later deletes run as SQL and would leave stale tracked rows
    }

    public async Task UpsertDayAsync(DailyEntry entry, CancellationToken ct = default)
    {
        await DeleteDayAsync(entry.Date, ct);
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

        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();   // the context lives for the whole Blazor circuit; later deletes run as SQL and would leave stale tracked rows
    }

    public async Task DeleteDayAsync(DateOnly date, CancellationToken ct = default)
    {
        var dateStr = date.ToString("yyyy-MM-dd");
        await _db.SpecialTimes.Where(s => s.Date == dateStr).ExecuteDeleteAsync(ct);
        await _db.PrayerTimes.Where(p => p.Date  == dateStr).ExecuteDeleteAsync(ct);
        await _db.DailyEntries.Where(e => e.Date  == dateStr).ExecuteDeleteAsync(ct);
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        await _db.SpecialTimes.ExecuteDeleteAsync(ct);
        await _db.PrayerTimes.ExecuteDeleteAsync(ct);
        await _db.DailyEntries.ExecuteDeleteAsync(ct);
    }
}
