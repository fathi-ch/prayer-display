using PrayerDisplay.Domain.Models;

namespace PrayerDisplay.Application.Repositories;

public interface IReminderRepository
{
    Task<IReadOnlyList<Reminder>> GetAllAsync(CancellationToken ct = default);
    Task<Reminder>                UpsertAsync(Reminder reminder, CancellationToken ct = default);
    Task                          DeleteAsync(int id, CancellationToken ct = default);
}
