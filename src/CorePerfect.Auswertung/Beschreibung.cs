namespace CorePerfect.Auswertung;

/// <summary>Namen stehen so in Datenbanken der Systeme und ändern sich nicht.</summary>
public enum Darstellung
{
    Tabelle,
    Balken,
    Linie,
}

/// <summary>Namen stehen so in Datenbanken der Systeme und ändern sich nicht.</summary>
public enum Zeitraumart
{
    /// <summary>Von und Bis sind angegeben.</summary>
    Fest,

    /// <summary>1. Januar bis heute.</summary>
    LaufendesJahr,

    Vorjahr,

    /// <summary>Ein Jahr bis heute.</summary>
    ZwoelfMonate,
}

/// <summary>Fest oder mitlaufend: Eine gespeicherte Auswertung „letzte 12 Monate“ stimmt auch nächstes Jahr noch.</summary>
public sealed record Zeitraum(Zeitraumart Art, DateOnly? Von = null, DateOnly? Bis = null)
{
    public static Zeitraum Fest(DateOnly von, DateOnly bis) => new(Zeitraumart.Fest, von, bis);

    /// <summary>Erster und letzter Tag, beide eingeschlossen.</summary>
    public (DateOnly Von, DateOnly Bis) Tage(DateOnly heute) => Art switch
    {
        Zeitraumart.LaufendesJahr => (new(heute.Year, 1, 1), heute),
        Zeitraumart.Vorjahr => (new(heute.Year - 1, 1, 1), new(heute.Year - 1, 12, 31)),
        Zeitraumart.ZwoelfMonate => (heute.AddYears(-1).AddDays(1), heute),
        _ => (Von ?? heute, Bis ?? heute),
    };
}

/// <summary>Eine Auswertung als Daten: nur Schlüssel und Werte aus dem Katalog, kein SQL, kein Ausdruck.</summary>
/// <param name="Filter">Je Dimension die Werte, die zählen sollen.</param>
public sealed record Auswertungsbeschreibung(string Kennzahl, IReadOnlyList<string> Dimensionen, IReadOnlyDictionary<string, IReadOnlyList<string>> Filter, Zeitraum Zeitraum,
    Darstellung Darstellung = Darstellung.Tabelle)
{
    public const int HoechstensDimensionen = 3;

    public const int HoechstensJahre = 20;

    /// <summary>Wer gezählt wird, ohne Aufteilung und Darstellung: Gleicher Schlüssel heißt gleiche Grundgesamtheit.</summary>
    public string Auswahl => string.Join('\u001e', new[] { Kennzahl, Zeitraum.Art.ToString() }
        .Concat(Zeitraum.Art == Zeitraumart.Fest ? [$"{Zeitraum.Von:yyyy-MM-dd}", $"{Zeitraum.Bis:yyyy-MM-dd}"] : [])
        .Concat(Filter.Where(f => f.Value.Count > 0).OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}={string.Join('\u001f', f.Value.Distinct().Order(StringComparer.Ordinal))}")));

    /// <summary>Was an der Beschreibung nicht geht, mit Erklärung; leer = gültig.</summary>
    public IReadOnlyList<string> Pruefen(Auswertungskatalog katalog, DateOnly heute)
    {
        ArgumentNullException.ThrowIfNull(katalog);
        if (katalog.Kennzahl(Kennzahl) is not { } k)
        {
            return [$"Die Kennzahl „{Kennzahl}“ gibt es nicht, oder Sie dürfen sie nicht auswerten."];
        }

        var fehler = new List<string>();
        if (Dimensionen.Count > HoechstensDimensionen)
        {
            fehler.Add($"Höchstens {HoechstensDimensionen} Aufteilungen auf einmal.");
        }

        if (Dimensionen.Distinct().Count() != Dimensionen.Count)
        {
            fehler.Add("Jede Aufteilung nur einmal.");
        }

        foreach (var d in Dimensionen.Concat(Filter.Keys).Distinct())
        {
            if (katalog.Dimension(d) is not { } dimension)
            {
                fehler.Add($"Die Aufteilung „{d}“ gibt es nicht. Nach einzelnen Personen lässt sich nicht auswerten.");
            }
            else if (!k.Dimensionen.Contains(d))
            {
                fehler.Add($"„{k.Name}“ lässt sich nicht nach „{dimension.Name}“ aufteilen oder filtern.");
            }
            else if (Filter.TryGetValue(d, out var werte))
            {
                if (dimension.Werte is not { } erlaubt)
                {
                    fehler.Add($"Nach „{dimension.Name}“ lässt sich nicht filtern.");
                }
                else if (werte.Count == 0)
                {
                    fehler.Add($"Der Filter „{dimension.Name}“ hat keinen Wert.");
                }
                else if (werte.FirstOrDefault(w => w != Auswertungsrechner.OhneAngabe && !erlaubt.Contains(w)) is { } falsch)
                {
                    fehler.Add($"„{falsch}“ ist kein Wert von „{dimension.Name}“.");
                }
            }
        }

        var (von, bis) = Zeitraum.Tage(heute);
        if (Zeitraum.Art == Zeitraumart.Fest && (Zeitraum.Bis is null || (Zeitraum.Von is null && !k.Stichtag)))
        {
            fehler.Add("Bitte Anfang und Ende des Zeitraums angeben.");
        }
        else if (!k.Stichtag && bis < von)
        {
            fehler.Add("Der Zeitraum endet vor seinem Beginn.");
        }
        else if (!k.Stichtag && bis >= von.AddYears(HoechstensJahre))
        {
            fehler.Add($"Der Zeitraum ist zu lang, höchstens {HoechstensJahre} Jahre.");
        }

        if (Darstellung == Darstellung.Linie && (Dimensionen.Count > 2 || Dimensionen.Count(Zeitdimension.IstVerlauf) != 1))
        {
            fehler.Add("Eine Linie braucht die Aufteilung nach Monat oder Jahr und höchstens eine weitere.");
        }
        else if (Darstellung == Darstellung.Balken && Dimensionen.Count is not (1 or 2))
        {
            fehler.Add("Balken brauchen eine oder zwei Aufteilungen.");
        }

        return fehler;
    }
}
