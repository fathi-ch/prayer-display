namespace PrayerDisplay.Infrastructure.Display;

public interface IDisplayStateService
{
    Task<DisplayState> GetAsync(CancellationToken ct = default);
    Task<DisplayState> GetStateAsync(CancellationToken ct = default);
}