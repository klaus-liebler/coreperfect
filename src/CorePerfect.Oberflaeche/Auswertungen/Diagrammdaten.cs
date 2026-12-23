using System.Globalization;
using CorePerfect.Auswertung;

namespace CorePerfect.Oberflaeche.Auswertungen;

/// <param name="Nummer">Farbe der Reihe; folgt der Reihenfolge im Katalog.</param>
/// <param name="Werte">Je Stelle der Wert; leer, wenn verdeckt oder nicht vorhanden.</param>
internal sealed record Diagrammreihe(string Name, int Nummer, IReadOnlyList<Diagrammwert> Werte);

/// <param name="Verdeckt">Es gibt einen Wert, aber zu wenige Personen dahinter. Ohne Wert und nicht verdeckt: keine Angabe.</param>
internal readonly record struct Diagrammwert(decimal? Wert, bool Verdeckt);

/// <summary>Zellen einer Auswertung, geordnet nach Stellen (Achse) und Reihen (Farben).</summary>
internal sealed record Diagrammdaten(IReadOnlyList<string> Stellen, IReadOnlyList<Diagrammreihe> Reihen, decimal Unten, decimal Oben)
{
    /// <summary>Mehr Farben lassen sich nicht sicher unterscheiden.</summary>
    public const int HoechstensReihen = 6;

    /// <summary>Ordnet das Ergebnis; <c>null</c>, wenn es sich nicht zeichnen lässt.</summary>
    public static Diagrammdaten? Aus(Auswertungsantwort a)
    {
        if (a.Ergebnis is not { } e || a.Kennzahl is not { } k || e.Dimensionen.Count is 0 or > 2 || e.Zellen.All(z => z.Verdeckt))
        {
            return null;
        }

        var dimensionen = e.Dimensionen.Select(d => d.Schluessel).ToList();
        var achse = Math.Max(0, dimensionen.FindIndex(Zeitdimension.IstVerlauf));
        var verlauf = Zeitdimension.IstVerlauf(dimensionen[achse]);
        var vorhanden = e.Zellen.Select(z => z.Schluessel[achse]).Distinct().ToList();
        var stellen = verlauf ? [.. Zeitdimension.Verlauf(dimensionen[achse], a.Von, a.Bis)] : vorhanden;
        var reihen = dimensionen.Count == 1 ? [""] : e.Zellen.Select(z => z.Schluessel[1 - achse]).Distinct().ToList();
        if (reihen.Count > 1)
        {
            var folge = (e.Dimensionen[1 - achse].Werte ?? []).ToList();
            reihen = [.. reihen.OrderBy(r => folge.IndexOf(r) is >= 0 and var i ? i : r == Auswertungsrechner.OhneAngabe ? int.MaxValue : folge.Count)];
        }

        if (reihen.Count > HoechstensReihen)
        {
            return null;
        }

        var zellen = e.Zellen.ToDictionary(z => (z.Schluessel[achse], dimensionen.Count == 1 ? "" : z.Schluessel[1 - achse]));

        // Ein Monat ohne Fakten ist eine Null; nur ein Durchschnitt hat dann keinen Wert
        var leer = new Diagrammwert(k.Art == Zusammenfassung.Mittel ? null : 0, false);
        var fertig = reihen.Select((r, i) => new Diagrammreihe(r, i + 1, [.. stellen.Select(s => zellen.TryGetValue((s, r), out var z) ? new Diagrammwert(z.Wert, z.Verdeckt) : leer)])).ToList();
        var werte = fertig.SelectMany(r => r.Werte).Select(w => w.Wert ?? 0).ToList();
        return new([.. stellen.Select(s => Auswertungstexte.Wert(dimensionen[achse], s))], fertig, -Rund(-Math.Min(0, werte.Min())), Math.Max(Rund(werte.Max()), werte.Min() < 0 ? 0 : 1));
    }

    /// <summary>Nächste glatte Zahl, die sich halbieren lässt: 2, 4, 5, 6, 8 oder 10 mal eine Zehnerpotenz.</summary>
    internal static decimal Rund(decimal wert)
    {
        if (wert <= 0)
        {
            return 0;
        }

        var zehner = 1m;
        while (zehner * 10 < wert)
        {
            zehner *= 10;
        }

        return new decimal[] { 1, 2, 4, 5, 6, 8, 10 }.First(s => s * zehner >= wert) * zehner;
    }

    /// <summary>Lage zwischen <see cref="Unten"/> (0) und <see cref="Oben"/> (100).</summary>
    public decimal Anteil(decimal wert) => Oben == Unten ? 0 : 100 * (wert - Unten) / (Oben - Unten);

    public string X(int stelle) => Zahl(Stellen.Count == 1 ? 50 : 100m * stelle / (Stellen.Count - 1));

    public string Y(decimal wert) => Zahl(100 - Anteil(wert));

    /// <summary>SVG-Pfad einer Reihe; Verdecktes und Fehlendes unterbricht die Linie.</summary>
    public string Linie(Diagrammreihe reihe)
    {
        var teile = new List<string>();
        var offen = false;
        for (var i = 0; i < reihe.Werte.Count; i++)
        {
            if (reihe.Werte[i].Wert is { } w)
            {
                teile.Add($"{(offen ? 'L' : 'M')}{X(i)} {Y(w)}");
                offen = true;
            }
            else
            {
                offen = false;
            }
        }

        return string.Join(' ', teile);
    }

    public static string Zahl(decimal wert) => Math.Round(wert, 2).ToString(CultureInfo.InvariantCulture);
}
