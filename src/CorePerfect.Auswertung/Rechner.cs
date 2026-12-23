namespace CorePerfect.Auswertung;

/// <summary>Ein gezählter Sachverhalt, wie ihn die Anwendung aus ihrer Datenbank liest.</summary>
/// <param name="Person">Unterscheidet Personen, um kleine Gruppen zu erkennen; verlässt den Rechner nie. Bei Kennzahlen ohne Personenbezug leer.</param>
/// <param name="Tag">Für Jahr, Monat und Wochentag.</param>
/// <param name="Merkmale">Je Dimension der Wert; Fehlendes zählt als „ohne Angabe“.</param>
public sealed record Fakt(string? Person, DateOnly? Tag, IReadOnlyDictionary<string, string> Merkmale, decimal Wert = 1);

/// <param name="Wert">Leer, wenn verdeckt.</param>
public sealed record Zelle(IReadOnlyList<string> Schluessel, decimal? Wert)
{
    public bool Verdeckt => Wert is null;
}

/// <param name="Gesamt">Leer, wenn verdeckt.</param>
public sealed record Auswertungsergebnis(IReadOnlyList<Dimension> Dimensionen, IReadOnlyList<Zelle> Zellen, decimal? Gesamt, int Mindestens)
{
    public int Verdeckte => Zellen.Count(z => z.Verdeckt);

    public bool GesamtVerdeckt => Gesamt is null;
}

/// <summary>
/// Gruppiert, rechnet und verdeckt. Ein Wert, hinter dem weniger Personen stehen als die Mindestgruppe, bekommt keine Zahl. Damit er sich nicht aus
/// Summen zurückrechnen lässt, werden weitere verdeckt, bis in jeder Teilsumme (auch in denen, die eine gröbere Auswertung zeigen würde)
/// mindestens zwei Werte fehlen und dahinter zusammen genug Personen stehen.
/// </summary>
public static class Auswertungsrechner
{
    public const string OhneAngabe = "ohne Angabe";

    public static Auswertungsergebnis Rechnen(IReadOnlyList<Fakt> fakten, Auswertungsbeschreibung b, Auswertungskatalog katalog, int mindestens)
    {
        ArgumentNullException.ThrowIfNull(b);
        ArgumentNullException.ThrowIfNull(katalog);
        var k = katalog.Kennzahl(b.Kennzahl) ?? throw new ArgumentException("Unbekannte Kennzahl.", nameof(b));
        var dimensionen = b.Dimensionen.Select(d => katalog.Dimension(d)!).ToList();
        var gezaehlt = Filtern(fakten, b);
        if (k.Personenbezug && gezaehlt.Any(f => f.Person is null))
        {
            throw new InvalidOperationException($"Kennzahl „{k.Schluessel}“: Ein Fakt nennt seine Person nicht, kleine Gruppen wären nicht erkennbar.");
        }

        var gruppen = gezaehlt.GroupBy(f => new Schluessel([.. b.Dimensionen.Select(d => Merkmal(f, d))]))
            .Select(g => new Gruppe(g.Key.Werte, Zusammenfassen(k, [.. g]), Personen(g)))
            .Order(Comparer<Gruppe>.Create((x, y) => Vergleichen(dimensionen, x.Schluessel, y.Schluessel))).ToList();
        var alle = Personen(gezaehlt);
        var gesamtSichtbar = !k.Personenbezug || alle.Count == 0 || alle.Count >= mindestens;
        if (k.Personenbezug)
        {
            Verdecken(gruppen, b.Dimensionen.Count, mindestens);
        }

        return new(dimensionen, [.. gruppen.Select(g => new Zelle(g.Schluessel, g.Verdeckt ? null : g.Wert))], gesamtSichtbar ? Zusammenfassen(k, gezaehlt) : null, mindestens);
    }

    /// <summary>Wer hinter einer Auswertung steht; für den Vergleich mit früheren Abfragen.</summary>
    public static IReadOnlySet<string> Grundgesamtheit(IReadOnlyList<Fakt> fakten, Auswertungsbeschreibung b) => Personen(Filtern(fakten, b));

    /// <summary>
    /// Unterscheiden sich zwei Abfragen nur um wenige Personen, verrät ihre Differenz etwas über diese. Verglichen wird, wenn die eine
    /// Grundgesamtheit in der anderen steckt.
    /// </summary>
    public static bool Differenzgefahr(IReadOnlySet<string> neu, IReadOnlySet<string> alt, int mindestens)
    {
        ArgumentNullException.ThrowIfNull(neu);
        ArgumentNullException.ThrowIfNull(alt);
        var (klein, gross) = neu.Count <= alt.Count ? (neu, alt) : (alt, neu);
        var differenz = gross.Count - klein.Count;
        return klein.Count > 0 && differenz > 0 && differenz < mindestens && klein.IsSubsetOf(gross);
    }

    private static List<Fakt> Filtern(IReadOnlyList<Fakt> fakten, Auswertungsbeschreibung b)
    {
        ArgumentNullException.ThrowIfNull(fakten);
        var filter = b.Filter.Select(f => (f.Key, Werte: f.Value.ToHashSet())).ToList();
        return [.. fakten.Where(f => filter.TrueForAll(x => x.Werte.Contains(Merkmal(f, x.Key))))];
    }

    private static string Merkmal(Fakt f, string dimension) =>
        Zeitdimension.Ist(dimension) ? f.Tag is { } t ? Zeitdimension.Wert(dimension, t) : OhneAngabe : f.Merkmale.GetValueOrDefault(dimension, OhneAngabe);

    private static HashSet<string> Personen(IEnumerable<Fakt> fakten) => [.. fakten.Select(f => f.Person).OfType<string>()];

    private static decimal Zusammenfassen(Kennzahl k, List<Fakt> fakten) => k.Art switch
    {
        Zusammenfassung.Personen => Personen(fakten).Count,
        Zusammenfassung.Summe => fakten.Sum(f => f.Wert),
        Zusammenfassung.Mittel => fakten.Count == 0 ? 0 : Math.Round(fakten.Average(f => f.Wert), 2),
        _ => fakten.Count,
    };

    private static void Verdecken(List<Gruppe> gruppen, int dimensionen, int mindestens)
    {
        foreach (var g in gruppen)
        {
            g.Verdeckt = g.Personen.Count < mindestens;
        }

        // Jede Teilmenge der Dimensionen ist eine Auswertung, deren Werte Summen dieser hier sind (leere Teilmenge: die Gesamtsumme)
        var teilsummen = Enumerable.Range(0, (1 << dimensionen) - 1).SelectMany(maske =>
            gruppen.GroupBy(g => new Schluessel([.. g.Schluessel.Where((_, i) => (maske & (1 << i)) != 0)])).Select(t => t.ToList())).ToList();
        for (var geaendert = true; geaendert;)
        {
            geaendert = false;
            foreach (var teil in teilsummen)
            {
                while (true)
                {
                    var verdeckt = teil.Where(g => g.Verdeckt).ToList();
                    var naechste = teil.Where(g => !g.Verdeckt).MinBy(g => g.Personen.Count);
                    if (verdeckt.Count == 0 || naechste is null || (verdeckt.Count > 1 && verdeckt.SelectMany(g => g.Personen).Distinct().Count() >= mindestens))
                    {
                        break;
                    }

                    naechste.Verdeckt = geaendert = true;
                }
            }
        }
    }

    private static int Vergleichen(List<Dimension> dimensionen, IReadOnlyList<string> x, IReadOnlyList<string> y)
    {
        for (var i = 0; i < dimensionen.Count; i++)
        {
            var v = Rang(dimensionen[i], x[i]).CompareTo(Rang(dimensionen[i], y[i]));
            v = v != 0 ? v : string.Compare(x[i], y[i], StringComparison.CurrentCulture);
            if (v != 0)
            {
                return v;
            }
        }

        return 0;
    }

    /// <summary>Bekannte Werte in der Reihenfolge des Katalogs, dann Unbekannte nach dem Alphabet, „ohne Angabe“ zuletzt.</summary>
    private static int Rang(Dimension d, string wert)
    {
        if (wert == OhneAngabe)
        {
            return int.MaxValue;
        }

        for (var i = 0; i < (d.Werte?.Count ?? 0); i++)
        {
            if (d.Werte![i] == wert)
            {
                return i;
            }
        }

        return int.MaxValue - 1;
    }

    private sealed class Gruppe(IReadOnlyList<string> schluessel, decimal wert, HashSet<string> personen)
    {
        public IReadOnlyList<string> Schluessel => schluessel;

        public decimal Wert => wert;

        public HashSet<string> Personen => personen;

        public bool Verdeckt { get; set; }
    }

    private sealed class Schluessel(string[] werte) : IEquatable<Schluessel>
    {
        public string[] Werte => werte;

        public bool Equals(Schluessel? other) => other is not null && werte.AsSpan().SequenceEqual(other.Werte);

        public override bool Equals(object? obj) => Equals(obj as Schluessel);

        public override int GetHashCode()
        {
            var h = default(HashCode);
            foreach (var w in werte)
            {
                h.Add(w);
            }

            return h.ToHashCode();
        }
    }
}
