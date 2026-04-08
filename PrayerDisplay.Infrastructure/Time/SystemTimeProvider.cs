using PrayerDisplay.Infrastructure.Display;

namespace PrayerDisplay.Infrastructure.Time;

public sealed class SystemTimeProvider : ITimeProvider
{
    public DateTime Now => DateTime.UtcNow.ToLocalTime();

}