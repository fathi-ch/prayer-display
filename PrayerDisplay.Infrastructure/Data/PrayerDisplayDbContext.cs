using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data.Entities;

namespace PrayerDisplay.Infrastructure.Data;

public sealed class PrayerDisplayDbContext : DbContext
{
    public PrayerDisplayDbContext(DbContextOptions<PrayerDisplayDbContext> options) : base(options) { }

    public DbSet<DailyEntryEntity>     DailyEntries    => Set<DailyEntryEntity>();
    public DbSet<PrayerTimeEntity>     PrayerTimes     => Set<PrayerTimeEntity>();
    public DbSet<SpecialTimeEntity>    SpecialTimes    => Set<SpecialTimeEntity>();
    public DbSet<IqamaSettingEntity>   IqamaSettings   => Set<IqamaSettingEntity>();
    public DbSet<PrayerOverrideEntity> PrayerOverrides => Set<PrayerOverrideEntity>();
    public DbSet<ReminderEntity>       Reminders       => Set<ReminderEntity>();
    public DbSet<DisplaySettingEntity> DisplaySettings => Set<DisplaySettingEntity>();
    public DbSet<RawatibSettingEntity> RawatibSettings => Set<RawatibSettingEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DailyEntryEntity>(e =>
        {
            e.ToTable("DailyEntries");
            e.HasKey(x => x.Date);
        });

        modelBuilder.Entity<PrayerTimeEntity>(e =>
        {
            e.ToTable("PrayerTimes");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Entry)
             .WithMany(x => x.PrayerTimes)
             .HasForeignKey(x => x.Date)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SpecialTimeEntity>(e =>
        {
            e.ToTable("SpecialTimes");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Entry)
             .WithMany(x => x.SpecialTimes)
             .HasForeignKey(x => x.Date)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<IqamaSettingEntity>(e =>
        {
            e.ToTable("IqamaSettings");
            e.HasKey(x => x.PrayerName);
            e.HasData(IqamaSetting.Defaults.Select(s =>
                new IqamaSettingEntity { PrayerName = (int)s.Prayer, OffsetMinutes = s.OffsetMinutes }));
        });

        modelBuilder.Entity<PrayerOverrideEntity>(e =>
        {
            e.ToTable("PrayerOverrides");
            e.HasKey(x => new { x.Date, x.PrayerName });
        });

        modelBuilder.Entity<ReminderEntity>(e =>
        {
            e.ToTable("Reminders");
            e.HasKey(x => x.Id);
            e.HasData(
                // Category 1 — Before Adhan
                new ReminderEntity { Id = 1, Category = 1, SortOrder = 1, IsEnabled = true,
                    Icon   = "volume-x",
                    TextAr = "أصمت هاتفك من فضلك",
                    TextEn = "Please silence your phone" },
                new ReminderEntity { Id = 2, Category = 1, SortOrder = 2, IsEnabled = true,
                    Icon   = "moon",
                    TextAr = "انقطع عن الدنيا وأقبل على الله",
                    TextEn = "Disconnect from the world and turn to Allah" },

                // Category 2 — Between Adhan and Iqama
                new ReminderEntity { Id = 3, Category = 2, SortOrder = 1, IsEnabled = true,
                    Icon   = "book-open",
                    TextAr = "صلِّ السنة القبلية إن أمكن",
                    TextEn = "Pray the before-prayer Sunnah if applicable" },
                new ReminderEntity { Id = 4, Category = 2, SortOrder = 2, IsEnabled = true,
                    Icon   = "hands-pray",
                    TextAr = "الدعاء مستجاب بين الأذان والإقامة",
                    TextEn = "Du'a is answered between Adhan and Iqama" },

                // Category 3 — Post-Prayer Athkar (screen is black; icons not shown)
                new ReminderEntity { Id = 5, Category = 3, SortOrder = 1, IsEnabled = true,
                    TextAr = "سُبْحَانَ اللَّهِ (٣٣ مرة)",
                    TextEn = "SubhanAllah (33×)" },
                new ReminderEntity { Id = 6, Category = 3, SortOrder = 2, IsEnabled = true,
                    TextAr = "الْحَمْدُ لِلَّهِ (٣٣ مرة)",
                    TextEn = "Alhamdulillah (33×)" },
                new ReminderEntity { Id = 7, Category = 3, SortOrder = 3, IsEnabled = true,
                    TextAr = "اللَّهُ أَكْبَرُ (٣٤ مرة)",
                    TextEn = "Allahu Akbar (34×)" },
                new ReminderEntity { Id = 8, Category = 3, SortOrder = 4, IsEnabled = true,
                    TextAr = "لَا إِلَهَ إِلَّا اللَّهُ وَحْدَهُ لَا شَرِيكَ لَهُ، لَهُ الْمُلْكُ وَلَهُ الْحَمْدُ وَهُوَ عَلَى كُلِّ شَيْءٍ قَدِيرٌ",
                    TextEn = "La ilaha illallah wahdahu la sharika lah, lahul-mulk wa lahul-hamd, wa huwa ʿala kulli shayʾin qadir" },
                new ReminderEntity { Id = 9, Category = 3, SortOrder = 5, IsEnabled = true,
                    TextAr = "اللَّهُمَّ أَنْتَ السَّلَامُ وَمِنْكَ السَّلَامُ تَبَارَكْتَ يَا ذَا الْجَلَالِ وَالْإِكْرَامِ",
                    TextEn = "Allahumma anta as-salam wa minka as-salam, tabarakta ya dhal-jalali wal-ikram" }
            );
        });

        modelBuilder.Entity<DisplaySettingEntity>(e =>
        {
            e.ToTable("DisplaySettings");
            e.HasKey(x => x.Key);
            e.HasData(new DisplaySettingEntity { Key = "AdhanDurationMinutes", Value = "5" });
        });

        modelBuilder.Entity<RawatibSettingEntity>(e =>
        {
            e.ToTable("RawatibSettings");
            e.HasKey(x => x.PrayerName);
            e.HasData(
                // Defaults from the confirmed Sunnah al-Rawatib
                new RawatibSettingEntity { PrayerName = (int)PrayerName.Fajr,    BeforeRakat = 2, AfterRakat = 0 },
                new RawatibSettingEntity { PrayerName = (int)PrayerName.Dhuhr,   BeforeRakat = 4, AfterRakat = 2 },
                new RawatibSettingEntity { PrayerName = (int)PrayerName.Asr,     BeforeRakat = 0, AfterRakat = 0 },
                new RawatibSettingEntity { PrayerName = (int)PrayerName.Maghrib, BeforeRakat = 0, AfterRakat = 2 },
                new RawatibSettingEntity { PrayerName = (int)PrayerName.Isha,    BeforeRakat = 0, AfterRakat = 2 }
            );
        });
    }
}
