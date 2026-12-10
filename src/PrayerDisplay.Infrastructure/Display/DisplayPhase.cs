namespace PrayerDisplay.Infrastructure.Display;

public enum DisplayPhase
{
    NextAdhan,        // Waiting for the next prayer's adhan — default state
    AdhanRinging,     // Adhan is being called (up to AdhanDurationMinutes after adhan time)
    IqamaCountdown,   // Adhan has finished; countdown to iqama is running
    IqamaAlignment,   // Iqama time reached — "Straighten the rows" fullscreen (IqamaAlignmentSeconds)
    PrayerInProgress, // Prayer underway — black screen (PrayerDurationMinutes)
    AfterPrayerAdhkar,// Prayer finished — full-screen after-prayer adhkar (AdhkarDurationMinutes)
    Sleeping,         // Night window (after Isha → before Fajr) — black screen to save energy
}
