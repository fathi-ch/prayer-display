namespace PrayerDisplay.Application.Display;

public interface IDisplayStateService
{
    Task<DisplayState> GetAsync(CancellationToken ct = default);
}