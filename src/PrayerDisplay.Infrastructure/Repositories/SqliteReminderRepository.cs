using Microsoft.EntityFrameworkCore;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data;
using PrayerDisplay.Infrastructure.Data.Entities;

namespace PrayerDisplay.Infrastructure.Repositories;

public sealed class SqliteReminderRepository : IReminderRepository
{
    private readonly PrayerDisplayDbContext _db;
    public SqliteReminderRepository(PrayerDisplayDbContext db) => _db = db;

    public async Task<IReadOnlyList<Reminder>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Reminders
            .AsNoTracking()
            .OrderBy(r => r.Category).ThenBy(r => r.SortOrder).ThenBy(r => r.Id)
            .Select(r => new Reminder(r.Id, (ReminderCategory)r.Category, r.TextAr, r.TextEn, r.SortOrder, r.IsEnabled,
                                      r.Icon, (ReminderKind)r.Kind, r.Source, (ReminderDays)r.Days))
            .ToListAsync(ct);

    public async Task<Reminder> UpsertAsync(Reminder reminder, CancellationToken ct = default)
    {
        if (reminder.Id == 0)
        {
            var entity = new ReminderEntity
            {
                Category  = (int)reminder.Category,
                TextAr    = reminder.TextAr,
                TextEn    = reminder.TextEn,
                SortOrder = reminder.SortOrder,
                IsEnabled = reminder.IsEnabled,
                Icon      = reminder.Icon,
                Kind      = (int)reminder.Kind,
                Source    = reminder.Source,
                Days      = (int)reminder.Days,
            };
            _db.Reminders.Add(entity);
            await _db.SaveChangesAsync(ct);
            return reminder with { Id = entity.Id };
        }

        await _db.Reminders
            .Where(r => r.Id == reminder.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.TextAr,    reminder.TextAr)
                .SetProperty(r => r.TextEn,    reminder.TextEn)
                .SetProperty(r => r.SortOrder, reminder.SortOrder)
                .SetProperty(r => r.IsEnabled, reminder.IsEnabled)
                .SetProperty(r => r.Icon,      reminder.Icon)
                .SetProperty(r => r.Kind,      (int)reminder.Kind)
                .SetProperty(r => r.Source,    reminder.Source)
                .SetProperty(r => r.Days,      (int)reminder.Days),
            ct);

        return reminder;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default) =>
        await _db.Reminders.Where(r => r.Id == id).ExecuteDeleteAsync(ct);
}
