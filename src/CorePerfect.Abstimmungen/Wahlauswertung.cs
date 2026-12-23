namespace CorePerfect.Abstimmungen;

/// <summary>Stimmen für eine Person.</summary>
public sealed record Personenstimmen(Guid Person, int Stimmen);

/// <param name="Gewaehlt">Gewählte Personen, die mit den meisten Stimmen zuerst.</param>
/// <param name="Strittig">Zwischen diesen Personen ist noch zu entscheiden: durch Stichwahl oder, wenn die Regeln es so vorsehen, durch das Los.</param>
/// <param name="OffeneSitze">Sitze, die noch nicht besetzt sind.</param>
public sealed record Wahlausgang(IReadOnlyList<Guid> Gewaehlt, IReadOnlyList<Guid> Strittig, int OffeneSitze);

/// <summary>
/// Zählt eine Wahl zwischen mehreren Personen aus. Welche Regel gilt, legt die Anwendung fest (Satzung, Wahl- oder Geschäftsordnung); hier steht nur das
/// Rechnen. Bei Gleichstand entscheidet nie das Programm.
/// </summary>
public static class Wahlauswertung
{
    /// <param name="stimmen">Alle Bewerbungen, auch die ohne Stimme.</param>
    /// <param name="sitze">So viele Personen sind zu wählen.</param>
    /// <param name="relativ">Die höchste Stimmenzahl genügt. Sonst braucht es bei einem Sitz mehr als die Hälfte der gültigen Stimmen.</param>
    /// <param name="weitereGueltige">Gültige Stimmen, die für niemanden abgegeben wurden: Nein-Stimmen, je nach Regel auch Enthaltungen.</param>
    public static Wahlausgang Auswerten(IReadOnlyCollection<Personenstimmen> stimmen, int sitze = 1, bool relativ = false, int weitereGueltige = 0)
    {
        ArgumentNullException.ThrowIfNull(stimmen);
        ArgumentOutOfRangeException.ThrowIfLessThan(sitze, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(weitereGueltige);
        if (stimmen.Any(s => s.Stimmen < 0))
        {
            throw new ArgumentException("Stimmen können nicht negativ sein.", nameof(stimmen));
        }

        var alle = stimmen.OrderByDescending(s => s.Stimmen).ToList();   // stabil: bei Gleichstand bleibt die übergebene Reihenfolge
        var reihe = alle.Where(s => s.Stimmen > 0).ToList();
        if (reihe.Count == 0)
        {
            return new([], Ids(alle), sitze);
        }

        if (sitze == 1 && !relativ && 2L * reihe[0].Stimmen <= reihe.Sum(s => (long)s.Stimmen) + weitereGueltige)
        {
            // Die beiden mit den meisten Stimmen, bei Gleichstand auf Platz zwei alle dort
            var grenze = alle[Math.Min(1, alle.Count - 1)].Stimmen;
            return new([], Ids(alle.Where(s => s.Stimmen >= grenze)), 1);
        }

        if (reihe.Count <= sitze)
        {
            return new(Ids(reihe), [], sitze - reihe.Count);
        }

        // Gleichstand an der Grenze: Nur um die strittigen Sitze geht es weiter
        var letzte = reihe[sitze - 1].Stimmen;
        if (reihe[sitze].Stimmen < letzte)
        {
            return new(Ids(reihe.Take(sitze)), [], 0);
        }

        var sicher = Ids(reihe.Where(s => s.Stimmen > letzte));
        return new(sicher, Ids(reihe.Where(s => s.Stimmen == letzte)), sitze - sicher.Count);
    }

    private static List<Guid> Ids(IEnumerable<Personenstimmen> stimmen) => stimmen.Select(s => s.Person).ToList();
}
