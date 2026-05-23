using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Application.Repositories;

public interface IRawatibSettingsRepository
{
    Task<IReadOnlyList<RawatibSetting>> GetAllAsync(CancellationToken ct = default);
    Task<RawatibSetting?>               GetAsync(PrayerName prayer, CancellationToken ct = default);
    Task                                SetAsync(PrayerName prayer, int beforeRakat, int afterRakat, CancellationToken ct = default);
}
