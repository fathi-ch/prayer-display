using PrayerDisplay.Domain.Models;
using PrayerDisplay.Infrastructure.Data.Entities;

namespace PrayerDisplay.Infrastructure.Data;

// Default reminders. Fresh databases get All via HasData; databases created before
// Kind/Source/Days existed get AddedByUpgrade from DatabaseInitializer.
// Ids 1–9 are the original seed and must keep their ids.
public static class ReminderSeed
{
    // Original id-4 wording, replaced by the exact hadith text on upgrade if never edited.
    internal const string LegacyDuaTextAr = "الدعاء مستجاب بين الأذان والإقامة";

    public static readonly ReminderEntity[] All =
    [
        // ── Before adhan ─────────────────────────────────────────────────────
        Seed(1, ReminderCategory.BeforeAdhan, 1, ReminderKind.Notice,
            "أصمت هاتفك من فضلك",
            "Please silence your phone",
            icon: "volume-x"),
        Seed(2, ReminderCategory.BeforeAdhan, 2, ReminderKind.Notice,
            "انقطع عن الدنيا وأقبل على الله",
            "Disconnect from the world and turn to Allah",
            icon: "moon"),
        Seed(12, ReminderCategory.BeforeAdhan, 3, ReminderKind.Hadith,
            "إِذَا دَخَلَ أَحَدُكُمُ الْمَسْجِدَ فَلْيَرْكَعْ رَكْعَتَيْنِ قَبْلَ أَنْ يَجْلِسَ",
            "When one of you enters the mosque, let him pray two rak'ahs before sitting.",
            source: "متفق عليه"),
        Seed(13, ReminderCategory.BeforeAdhan, 4, ReminderKind.Ayah,
            "أَلَا بِذِكْرِ اللَّهِ تَطْمَئِنُّ الْقُلُوبُ",
            "Surely, in the remembrance of Allah do hearts find rest.",
            source: "الرعد: ٢٨"),
        Seed(14, ReminderCategory.BeforeAdhan, 5, ReminderKind.Hadith,
            "مَنْ قَرَأَ سُورَةَ الْكَهْفِ يَوْمَ الْجُمُعَةِ أَضَاءَ لَهُ مِنَ النُّورِ مَا بَيْنَ الْجُمُعَتَيْنِ",
            "Whoever reads Surat al-Kahf on Friday, light will shine for him between the two Fridays.",
            source: "رواه الحاكم والبيهقي", days: ReminderDays.Friday),
        Seed(15, ReminderCategory.BeforeAdhan, 6, ReminderKind.Hadith,
            "أَكْثِرُوا الصَّلَاةَ عَلَيَّ يَوْمَ الْجُمُعَةِ وَلَيْلَةَ الْجُمُعَةِ",
            "Send abundant blessings upon me on Friday and the night of Friday.",
            source: "رواه البيهقي", days: ReminderDays.Friday),
        Seed(16, ReminderCategory.BeforeAdhan, 7, ReminderKind.Hadith,
            "تُعْرَضُ الْأَعْمَالُ يَوْمَ الِاثْنَيْنِ وَالْخَمِيسِ، فَأُحِبُّ أَنْ يُعْرَضَ عَمَلِي وَأَنَا صَائِمٌ",
            "Deeds are presented on Monday and Thursday, and I love that my deeds are presented while I am fasting.",
            source: "رواه الترمذي", days: ReminderDays.EveOfMondayThursday),
        Seed(17, ReminderCategory.BeforeAdhan, 8, ReminderKind.Hadith,
            "صَوْمُ ثَلَاثَةِ أَيَّامٍ مِنْ كُلِّ شَهْرٍ صَوْمُ الدَّهْرِ كُلِّهِ",
            "Fasting three days of every month is like fasting the whole year.",
            source: "متفق عليه", days: ReminderDays.WhiteDays),
        Seed(18, ReminderCategory.BeforeAdhan, 9, ReminderKind.Ayah,
            "شَهْرُ رَمَضَانَ الَّذِي أُنزِلَ فِيهِ الْقُرْآنُ هُدًى لِّلنَّاسِ",
            "The month of Ramadan in which the Quran was revealed, a guidance for mankind.",
            source: "البقرة: ١٨٥", days: ReminderDays.Ramadan),

        // ── Between adhan and iqama ──────────────────────────────────────────
        Seed(3, ReminderCategory.AdhanToIqama, 1, ReminderKind.Notice,
            "صلِّ السنة القبلية إن أمكن",
            "Pray the before-prayer Sunnah if applicable",
            icon: "book-open"),
        Seed(4, ReminderCategory.AdhanToIqama, 2, ReminderKind.Hadith,
            "الدُّعَاءُ لَا يُرَدُّ بَيْنَ الْأَذَانِ وَالْإِقَامَةِ",
            "Supplication between the adhan and the iqama is not rejected.",
            source: "رواه أبو داود والترمذي"),
        Seed(19, ReminderCategory.AdhanToIqama, 3, ReminderKind.Ayah,
            "وَإِذَا سَأَلَكَ عِبَادِي عَنِّي فَإِنِّي قَرِيبٌ ۖ أُجِيبُ دَعْوَةَ الدَّاعِ إِذَا دَعَانِ",
            "When My servants ask you about Me, I am near. I answer the call of the caller when he calls upon Me.",
            source: "البقرة: ١٨٦"),
        Seed(20, ReminderCategory.AdhanToIqama, 4, ReminderKind.Hadith,
            "سَوُّوا صُفُوفَكُمْ، فَإِنَّ تَسْوِيَةَ الصُّفُوفِ مِنْ تَمَامِ الصَّلَاةِ",
            "Straighten your rows, for straightening the rows is part of completing the prayer.",
            source: "رواه مسلم"),

        // ── After prayer, in the order they are said ─────────────────────────
        Seed(10, ReminderCategory.AfterPrayer, 1, ReminderKind.Dhikr,
            "أَسْتَغْفِرُ اللَّهَ (٣ مرات)",
            "Astaghfirullah — I seek Allah's forgiveness (3×)",
            source: "رواه مسلم"),
        Seed(9, ReminderCategory.AfterPrayer, 2, ReminderKind.Dhikr,
            "اللَّهُمَّ أَنْتَ السَّلَامُ وَمِنْكَ السَّلَامُ تَبَارَكْتَ يَا ذَا الْجَلَالِ وَالْإِكْرَامِ",
            "Allahumma anta as-salam wa minka as-salam, tabarakta ya dhal-jalali wal-ikram",
            source: "رواه مسلم"),
        Seed(5, ReminderCategory.AfterPrayer, 3, ReminderKind.Dhikr,
            "سُبْحَانَ اللَّهِ (٣٣ مرة)",
            "SubhanAllah (33×)"),
        Seed(6, ReminderCategory.AfterPrayer, 4, ReminderKind.Dhikr,
            "الْحَمْدُ لِلَّهِ (٣٣ مرة)",
            "Alhamdulillah (33×)"),
        Seed(7, ReminderCategory.AfterPrayer, 5, ReminderKind.Dhikr,
            "اللَّهُ أَكْبَرُ (٣٤ مرة)",
            "Allahu Akbar (34×)"),
        Seed(8, ReminderCategory.AfterPrayer, 6, ReminderKind.Dhikr,
            "لَا إِلَهَ إِلَّا اللَّهُ وَحْدَهُ لَا شَرِيكَ لَهُ، لَهُ الْمُلْكُ وَلَهُ الْحَمْدُ وَهُوَ عَلَى كُلِّ شَيْءٍ قَدِيرٌ",
            "La ilaha illallah wahdahu la sharika lah, lahul-mulk wa lahul-hamd, wa huwa ʿala kulli shayʾin qadir"),
        Seed(11, ReminderCategory.AfterPrayer, 7, ReminderKind.Ayah,
            "اللَّهُ لَا إِلَٰهَ إِلَّا هُوَ الْحَيُّ الْقَيُّومُ ۚ لَا تَأْخُذُهُ سِنَةٌ وَلَا نَوْمٌ ۚ لَّهُ مَا فِي السَّمَاوَاتِ وَمَا فِي الْأَرْضِ ۗ مَن ذَا الَّذِي يَشْفَعُ عِندَهُ إِلَّا بِإِذْنِهِ ۚ يَعْلَمُ مَا بَيْنَ أَيْدِيهِمْ وَمَا خَلْفَهُمْ ۖ وَلَا يُحِيطُونَ بِشَيْءٍ مِّنْ عِلْمِهِ إِلَّا بِمَا شَاءَ ۚ وَسِعَ كُرْسِيُّهُ السَّمَاوَاتِ وَالْأَرْضَ ۖ وَلَا يَئُودُهُ حِفْظُهُمَا ۚ وَهُوَ الْعَلِيُّ الْعَظِيمُ",
            "Allah — there is no god except Him, the Ever-Living, the Sustainer of all existence. His Throne extends over the heavens and the earth, and He is the Most High, the Most Great.",
            source: "آية الكرسي — البقرة: ٢٥٥"),
    ];

    public static IEnumerable<ReminderEntity> AddedByUpgrade => All.Where(r => r.Id > 9);

    private static ReminderEntity Seed(
        int id, ReminderCategory category, int sort, ReminderKind kind, string ar, string en,
        string? icon = null, string? source = null, ReminderDays days = ReminderDays.Every) =>
        new()
        {
            Id        = id,
            Category  = (int)category,
            SortOrder = sort,
            Kind      = (int)kind,
            TextAr    = ar,
            TextEn    = en,
            Icon      = icon,
            Source    = source,
            Days      = (int)days,
            IsEnabled = true,
        };
}
