using PrayerDisplay.Domain.Events;
using PrayerDisplay.Domain.Scheduling;

namespace PrayerDisplay.Application.Display;

public sealed class DisplayStateService : IDisplayStateService
{
    private readonly IPrayerScheduleBuilder _builder;
    private readonly ITimeProvider _time;

    public DisplayStateService(IPrayerScheduleBuilder builder, ITimeProvider time)
    {
        _builder = builder;
        _time = time;
    }

    public async Task<DisplayState> GetAsync(CancellationToken ct = default)
    {
        var now = _time.Now;
        var today = DateOnly.FromDateTime(now);

        var schedule = await _builder.BuildAsync(today, ct);

        var events = ScheduleEventFactory.Create(schedule);
        var timeline = new EventTimeline(events);

        var next = timeline.GetNextForDisplay(now);

        // fallback → tomorrow Fajr
        if (next is null)
        {
            var tomorrow = today.AddDays(1);
            var tomorrowSchedule = await _builder.BuildAsync(tomorrow, ct);

            var tomorrowEvents = ScheduleEventFactory.Create(tomorrowSchedule);
            next = tomorrowEvents
                .Where(e => e.Type == ScheduleEventType.Iqama)
                .OrderBy(e => e.OccursAt)
                .First();
        }

        var countdown = next.OccursAt - now;

        var prayers = schedule.Prayers.OrderBy(p => p.Adhan).ToList();

        // Current prayer → based on Iqama
        var currentPrayer = prayers
            .LastOrDefault(p => now.TimeOfDay >= p.Iqama.ToTimeSpan())?.Prayer
            ?? prayers.First().Prayer;

        // Next prayer → based on Iqama
        var nextPrayer = prayers
            .FirstOrDefault(p => p.Iqama.ToTimeSpan() > now.TimeOfDay)?.Prayer
            ?? prayers.First().Prayer;

        // Phase detection
        var sourceEvents = events;

// if next comes from tomorrow → use tomorrow events
        if (next.OccursAt.Date > now.Date)
        {
            var tomorrow = today.AddDays(1);
            var tomorrowSchedule = await _builder.BuildAsync(tomorrow, ct);
            sourceEvents = ScheduleEventFactory.Create(tomorrowSchedule);
        }

        var adhanEvent = sourceEvents
            .FirstOrDefault(e => e.Type == ScheduleEventType.Adhan && e.Prayer == next.Prayer);

        DisplayPhase phase;

        if (adhanEvent is not null && now >= adhanEvent.OccursAt && now < next.OccursAt)
        {
            phase = DisplayPhase.AdhanPlaying;
        }
        else if (now >= next.OccursAt)
        {
            phase = DisplayPhase.AfterIqama;
        }
        else
        {
            phase = DisplayPhase.BeforeIqama;
        }

        return new DisplayState
        {
            Now = now,
            CurrentPrayer = currentPrayer,
            NextPrayer = nextPrayer,
            CountdownToIqama = countdown,
            Phase = phase
        };
    }
}
