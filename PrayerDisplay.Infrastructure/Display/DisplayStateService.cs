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
    

    public async Task<DisplayState> GetStateAsync(CancellationToken ct)
{
    var now = _time.Now;
    var today = DateOnly.FromDateTime(now);
    var nowTime = TimeOnly.FromDateTime(now);

    var schedule = await _builder.BuildEntryAsync(today, ct);
    var prayers = schedule.Prayers;

    // CURRENT
    var current = prayers
        .Where(p => p.Adhan <= nowTime)
        .OrderByDescending(p => p.Adhan)
        .FirstOrDefault();

    // NEXT (today)
    var next = prayers
        .Where(p => p.Adhan > nowTime)
        .OrderBy(p => p.Adhan)
        .FirstOrDefault();

    DateOnly nextDate = today;

    // if no next today → take tomorrow first prayer
    if (next is null)
    {
        nextDate = today.AddDays(1);

        var tomorrowSchedule = await _builder.BuildEntryAsync(nextDate, ct);
        next = tomorrowSchedule.Prayers
            .OrderBy(p => p.Adhan)
            .First();
    }

    // ===== ABSOLUTE TIMES =====

    DateTime currentAdhanTime;
    DateTime currentIqamaTime;

    if (current is not null)
    {
        currentAdhanTime = today.ToDateTime(current.Adhan);
        currentIqamaTime = today.ToDateTime(current.Iqama);
    }
    else
    {
        // before Fajr → treat next as current reference
        currentAdhanTime = nextDate.ToDateTime(next.Adhan);
        currentIqamaTime = nextDate.ToDateTime(next.Iqama);
    }

    var nextAdhanTime = nextDate.ToDateTime(next.Adhan);

    // ===== NAMES =====

    var currentPrayer = current?.PrayerName ?? next.PrayerName;
    var nextPrayer = next.PrayerName;

    // ===== PHASE (STRICT) =====

    DisplayPhase phase;

    if (current is null)
    {
        phase = DisplayPhase.NextAdhan;
    }
    else if (nowTime >= current.Adhan && nowTime < current.Adhan.Add(TimeSpan.FromMinutes(2)))
    {
        phase = DisplayPhase.CurrentAdhan;
    }
    else if (now >= currentAdhanTime && now < currentIqamaTime)
    {
        phase = DisplayPhase.BeforeIqama;
    }
    else
    {
        phase = DisplayPhase.NextAdhan;
    }

    // ===== RETURN =====

    return new DisplayState
    {
        Now = now,

        CurrentPrayer = currentPrayer,
        NextPrayer = nextPrayer,

        CurrentAdhanTime = currentAdhanTime,
        CurrentIqamaTime = currentIqamaTime,
        NextAdhanTime = nextAdhanTime,

        Phase = phase
    };
}
    
    private static DisplayPhase ResolvePhase(TimeOnly now, Prayer? current, Prayer next)
    {
        if (current is null)
            return DisplayPhase.NextAdhan;

        if (now >= current.Adhan && now < current.Adhan.Add(TimeSpan.FromMinutes(2)))
            return DisplayPhase.CurrentAdhan;

        if (now >= current.Adhan && now < current.Iqama)
            return DisplayPhase.BeforeIqama;

        return DisplayPhase.NextAdhan;
    }
}