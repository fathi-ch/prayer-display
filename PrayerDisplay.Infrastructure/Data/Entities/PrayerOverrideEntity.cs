namespace PrayerDisplay.Infrastructure.Data.Entities;

public sealed class PrayerOverrideEntity
{
    public string Date { get; set; } = null!;   // "yyyy-MM-dd", composite PK
    public int PrayerName { get; set; }         // PrayerName enum, composite PK
    public string? AdhanOverride { get; set; }  // "HH:mm" or null
    public string? IqamaOverride { get; set; }  // "HH:mm" or null
}
