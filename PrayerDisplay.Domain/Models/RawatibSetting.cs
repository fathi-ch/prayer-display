namespace PrayerDisplay.Domain.Models;

public record RawatibSetting(
    PrayerName Prayer,
    int        BeforeRakat, // 0, 2, or 4
    int        AfterRakat   // 0, 2, or 4
);
