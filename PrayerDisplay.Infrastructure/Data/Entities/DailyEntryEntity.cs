namespace PrayerDisplay.Infrastructure.Data.Entities;

public sealed class DailyEntryEntity
{
    public string Date { get; set; } = null!;   // "yyyy-MM-dd", PK
    public List<PrayerTimeEntity> PrayerTimes { get; set; } = [];
    public List<SpecialTimeEntity> SpecialTimes { get; set; } = [];
}
