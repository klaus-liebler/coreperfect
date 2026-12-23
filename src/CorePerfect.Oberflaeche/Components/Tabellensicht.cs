using System.Collections;
using System.Globalization;
using CorePerfect.Suche;

namespace CorePerfect.Oberflaeche.Components;

/// <summary>Was Filter, Sortierung, Suche und Ausgabe von einer Spalte wissen müssen; auf der Seite steht dafür <see cref="Spalte{TZeile}"/>.</summary>
public interface ITabellenspalte<in TZeile>
{
    /// <summary>Kurzer Name für Adresse und Abfrage, z. B. „alter“.</summary>
    string Kennung { get; }

    string Titel { get; }

    /// <summary>Nennt die Zeile: Bei der Suche zählt sie mehr als die übrigen Spalten.</summary>
    bool Haupt { get; }

    /// <summary>Wert zum Sortieren und für Excel: Zahl, Datum, Text, Ja/Nein oder mehrere Texte.</summary>
    object? Wert(TZeile zeile);

    string Text(TZeile zeile);

    /// <summary>Wonach sich filtern lässt; mehrere, wenn eine Zeile mehreres zugleich ist. Leer = „ohne Angabe“.</summary>
    IReadOnlyList<string> Filterwerte(TZeile zeile);
}

public sealed record Sortierung(string Spalte, bool Absteigend = false);

/// <summary>Suche, Filter und Sortierung einer Tabelle, wie sie gerade eingestellt sind.</summary>
public sealed class Tabellenstand
{
    /// <summary>Steht in der Adresse für den Filterwert „ohne Angabe“.</summary>
    private const string Ohne = "-";

    /// <summary>Name in der Adresse für die gewählte Ansicht, Tabelle oder Kalender.</summary>
    internal const string Ansicht = "ansicht";

    private readonly SortedDictionary<string, SortedSet<string>> filter = new(StringComparer.Ordinal);
    private readonly List<Sortierung> sortierung = [];

    public string? Suche { get; set; }

    /// <summary>Gewählte Werte je Spalte: innerhalb einer Spalte gilt „oder“, zwischen Spalten „und“.</summary>
    public IReadOnlyDictionary<string, SortedSet<string>> Filter => filter;

    /// <summary>Wichtigste Spalte zuerst.</summary>
    public IReadOnlyList<Sortierung> Sortierung => sortierung;

    public bool Eingeschraenkt => filter.Count > 0 || !string.IsNullOrWhiteSpace(Suche);

    public bool Gewaehlt(string spalte, string wert) => filter.TryGetValue(spalte, out var w) && w.Contains(wert);

    public void Umschalten(string spalte, string wert)
    {
        if (!filter.TryGetValue(spalte, out var werte))
        {
            filter[spalte] = werte = new(StringComparer.Ordinal);
        }

        if (!werte.Remove(wert))
        {
            werte.Add(wert);
        }

        if (werte.Count == 0)
        {
            filter.Remove(spalte);
        }
    }

    public void Zuruecksetzen()
    {
        filter.Clear();
        Suche = null;
    }

    /// <summary>Reihum aufsteigend, absteigend, unsortiert. Mit <paramref name="dazu"/> bleiben die anderen Spalten als weitere Stufen stehen; <paramref name="absteigend"/> legt die Richtung fest.</summary>
    public void SortierenNach(string spalte, bool dazu, bool? absteigend = null)
    {
        var stelle = sortierung.FindIndex(s => s.Spalte == spalte);
        Sortierung? neu = absteigend is { } fest ? new(spalte, fest) : stelle < 0 ? new(spalte) : sortierung[stelle].Absteigend ? null : new(spalte, true);
        if (!dazu)
        {
            sortierung.Clear();
            stelle = -1;
        }

        if (stelle >= 0)
        {
            sortierung.RemoveAt(stelle);
        }

        if (neu is not null)
        {
            sortierung.Insert(stelle >= 0 ? stelle : sortierung.Count, neu);
        }
    }

    /// <summary>Teile der Adresse, ohne Suchtext: Er nennt meist Personen. Ebenso fehlen die Filter der <paramref name="vertraulich"/>en Spalten.</summary>
    public IEnumerable<(string Name, string? Wert)> Adressteile(string kennung, IReadOnlySet<string> vertraulich)
    {
        ArgumentNullException.ThrowIfNull(vertraulich);
        foreach (var (spalte, werte) in filter.Where(f => !vertraulich.Contains(f.Key)))
        {
            foreach (var w in werte)
            {
                yield return ($"{kennung}.{spalte}", w.Length == 0 ? Ohne : w);
            }
        }

        if (sortierung.Count > 0)
        {
            yield return ($"{kennung}.sortierung", string.Join(',', sortierung.Select(s => (s.Absteigend ? "-" : "") + s.Spalte)));
        }
    }

    public static Tabellenstand Lesen(string kennung, IEnumerable<(string Name, string Wert)> adresse)
    {
        ArgumentNullException.ThrowIfNull(adresse);
        var stand = new Tabellenstand();
        foreach (var (name, wert) in adresse.Where(a => a.Name.StartsWith(kennung + ".", StringComparison.Ordinal)))
        {
            var spalte = name[(kennung.Length + 1)..];
            if (spalte == "sortierung")
            {
                stand.sortierung.AddRange(wert.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => new Sortierung(s.TrimStart('-'), s[0] == '-')).DistinctBy(s => s.Spalte));
            }
            else if (spalte != Ansicht && !stand.Gewaehlt(spalte, wert == Ohne ? "" : wert))
            {
                stand.Umschalten(spalte, wert == Ohne ? "" : wert);
            }
        }

        return stand;
    }
}

/// <summary>Zeile, wie die Tabelle sie zeigt. Kein Treffer heißt: Sie steht nur da, weil darunter einer ist.</summary>
public sealed record Sichtzeile<TZeile>(TZeile Zeile, int Tiefe, bool Treffer, bool HatUnterebenen, bool Offen)
{
    /// <summary>Baumlinien, eine Angabe je Stufe über der Zeile: Folgt weiter unten noch eine Zeile an derselben Linie?</summary>
    public IReadOnlyList<bool> Linien { get; init; } = [];
}

/// <summary>Filterwert mit der Zahl der Zeilen, die er unter den übrigen Filtern brächte; leer, wenn die Datenbank filtert.</summary>
public sealed record Filterangebot(string Wert, int? Anzahl);

/// <summary>Ausschnitt einer langen Tabelle, den der Dienst in der Datenbank sucht, filtert und sortiert.</summary>
/// <param name="Nur">Nur diese Zeilen, für die Ausgabe der angehakten; Suche und Filter sind dann leer.</param>
public sealed record Tabellenabfrage(string? Suche, IReadOnlyDictionary<string, SortedSet<string>> Filter, IReadOnlyList<Sortierung> Sortierung, int Ab, int Anzahl,
    IReadOnlyCollection<Guid>? Nur = null);

public sealed record Tabellenseite<TZeile>(IReadOnlyList<TZeile> Zeilen, int Gesamt);

/// <summary>Sucht, filtert und sortiert die Zeilen einer Tabelle oder Baumtabelle.</summary>
public static class Tabellensicht
{
    private static readonly CompareInfo Vergleich = CultureInfo.GetCultureInfo("de-DE").CompareInfo;

    /// <summary>Zeilen, auf die Suche und Filter passen, in der Reihenfolge der Eingabe.</summary>
    public static List<TZeile> Treffer<TZeile>(IEnumerable<TZeile> zeilen, IReadOnlyList<ITabellenspalte<TZeile>> spalten, Tabellenstand stand, string? ohneFilter = null)
    {
        ArgumentNullException.ThrowIfNull(zeilen);
        ArgumentNullException.ThrowIfNull(spalten);
        ArgumentNullException.ThrowIfNull(stand);
        var filter = spalten.Where(s => s.Kennung != ohneFilter && stand.Filter.ContainsKey(s.Kennung)).Select(s => (Spalte: s, Werte: stand.Filter[s.Kennung])).ToList();
        var (suche, genau) = (new Suchanfrage(stand.Suche), stand.Suche?.Trim());
        return zeilen.Where(z => filter.All(f => Werte(f.Spalte, z).Any(f.Werte.Contains)) && (suche.Leer || Passt(z))).ToList();

        // Nummern müssen genau stimmen, Namen dürfen Tippfehler haben
        bool Passt(TZeile z) =>
            suche.Passt(string.Join(' ', spalten.Where(s => s.Haupt).Select(s => s.Text(z))), string.Join(' ', spalten.Where(s => !s.Haupt).Select(s => s.Text(z))))
            || spalten.Any(s => string.Equals(s.Text(z), genau, StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>Alle Werte einer Spalte mit der Zahl der Zeilen unter den übrigen Filtern.</summary>
    public static IReadOnlyList<Filterangebot> Angebote<TZeile>(IReadOnlyList<TZeile> zeilen, IReadOnlyList<ITabellenspalte<TZeile>> spalten, Tabellenstand stand, ITabellenspalte<TZeile> spalte)
    {
        var anzahl = Treffer(zeilen, spalten, stand, spalte.Kennung).SelectMany(z => Werte(spalte, z)).CountBy(w => w).ToDictionary();
        return zeilen.SelectMany(z => Werte(spalte, z)).Concat(stand.Filter.GetValueOrDefault(spalte.Kennung) ?? []).Distinct()
            .OrderBy(w => w.Length == 0).ThenBy(w => w, Comparer<string>.Create(Texte)).Select(w => new Filterangebot(w, anzahl.GetValueOrDefault(w))).ToList();
    }

    public static IReadOnlyList<TZeile> Sortieren<TZeile>(IEnumerable<TZeile> zeilen, IReadOnlyList<ITabellenspalte<TZeile>> spalten, IReadOnlyList<Sortierung> sortierung)
    {
        ArgumentNullException.ThrowIfNull(zeilen);
        ArgumentNullException.ThrowIfNull(sortierung);
        IOrderedEnumerable<TZeile>? geordnet = null;
        foreach (var s in sortierung)
        {
            if (spalten.FirstOrDefault(x => x.Kennung == s.Spalte) is not { } spalte)
            {
                continue;   // alte oder fremde Adresse
            }

            // Leeres steht in beiden Richtungen unten
            var ordnung = Comparer<object?>.Create((a, b) => a is null || b is null ? (a is null).CompareTo(b is null) : s.Absteigend ? Vergleichen(b, a) : Vergleichen(a, b));
            geordnet = geordnet is null ? zeilen.OrderBy(z => Sortierwert(spalte.Wert(z)), ordnung) : geordnet.ThenBy(z => Sortierwert(spalte.Wert(z)), ordnung);
        }

        return (geordnet ?? zeilen).ToList();
    }

    /// <summary>
    /// Hierarchie in Lesereihenfolge: sortiert wird innerhalb jeder Ebene, über Treffern bleiben die Vorfahren stehen. Solange gesucht oder gefiltert wird,
    /// stehen die Vorfahren von Treffern offen, auch wenn sie zugeklappt waren.
    /// </summary>
    public static IReadOnlyList<Sichtzeile<TZeile>> Baum<TZeile>(IReadOnlyList<TZeile> zeilen, IReadOnlyList<ITabellenspalte<TZeile>> spalten, Tabellenstand stand,
        Func<TZeile, Guid> schluessel, Func<TZeile, Guid?> ueber, IReadOnlySet<Guid> zugeklappt, Func<TZeile, bool>? hatUnterebenen = null)
    {
        ArgumentNullException.ThrowIfNull(stand);
        ArgumentNullException.ThrowIfNull(zugeklappt);
        var kinder = Unterebenen(zeilen, schluessel, ueber);
        var treffer = Treffer(zeilen, spalten, stand).Select(schluessel).ToHashSet();
        var sichtbar = new List<Sichtzeile<TZeile>>();
        Ebene(Guid.Empty, 0);
        return MitLinien(sichtbar);

        void Ebene(Guid oben, int tiefe)
        {
            foreach (var z in Sortieren(kinder[oben], spalten, stand.Sortierung))
            {
                var id = schluessel(z);
                var weg = stand.Eingeschraenkt && Darunter(id).Any(treffer.Contains);
                if (!treffer.Contains(id) && !weg)
                {
                    continue;
                }

                var offen = weg || (!stand.Eingeschraenkt && !zugeklappt.Contains(id));
                var eltern = weg || (!stand.Eingeschraenkt && (kinder[id].Any() || hatUnterebenen?.Invoke(z) == true));
                sichtbar.Add(new(z, tiefe, treffer.Contains(id), eltern, offen));
                if (offen)
                {
                    Ebene(id, tiefe + 1);
                }
            }
        }

        IEnumerable<Guid> Darunter(Guid id) => kinder[id].Select(schluessel).SelectMany(k => Darunter(k).Prepend(k));
    }

    /// <summary>Von unten nach oben: Eine Linie läuft weiter, solange unter derselben Oberebene noch eine sichtbare Zeile folgt.</summary>
    private static List<Sichtzeile<TZeile>> MitLinien<TZeile>(List<Sichtzeile<TZeile>> zeilen)
    {
        var weiter = new bool[zeilen.Select(z => z.Tiefe).DefaultIfEmpty().Max() + 1];
        for (var i = zeilen.Count - 1; i >= 0; i--)
        {
            var tiefe = zeilen[i].Tiefe;
            zeilen[i] = zeilen[i] with { Linien = weiter[1..(tiefe + 1)] };
            weiter[tiefe] = true;
            Array.Clear(weiter, tiefe + 1, weiter.Length - tiefe - 1);
        }

        return zeilen;
    }

    /// <summary>Die gewählten Zeilen samt allem, was darunter hängt.</summary>
    public static HashSet<Guid> MitUnterebenen<TZeile>(IReadOnlyList<TZeile> zeilen, Func<TZeile, Guid> schluessel, Func<TZeile, Guid?> ueber, IEnumerable<Guid> gewaehlt)
    {
        ArgumentNullException.ThrowIfNull(gewaehlt);
        var kinder = Unterebenen(zeilen, schluessel, ueber);
        var alle = new HashSet<Guid>();
        var offen = new Stack<Guid>(gewaehlt);
        while (offen.TryPop(out var id))
        {
            if (alle.Add(id))
            {
                foreach (var k in kinder[id])
                {
                    offen.Push(schluessel(k));
                }
            }
        }

        return alle;
    }

    /// <summary>Kinder je Zeile; was über sich niemanden (mehr) hat, steht unter <see cref="Guid.Empty"/>.</summary>
    private static ILookup<Guid, TZeile> Unterebenen<TZeile>(IReadOnlyList<TZeile> zeilen, Func<TZeile, Guid> schluessel, Func<TZeile, Guid?> ueber)
    {
        var alle = zeilen.Select(schluessel).ToHashSet();
        return zeilen.ToLookup(z => ueber(z) is { } u && alle.Contains(u) && u != schluessel(z) ? u : Guid.Empty);
    }

    private static IReadOnlyList<string> Werte<TZeile>(ITabellenspalte<TZeile> spalte, TZeile zeile) => spalte.Filterwerte(zeile) is { Count: > 0 } w ? w : [""];

    private static object? Sortierwert(object? wert) => wert switch
    {
        string s => s.Length == 0 ? null : s,
        IEnumerable mehrere => string.Join(", ", mehrere.Cast<object?>()) is { Length: > 0 } text ? text : null,
        _ => wert,
    };

    private static int Vergleichen(object a, object b) =>
        a is string x && b is string y ? Texte(x, y) : a.GetType() == b.GetType() && a is IComparable c ? c.CompareTo(b) : Texte(a.ToString() ?? "", b.ToString() ?? "");

    // „F9-Jugend“ vor „F10-Jugend“
    private static int Texte(string a, string b) => Vergleich.Compare(a, b, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
}
