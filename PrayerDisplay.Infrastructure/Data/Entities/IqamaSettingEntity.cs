namespace PrayerDisplay.Infrastructure.Data.Entities;

public sealed class IqamaSettingEntity
{
    public int PrayerName { get; set; }    // PK (PrayerName enum cast to int)
    public int OffsetMinutes { get; set; }
}
