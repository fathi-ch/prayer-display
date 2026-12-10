using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Repositories;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Tests;

public sealed class ScheduleStorageTests : IDisposable
{
    private readonly SqliteConnection _conn = new("Data Source=:memory:");

    public ScheduleStorageTests() => _conn.Open();
    public void Dispose() => _conn.Dispose();

    private SqliteDailyScheduleRepository NewRepo()
    {
        var db = new PrayerDisplayDbContext(new DbContextOptionsBuilder<PrayerDisplayDbContext>().UseSqlite(_conn).Options);
        db.Database.EnsureCreated();
        return new SqliteDailyScheduleRepository(db);
    }

    private static DailyEntry Day(string date, string fajr) => new(
        DateOnly.Parse(date),
        [
            new Prayer(PrayerName.Isha,    new TimeOnly(19, 0)),   // out of order on purpose
            new Prayer(PrayerName.Fajr,    TimeOnly.Parse(fajr)),
            new Prayer(PrayerName.Dhuhr,   new TimeOnly(12, 0)),
            new Prayer(PrayerName.Asr,     new TimeOnly(15, 0)),
            new Prayer(PrayerName.Maghrib, new TimeOnly(17, 0)),
        ],
        [new SpecialTimeEntry(SpecialTime.Sunrise, new TimeOnly(7, 0))]);

    [Fact]
    public async Task List_upsert_and_delete_single_days()
    {
        var repo = NewRepo();
        await repo.UpsertDayAsync(Day("2026-12-02", "05:10"));
        await repo.UpsertDayAsync(Day("2026-12-01", "05:00"));
        await repo.UpsertDayAsync(Day("2026-12-03", "05:20"));

        // Edit in place: same date replaces the day, no duplicate.
        await repo.UpsertDayAsync(Day("2026-12-02", "05:15"));
        await repo.DeleteDayAsync(DateOnly.Parse("2026-12-03"));

        var days = await repo.GetAllAsync();

        Assert.Equal(["2026-12-01", "2026-12-02"], days.Select(d => d.Date.ToString("yyyy-MM-dd")));
        Assert.Equal(new TimeOnly(5, 15), days[1].Prayers[0].Adhan);
        Assert.Equal(PrayerName.Fajr, days[1].Prayers[0].PrayerName);
        Assert.Equal(new TimeOnly(7, 0), days[1].Specials.Single().Time);
    }
}
