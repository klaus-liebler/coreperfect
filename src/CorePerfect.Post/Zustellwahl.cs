namespace CorePerfect.Post;

/// <summary>Wie eine Person Einladungen und Erinnerungen bekommen möchte (WK-1123).</summary>
public enum Zustellwahl
{
    Beides,

    /// <summary>Mitteilung der App; eine Mail nur als Ersatz.</summary>
    Mitteilung,

    Mail,
}

public static class Zustellwahlregel
{
    /// <summary>
    /// So lange bleibt eine Mitteilung ohne Antwort, bevor eine Mail folgt: Der Push-Dienst meldet nur die Annahme, nicht, ob jemand sie gesehen hat.
    /// </summary>
    public static readonly TimeSpan Wartezeit = TimeSpan.FromHours(24);

    /// <summary>Beginnt der Termin früher, bliebe für einen Ersatz keine Zeit; die Mail geht gleich mit.</summary>
    public static readonly TimeSpan Kurzfristig = TimeSpan.FromHours(48);

    /// <param name="wahl">Wunsch der Person.</param>
    /// <param name="hatGeraet">Mindestens ein Gerät ist eingeschaltet.</param>
    /// <param name="vorlauf">Zeit bis zum ersten Termin.</param>
    public static (bool Mitteilung, bool Mail) Wege(Zustellwahl wahl, bool hatGeraet, TimeSpan vorlauf) => wahl switch
    {
        Zustellwahl.Mail => (false, true),
        Zustellwahl.Mitteilung => (hatGeraet, !hatGeraet || vorlauf < Kurzfristig),
        _ => (hatGeraet, true),
    };

    /// <summary>Muss auf eine Mitteilung, zu der keine Mail ging, jetzt noch eine Mail folgen?</summary>
    /// <param name="staende">Stand der Mitteilung je Gerät.</param>
    /// <param name="seitVersand">Zeit seit der Mitteilung.</param>
    /// <param name="beantwortet">Alle Fragen darin sind beantwortet.</param>
    public static bool MailNachholen(IReadOnlyCollection<Zustellstand> staende, TimeSpan seitVersand, bool beantwortet)
    {
        ArgumentNullException.ThrowIfNull(staende);
        return !beantwortet && (seitVersand >= Wartezeit || staende.All(s => s is Zustellstand.Fehlgeschlagen or Zustellstand.Unterdrueckt));
    }
}
