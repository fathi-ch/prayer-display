namespace PrayerDisplay.Infrastructure.Data.Entities;

public sealed class SpecialTimeEntity
{
    public int Id { get; set; }                 // PK autoincrement
    public string Date { get; set; } = null!;   // FK → DailyEntries.Date
    public int Type { get; set; }               // SpecialTime enum cast to int
    public string Time { get; set; } = null!;   // "HH:mm"
    public DailyEntryEntity Entry { get; set; } = null!;
}
