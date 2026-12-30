namespace CorePerfect.Auswertung;

public enum Zusammenfassung
{
    /// <summary>Zahl der Fakten, z. B. Anmeldungen.</summary>
    Anzahl,

    /// <summary>Zahl verschiedener Personen; wer in mehreren Gruppen ist, zählt in jeder, in der Summe einmal.</summary>
    Personen,

    Summe,

    Mittel,
}

/// <summary>Wonach sich eine Kennzahl aufteilen und filtern lässt. Merkmale, die eine Person benennen, gehören nicht in den Katalog.</summary>
/// <param name="Werte">In der Reihenfolge der Anzeige. Ohne Werte lässt sich danach aufteilen, aber nicht filtern.</param>
/// <param name="WerteVertraulich">Die Werte stammen aus der Einrichtung (z. B. Namen von Abteilungen) und stehen deshalb nicht im Katalog für eine KI.</param>
public sealed record Dimension(string Schluessel, string Name, IReadOnlyList<string>? Werte = null, bool WerteVertraulich = false);

/// <summary>Was gezählt oder gemessen wird. Woher die Zahlen kommen, weiß nur die Anwendung (<see cref="IAuswertungsquelle"/>).</summary>
/// <param name="Zweck">Wozu die Zahl gebraucht wird (Zweckbindung); steht neben der Auswahl.</param>
/// <param name="Personenbezug">Hinter den Fakten stehen Personen: Kleine Gruppen werden verdeckt. Dann muss jeder Fakt seine Person nennen.</param>
/// <param name="Besonders">Gesundheits- oder Förderdaten: höhere Mindestgruppe.</param>
/// <param name="Stichtag">Zählt den Stand am Ende des Zeitraums; Zeitdimensionen sind dann nicht möglich.</param>
/// <param name="EinzelnSichtbar">
/// Die fragende Person darf die einzelnen Datensätze ohnehin lesen. Kleine Gruppen bleiben verdeckt, weil Auswertungen weitergegeben werden; der
/// Vergleich mit früheren Abfragen entfällt, denn er schützt nur vor Fragenden, die Einzelne nicht sehen dürfen.
/// </param>
/// <param name="Nachkommastellen">Immer so viele, bei Geld 2; leer = höchstens zwei, soweit nötig.</param>
public sealed record Kennzahl(string Schluessel, string Name, string Einheit, string Zweck, Zusammenfassung Art, IReadOnlyList<string> Dimensionen,
    bool Personenbezug = true, bool Besonders = false, bool Stichtag = false, bool EinzelnSichtbar = false, int? Nachkommastellen = null);

/// <summary>Dimensionen, die sich aus dem Tag eines Fakts ergeben; jeder Katalog kennt sie.</summary>
public static class Zeitdimension
{
    public const string Jahr = "jahr";
    public const string Monat = "monat";
    public const string Wochentag = "wochentag";

    private static readonly string[] Tage = ["Montag", "Dienstag", "Mittwoch", "Donnerstag", "Freitag", "Samstag", "Sonntag"];

    public static IReadOnlyList<Dimension> Alle { get; } = [new(Jahr, "Jahr"), new(Monat, "Monat"), new(Wochentag, "Wochentag", Tage)];

    /// <summary>Hat eine Reihenfolge ohne Ende und taugt damit als Achse einer Linie.</summary>
    public static bool IstVerlauf(string dimension) => dimension is Jahr or Monat;

    public static bool Ist(string dimension) => dimension is Jahr or Monat or Wochentag;

    /// <summary>Sortierbarer Wert, z. B. „2026-03“.</summary>
    public static string Wert(string dimension, DateOnly tag) => dimension switch
    {
        Jahr => $"{tag.Year:0000}",
        Monat => $"{tag.Year:0000}-{tag.Month:00}",
        Wochentag => Tage[((int)tag.DayOfWeek + 6) % 7],
        _ => throw new ArgumentOutOfRangeException(nameof(dimension)),
    };

    /// <summary>Alle Jahre oder Monate des Zeitraums, auch die ohne Fakten.</summary>
    public static IReadOnlyList<string> Verlauf(string dimension, DateOnly von, DateOnly bis)
    {
        var werte = new List<string>();
        var schritt = dimension == Jahr ? 12 : 1;
        for (var t = new DateOnly(von.Year, dimension == Jahr ? 1 : von.Month, 1); t <= bis; t = t.AddMonths(schritt))
        {
            werte.Add(Wert(dimension, t));
        }

        return werte;
    }
}

/// <summary>
/// Kennzahlen und Dimensionen, aus denen sich eine Auswertung zusammensetzt. Die Anwendung baut ihn für die fragende Person:
/// Was sie nicht auswerten darf, steht nicht darin.
/// </summary>
public sealed class Auswertungskatalog
{
    public Auswertungskatalog(IReadOnlyList<Kennzahl> kennzahlen, IReadOnlyList<Dimension> dimensionen)
    {
        ArgumentNullException.ThrowIfNull(kennzahlen);
        ArgumentNullException.ThrowIfNull(dimensionen);
        Kennzahlen = kennzahlen;
        Dimensionen = [.. dimensionen, .. Zeitdimension.Alle];
        var namen = Dimensionen.Select(d => d.Schluessel).ToHashSet();
        if (namen.Count != Dimensionen.Count || kennzahlen.Select(k => k.Schluessel).Distinct().Count() != kennzahlen.Count)
        {
            throw new ArgumentException("Schlüssel im Katalog sind nicht eindeutig.");
        }

        foreach (var k in kennzahlen)
        {
            if (k.Dimensionen.FirstOrDefault(d => !namen.Contains(d)) is { } fremd)
            {
                throw new ArgumentException($"Kennzahl „{k.Schluessel}“ nennt die unbekannte Dimension „{fremd}“.");
            }

            if (k.Stichtag && k.Dimensionen.Any(Zeitdimension.Ist))
            {
                throw new ArgumentException($"Kennzahl „{k.Schluessel}“ gilt zum Stichtag und hat keine Zeitdimension.");
            }
        }
    }

    public IReadOnlyList<Kennzahl> Kennzahlen { get; }

    public IReadOnlyList<Dimension> Dimensionen { get; }

    public Kennzahl? Kennzahl(string schluessel) => Kennzahlen.FirstOrDefault(k => k.Schluessel == schluessel);

    public Dimension? Dimension(string schluessel) => Dimensionen.FirstOrDefault(d => d.Schluessel == schluessel);
}
