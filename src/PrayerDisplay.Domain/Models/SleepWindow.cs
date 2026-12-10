namespace PrayerDisplay.Domain.Models;

// The overnight stretch when the display is blanked to save energy.
public sealed record SleepWindow(DateTime Start, DateTime End)
{
    // Blanking for less than this is not worth it (short summer nights at high latitudes).
    private static readonly TimeSpan MinimumLength = TimeSpan.FromMinutes(30);

    public static SleepWindow? For(DateTime ishaIqama, DateTime fajrAdhan, int afterIshaMinutes, int beforeFajrMinutes)
    {
        var start = ishaIqama.AddMinutes(afterIshaMinutes);
        var end   = fajrAdhan.AddMinutes(-beforeFajrMinutes);
        return end - start >= MinimumLength ? new SleepWindow(start, end) : null;
    }

    public bool Contains(DateTime time) => time >= Start && time < End;
}
