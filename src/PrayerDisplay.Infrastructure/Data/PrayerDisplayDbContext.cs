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
            e.HasData(ReminderSeed.All);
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
