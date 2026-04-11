using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Infrastructure.Display;

public sealed class DisplayState
{
    public DateTime Now { get; init; }

    public PrayerName CurrentPrayer { get; init; }

    public PrayerName NextPrayer { get; init; }

    public TimeSpan CountDownToNextAdhan { get; init; }
    public TimeSpan CountdownToIqama { get; init; }
    
    public DisplayPhase Phase { get; init; }
}