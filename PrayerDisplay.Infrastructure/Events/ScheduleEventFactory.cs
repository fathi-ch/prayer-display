using PrayerDisplay.Domain.Data;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Infrastructure.Events;

public class ScheduleEventFactory
{
    public static IReadOnlyList<ScheduleEvent> Create(FinalDailySchedule schedule)
    {
        var date = schedule.Date;

        var events = schedule.Prayers
            .SelectMany(p => new[]
            {
                new ScheduleEvent(
                    ScheduleEventType.Adhan,
                    p.Prayer,
                    date.ToDateTime(p.Adhan)),

                new ScheduleEvent(
                    ScheduleEventType.Iqama,
                    p.Prayer,
                    date.ToDateTime(p.Iqama))
            })
            .OrderBy(e => e.OccursAt)
            .ToList();

        return events;
    }
}