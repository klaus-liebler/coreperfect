using System.Linq.Expressions;
using System.Text.RegularExpressions;

namespace CorePerfect.Post;

/// <summary>Zeile der Postausgangsübersicht. Die Anwendung füllt sie als Teil ihrer Datenbankabfrage, ohne den Text.</summary>
public sealed class Postzeile
{
    public Guid Id { get; init; }

    public DateTimeOffset Eingestellt { get; init; }

    /// <summary>Name, wie ihn die Anwendung heute kennt.</summary>
    public string? Empfaenger { get; init; }

    /// <summary>Mailadresse beim Einstellen oder Name des Geräts.</summary>
    public string? Adresse { get; init; }

    public string Betreff { get; init; } = "";

    public string Anlass { get; init; } = "";

    public Zustellweg Weg { get; init; }

    public Zustellstand Stand { get; init; }

    public int Versuche { get; init; }

    /// <summary>Ergebnis des letzten Versuchs oder warum nicht verschickt wurde.</summary>
    public string? Bemerkung { get; init; }
}

public enum Postspalte
{
    Eingestellt,
    Empfaenger,
    Adresse,
    Betreff,
    Anlass,
    Weg,
    Stand,
    Bemerkung,
}

/// <summary>Ausschnitt des Postausgangs; leere Angaben schränken nicht ein.</summary>
/// <param name="Suche">Jedes Wort muss in Empfänger, Adresse, Betreff, Anlass oder Bemerkung vorkommen.</param>
/// <param name="Sortierung">Wichtigste Spalte zuerst; ohne Angabe das Neueste.</param>
/// <param name="Nur">Nur diese Einträge.</param>
public sealed record Postabfrage(string? Suche = null, IReadOnlyCollection<Zustellstand>? Stand = null, IReadOnlyCollection<string>? Anlass = null, IReadOnlyCollection<Zustellweg>? Weg = null,
    IReadOnlyList<(Postspalte Spalte, bool Absteigend)>? Sortierung = null, int Ab = 0, int Anzahl = 200, IReadOnlyCollection<Guid>? Nur = null)
{
    /// <summary>Alle Treffer, zum Zählen; der Postausgang wächst ohne Grenze, deshalb filtert die Datenbank.</summary>
    public IQueryable<Postzeile> Treffer(IQueryable<Postzeile> zeilen)
    {
        ArgumentNullException.ThrowIfNull(zeilen);
        foreach (var wort in (Suche ?? "").ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
#pragma warning disable CA1304, CA1311, CA1862 // wird zu SQL
            zeilen = zeilen.Where(z => (z.Empfaenger + " " + z.Adresse + " " + z.Betreff + " " + z.Anlass + " " + z.Bemerkung).ToLower().Contains(wort));
#pragma warning restore CA1304, CA1311, CA1862
        }

        if (Stand is { Count: > 0 } stand)
        {
            zeilen = zeilen.Where(z => stand.Contains(z.Stand));
        }

        if (Anlass is { Count: > 0 } anlass)
        {
            zeilen = zeilen.Where(z => anlass.Contains(z.Anlass));
        }

        if (Weg is { Count: > 0 } weg)
        {
            zeilen = zeilen.Where(z => weg.Contains(z.Weg));
        }

        return Nur is { } nur ? zeilen.Where(z => nur.Contains(z.Id)) : zeilen;
    }

    /// <summary>Der sortierte Ausschnitt der <see cref="Treffer"/>.</summary>
    public IQueryable<Postzeile> Ausschnitt(IQueryable<Postzeile> treffer)
    {
        ArgumentNullException.ThrowIfNull(treffer);
        IOrderedQueryable<Postzeile>? geordnet = null;
        foreach (var (spalte, ab) in Sortierung ?? [])
        {
            geordnet = spalte switch
            {
                Postspalte.Eingestellt => Nach(z => z.Eingestellt),
                Postspalte.Empfaenger => Nach(z => z.Empfaenger),
                Postspalte.Adresse => Nach(z => z.Adresse),
                Postspalte.Betreff => Nach(z => z.Betreff),
                Postspalte.Anlass => Nach(z => z.Anlass),
                Postspalte.Weg => Nach(z => z.Weg),
                Postspalte.Stand => Nach(z => z.Stand),
                _ => Nach(z => z.Bemerkung),
            };

            IOrderedQueryable<Postzeile> Nach<T>(Expression<Func<Postzeile, T>> wert) =>
                geordnet is null ? ab ? treffer.OrderByDescending(wert) : treffer.OrderBy(wert) : ab ? geordnet.ThenByDescending(wert) : geordnet.ThenBy(wert);
        }

        return (geordnet is null ? treffer.OrderByDescending(z => z.Eingestellt) : geordnet.ThenByDescending(z => z.Eingestellt)).ThenBy(z => z.Id).Skip(Ab).Take(Anzahl);
    }
}

/// <summary>Vollständige Nachricht zum Nachlesen.</summary>
/// <param name="Html">Gestaltete Fassung, schon bereinigt; Bilder als Daten-Adressen.</param>
public sealed record Postinhalt(string Betreff, string Text, string? Html = null)
{
    /// <summary>
    /// Text für die Anzeige: Verweise mit Zugangscode sind gekürzt. Wer den Postausgang verwaltet, soll sehen, was jemand bekommen hat, sich aber nicht mit
    /// dessen Link anmelden, etwas bestätigen oder bestellen können.
    /// </summary>
    public string OhneZugangscodes() => Verweise.Kuerzen(Text);
}

/// <summary>Was die Übersicht von der Anwendung braucht; Rechte prüft sie dort.</summary>
public interface IPostausgangsquelle
{
    Task<(IReadOnlyList<Postzeile> Zeilen, int Gesamt)> SeiteAsync(Postabfrage frage, CancellationToken abbruch = default);

    /// <summary>Anlässe, die vorkommen, zum Filtern.</summary>
    Task<IReadOnlyList<string>> AnlaesseAsync(CancellationToken abbruch = default);

    Task<Postinhalt> InhaltAsync(Guid id, CancellationToken abbruch = default);
}

internal static partial class Verweise
{
    /// <summary>Ein Pfadteil oder Wert ab 10 Zeichen mit einer Ziffer oder gemischter Schreibweise gilt als Code: lieber einen harmlosen Verweis zu viel kürzen.</summary>
    public static string Kuerzen(string text) => Adresse().Replace(text, m =>
    {
        var ab = m.Value.IndexOf('/', m.Value.IndexOf("://", StringComparison.Ordinal) + 3);
        if (ab < 0)
        {
            return m.Value;
        }

        var teil = Trenner().Split(m.Value[ab..]);   // gerade Stellen Text, ungerade Trenner
        for (var i = 0; i < teil.Length; i += 2)
        {
            if (teil[i].Length >= 10 && (teil[i].Any(char.IsAsciiDigit) || (teil[i].Any(char.IsAsciiLetterUpper) && teil[i].Any(char.IsAsciiLetterLower))))
            {
                return $"{m.Value[..ab]}{string.Concat(teil[..i])}… [Zugangscode ausgeblendet]";
            }
        }

        return m.Value;
    });

    [GeneratedRegex(@"https?://[^\s<>""]+", RegexOptions.IgnoreCase)]
    private static partial Regex Adresse();

    [GeneratedRegex(@"([/?&=#])")]
    private static partial Regex Trenner();
}
