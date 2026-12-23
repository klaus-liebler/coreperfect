namespace CorePerfect.Planung;

/// <summary>
/// Stellt Plan, Ist und Vorgemerktes gegenüber. Die Voraussicht nimmt je Posten den größeren Wert aus Plan und Ist mit Vorgemerktem; ist das Jahr vorbei,
/// zählt nur das Ist. Vom bisherigen Verlauf wird nicht hochgerechnet: Beiträge, Turniere und Zuschüsse kommen nicht gleichmäßig übers Jahr.
/// </summary>
public static class Planrechner
{
    /// <summary>Ab so viel Prozent des Plans gilt eine Ausgabe als knapp.</summary>
    public const int KnappAbProzent = 90;

    /// <param name="nach">Merkmal, nach dem zusammengefasst wird.</param>
    /// <param name="abgeschlossen">Das Jahr ist vorbei.</param>
    public static Planbild Rechnen(IEnumerable<Geldfakt> fakten, Planmerkmal nach, bool abgeschlossen)
    {
        ArgumentNullException.ThrowIfNull(fakten);
        ArgumentNullException.ThrowIfNull(nach);
        var alle = fakten.ToList();
        var folge = nach.Werte.Select((w, i) => (w.Schluessel, i)).ToDictionary(x => x.Schluessel, x => x.i);
        var zeilen = alle.GroupBy(f => (Schluessel: f.Merkmale.GetValueOrDefault(nach.Id, ""), f.Seite))
            .OrderBy(g => g.Key.Seite).ThenBy(g => folge.GetValueOrDefault(g.Key.Schluessel, int.MaxValue)).ThenBy(g => g.Key.Schluessel, StringComparer.Ordinal)
            .Select(g => Zeile(g.Key.Schluessel, g.Key.Seite, g, abgeschlossen)).ToList();
        return new(zeilen, Summe(Geldseite.Einnahme), Summe(Geldseite.Ausgabe));

        Budgetzeile Summe(Geldseite seite) => Zeile("", seite, alle.Where(f => f.Seite == seite), abgeschlossen);
    }

    /// <summary>Nur Fakten, bei denen jedes genannte Merkmal den gewünschten Wert hat.</summary>
    public static IEnumerable<Geldfakt> Filtern(IEnumerable<Geldfakt> fakten, IReadOnlyDictionary<string, string> filter, Geldseite? seite = null) =>
        fakten.Where(f => (seite is null || f.Seite == seite) && filter.All(w => f.Merkmale.GetValueOrDefault(w.Key, "") == w.Value));

    public static Planlage Lage(Geldseite seite, long? planCent, long gebundenCent, bool abgeschlossen) => (seite, planCent) switch
    {
        (_, null) => Planlage.OhnePlan,
        (Geldseite.Einnahme, { } plan) => gebundenCent >= plan ? Planlage.Erreicht : abgeschlossen ? Planlage.UnterPlan : Planlage.FehltNoch,
        (_, { } plan) => gebundenCent > plan ? Planlage.UeberPlan : plan > 0 && gebundenCent * 100 >= plan * KnappAbProzent ? Planlage.Knapp : Planlage.ImPlan,
    };

    /// <summary>Was sich zwischen zwei Fassungen geändert hat; unveränderte Posten fehlen. Erst die Folge der neuen Fassung, dann Weggefallenes.</summary>
    public static IReadOnlyList<Planaenderung<TPosten>> Vergleichen<TPosten>(IReadOnlyDictionary<TPosten, long> alt, IReadOnlyDictionary<TPosten, long> neu) where TPosten : notnull
    {
        ArgumentNullException.ThrowIfNull(alt);
        ArgumentNullException.ThrowIfNull(neu);
        return [.. neu.Keys.Concat(alt.Keys.Where(k => !neu.ContainsKey(k)))
            .Select(k => new Planaenderung<TPosten>(k, alt.TryGetValue(k, out var a) ? a : null, neu.TryGetValue(k, out var n) ? n : null)).Where(p => p.AltCent != p.NeuCent)];
    }

    private static Budgetzeile Zeile(string schluessel, Geldseite seite, IEnumerable<Geldfakt> fakten, bool abgeschlossen)
    {
        long? plan = null;
        long ist = 0, vorgemerkt = 0, voraussicht = 0;
        foreach (var posten in fakten.GroupBy(f => string.Join('\u001f', f.Merkmale.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => $"{m.Key}\u001e{m.Value}"))))
        {
            long? p = posten.Any(f => f.Art == Geldart.Plan) ? Summe(posten, Geldart.Plan) : null;
            var (i, v) = (Summe(posten, Geldart.Ist), Summe(posten, Geldart.Vorgemerkt));
            plan = p is null ? plan : (plan ?? 0) + p;
            (ist, vorgemerkt) = (ist + i, vorgemerkt + v);
            voraussicht += abgeschlossen ? i : Math.Max(p ?? i + v, i + v);
        }

        return new(schluessel, seite, plan, ist, vorgemerkt, voraussicht, Lage(seite, plan, ist + vorgemerkt, abgeschlossen));
    }

    private static long Summe(IEnumerable<Geldfakt> fakten, Geldart art) => fakten.Where(f => f.Art == art).Sum(f => f.BetragCent);
}
