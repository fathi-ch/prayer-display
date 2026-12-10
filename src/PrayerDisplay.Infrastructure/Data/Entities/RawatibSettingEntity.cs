namespace PrayerDisplay.Infrastructure.Data.Entities;

public sealed class RawatibSettingEntity
{
    public int PrayerName  { get; set; } // PK — maps to PrayerName enum value
    public int BeforeRakat { get; set; }
    public int AfterRakat  { get; set; }
}
