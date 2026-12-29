using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Display;

namespace PrayerDisplay.Web.Components.Pages;

public partial class Home : IDisposable
{
    [Inject] private IDisplayStateService      Service      { get; set; } = default!;
    [Inject] private IPrayerOverrideRepository OverrideRepo { get; set; } = default!;
    [Inject] private IReminderRepository       ReminderRepo { get; set; } = default!;
    [Inject] private IJSRuntime                JS           { get; set; } = default!;
    [Inject] private IWebHostEnvironment       Env          { get; set; } = default!;

    private const int IqamaAlignmentSeconds = 8;
    private const int PrayerDurationMinutes = 8;  // black screen while the prayer is underway
    private const int AdhkarDurationMinutes = 7;  // then the after-prayer adhkar screen

    // ── Core state ────────────────────────────────────────────────────────────
    private DisplayState? _state;
    private DateTime      _uiNow;
    private System.Timers.Timer? _timer;
    private int  _syncTick;
    private DotNetObjectReference<Home>? _selfRef;

    // ── Language ──────────────────────────────────────────────────────────────
    private bool   _isArabic = true;
    private string Dir       => _isArabic ? "rtl" : "ltr";

    // ── Hijri offset (admin → display via localStorage storage event) ─────────
    private int _hijriOffset;

    // ── Reminders ─────────────────────────────────────────────────────────────
    // All reminders are reloaded on every sync so admin edits reach the display within 10 s;
    // the per-category lists only change reference when their content changes (see Keep).
    private IReadOnlyList<Reminder> _allReminders = [];
    private IReadOnlyList<Reminder> _remindersBeforeAdhan = [];
    private IReadOnlyList<Reminder> _remindersDuringIqama = [];
    private IReadOnlyList<Reminder> _remindersAfterPrayer = [];

    // ── Current-prayer data passed to HeroZone ────────────────────────────────
    private string   _selectedPrayerName = string.Empty;
    private TimeOnly? _selectedAdhanTime;
    private TimeOnly? _selectedIqamaTime;
    private bool      _hasActiveOverride;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected override async Task OnInitializedAsync()
    {
        await Sync();

        _timer = new System.Timers.Timer(1000);
        _timer.Elapsed   += OnTick;
        _timer.AutoReset =  true;
        _timer.Start();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        await JS.InvokeVoidAsync("autoScale");
        await JS.InvokeVoidAsync("initAutoFullscreen");
        await JS.InvokeVoidAsync("checkResolution");

        var lang         = await JS.InvokeAsync<string>("getLang");
        var storedOffset = await JS.InvokeAsync<int>("getHijriOffset");
        var clamped      = Math.Clamp(storedOffset, -2, 2);

        if ((_isArabic ? "ar" : "en") != lang || clamped != _hijriOffset)
        {
            _isArabic    = lang == "ar";
            _hijriOffset = clamped;
            StateHasChanged();
        }

        _selfRef = DotNetObjectReference.Create(this);
        await JS.InvokeVoidAsync("watchHijriOffset", _selfRef);
    }

    public void Dispose()
    {
        _selfRef?.Dispose();
        _ = JS.InvokeVoidAsync("stopWatchingHijriOffset");
        if (_timer is null) return;
        _timer.Elapsed -= OnTick;
        _timer.Stop();
        _timer.Dispose();
    }

    // ── Timer & sync ──────────────────────────────────────────────────────────

    private void OnTick(object? sender, System.Timers.ElapsedEventArgs e)
    {
        _ = InvokeAsync(async () =>
        {
            _uiNow = DateTime.Now;
            _syncTick++;

            if (_syncTick >= 10)
            {
                _syncTick = 0;
                await Sync();
                return;
            }

            StateHasChanged();
        });
    }

    private async Task Sync()
    {
        _state = await Service.GetStateAsync();
        _uiNow = DateTime.Now;

        if (_state is not null)
        {
            _selectedPrayerName = _state.CurrentPrayer.ToString();
            _selectedAdhanTime  = TimeOnly.FromDateTime(_state.CurrentAdhanTime);
            _selectedIqamaTime  = TimeOnly.FromDateTime(_state.CurrentIqamaTime);

            var today = DateOnly.FromDateTime(DateTime.Now);
            _hasActiveOverride = await OverrideRepo.GetAsync(today, _state.CurrentPrayer) is not null;
        }

        _allReminders = await ReminderRepo.GetAllAsync();
        RefreshReminderLists();

        await InvokeAsync(StateHasChanged);
    }

    // ── Phase & countdowns ────────────────────────────────────────────────────

    private DisplayPhase CurrentPhase
    {
        get
        {
            if (_state is null) return DisplayPhase.NextAdhan;
            var now   = DateTime.Now;
            var adhan         = _state.CurrentAdhanTime;
            var iqama         = _state.CurrentIqamaTime;
            var adhanDuration = _state.AdhanDurationMinutes;

            if (now >= adhan && now < adhan.AddMinutes(adhanDuration))
                return DisplayPhase.AdhanRinging;
            if (now >= adhan.AddMinutes(adhanDuration) && now < iqama)
                return DisplayPhase.IqamaCountdown;
            if (now >= iqama && now < iqama.AddSeconds(IqamaAlignmentSeconds))
                return DisplayPhase.IqamaAlignment;
            if (now >= iqama.AddSeconds(IqamaAlignmentSeconds) && now < iqama.AddMinutes(PrayerDurationMinutes))
                return DisplayPhase.PrayerInProgress;
            if (now >= iqama.AddMinutes(PrayerDurationMinutes)
                && now < iqama.AddMinutes(PrayerDurationMinutes + AdhkarDurationMinutes)
                && _remindersAfterPrayer.Count > 0)
                return DisplayPhase.AfterPrayerAdhkar;
            // Never blank the screen while developing (dotnet run = Development environment).
            if (!Env.IsDevelopment() && _state.Sleep?.Contains(now) == true)
                return DisplayPhase.Sleeping;
            return DisplayPhase.NextAdhan;
        }
    }

    private IReadOnlyList<Reminder> CurrentReminders => CurrentPhase switch
    {
        DisplayPhase.NextAdhan or DisplayPhase.AdhanRinging => _remindersBeforeAdhan,
        DisplayPhase.IqamaCountdown                         => _remindersDuringIqama,
        DisplayPhase.AfterPrayerAdhkar                      => _remindersAfterPrayer,
        _                                                   => [],
    };

    private void RefreshReminderLists()
    {
        var now = DateTime.Now;
        _remindersBeforeAdhan = Keep(_remindersBeforeAdhan, ReminderRules.Select(_allReminders, ReminderCategory.BeforeAdhan,  now, _hijriOffset));
        _remindersDuringIqama = Keep(_remindersDuringIqama, ReminderRules.Select(_allReminders, ReminderCategory.AdhanToIqama, now, _hijriOffset));
        _remindersAfterPrayer = Keep(_remindersAfterPrayer, ReminderRules.Select(_allReminders, ReminderCategory.AfterPrayer,  now, _hijriOffset));
    }

    // Same reference when nothing changed, so ReminderCard keeps its place in the rotation.
    private static IReadOnlyList<Reminder> Keep(IReadOnlyList<Reminder> current, IReadOnlyList<Reminder> next) =>
        current.SequenceEqual(next) ? current : next;

    private string IqamaCountdown
    {
        get
        {
            if (_state is null) return "--:--";
            var remaining = _state.CurrentIqamaTime - DateTime.Now;
            return remaining <= TimeSpan.Zero ? "00:00" : Format(remaining);
        }
    }

    private bool NextAdhanIsTomorrow => _state is not null && _state.NextAdhanTime.Date > DateTime.Today;

    private string NextAdhanCountdown
    {
        get
        {
            if (_state is null) return "--:--";
            var remaining = _state.NextAdhanTime - DateTime.Now;
            return remaining <= TimeSpan.Zero ? "00:00" : Format(remaining);
        }
    }

    private static string Format(TimeSpan t) =>
        t.TotalHours >= 1 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");

    // ── Hijri calendar & special-day theming ─────────────────────────────────

    // TODO: remove `true ||` to restore real condition — forces Friday theme for easy testing
    private bool IsFridayTheme => false || IsSpecialOccasion;

    private bool IsSpecialOccasion
    {
        get
        {
            if (DateTime.Now.DayOfWeek == DayOfWeek.Friday) return true;
            var hijri    = new System.Globalization.HijriCalendar();
            var adjusted = DateTime.Now.AddDays(_hijriOffset);
            return (hijri.GetMonth(adjusted), hijri.GetDayOfMonth(adjusted)) is (10, 1) or (12, 10);
        }
    }

    private string? IslamicSpecialDay
    {
        get
        {
            var hijri    = new System.Globalization.HijriCalendar();
            var adjusted = DateTime.Now.AddDays(_hijriOffset);
            return (hijri.GetMonth(adjusted), hijri.GetDayOfMonth(adjusted)) switch
            {
                (10, 1)  => _isArabic ? "عيد الفطر المبارك 🌙" : "Eid Al-Fitr Mubarak 🌙",
                (12, 10) => _isArabic ? "عيد الأضحى المبارك 🐑" : "Eid Al-Adha Mubarak 🐑",
                _        => null,
            };
        }
    }

    private string GetHijriDisplay()
    {
        var hijri    = new System.Globalization.HijriCalendar();
        var adjusted = DateTime.Now.AddDays(_hijriOffset);
        var day   = hijri.GetDayOfMonth(adjusted);
        var month = hijri.GetMonth(adjusted);
        var year  = hijri.GetYear(adjusted);

        if (_isArabic)
        {
            string[] ar = { "", "محرم", "صفر", "ربيع الأول", "ربيع الثاني",
                            "جمادى الأولى", "جمادى الثانية", "رجب", "شعبان",
                            "رمضان", "شوال", "ذو القعدة", "ذو الحجة" };
            return $"{day} {ar[month]} {year} هـ";
        }

        string[] en = { "", "Muharram", "Safar", "Rabie Al Awal", "Rabie El Thani",
                        "Jumada Al Oula", "Jumada El Theniya", "Rajab", "Shaaban",
                        "Ramadan", "Shawwal", "Dhul Qadah", "Dhul Hijjah" };
        return $"{day} {en[month]} {year}";
    }

    private string GetDateDisplay()
    {
        if (_isArabic)
        {
            try
            {
                return DateTime.Now.ToString("dddd، dd MMMM yyyy", new System.Globalization.CultureInfo("ar"));
            }
            catch { /* fall through */ }
        }
        return DateTime.Now.ToString("dddd, dd MMMM yyyy");
    }

    // ── Display helpers ───────────────────────────────────────────────────────

    private string GetPrayerNameDisplay(string? name) => _isArabic
        ? name switch
        {
            "Fajr"    => "الفجر",
            "Sunrise" => "الشروق",
            "Dhuhr"   => "الظهر",
            "Asr"     => "العصر",
            "Maghrib" => "المغرب",
            "Isha"    => "العشاء",
            _         => name ?? string.Empty
        }
        : name ?? string.Empty;

    private async Task EnterFullscreen() =>
        await JS.InvokeVoidAsync("enterFullscreen");

    private async Task ToggleLang()
    {
        _isArabic = !_isArabic;
        await JS.InvokeVoidAsync("setLang", _isArabic ? "ar" : "en");
    }

    // ── HeroZone callbacks ────────────────────────────────────────────────────

    private async Task HandleSave((TimeOnly Adhan, TimeOnly Iqama) times)
    {
        if (_state is null) return;
        var today = DateOnly.FromDateTime(DateTime.Now);
        await OverrideRepo.SetAsync(new PrayerOverride(today, _state.CurrentPrayer, times.Adhan, times.Iqama));
        await Sync();
    }

    private async Task HandleClearOverride()
    {
        if (_state is null) return;
        var today = DateOnly.FromDateTime(DateTime.Now);
        await OverrideRepo.ClearAsync(today, _state.CurrentPrayer);
        await Sync();
    }

    // ── JS interop callback (called from admin tab via storage event) ─────────

    [JSInvokable]
    public void OnHijriOffsetChanged(int newOffset)
    {
        _hijriOffset = Math.Clamp(newOffset, -2, 2);
        _ = InvokeAsync(StateHasChanged);
    }
}
