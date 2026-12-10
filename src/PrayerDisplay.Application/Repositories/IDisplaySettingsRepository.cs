using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Application.Repositories;

public interface IDisplaySettingsRepository
{
    Task<int> GetAdhanDurationMinutesAsync(CancellationToken ct = default);
    Task      SetAdhanDurationMinutesAsync(int minutes, CancellationToken ct = default);

    Task<SleepSettings> GetSleepSettingsAsync(CancellationToken ct = default);
    Task                SetSleepSettingsAsync(SleepSettings settings, CancellationToken ct = default);
}
