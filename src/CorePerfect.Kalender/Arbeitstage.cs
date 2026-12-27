namespace CorePerfect.Kalender;

/// <summary>
/// Fristen in Arbeitstagen: Montag bis Freitag ohne die landesweiten gesetzlichen Feiertage. Feiertage, die nur in einzelnen Gemeinden gelten, zählen als Arbeitstag.
/// Der Ausgangstag zählt nie mit. Ohne Bundesland entfallen nur die Wochenenden.
/// </summary>
public static class Arbeitstage
{
    public static bool Ist(DateOnly tag, Bundesland? land) =>
        tag.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && (land is not { } l || Feiertage.Am(tag, l) is not { Landesweit: true });

    /// <summary>Der <paramref name="anzahl"/>-te Arbeitstag nach dem Tag, bei negativer Zahl davor; bei 0 der Tag selbst.</summary>
    public static DateOnly Verschieben(DateOnly tag, int anzahl, Bundesland? land)
    {
        var schritt = Math.Sign(anzahl);
        for (var offen = Math.Abs(anzahl); offen > 0;)
        {
            tag = tag.AddDays(schritt);
            offen -= Ist(tag, land) ? 1 : 0;
        }

        return tag;
    }
}
