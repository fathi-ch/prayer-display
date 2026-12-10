using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Repositories;

namespace PrayerDisplay.Tests;

public sealed class ReminderStorageTests : IDisposable
{
    // In-memory SQLite lives as long as this connection stays open.
    private readonly SqliteConnection _conn = new("Data Source=:memory:");

    public ReminderStorageTests() => _conn.Open();
    public void Dispose() => _conn.Dispose();

    private PrayerDisplayDbContext NewContext() =>
        new(new DbContextOptionsBuilder<PrayerDisplayDbContext>().UseSqlite(_conn).Options);

    private void Exec(string sql)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    // Reminders table exactly as shipped before Kind/Source/Days existed.
    private void CreateLegacyDatabase()
    {
        Exec("""
            CREATE TABLE "Reminders" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Reminders" PRIMARY KEY AUTOINCREMENT,
                "Category" INTEGER NOT NULL, "TextAr" TEXT NOT NULL, "TextEn" TEXT NOT NULL,
                "SortOrder" INTEGER NOT NULL, "IsEnabled" INTEGER NOT NULL, "Icon" TEXT NULL);
            INSERT INTO Reminders VALUES (1, 1, 'أصمت هاتفك من فضلك', 'Please silence your phone', 1, 1, 'volume-x');
            INSERT INTO Reminders VALUES (4, 2, 'الدعاء مستجاب بين الأذان والإقامة', 'Du''a is answered between Adhan and Iqama', 2, 1, 'hands-pray');
            INSERT INTO Reminders VALUES (5, 3, 'سُبْحَانَ اللَّهِ (٣٣ مرة)', 'SubhanAllah (33×)', 1, 1, NULL);
            INSERT INTO Reminders VALUES (10, 1, 'تذكير خاص', 'Custom reminder', 3, 0, NULL);
            """);
    }

    [Fact]
    public async Task Fresh_database_gets_the_full_seed()
    {
        await using var db = NewContext();
        await DatabaseInitializer.InitializeAsync(db);

        var all = await new SqliteReminderRepository(db).GetAllAsync();

        Assert.Equal(ReminderSeed.All.Length, all.Count);
        Assert.Contains(all, r => r.Kind == ReminderKind.Ayah && !string.IsNullOrEmpty(r.Source));
        Assert.Contains(all, r => r.Days == ReminderDays.Friday);
    }

    [Fact]
    public async Task Legacy_database_is_upgraded_without_losing_rows()
    {
        CreateLegacyDatabase();
        await using var db = NewContext();
        await DatabaseInitializer.InitializeAsync(db);

        var all = await new SqliteReminderRepository(db).GetAllAsync();

        var custom = Assert.Single(all, r => r.Id == 10);
        Assert.Equal("Custom reminder", custom.TextEn);
        Assert.False(custom.IsEnabled);
        Assert.Equal(ReminderKind.Notice, custom.Kind);
        Assert.Equal(ReminderDays.Every, custom.Days);

        Assert.Equal(ReminderKind.Dhikr, all.Single(r => r.Id == 5).Kind);

        var dua = all.Single(r => r.Id == 4);
        Assert.Equal(ReminderKind.Hadith, dua.Kind);
        Assert.False(string.IsNullOrEmpty(dua.Source));

        Assert.Equal(4 + ReminderSeed.AddedByUpgrade.Count(), all.Count);
    }

    [Fact]
    public async Task Upgrade_runs_only_once()
    {
        CreateLegacyDatabase();
        await using (var first = NewContext()) await DatabaseInitializer.InitializeAsync(first);
        await using var db = NewContext();
        var before = (await new SqliteReminderRepository(db).GetAllAsync()).Count;

        await DatabaseInitializer.InitializeAsync(db);

        Assert.Equal(before, (await new SqliteReminderRepository(db).GetAllAsync()).Count);
    }

    [Fact]
    public async Task Repository_round_trips_kind_source_and_days()
    {
        await using var db = NewContext();
        await DatabaseInitializer.InitializeAsync(db);
        var repo = new SqliteReminderRepository(db);

        var saved = await repo.UpsertAsync(new Reminder(0, ReminderCategory.BeforeAdhan, "آية", "Verse", 50, true,
            Kind: ReminderKind.Ayah, Source: "البقرة ١٨٦", Days: ReminderDays.Friday | ReminderDays.Ramadan));
        await repo.UpsertAsync(saved with { Source = "الرعد ٢٨", Days = ReminderDays.Every });

        var loaded = (await repo.GetAllAsync()).Single(r => r.Id == saved.Id);
        Assert.Equal(ReminderKind.Ayah, loaded.Kind);
        Assert.Equal("الرعد ٢٨", loaded.Source);
        Assert.Equal(ReminderDays.Every, loaded.Days);
    }
}
