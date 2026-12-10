using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Infrastructure.Data.Entities;

namespace PrayerDisplay.Infrastructure.Data;

// The project has no EF migrations: EnsureCreated builds a fresh database but never alters
// an existing one. Columns added after the first release are patched in here, idempotently.
// ponytail: hand-written ALTERs; switch to EF migrations (with a baseline) once a second schema change lands.
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(PrayerDisplayDbContext db, CancellationToken ct = default)
    {
        await db.Database.EnsureCreatedAsync(ct);
        await UpgradeRemindersAsync(db, ct);
    }

    private static async Task UpgradeRemindersAsync(PrayerDisplayDbContext db, CancellationToken ct)
    {
        if (await HasColumnAsync(db, "Reminders", "Kind", ct)) return;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "Reminders" ADD COLUMN "Kind" INTEGER NOT NULL DEFAULT 1;
            ALTER TABLE "Reminders" ADD COLUMN "Source" TEXT NULL;
            ALTER TABLE "Reminders" ADD COLUMN "Days" INTEGER NOT NULL DEFAULT 0;
            """, ct);

        // Original seed rows keep their text; they gain kind, source and the new order
        // (SortOrder is not editable in the admin, so overwriting it loses nothing).
        foreach (var seed in ReminderSeed.All.Where(r => r.Id <= 9))
        {
            await db.Reminders
                .Where(r => r.Id == seed.Id && r.Category == seed.Category)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Kind,      seed.Kind)
                    .SetProperty(r => r.Source,    seed.Source)
                    .SetProperty(r => r.SortOrder, seed.SortOrder), ct);
        }

        // The old id-4 wording paraphrased the hadith; swap in the exact text unless it was edited.
        var dua = ReminderSeed.All.Single(r => r.Id == 4);
        await db.Reminders
            .Where(r => r.Id == 4 && r.TextAr == ReminderSeed.LegacyDuaTextAr)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.TextAr, dua.TextAr)
                .SetProperty(r => r.TextEn, dua.TextEn)
                .SetProperty(r => r.Icon,   (string?)null), ct);

        // New defaults get fresh ids: admins may already own ids above 9.
        db.Reminders.AddRange(ReminderSeed.AddedByUpgrade.Select(r => new ReminderEntity
        {
            Category  = r.Category,
            TextAr    = r.TextAr,
            TextEn    = r.TextEn,
            SortOrder = r.SortOrder,
            IsEnabled = r.IsEnabled,
            Icon      = r.Icon,
            Kind      = r.Kind,
            Source    = r.Source,
            Days      = r.Days,
        }));
        await db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
    }

    private static async Task<bool> HasColumnAsync(
        PrayerDisplayDbContext db, string table, string column, CancellationToken ct) =>
        await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM pragma_table_info({table}) WHERE name = {column}")
            .SingleAsync(ct) > 0;
}
