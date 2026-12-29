using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Display;
using PrayerDisplay.Infrastructure.Repositories;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Tests;

public sealed class SleepTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 10, 23);
    private static DateTime At(DateOnly d, int h, int m) => d.ToDateTime(new TimeOnly(h, m));

    private readonly SqliteConnection _conn = new("Data Source=:memory:");
    public SleepTests() => _conn.Open();
    public void Dispose() => _conn.Dispose();

    private async Task<PrayerDisplayDbContext> NewDbAsync()
    {
        var db = new PrayerDisplayDbContext(new DbContextOptionsBuilder<PrayerDisplayDbContext>().UseSqlite(_conn).Options);
        await DatabaseInitializer.InitializeAsync(db);
        return db;
    }

    // ── SleepWindow ───────────────────────────────────────────────────────────

    [Fact]
    public void Window_runs_from_after_isha_iqama_to_before_fajr()
    {
        var w = SleepWindow.For(At(Day, 21, 15), At(Day.AddDays(1), 5, 0), afterIshaMinutes: 30, beforeFajrMinutes: 30);

        Assert.NotNull(w);
        Assert.Equal(At(Day, 21, 45), w.Start);
        Assert.Equal(At(Day.AddDays(1), 4, 30), w.End);
    }

    [Fact]
    public void Short_summer_nights_do_not_sleep()
    {
        // 30 min after Isha iqama is already past 30 min before Fajr.
        Assert.Null(SleepWindow.For(At(Day, 23, 50), At(Day.AddDays(1), 1, 0), 30, 30));
    }

    [Fact]
    public void Start_is_inclusive_end_is_exclusive()
    {
        var w = SleepWindow.For(At(Day, 21, 0), At(Day.AddDays(1), 5, 0), 30, 30)!;

        Assert.True(w.Contains(w.Start));
        Assert.False(w.Contains(w.End));
        Assert.False(w.Contains(w.Start.AddSeconds(-1)));
    }

    // ── Settings storage ──────────────────────────────────────────────────────

    [Fact]
    public async Task Sleep_settings_default_when_never_saved()
    {
        await using var db = await NewDbAsync();
        Assert.Equal(SleepSettings.Default, await new SqliteDisplaySettingsRepository(db).GetSleepSettingsAsync());
    }

    [Fact]
    public async Task Sleep_settings_round_trip_and_clamp()
    {
        await using var db = await NewDbAsync();
        var repo = new SqliteDisplaySettingsRepository(db);

        await repo.SetSleepSettingsAsync(new SleepSettings(false, 45, 20));
        Assert.Equal(new SleepSettings(false, 45, 20), await repo.GetSleepSettingsAsync());

        await repo.SetSleepSettingsAsync(new SleepSettings(true, 1, 999));
        Assert.Equal(new SleepSettings(true, SleepSettings.MinAfterIsha, SleepSettings.MaxBeforeFajr), await repo.GetSleepSettingsAsync());
    }

    // ── DisplayStateService: the night window around midnight ────────────────

    private sealed class FixedTime(DateTime now) : ITimeProvider
    {
        public DateTime Now => now;
    }

    // Same timetable every day: Fajr 05:00 … Isha 20:00.
    private sealed class FixedSchedule : IPrayerScheduleBuilder
    {
        public Task<DailyEntry> BuildEntryAsync(DateOnly date, CancellationToken ct = default) =>
            Task.FromResult(new DailyEntry(date,
            [
                new Prayer(PrayerName.Fajr,    new TimeOnly(5, 0)),
                new Prayer(PrayerName.Dhuhr,   new TimeOnly(12, 30)),
                new Prayer(PrayerName.Asr,     new TimeOnly(15, 45)),
                new Prayer(PrayerName.Maghrib, new TimeOnly(18, 20)),
                new Prayer(PrayerName.Isha,    new TimeOnly(20, 0)),
            ], Array.Empty<SpecialTimeEntry>()));
    }

    private async Task<DisplayState> StateAtAsync(DateTime now, Func<PrayerDisplayDbContext, Task>? arrange = null)
    {
        await using var db = await NewDbAsync();
        await new SqliteIqamaSettingsRepository(db).SetOffsetMinutesAsync(PrayerName.Isha, 15); // Isha iqama 20:15
        await new SqliteDisplaySettingsRepository(db).SetSleepSettingsAsync(SleepSettings.Default with { Enabled = true });
        if (arrange is not null) await arrange(db);

        var service = new DisplayStateService(
            new FixedSchedule(), new FixedTime(now),
            new SqliteIqamaSettingsRepository(db), new SqlitePrayerOverrideRepository(db),
            new SqliteDisplaySettingsRepository(db), new SqliteRawatibSettingsRepository(db));
        return await service.GetStateAsync();
    }

    [Fact]
    public async Task Evening_after_isha_is_asleep()
    {
        var state = await StateAtAsync(At(Day, 21, 0));

        Assert.Equal(At(Day, 20, 45), state.Sleep!.Start);              // 20:15 iqama + 30
        Assert.Equal(At(Day.AddDays(1), 4, 30), state.Sleep.End);       // 05:00 Fajr − 30
        Assert.True(state.Sleep.Contains(state.Now));
    }

    [Fact]
    public async Task After_midnight_uses_yesterdays_isha()
    {
        var state = await StateAtAsync(At(Day, 2, 0));

        Assert.Equal(At(Day.AddDays(-1), 20, 45), state.Sleep!.Start);
        Assert.Equal(At(Day, 4, 30), state.Sleep.End);
        Assert.True(state.Sleep.Contains(state.Now));
    }

    [Fact]
    public async Task Awake_from_thirty_minutes_before_fajr()
    {
        var state = await StateAtAsync(At(Day, 4, 45));
        Assert.False(state.Sleep!.Contains(state.Now));
    }

    [Fact]
    public async Task Isha_iqama_override_moves_the_start()
    {
        var state = await StateAtAsync(At(Day, 21, 0), db =>
            new SqlitePrayerOverrideRepository(db).SetAsync(
                new PrayerOverride(Day, PrayerName.Isha, new TimeOnly(20, 0), new TimeOnly(21, 30))));

        Assert.Equal(At(Day, 22, 0), state.Sleep!.Start);
        Assert.False(state.Sleep.Contains(state.Now));
    }

    [Fact]
    public void Sleep_is_off_by_default() => Assert.False(SleepSettings.Default.Enabled);

    [Fact]
    public async Task After_isha_next_prayer_is_tomorrows_fajr()
    {
        var state = await StateAtAsync(At(Day, 21, 0));

        Assert.Equal(PrayerName.Fajr, state.NextPrayer);
        Assert.Equal(At(Day.AddDays(1), 5, 0), state.NextAdhanTime);
    }

    [Fact]
    public async Task Disabled_sleep_has_no_window()
    {
        var state = await StateAtAsync(At(Day, 21, 0), db =>
            new SqliteDisplaySettingsRepository(db).SetSleepSettingsAsync(SleepSettings.Default with { Enabled = false }));

        Assert.Null(state.Sleep);
    }
}
