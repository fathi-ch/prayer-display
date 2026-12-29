namespace PrayerDisplay.Domain.Models;

public sealed record SleepSettings(bool Enabled, int AfterIshaMinutes, int BeforeFajrMinutes)
{
    // After-Isha starts at 15: the black prayer screen and the adhkar end 15 min after iqama.
    public const int MinAfterIsha  = 15;
    public const int MaxAfterIsha  = 120;
    public const int MinBeforeFajr = 10;
    public const int MaxBeforeFajr = 120;

    // Off by default: after Isha the display keeps showing tomorrow's Fajr.
    public static readonly SleepSettings Default = new(false, 30, 30);

    public SleepSettings Clamped() => this with
    {
        AfterIshaMinutes  = Math.Clamp(AfterIshaMinutes,  MinAfterIsha,  MaxAfterIsha),
        BeforeFajrMinutes = Math.Clamp(BeforeFajrMinutes, MinBeforeFajr, MaxBeforeFajr),
    };
}
