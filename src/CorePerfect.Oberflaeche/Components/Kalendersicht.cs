using System.Globalization;
using CorePerfect.Ressourcen;

namespace CorePerfect.Oberflaeche.Components;

public enum Kalenderansicht
{
    Tag,
    Woche,
    Monat,

    /// <summary>Räume oder Plätze × Wochentage (<see cref="Wochenplan"/>).</summary>
    Plan,
}

/// <summary>Was der Kalender zeigen soll.</summary>
public sealed record Kalenderwahl(Kalenderansicht Ansicht, DateOnly Tag);

/// <summary>Ein Eintrag im Kalender. Ohne Uhrzeit: <paramref name="Ganztags"/>, dann zählen nur die Tage und <paramref name="Bis"/> ist der letzte.</summary>
/// <param name="Ziel">Verweis auf die Detailansicht.</param>
/// <param name="Zusatz">Kleine Zeile darunter, z. B. Ort.</param>
public sealed record Kalenderposten(string Schluessel, DateTime Von, DateTime Bis, string Titel, string? Ziel = null, string? Zusatz = null, Belegungsart Art = Belegungsart.Termin, bool Ganztags = false)
{
    public bool AmTag(DateOnly tag) => Ganztags
        ? DateOnly.FromDateTime(Von) <= tag && tag <= DateOnly.FromDateTime(Bis)
        : Von < tag.AddDays(1).ToDateTime(TimeOnly.MinValue) && (Bis > tag.ToDateTime(TimeOnly.MinValue) || Von == tag.ToDateTime(TimeOnly.MinValue));
}

/// <summary>Was für den ganzen Tag gilt, z. B. Feiertag, Ferien oder Sperre; steht im Hintergrund.</summary>
public sealed record Tagesgrund(string Text, bool Frei = true);

/// <summary>Platz eines Eintrags im Tagesraster: Viertelstunden ab Mitternacht und Spur neben gleichzeitigen Einträgen.</summary>
public sealed record Rasterplatz(Kalenderposten Eintrag, int Beginn, int Dauer, int Spur, int Spuren);

/// <summary>Reine Kalenderrechnung ohne Anzeige.</summary>
public static class Kalendersicht
{
    public const int Viertel = 96;

    /// <summary>Kürzer lässt sich ein Eintrag nicht mehr lesen: eine Dreiviertelstunde.</summary>
    private const int Mindesthoehe = 3;

    public static DateOnly Montag(DateOnly tag) => tag.AddDays(-(((int)tag.DayOfWeek + 6) % 7));

    /// <summary>Angezeigte Tage; der Monat beginnt und endet mit einer ganzen Woche.</summary>
    public static (DateOnly Von, DateOnly Bis) Zeitraum(Kalenderansicht ansicht, DateOnly tag)
    {
        if (ansicht == Kalenderansicht.Tag)
        {
            return (tag, tag);
        }

        if (ansicht != Kalenderansicht.Monat)
        {
            return (Montag(tag), Montag(tag).AddDays(6));
        }

        var erster = new DateOnly(tag.Year, tag.Month, 1);
        return (Montag(erster), Montag(erster.AddMonths(1).AddDays(-1)).AddDays(6));
    }

    public static DateOnly Blaettern(Kalenderansicht ansicht, DateOnly tag, int schritt) => ansicht switch
    {
        Kalenderansicht.Tag => tag.AddDays(schritt),
        Kalenderansicht.Monat => tag.AddMonths(schritt),
        _ => tag.AddDays(7 * schritt),
    };

    public static string Titel(Kalenderansicht ansicht, DateOnly tag)
    {
        var (von, bis) = Zeitraum(ansicht, tag);
        return ansicht switch
        {
            Kalenderansicht.Tag => tag.ToString("D", CultureInfo.CurrentCulture),
            Kalenderansicht.Monat => tag.ToString("MMMM yyyy", CultureInfo.CurrentCulture),
            _ => $"{von:d} – {bis:d}",
        };
    }

    public static IReadOnlyList<Kalenderposten> AmTag(IEnumerable<Kalenderposten> eintraege, DateOnly tag)
    {
        ArgumentNullException.ThrowIfNull(eintraege);
        return [.. eintraege.Where(e => e.AmTag(tag)).OrderBy(e => !e.Ganztags).ThenBy(e => e.Von).ThenBy(e => e.Titel, StringComparer.CurrentCulture)];
    }

    /// <summary>Gleichzeitiges steht nebeneinander, alles andere über die ganze Breite.</summary>
    public static IReadOnlyList<Rasterplatz> Raster(IEnumerable<Kalenderposten> eintraege, DateOnly tag)
    {
        var mitternacht = tag.ToDateTime(TimeOnly.MinValue);
        var fertig = new List<Rasterplatz>();
        var gruppe = new List<(Kalenderposten Eintrag, int Beginn, int Ende, int Spur)>();
        var ende = 0;
        void Abschliessen()
        {
            var spuren = gruppe.Count == 0 ? 0 : gruppe.Max(g => g.Spur) + 1;
            fertig.AddRange(gruppe.Select(g => new Rasterplatz(g.Eintrag, g.Beginn, g.Ende - g.Beginn, g.Spur, spuren)));
            gruppe.Clear();
        }

        foreach (var e in AmTag(eintraege, tag).Where(e => !e.Ganztags))
        {
            var beginn = Math.Clamp((int)Math.Floor((e.Von - mitternacht).TotalMinutes / 15), 0, Viertel - Mindesthoehe);
            var bis = Math.Clamp((int)Math.Ceiling((e.Bis - mitternacht).TotalMinutes / 15), beginn + Mindesthoehe, Viertel);
            if (beginn >= ende)
            {
                Abschliessen();
                ende = 0;
            }

            var spur = Enumerable.Range(0, gruppe.Count + 1).First(s => gruppe.All(g => g.Spur != s || g.Ende <= beginn));
            gruppe.Add((e, beginn, bis, spur));
            ende = Math.Max(ende, bis);
        }

        Abschliessen();
        return fertig;
    }

    /// <summary>Volle Stunden, die zu sehen sein müssen; mindestens der übliche Tag.</summary>
    public static (int Von, int Bis) Stunden(IEnumerable<Rasterplatz> plaetze, int von = 8, int bis = 20)
    {
        ArgumentNullException.ThrowIfNull(plaetze);
        var alle = plaetze.ToList();
        return alle.Count == 0 ? (von, bis) : (Math.Min(von, alle.Min(p => p.Beginn) / 4), Math.Max(bis, (alle.Max(p => p.Beginn + p.Dauer) + 3) / 4));
    }
}
