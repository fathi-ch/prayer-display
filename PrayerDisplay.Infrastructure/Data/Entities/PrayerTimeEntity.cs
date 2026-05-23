namespace PrayerDisplay.Infrastructure.Data.Entities;

public sealed class PrayerTimeEntity
{
    public int Id { get; set; }                 // PK autoincrement
    public string Date { get; set; } = null!;   // FK → DailyEntries.Date
    public int PrayerName { get; set; }         // PrayerName enum cast to int
    public string AdhanTime { get; set; } = null!; // "HH:mm"
    public DailyEntryEntity Entry { get; set; } = null!;
}
