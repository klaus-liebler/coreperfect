namespace CorePerfect.Ablauf;

/// <summary>Ein Lauf einer Automatik, wie ihn das Protokoll der Anwendung kennt. Keine Namen von Personen.</summary>
/// <param name="Was">Was erledigt wurde, in der Vergangenheit, z. B. „An Termin erinnert“.</param>
/// <param name="Zeitpunkt">Wann, in der Ortszeit der Anwendung.</param>
/// <param name="Regel">Nach welcher Regel.</param>
/// <param name="Umfang">Wie viel betroffen war, z. B. „12 Dateien“.</param>
public sealed record Automatiklauf(string Was, DateTime Zeitpunkt, string? Regel = null, string? Umfang = null);

/// <summary>Alle Läufe derselben Art eines Tages.</summary>
public sealed record Automatikgruppe(string Was, int Laeufe, DateTime Zuletzt, IReadOnlyList<string> Regeln, IReadOnlyList<string> Umfaenge);

/// <summary>„Heute automatisch erledigt“ (WK-911, WK-1101): Was die Automatik getan hat, sieht die Verwaltung, ohne das Protokoll zu öffnen.</summary>
public static class Automatikuebersicht
{
    /// <summary>Fasst gleiche Läufe zusammen, das Neueste zuerst.</summary>
    public static IReadOnlyList<Automatikgruppe> Zusammenfassen(IEnumerable<Automatiklauf> laeufe)
    {
        ArgumentNullException.ThrowIfNull(laeufe);
        return laeufe.GroupBy(l => l.Was, StringComparer.Ordinal)
            .Select(g => new Automatikgruppe(g.Key, g.Count(), g.Max(l => l.Zeitpunkt), Verschiedene(g.Select(l => l.Regel)), Verschiedene(g.OrderByDescending(l => l.Zeitpunkt).Select(l => l.Umfang))))
            .OrderByDescending(g => g.Zuletzt).ThenBy(g => g.Was, StringComparer.Ordinal).ToList();
    }

    private static List<string> Verschiedene(IEnumerable<string?> werte) => werte.OfType<string>().Where(w => w.Length > 0).Distinct(StringComparer.Ordinal).ToList();
}
