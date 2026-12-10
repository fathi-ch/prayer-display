namespace PrayerDisplay.Domain.Models;

// Drives how a reminder is typeset on the display.
public enum ReminderKind
{
    Notice = 1, // practical note (phone, rows…) — plain UI font, may have an icon
    Ayah   = 2, // Quran verse — Amiri inside ﴿ ﴾ with surah reference
    Hadith = 3, // Amiri with narrator/collection as source
    Dhikr  = 4, // remembrance — Amiri, Arabic always primary
}
