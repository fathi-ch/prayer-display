using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Display;

public sealed class DisplayState
{
    public DateTime Now { get; init; }

    public PrayerName CurrentPrayer { get; init; }
    public PrayerName NextPrayer { get; init; }

    public DateTime CurrentAdhanTime { get; init; }
    public DateTime CurrentIqamaTime { get; init; }

    public DateTime NextAdhanTime { get; init; }

    public DisplayPhase Phase { get; init; }

    public int AdhanDurationMinutes { get; init; }

    public RawatibSetting? CurrentRawatib { get; init; }

    // Tonight's (or the current) blank-screen window; null when disabled or the night is too short.
    public SleepWindow? Sleep { get; init; }
}
