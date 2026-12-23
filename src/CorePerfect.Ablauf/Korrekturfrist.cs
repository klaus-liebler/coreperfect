namespace CorePerfect.Ablauf;

/// <summary>
/// Eigene Einträge lassen sich kurze Zeit ohne Begründung berichtigen oder zurückziehen, danach und bei fremden Einträgen nur mit Begründung (WK-907).
/// Der ursprüngliche Eintrag bleibt erhalten. Gilt nicht für festgeschriebene Buchungen und nicht für bitemporale Stammdaten.
/// </summary>
public static class Korrekturfrist
{
    public const string KeinRecht = "KEIN_RECHT";

    public const string GrundFehlt = "GRUND_FEHLT";

    public static readonly TimeSpan Vorgabe = TimeSpan.FromMinutes(30);

    /// <summary>Darf die Person noch ohne Begründung berichtigen? Ohne bekannten Zeitpunkt nie.</summary>
    public static bool OhneGrund(bool eigener, DateTimeOffset? eingetragen, DateTimeOffset jetzt, TimeSpan? frist = null) =>
        eigener && eingetragen is { } am && jetzt <= am + (frist ?? Vorgabe);

    /// <summary>Bis wann eine Berichtigung ohne Begründung möglich ist.</summary>
    public static DateTimeOffset Ende(DateTimeOffset eingetragen, TimeSpan? frist = null) => eingetragen + (frist ?? Vorgabe);

    /// <param name="eigener">Die handelnde Person hat den Eintrag selbst gemacht.</param>
    /// <param name="zustaendig">Sie darf auch fremde Einträge berichtigen.</param>
    /// <param name="grund">Angegebene Begründung.</param>
    /// <param name="werDarf">Für die Meldung, z. B. „die eintragende Person und der Vorstand“.</param>
    public static Freigabe Pruefen(bool eigener, bool zustaendig, DateTimeOffset? eingetragen, DateTimeOffset jetzt, string? grund, string werDarf, TimeSpan? frist = null)
    {
        if (!eigener && !zustaendig)
        {
            return Freigabe.Nein(KeinRecht, $"Zurückziehen oder berichtigen dürfen {werDarf}.");
        }

        return OhneGrund(eigener, eingetragen, jetzt, frist) || !string.IsNullOrWhiteSpace(grund) ? Freigabe.Ja
            : Freigabe.Nein(GrundFehlt, eigener
                ? $"Nach {(frist ?? Vorgabe).TotalMinutes:0} Minuten bitte einen Grund angeben. Der ursprüngliche Eintrag bleibt erhalten."
                : "Für einen fremden Eintrag bitte einen Grund angeben. Der ursprüngliche Eintrag bleibt erhalten.");
    }

    /// <summary>Text für den Nachweis: die Begründung oder, innerhalb der Frist, ein fester Satz.</summary>
    public static string Grund(string? grund) => string.IsNullOrWhiteSpace(grund) ? "Fehleingabe, von der eintragenden Person zurückgezogen" : grund.Trim();
}
