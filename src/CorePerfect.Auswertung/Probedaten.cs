namespace CorePerfect.Auswertung;

/// <summary>Erfundene Fakten zum Ausprobieren einer Beschreibung; je Kennzahl immer dieselben.</summary>
public static class Probedaten
{
    private const int Anzahl = 600;

    public static IReadOnlyList<Fakt> Fakten(Auswertungskatalog katalog, Kennzahl k, DateOnly von, DateOnly bis)
    {
        ArgumentNullException.ThrowIfNull(katalog);
        ArgumentNullException.ThrowIfNull(k);
        var zufall = new Random(k.Schluessel.Aggregate(17, (h, c) => unchecked((h * 31) + c)));
        var dimensionen = k.Dimensionen.Where(d => !Zeitdimension.Ist(d)).Select(d => katalog.Dimension(d)!)
            .Select(d => (d.Schluessel, Werte: d.Werte is { Count: > 0 } w && !d.WerteVertraulich ? w : [.. Enumerable.Range(1, 5).Select(i => $"{d.Name} {i}")])).ToList();
        var tage = Math.Max(1, bis.DayNumber - von.DayNumber + 1);
        return [.. Enumerable.Range(0, Anzahl).Select(_ => new Fakt(
            k.Personenbezug ? $"P{zufall.Next(Anzahl)}" : null,
            von.AddDays(zufall.Next(tage)),
            dimensionen.ToDictionary(d => d.Schluessel, d => d.Werte[Math.Min(zufall.Next(d.Werte.Count), zufall.Next(d.Werte.Count))]),
            k.Art is Zusammenfassung.Summe or Zusammenfassung.Mittel ? zufall.Next(1, 20) : 1))];
    }
}
