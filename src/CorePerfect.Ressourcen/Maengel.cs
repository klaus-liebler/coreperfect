namespace CorePerfect.Ressourcen;

/// <summary>Namen stehen so in Datenbanken der Systeme und ändern sich nicht.</summary>
public enum Dringlichkeit
{
    Normal,
    Hoch,

    /// <summary>Jemand könnte sich verletzen: Zuständige sofort benachrichtigen.</summary>
    Gefahr,
}

/// <summary>Stand eines gemeldeten Mangels. Namen stehen so in Datenbanken der Systeme und ändern sich nicht.</summary>
public enum Mangelstatus
{
    Gemeldet,
    InArbeit,

    /// <summary>An Träger, Firma oder Werkstatt gegeben; an wen, ist Pflicht.</summary>
    Weitergegeben,

    Behoben,

    /// <summary>Kein Mangel oder doppelt gemeldet; warum, ist Pflicht.</summary>
    Abgelehnt,
}

/// <summary>Ablauf einer Mangelmeldung. Behoben und abgelehnt sind Endstände; taucht der Mangel wieder auf, ist das eine neue Meldung.</summary>
public static class Mangelablauf
{
    public static bool Abgeschlossen(this Mangelstatus status) => status is Mangelstatus.Behoben or Mangelstatus.Abgelehnt;

    /// <summary>Mögliche nächste Stände. „Weitergegeben“ geht mehrfach, z. B. erst an den Träger, dann an eine Firma.</summary>
    public static IReadOnlyList<Mangelstatus> Weiter(this Mangelstatus status) => status switch
    {
        Mangelstatus.Gemeldet or Mangelstatus.Weitergegeben => [Mangelstatus.InArbeit, Mangelstatus.Weitergegeben, Mangelstatus.Behoben, Mangelstatus.Abgelehnt],
        Mangelstatus.InArbeit => [Mangelstatus.Weitergegeben, Mangelstatus.Behoben, Mangelstatus.Abgelehnt],
        _ => [],
    };

    public static bool BemerkungNoetig(this Mangelstatus status) => status is Mangelstatus.Weitergegeben or Mangelstatus.Abgelehnt;

    /// <summary>Warum der Wechsel nicht geht; <c>null</c> = er geht.</summary>
    public static string? Hindernis(Mangelstatus von, Mangelstatus nach, string? bemerkung) =>
        von.Abgeschlossen() ? "Dieser Mangel ist schon erledigt."
        : !von.Weiter().Contains(nach) ? "Dieser Schritt passt nicht zum jetzigen Stand."
        : !nach.BemerkungNoetig() || !string.IsNullOrWhiteSpace(bemerkung) ? null
        : nach == Mangelstatus.Weitergegeben ? "Bitte sagen, an wen der Mangel weitergegeben wurde." : "Bitte kurz sagen, warum der Mangel abgelehnt wird.";
}
