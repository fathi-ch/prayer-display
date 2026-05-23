using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Application.Repositories;

public interface IPrayerOverrideRepository
{
    Task<PrayerOverride?> GetAsync(DateOnly date, PrayerName prayer, CancellationToken ct = default);
    Task SetAsync(PrayerOverride @override, CancellationToken ct = default);
    Task ClearAsync(DateOnly date, PrayerName prayer, CancellationToken ct = default);
}
