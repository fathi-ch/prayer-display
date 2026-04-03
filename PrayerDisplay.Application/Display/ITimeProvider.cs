namespace PrayerDisplay.Application.Display;

public interface ITimeProvider
{
    DateTime Now { get; }
}