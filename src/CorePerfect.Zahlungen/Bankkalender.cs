using CorePerfect.Kalender;

namespace CorePerfect.Zahlungen;

/// <summary>
/// Tage, an denen Banken im Euroraum Zahlungen ausführen (T2-Kalender): Montag bis Freitag außer Neujahr, Karfreitag, Ostermontag, 1. Mai und den beiden
/// Weihnachtstagen. Andere Feiertage, auch der 3. Oktober, sind Bankarbeitstage.
/// </summary>
public static class Bankkalender
{
    public static bool Geschaeftstag(DateOnly tag)
    {
        if (tag.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || (tag.Month, tag.Day) is (1, 1) or (5, 1) or (12, 25) or (12, 26))
        {
            return false;
        }

        var ostern = Feiertage.Ostersonntag(tag.Year);
        return tag != ostern.AddDays(-2) && tag != ostern.AddDays(1);
    }

    /// <summary>Der Tag selbst oder der nächste Geschäftstag danach.</summary>
    public static DateOnly Ab(DateOnly tag)
    {
        while (!Geschaeftstag(tag))
        {
            tag = tag.AddDays(1);
        }

        return tag;
    }
}
