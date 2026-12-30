namespace CorePerfect.Abstimmungen;

/// <summary>Stimmen für eine Person.</summary>
public sealed record Personenstimmen(Guid Person, int Stimmen);

/// <summary>Eine Liste mit ihren Stimmen und den Personen in ihrer Reihenfolge.</summary>
public sealed record Listenstimmen(int Stimmen, IReadOnlyList<Guid> Personen);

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

    /// <summary>
    /// Verteilt Sitze auf Listen im Höchstzahlverfahren nach Sainte-Laguë (Stimmen geteilt durch 1, 3, 5 …); innerhalb einer Liste nach ihrer Reihenfolge. Hat eine
    /// Liste zu wenige Personen, gehen ihre weiteren Sitze an die nächste Höchstzahl. Bei gleichen Höchstzahlen um die letzten Sitze sind die Nächsten dieser Listen strittig.
    /// </summary>
    public static Wahlausgang NachListen(IReadOnlyList<Listenstimmen> listen, int sitze)
    {
        ArgumentNullException.ThrowIfNull(listen);
        ArgumentOutOfRangeException.ThrowIfLessThan(sitze, 1);
        if (listen.Any(l => l.Stimmen < 0))
        {
            throw new ArgumentException("Stimmen können nicht negativ sein.", nameof(listen));
        }

        var bekommen = new int[listen.Count];
        List<Guid> gewaehlt = [];
        while (gewaehlt.Count < sitze)
        {
            var offen = Enumerable.Range(0, listen.Count).Where(i => listen[i].Stimmen > 0 && bekommen[i] < listen[i].Personen.Count).ToList();
            if (offen.Count == 0)
            {
                break;
            }

            // Brüche über Kreuz verglichen, damit Rundung keinen Gleichstand verdeckt
            int Vergleich(int a, int b) => ((long)listen[a].Stimmen * (2 * bekommen[b] + 1)).CompareTo((long)listen[b].Stimmen * (2 * bekommen[a] + 1));
            var beste = offen.Aggregate((a, b) => Vergleich(a, b) >= 0 ? a : b);
            var vorn = offen.Where(i => Vergleich(i, beste) == 0).ToList();
            if (vorn.Count > sitze - gewaehlt.Count)
            {
                return new(gewaehlt, vorn.Select(i => listen[i].Personen[bekommen[i]]).ToList(), sitze - gewaehlt.Count);
            }

            foreach (var i in vorn)
            {
                gewaehlt.Add(listen[i].Personen[bekommen[i]++]);
            }
        }

        return new(gewaehlt, [], sitze - gewaehlt.Count);
    }

    private static List<Guid> Ids(IEnumerable<Personenstimmen> stimmen) => stimmen.Select(s => s.Person).ToList();
}
