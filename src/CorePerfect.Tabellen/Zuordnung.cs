using System.Globalization;
using System.Text;

namespace CorePerfect.Tabellen;

/// <summary>Schlägt vor, welche Spalte welches Feld ist, und deutet einzelne Zellen.</summary>
public static class Zuordnung
{
    /// <summary>
    /// Je Spalte das Feld, dessen Bezeichnungen zur Überschrift passen („E-Mail-Adresse“ = „emailadresse“), sonst <c>default</c>. Ein Feld wird nur einmal
    /// vergeben, außer es steht in <paramref name="mehrfach"/>. Die erste Bezeichnung eines Feldes gewinnt vor den weiteren.
    /// </summary>
    public static IReadOnlyList<T> Vorschlagen<T>(IReadOnlyList<string> spalten, IReadOnlyDictionary<T, string[]> bezeichnungen, params T[] mehrfach) where T : struct
    {
        ArgumentNullException.ThrowIfNull(spalten);
        ArgumentNullException.ThrowIfNull(bezeichnungen);
        var namen = spalten.Select(Schluessel).ToList();
        var ergebnis = new T[spalten.Count];
        var vergeben = new bool[spalten.Count];
        foreach (var (feld, woerter) in bezeichnungen)
        {
            var treffer = woerter.Select(Schluessel).SelectMany(w => Enumerable.Range(0, namen.Count).Where(i => !vergeben[i] && namen[i] == w)).Distinct().ToList();
            foreach (var i in mehrfach.Contains(feld) ? treffer : treffer.Take(1))
            {
                (ergebnis[i], vergeben[i]) = (feld, true);
            }
        }

        return ergebnis;
    }

    /// <summary>Überschrift zum Vergleichen: klein, Umlaute aufgelöst, nur Buchstaben und Ziffern.</summary>
    public static string Schluessel(string? text)
    {
        var s = new StringBuilder();
        foreach (var c in (text ?? string.Empty).ToLowerInvariant())
        {
            _ = c switch
            {
                'ä' => s.Append("ae"),
                'ö' => s.Append("oe"),
                'ü' => s.Append("ue"),
                'ß' => s.Append("ss"),
                _ when char.IsLetterOrDigit(c) => s.Append(c),
                _ => s,
            };
        }

        return s.ToString();
    }

    private static readonly string[] Datumsformate = ["d.M.yyyy", "yyyy-M-d", "d/M/yyyy", "d-M-yyyy", "yyyyMMdd"];

    /// <summary>Datum in deutscher oder ISO-Schreibweise, eine Uhrzeit dahinter zählt nicht. Zweistellige Jahre liegen nie in der Zukunft.</summary>
    public static DateOnly? Datum(string? text, DateOnly heute)
    {
        var s = (text ?? string.Empty).Trim().Split(' ', 'T')[0];
        if (DateOnly.TryParseExact(s, Datumsformate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            return d;
        }

        var teile = s.Split('.');
        if (teile is not [_, _, { Length: 2 } kurz] || !int.TryParse(kurz, NumberStyles.None, CultureInfo.InvariantCulture, out var jj))
        {
            return null;
        }

        var jahr = (heute.Year / 100 * 100) + jj;
        return DateOnly.TryParseExact($"{teile[0]}.{teile[1]}.{(jahr > heute.Year ? jahr - 100 : jahr)}", "d.M.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
            ? d > heute ? d.AddYears(-100) : d
            : null;
    }

    /// <summary>Angekreuzt: x, ja, j, wahr, true, 1.</summary>
    public static bool Ja(string? text) => Schluessel(text) is "x" or "ja" or "j" or "wahr" or "true" or "yes" or "1";
}
