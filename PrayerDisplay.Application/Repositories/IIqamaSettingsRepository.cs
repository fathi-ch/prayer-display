using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Application.Repositories;

public interface IIqamaSettingsRepository
{
    Task<IReadOnlyList<IqamaSetting>> GetAllAsync(CancellationToken ct = default);
    Task<int> GetOffsetMinutesAsync(PrayerName prayer, CancellationToken ct = default);
    Task SetOffsetMinutesAsync(PrayerName prayer, int offsetMinutes, CancellationToken ct = default);
}
