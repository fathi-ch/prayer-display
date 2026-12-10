namespace PrayerDisplay.Domain.Models;

public record IqamaSetting(PrayerName Prayer, int OffsetMinutes)
{
    // Shipped as defaults until IqamaSettings is persisted to the database.
    // Fajr is longer because the sunnah window is wider; Maghrib is shorter because it's near sunset.
    public static IReadOnlyList<IqamaSetting> Defaults { get; } =
    [
        new(PrayerName.Fajr,    20),
        new(PrayerName.Dhuhr,   10),
        new(PrayerName.Asr,     10),
        new(PrayerName.Maghrib,  5),
        new(PrayerName.Isha,    15),
    ];
}
