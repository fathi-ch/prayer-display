namespace PrayerDisplay.Infrastructure.Display;

public interface IDisplayStateService
{
    Task<DisplayState> GetStateAsync(CancellationToken ct = default);
}