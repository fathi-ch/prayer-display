using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Infrastructure.Display;


public sealed class DisplayStateService : IDisplayStateService
{
    private readonly IPrayerScheduleBuilder _builder;
    private readonly ITimeProvider _time;

    public DisplayStateService(IPrayerScheduleBuilder builder, ITimeProvider time)
    {
        _builder = builder;
        _time = time;
    }

    public async Task<DisplayState> GetAsync(CancellationToken ct)
    {
        var now = _time.Now;
        var today = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);

        var schedule = await _builder.BuildAsync(today, ct);
        var prayers = schedule.Prayers;

        var current = prayers
            .Where(p => p.Adhan <= nowTime)
            .OrderByDescending(p => p.Adhan)
            .FirstOrDefault();

        var next = prayers
            .Where(p => p.Adhan > nowTime)
            .OrderBy(p => p.Adhan)
            .FirstOrDefault();

        // 🔥 FIX: if no next → take tomorrow Fajr
        if (next is null)
        {
            var tomorrow = today.AddDays(1);
            var nextSchedule = await _builder.BuildAsync(tomorrow, ct);

            next = nextSchedule.Prayers
                .OrderBy(p => p.Adhan)
                .First();
        }

        var currentPrayer = current?.Prayer ?? PrayerName.Fajr;
        var nextPrayer = next.Prayer;

        // COUNTDOWN (always future iqama)
        DateTime targetIqama;

        if (current is not null && nowTime < current.Iqama)
        {
            targetIqama = today.ToDateTime(current.Iqama);
        }
        else
        {
            var nextDate = next.Adhan < nowTime ? today.AddDays(1) : today;
            targetIqama = nextDate.ToDateTime(next.Iqama);
        }

        var countdown = targetIqama - now;
        if (countdown < TimeSpan.Zero)
            countdown = TimeSpan.Zero;

        var phase = ResolvePhase(nowTime, current, next);

        return new DisplayState
        {
            Now = now,
            CurrentPrayer = currentPrayer,
            NextPrayer = nextPrayer,
            Phase = phase,
            CountdownToIqama = countdown
        };
    }

    public async Task<DisplayState> GetStateAsync(CancellationToken ct)
    {
        var now = _time.Now;
        var today = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);
        
        var schedule = await _builder.BuildEntryAsync(today, ct);
        var prayers = schedule.Prayers;
        
        var current = prayers
            .Where(p => p.Adhan <= nowTime)
            .OrderByDescending(p => p.Adhan)
            .FirstOrDefault();
        
        var next = prayers
            .Where(p => p.Adhan > nowTime)
            .OrderBy(p => p.Adhan)
            .FirstOrDefault();
        
        if (next is null)
        {
            var tomorrow = today.AddDays(1);
            var nextSchedule = await _builder.BuildEntryAsync(tomorrow, ct);

            next = nextSchedule.Prayers
                .OrderBy(p => p.Adhan)
                .First();
        }
        
        var currentPrayer = current?.PrayerName ?? PrayerName.Fajr;
        var nextPrayer = next.PrayerName;

        DateTime targetIqama;

        if (current is not null && nowTime < current.Iqama)
        {
            targetIqama = today.ToDateTime(current.Iqama);
        }
        else
        {
            var nextDate = next.Adhan < nowTime ? today.AddDays(1) : today;
            targetIqama = nextDate.ToDateTime(next.Iqama);
        }
        
        var countdown = targetIqama - now;
        if (countdown < TimeSpan.Zero)
            countdown = TimeSpan.Zero;
        
        var phase = ResolvePhaseV1(nowTime, current, next);

        return new DisplayState
        {
            Now = now,
            CurrentPrayer = currentPrayer,
            NextPrayer = nextPrayer,
            Phase = phase,
            CountdownToIqama = countdown
        };
        
        
    }

    private static DisplayPhase ResolvePhase(TimeOnly now, PrayerSchedule? current, PrayerSchedule next)
    {
        if (current is null)
            return DisplayPhase.BeforeIqama;

        if (now >= current.Adhan && now < current.Adhan.Add(TimeSpan.FromSeconds(60)))
            return DisplayPhase.CurrentAdhan;

        if (now < next.Adhan)
            return DisplayPhase.BeforeIqama;

        return DisplayPhase.NextAdhan;
    }
    private static DisplayPhase ResolvePhaseV1(TimeOnly now, Prayer? current, Prayer next)
    {
        if (current is null)
            return DisplayPhase.BeforeIqama;

        if (now >= current.Adhan && now < current.Adhan.Add(TimeSpan.FromSeconds(60)))
            return DisplayPhase.CurrentAdhan;

        if (now < next.Adhan)
            return DisplayPhase.BeforeIqama;

        return DisplayPhase.NextAdhan;
    }
}