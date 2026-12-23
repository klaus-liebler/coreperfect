using System.Text.RegularExpressions;

namespace CorePerfect.Oberflaeche.Anforderungen;

/// <summary>
/// Für einen Test je Anwendung: Zu jeder Anforderung <c>WK-…</c> aus coreperfect steht genau einmal ein Stand in den Dateien der Anwendung.
/// Ergänzt coreperfect eine Anforderung, schlägt der Test fehl, bis die Anwendung sich dazu äußert.
/// </summary>
public static partial class Anforderungsabdeckung
{
    private static readonly string[] Kataloge =
    [
        "docs/sicherheit-und-betrieb/anforderungen.md",
        "docs/mehrsprachigkeit/konzept.md",
        "docs/anforderungen/anwendungen.md",
    ];

    /// <summary>Alle gültigen Nummern aus den Katalogen von coreperfect; „entfallen“ zählt nicht mehr.</summary>
    /// <param name="coreperfectOrdner">Wurzel von coreperfect, in den Anwendungen <c>extern/coreperfect</c>.</param>
    public static IReadOnlyList<string> Nummern(string coreperfectOrdner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(coreperfectOrdner);
        return Kataloge.SelectMany(k => Zeilen(Path.Combine(coreperfectOrdner, k)))
            .Where(z => !z.Zellen.Any(s => s.StartsWith("entfallen", StringComparison.OrdinalIgnoreCase)))
            .Select(z => z.Nummer)
            .ToList();
    }

    /// <summary>Was an den Ständen der Anwendung nicht stimmt; leer, wenn alles abgedeckt ist.</summary>
    /// <param name="coreperfectOrdner">Wurzel von coreperfect.</param>
    /// <param name="standdateien">Markdown-Dateien mit Tabellenzeilen <c>| WK-nnn | Stand | Umsetzung |</c>.</param>
    public static IReadOnlyList<string> Befunde(string coreperfectOrdner, params string[] standdateien)
    {
        ArgumentNullException.ThrowIfNull(standdateien);
        var gefordert = Nummern(coreperfectOrdner).ToHashSet(StringComparer.Ordinal);
        var staende = standdateien.SelectMany(Zeilen).ToList();
        var genannt = staende.Select(z => z.Nummer).ToHashSet(StringComparer.Ordinal);

        var befunde = gefordert.Where(n => !genannt.Contains(n)).Select(n => $"{n}: kein Stand").ToList();
        befunde.AddRange(genannt.Where(n => !gefordert.Contains(n)).Select(n => $"{n}: in coreperfect unbekannt oder entfallen"));
        befunde.AddRange(staende.GroupBy(z => z.Nummer, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => $"{g.Key}: mehrfach genannt"));
        foreach (var (nummer, zellen) in staende)
        {
            var stand = zellen.Length > 0 ? zellen[0] : "";
            var umgesetzt = stand.StartsWith('✅');
            if (!umgesetzt && !stand.StartsWith('⚠') && !stand.StartsWith('❌') && !stand.StartsWith("entfällt", StringComparison.OrdinalIgnoreCase))
            {
                befunde.Add($"{nummer}: Stand „{stand}“ ist weder ✅, ⚠️, ❌ noch „entfällt“");
            }
            else if (!umgesetzt && (zellen.Length < 2 || zellen[1].Length == 0))
            {
                befunde.Add($"{nummer}: Begründung fehlt");
            }
        }

        return befunde;
    }

    private static IEnumerable<(string Nummer, string[] Zellen)> Zeilen(string datei) =>
        File.ReadLines(datei)
            .Select(z => Zeile().Match(z))
            .Where(m => m.Success)
            .Select(m => (m.Groups["nummer"].Value, m.Groups["rest"].Value.Split('|', StringSplitOptions.TrimEntries)));

    [GeneratedRegex(@"^\|\s*(?<nummer>WK-\d{3,4})\s*\|(?<rest>.*)\|\s*$", RegexOptions.CultureInvariant)]
    private static partial Regex Zeile();
}
