using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using PrayerDisplay.Application.Repositories;
using PrayerDisplay.Domain.Data;
using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Scheduling;

namespace PrayerDisplay.Web.Components.Pages;

public partial class Admin
{
    [Inject] private IDailyScheduleRepository   Schedule        { get; set; } = default!;
    [Inject] private IIqamaSettingsRepository   IqamaRepo       { get; set; } = default!;
    [Inject] private IReminderRepository        ReminderRepo    { get; set; } = default!;
    [Inject] private IDisplaySettingsRepository DisplaySettings { get; set; } = default!;
    [Inject] private IRawatibSettingsRepository RawatibRepo     { get; set; } = default!;
    [Inject] private IJSRuntime                 JS              { get; set; } = default!;

    // ── Access (see AdminPassword) — locks again when the page is left ───────
    private bool   _unlocked;
    private bool   _passwordError;
    private bool   _checkingPassword;
    private string _password = string.Empty;

    // ── Language ──────────────────────────────────────────────────────────────
    private bool   _isArabic  = true;
    private string _activeTab = "schedule";

    // ── Schedule tab ──────────────────────────────────────────────────────────
    private string          _csvText          = string.Empty;
    private string?         _selectedFileName;
    private CsvParseResult? _parseResult;
    private string?         _importedMessage;

    private bool     _hasData;
    private int      _scheduleCount;
    private DateOnly? _firstDate;
    private DateOnly? _lastDate;

    // ── Settings tab ──────────────────────────────────────────────────────────
    private int                         _hijriOffset          = 0;
    private int                         _adhanDuration        = 5;
    private IReadOnlyList<IqamaSetting> _iqamaSettings        = [];
    private string?                     _settingsSavedMessage;

    // ── Rawatib tab ───────────────────────────────────────────────────────────
    private IReadOnlyList<RawatibSetting> _rawatibSettings = [];

    // ── Screen picker ─────────────────────────────────────────────────────────
    private List<ScreenInfo>? _screens;
    private bool              _screensDetected;
    private int               _preferredScreen = 0;

    // ── Manual schedule entry ─────────────────────────────────────────────────
    private HashSet<DateOnly> _loadedDates       = [];
    private DateOnly          _calendarMonth     = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateOnly?         _calendarDate;
    private string            _manualFajr        = string.Empty;
    private string            _manualDhuhr       = string.Empty;
    private string            _manualAsr         = string.Empty;
    private string            _manualMaghrib     = string.Empty;
    private string            _manualIsha        = string.Empty;
    private string            _manualImsak       = string.Empty;
    private string            _manualSunrise     = string.Empty;
    private string?           _manualSavedMessage;
    private bool              _manualShowForm;

    // ── Reminders tab ─────────────────────────────────────────────────────────
    private IReadOnlyList<Reminder> _allReminders    = [];
    private ReminderCategory?       _addingCategory;
    private string                  _newReminderAr   = string.Empty;
    private string                  _newReminderEn   = string.Empty;
    private string?                 _newReminderIcon;
    private const int               MaxPerCategory   = 15;

    private static readonly (string Name, string Label)[] AvailableIcons =
    [
        ("volume-x",   "🔇 Silence"),
        ("moon",       "🌙 Moon"),
        ("book-open",  "📖 Book"),
        ("hands-pray", "🤲 Hands (pray)"),
        ("heart",      "❤ Heart"),
        ("star",       "⭐ Star"),
    ];

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        await JS.InvokeVoidAsync("initAutoFullscreen");

        var lang         = await JS.InvokeAsync<string>("getLang");
        var storedOffset = await JS.InvokeAsync<int>("getHijriOffset");
        _isArabic        = lang == "ar";
        _hijriOffset     = Math.Clamp(storedOffset, -2, 2);
        _adhanDuration   = await DisplaySettings.GetAdhanDurationMinutesAsync();
        _iqamaSettings   = await IqamaRepo.GetAllAsync();
        _rawatibSettings = await RawatibRepo.GetAllAsync();
        _preferredScreen = await JS.InvokeAsync<int>("getPreferredScreen");
        await RefreshScheduleStatusAsync();
        await LoadRemindersAsync();
        StateHasChanged();
    }

    private async Task UnlockAsync()
    {
        _checkingPassword = true;
        if (AdminPassword.Matches(_password))
        {
            _unlocked      = true;
            _passwordError = false;
        }
        else
        {
            await Task.Delay(1000); // slow down guessing
            _passwordError = true;
        }
        _password         = string.Empty;
        _checkingPassword = false;
    }

    // ── Schedule ──────────────────────────────────────────────────────────────

    private async Task RefreshScheduleStatusAsync()
    {
        _hasData       = await Schedule.HasDataAsync();
        _scheduleCount = await Schedule.CountAsync();
        _firstDate     = await Schedule.GetFirstDateAsync();
        _lastDate      = await Schedule.GetLastDateAsync();
        _loadedDates   = (await Schedule.GetLoadedDatesAsync()).ToHashSet();
    }

    private void Validate()
    {
        _importedMessage = null;
        _parseResult = CsvScheduleParser.Parse(_csvText);
    }

    private async Task Import()
    {
        if (_parseResult?.IsValid != true) return;
        await Schedule.LoadAsync(_parseResult.Entries);
        await RefreshScheduleStatusAsync();
        _importedMessage = _isArabic
            ? $"تم استيراد {_scheduleCount} يوم ({_firstDate:yyyy-MM-dd} → {_lastDate:yyyy-MM-dd})."
            : $"Imported {_scheduleCount} days ({_firstDate:yyyy-MM-dd} → {_lastDate:yyyy-MM-dd}).";
        _parseResult = null;
        _csvText     = string.Empty;
    }

    private async Task ClearStore()
    {
        await Schedule.ClearAsync();
        await RefreshScheduleStatusAsync();
        _importedMessage = _isArabic
            ? "تم مسح الجدول. يُستخدم الجدول الافتراضي."
            : "Schedule cleared. Using built-in dummy data.";
        _parseResult = null;
    }

    private async Task OnFileSelected(InputFileChangeEventArgs e)
    {
        _selectedFileName = e.File.Name;
        using var reader  = new System.IO.StreamReader(e.File.OpenReadStream(maxAllowedSize: 512 * 1024));
        _csvText          = await reader.ReadToEndAsync();
        Validate();
    }

    // ── Settings: Adhan duration ──────────────────────────────────────────────

    private async Task AdjustAdhanDurationAsync(int delta)
    {
        _settingsSavedMessage = null;
        var next = Math.Clamp(_adhanDuration + delta, 1, 15);
        if (next == _adhanDuration) return;
        await DisplaySettings.SetAdhanDurationMinutesAsync(next);
        _adhanDuration = next;
        _settingsSavedMessage = _isArabic
            ? $"تم الحفظ — مدة الأذان: {next} دقائق"
            : $"Saved — Adhan duration: {next} min";
    }

    // ── Settings: Hijri ───────────────────────────────────────────────────────

    private async Task AdjustHijri(int delta)
    {
        _hijriOffset = Math.Clamp(_hijriOffset + delta, -2, 2);
        await JS.InvokeVoidAsync("setHijriOffset", _hijriOffset);
    }

    // ── Settings: Iqama ───────────────────────────────────────────────────────

    private async Task AdjustIqamaAsync(PrayerName prayer, int delta)
    {
        _settingsSavedMessage = null;
        var current = _iqamaSettings.First(s => s.Prayer == prayer).OffsetMinutes;
        var next    = Math.Clamp(current + delta, 1, 60);
        if (next == current) return;

        await IqamaRepo.SetOffsetMinutesAsync(prayer, next);
        _iqamaSettings = await IqamaRepo.GetAllAsync();

        _settingsSavedMessage = _isArabic
            ? $"تم الحفظ — {GetPrayerLabel(prayer)}: {next} دقيقة"
            : $"Saved — {GetPrayerLabel(prayer)}: {next} min";
    }

    // ── Rawatib CRUD ──────────────────────────────────────────────────────────

    private async Task AdjustRawatibAsync(PrayerName prayer, bool isBefore, int delta)
    {
        _settingsSavedMessage = null;
        var current = _rawatibSettings.FirstOrDefault(r => r.Prayer == prayer);
        if (current is null) return;

        var currentVal = isBefore ? current.BeforeRakat : current.AfterRakat;
        var next       = Math.Clamp(currentVal + delta * 2, 0, 4);
        if (next == currentVal) return;

        var newBefore = isBefore ? next : current.BeforeRakat;
        var newAfter  = isBefore ? current.AfterRakat : next;
        await RawatibRepo.SetAsync(prayer, newBefore, newAfter);
        _rawatibSettings = await RawatibRepo.GetAllAsync();

        _settingsSavedMessage = _isArabic
            ? $"تم الحفظ — {GetPrayerLabel(prayer)}"
            : $"Saved — {GetPrayerLabel(prayer)}";
    }

    private string FormatRakat(int rakat) => rakat switch
    {
        0 => _isArabic ? "—" : "—",
        2 => _isArabic ? "ركعتان" : "2 rak.",
        4 => _isArabic ? "٤ ركعات" : "4 rak.",
        _ => rakat.ToString(),
    };

    // ── Reminders CRUD ────────────────────────────────────────────────────────

    private IEnumerable<Reminder> RemindersFor(ReminderCategory cat) =>
        _allReminders.Where(r => r.Category == cat);

    private async Task LoadRemindersAsync() =>
        _allReminders = await ReminderRepo.GetAllAsync();

    private async Task ToggleReminderAsync(Reminder r)
    {
        await ReminderRepo.UpsertAsync(r with { IsEnabled = !r.IsEnabled });
        await LoadRemindersAsync();
    }

    private async Task DeleteReminderAsync(int id)
    {
        await ReminderRepo.DeleteAsync(id);
        await LoadRemindersAsync();
    }

    private void BeginAdd(ReminderCategory cat)
    {
        _addingCategory  = cat;
        _newReminderAr   = string.Empty;
        _newReminderEn   = string.Empty;
        _newReminderIcon = null;
    }

    private void CancelAdd()
    {
        _addingCategory  = null;
        _newReminderAr   = string.Empty;
        _newReminderEn   = string.Empty;
        _newReminderIcon = null;
    }

    private async Task SaveNewReminder()
    {
        if (_addingCategory is null) return;
        if (string.IsNullOrWhiteSpace(_newReminderAr) && string.IsNullOrWhiteSpace(_newReminderEn)) return;

        var cat   = _addingCategory.Value;
        var count = _allReminders.Count(r => r.Category == cat);
        if (count >= MaxPerCategory) return;

        var nextSort = _allReminders.Where(r => r.Category == cat)
                                    .Select(r => r.SortOrder)
                                    .DefaultIfEmpty(0)
                                    .Max() + 1;

        await ReminderRepo.UpsertAsync(new Reminder(
            0, cat, _newReminderAr.Trim(), _newReminderEn.Trim(),
            nextSort, true,
            string.IsNullOrEmpty(_newReminderIcon) ? null : _newReminderIcon));
        await LoadRemindersAsync();
        CancelAdd();
    }

    private string GetCategoryLabel(ReminderCategory cat) => _isArabic
        ? cat switch
        {
            ReminderCategory.BeforeAdhan  => "قبل الأذان",
            ReminderCategory.AdhanToIqama => "بين الأذان والإقامة",
            ReminderCategory.AfterPrayer  => "أذكار ما بعد الصلاة",
            _                             => cat.ToString()
        }
        : cat switch
        {
            ReminderCategory.BeforeAdhan  => "Before Adhan",
            ReminderCategory.AdhanToIqama => "Between Adhan & Iqama",
            ReminderCategory.AfterPrayer  => "After Prayer (Athkar)",
            _                             => cat.ToString()
        };

    // ── Purge ─────────────────────────────────────────────────────────────────

    private async Task PurgeAllAsync()
    {
        await Schedule.ClearAsync();
        await RefreshScheduleStatusAsync();
        _calendarDate    = null;
        _importedMessage = _isArabic
            ? "تم حذف جميع البيانات. يُستخدم الجدول الافتراضي."
            : "All schedule data purged. Using built-in dummy schedule.";
        _parseResult = null;
        _csvText     = string.Empty;
    }

    // ── Screen picker ─────────────────────────────────────────────────────────

    private async Task DetectScreensAsync()
    {
        _screensDetected = true;
        _screens = await JS.InvokeAsync<List<ScreenInfo>?>("getAvailableScreens");
    }

    private async Task SetPreferredScreenAsync(int index)
    {
        _preferredScreen = index;
        await JS.InvokeVoidAsync("setPreferredScreen", index);
    }

    private async Task OpenDisplayOnScreen(int index) =>
        await JS.InvokeVoidAsync("openDisplayOnScreen", index);

    // ── Manual schedule entry ─────────────────────────────────────────────────

    private void PrevCalendarMonth() => _calendarMonth = _calendarMonth.AddMonths(-1);
    private void NextCalendarMonth() => _calendarMonth = _calendarMonth.AddMonths(1);

    private string GetCalendarHeader() =>
        _isArabic
            ? _calendarMonth.Month switch
            {
                1 => "يناير",  2 => "فبراير",  3 => "مارس",
                4 => "أبريل",  5 => "مايو",    6 => "يونيو",
                7 => "يوليو",  8 => "أغسطس",  9 => "سبتمبر",
                10 => "أكتوبر", 11 => "نوفمبر", 12 => "ديسمبر",
                _  => _calendarMonth.Month.ToString()
            } + $" {_calendarMonth.Year}"
            : _calendarMonth.ToString("MMMM yyyy");

    private void ClearManualTimeFields()
    {
        _manualFajr    = string.Empty;
        _manualDhuhr   = string.Empty;
        _manualAsr     = string.Empty;
        _manualMaghrib = string.Empty;
        _manualIsha    = string.Empty;
        _manualImsak   = string.Empty;
        _manualSunrise = string.Empty;
    }

    private async Task SelectCalendarDateAsync(DateOnly date)
    {
        _calendarDate       = date;
        _manualSavedMessage = null;
        ClearManualTimeFields();

        if (_loadedDates.Contains(date))
        {
            var existing = await Schedule.GetDayAsync(date);
            if (existing is not null)
            {
                _manualFajr    = existing.Prayers.FirstOrDefault(p => p.PrayerName == PrayerName.Fajr)?.Adhan.ToString("HH:mm")    ?? string.Empty;
                _manualDhuhr   = existing.Prayers.FirstOrDefault(p => p.PrayerName == PrayerName.Dhuhr)?.Adhan.ToString("HH:mm")   ?? string.Empty;
                _manualAsr     = existing.Prayers.FirstOrDefault(p => p.PrayerName == PrayerName.Asr)?.Adhan.ToString("HH:mm")     ?? string.Empty;
                _manualMaghrib = existing.Prayers.FirstOrDefault(p => p.PrayerName == PrayerName.Maghrib)?.Adhan.ToString("HH:mm") ?? string.Empty;
                _manualIsha    = existing.Prayers.FirstOrDefault(p => p.PrayerName == PrayerName.Isha)?.Adhan.ToString("HH:mm")    ?? string.Empty;
                _manualImsak   = existing.Specials.FirstOrDefault(s => s.Type == SpecialTime.Imsak)?.Time.ToString("HH:mm")        ?? string.Empty;
                _manualSunrise = existing.Specials.FirstOrDefault(s => s.Type == SpecialTime.Sunrise)?.Time.ToString("HH:mm")      ?? string.Empty;
            }
        }
    }

    private bool CanSaveManualEntry() =>
        _calendarDate.HasValue &&
        !string.IsNullOrEmpty(_manualFajr) &&
        !string.IsNullOrEmpty(_manualDhuhr) &&
        !string.IsNullOrEmpty(_manualAsr) &&
        !string.IsNullOrEmpty(_manualMaghrib) &&
        !string.IsNullOrEmpty(_manualIsha);

    private async Task SaveManualEntryAsync()
    {
        _manualSavedMessage = null;
        if (!_calendarDate.HasValue)                               return;
        if (!TimeOnly.TryParse(_manualFajr,    out var fajr))    return;
        if (!TimeOnly.TryParse(_manualDhuhr,   out var dhuhr))   return;
        if (!TimeOnly.TryParse(_manualAsr,     out var asr))     return;
        if (!TimeOnly.TryParse(_manualMaghrib, out var maghrib)) return;
        if (!TimeOnly.TryParse(_manualIsha,    out var isha))    return;

        var date = _calendarDate.Value;

        Prayer[] prayers =
        [
            new(PrayerName.Fajr,    fajr),
            new(PrayerName.Dhuhr,   dhuhr),
            new(PrayerName.Asr,     asr),
            new(PrayerName.Maghrib, maghrib),
            new(PrayerName.Isha,    isha),
        ];

        var specials = new List<SpecialTimeEntry>();
        if (TimeOnly.TryParse(_manualImsak,   out var imsak))   specials.Add(new(SpecialTime.Imsak,   imsak));
        if (TimeOnly.TryParse(_manualSunrise, out var sunrise))  specials.Add(new(SpecialTime.Sunrise, sunrise));

        await Schedule.UpsertDayAsync(new DailyEntry(date, prayers, specials));
        await RefreshScheduleStatusAsync();

        _manualSavedMessage = _isArabic
            ? $"تم حفظ يوم {date:yyyy-MM-dd}."
            : $"Saved {date:yyyy-MM-dd}.";
        _calendarDate = null;
        ClearManualTimeFields();
    }

    // ── Display helpers ───────────────────────────────────────────────────────

    private async Task ToggleFullscreen() =>
        await JS.InvokeVoidAsync("toggleFullscreen");

    private string GetPrayerLabel(PrayerName prayer) => _isArabic
        ? prayer switch
        {
            PrayerName.Fajr    => "الفجر",
            PrayerName.Dhuhr   => "الظهر",
            PrayerName.Asr     => "العصر",
            PrayerName.Maghrib => "المغرب",
            PrayerName.Isha    => "العشاء",
            _                  => prayer.ToString()
        }
        : prayer.ToString();

    private string GetDayName(DayOfWeek day) => _isArabic
        ? day switch
        {
            DayOfWeek.Monday    => "الاثنين",
            DayOfWeek.Tuesday   => "الثلاثاء",
            DayOfWeek.Wednesday => "الأربعاء",
            DayOfWeek.Thursday  => "الخميس",
            DayOfWeek.Friday    => "الجمعة",
            DayOfWeek.Saturday  => "السبت",
            DayOfWeek.Sunday    => "الأحد",
            _                   => day.ToString()
        }
        : day.ToString();
}

public sealed record ScreenInfo(
    int    Index,
    string Label,
    int    Width,
    int    Height,
    bool   IsPrimary,
    int    AvailLeft,
    int    AvailTop
);
