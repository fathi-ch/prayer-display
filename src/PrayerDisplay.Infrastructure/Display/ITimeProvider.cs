namespace PrayerDisplay.Infrastructure.Display;

public interface ITimeProvider
{
    DateTime Now { get; }
}