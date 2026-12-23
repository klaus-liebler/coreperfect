namespace CorePerfect.Ablauf;

public enum Verzugsstufe
{
    Keiner,

    /// <summary>Wer zuständig ist, wird erinnert.</summary>
    Erinnern,

    /// <summary>Die Leitung sieht die Aufgabe und kann sie neu vergeben.</summary>
    Weitergeben,
}

/// <summary>
/// Was bei überfälligen Aufgaben geschieht (WK-1106): erst die Zuständigen erinnern, dann die Leitung einschalten. Die Stufe wird aus der Frist
/// gerechnet und nie gespeichert; die Anwendung merkt sich nur, welche Mitteilung schon hinausging.
/// </summary>
/// <param name="ErinnernNach">Tage nach der Frist bis zur Erinnerung.</param>
/// <param name="WeitergebenNach">Tage nach der Frist bis zur Weitergabe.</param>
public sealed record Verzugsregel(int ErinnernNach = 1, int WeitergebenNach = 7)
{
    /// <param name="frist">Letzter Tag zum Erledigen; ohne Frist gibt es keinen Verzug.</param>
    /// <param name="heute">Stichtag.</param>
    /// <param name="ohneZustaendige">Niemand kann erinnert werden: Mit der Frist geht die Aufgabe gleich an die Leitung.</param>
    public Verzugsstufe Stufe(DateOnly? frist, DateOnly heute, bool ohneZustaendige = false)
    {
        if (frist is not { } f || f >= heute)
        {
            return Verzugsstufe.Keiner;
        }

        var tage = heute.DayNumber - f.DayNumber;
        return ohneZustaendige || tage >= WeitergebenNach ? Verzugsstufe.Weitergeben : tage >= ErinnernNach ? Verzugsstufe.Erinnern : Verzugsstufe.Keiner;
    }
}
