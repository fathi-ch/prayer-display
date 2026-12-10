namespace PrayerDisplay.Domain.Models;

public enum ReminderCategory
{
    BeforeAdhan  = 1, // shown during NextAdhan / AdhanRinging phases
    AdhanToIqama = 2, // shown during IqamaCountdown phase
    AfterPrayer  = 3, // shown on the black screen during PrayerInProgress phase
}
