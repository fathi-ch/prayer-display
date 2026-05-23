namespace PrayerDisplay.Application.Repositories;

public interface IDisplaySettingsRepository
{
    Task<int> GetAdhanDurationMinutesAsync(CancellationToken ct = default);
    Task      SetAdhanDurationMinutesAsync(int minutes, CancellationToken ct = default);
}
