namespace CorePerfect.Ressourcen;

/// <summary>Wie viele Personen ein Posten (Rolle, Stimme, Aufgabe) braucht.</summary>
/// <param name="Mindestens">Darunter „fehlt“ jemand.</param>
/// <param name="Wunsch">Ab hier „gut besetzt“; leer = die Mindestzahl genügt.</param>
public sealed record Bedarf(Guid Posten, int Mindestens = 1, int? Wunsch = null)
{
    public int Ziel => Math.Max(Mindestens, Wunsch ?? Mindestens);
}

public enum Bedarfsstufe
{
    Fehlt,
    Knapp,
    Gut,
}

public enum Zusagestand
{
    Kommt,
    Offen,
    Abgesagt,
}

/// <summary>Eine Person mit ihren Posten. Wer mehrere fest hat (Doppelrolle), zählt in jedem.</summary>
/// <param name="Fest">Erste Wahl für diese Posten.</param>
/// <param name="Ersatz">Zählt, wenn eine feste Person absagt oder der Posten keine hat.</param>
/// <param name="Moeglich">Kann einspringen; zählt nie von selbst.</param>
public sealed record Bedarfsperson(Guid Id, Zusagestand Stand, IReadOnlyCollection<Guid> Fest, IReadOnlyCollection<Guid> Ersatz, IReadOnlyCollection<Guid> Moeglich);

/// <param name="Zugesagt">So viele zählen als da.</param>
/// <param name="Offen">Zusätzlich ohne Antwort.</param>
/// <param name="Abgesagt">Feste Personen, die nicht kommen.</param>
/// <param name="MitOffenen">Stufe, wenn alle ohne Antwort kämen.</param>
/// <param name="Vorschlaege">Wer einspringen könnte, höchstens so viele wie zum Ziel fehlen.</param>
public sealed record Bedarfsstand(Bedarf Bedarf, int Zugesagt, int Offen, int Abgesagt, Bedarfsstufe Stufe, Bedarfsstufe MitOffenen, IReadOnlyList<Guid> Vorschlaege);

/// <summary>Sind alle Posten besetzt, und wer kann einspringen? Bewertet Posten, nicht Menschen; gespeichert wird nichts.</summary>
public static class Bedarfsregeln
{
    public static Bedarfsstufe Stufe(Bedarf bedarf, int da)
    {
        ArgumentNullException.ThrowIfNull(bedarf);
        return da < bedarf.Mindestens ? Bedarfsstufe.Fehlt : da < bedarf.Ziel ? Bedarfsstufe.Knapp : Bedarfsstufe.Gut;
    }

    /// <summary>
    /// Prüft alle Posten eines Stücks oder Einsatzes zusammen. Vorschläge verplanen jede Person nur einmal, und ihr eigener Posten fällt dadurch nicht unter die Mindestzahl.
    /// </summary>
    public static IReadOnlyList<Bedarfsstand> Pruefen(IReadOnlyList<Bedarf> bedarf, IReadOnlyList<Bedarfsperson> personen)
    {
        ArgumentNullException.ThrowIfNull(bedarf);
        ArgumentNullException.ThrowIfNull(personen);
        var da = bedarf.ToDictionary(b => b.Posten, b => Zaehlende(b.Posten, personen, mitOffenen: false));
        var vorschlaege = new Einspringplan(bedarf, personen, da).Rechnen();
        return bedarf.Select(b =>
        {
            var mitOffenen = Zaehlende(b.Posten, personen, mitOffenen: true).Count;
            return new Bedarfsstand(b, da[b.Posten].Count, Math.Max(0, mitOffenen - da[b.Posten].Count), personen.Count(p => p.Stand == Zusagestand.Abgesagt && p.Fest.Contains(b.Posten)),
                Stufe(b, da[b.Posten].Count), Stufe(b, mitOffenen), vorschlaege[b.Posten]);
        }).ToList();
    }

    private static HashSet<Guid> Zaehlende(Guid posten, IReadOnlyList<Bedarfsperson> personen, bool mitOffenen)
    {
        bool Da(Bedarfsperson p) => p.Stand == Zusagestand.Kommt || (mitOffenen && p.Stand == Zusagestand.Offen);
        var fest = personen.Where(p => p.Fest.Contains(posten)).ToList();
        var ersatz = personen.Where(p => p.Ersatz.Contains(posten) && !p.Fest.Contains(posten) && Da(p)).OrderBy(p => p.Stand).Select(p => p.Id);
        return fest.Where(Da).Select(p => p.Id).Concat(fest.Count == 0 ? ersatz : ersatz.Take(fest.Count(p => p.Stand == Zusagestand.Abgesagt))).ToHashSet();
    }

    /// <summary>Größte Zuordnung mit Verbesserungswegen: zuerst alle Mindestzahlen, dann die Wunschzahlen.</summary>
    private sealed class Einspringplan(IReadOnlyList<Bedarf> bedarf, IReadOnlyList<Bedarfsperson> personen, Dictionary<Guid, HashSet<Guid>> da)
    {
        private readonly Dictionary<Guid, Guid> platz = [];   // Person → Posten, bei dem sie einspringt
        private readonly Dictionary<Guid, List<Guid>> eigene = personen.ToDictionary(p => p.Id, p => da.Where(d => d.Value.Contains(p.Id)).Select(d => d.Key).ToList());
        private readonly Dictionary<Guid, int> entbehrlich = bedarf.ToDictionary(b => b.Posten, b => Math.Max(0, da[b.Posten].Count - b.Mindestens));

        public Dictionary<Guid, IReadOnlyList<Guid>> Rechnen()
        {
            foreach (var ziel in new Func<Bedarf, int>[] { b => b.Mindestens, b => b.Ziel })
            {
                foreach (var b in bedarf)
                {
                    for (var fehlt = ziel(b) - da[b.Posten].Count - platz.Values.Count(p => p == b.Posten); fehlt > 0 && Besetzen(b.Posten, []); fehlt--)
                    {
                    }
                }
            }

            return bedarf.ToDictionary(b => b.Posten, b => (IReadOnlyList<Guid>)personen.Where(p => platz.GetValueOrDefault(p.Id) == b.Posten).Select(p => p.Id).ToList());
        }

        private bool Besetzen(Guid posten, HashSet<Guid> versucht)
        {
            foreach (var p in personen.Where(p => p.Stand == Zusagestand.Kommt && !da[posten].Contains(p.Id) && (p.Moeglich.Contains(posten) || p.Ersatz.Contains(posten)))
                         .OrderBy(p => platz.ContainsKey(p.Id)).ThenBy(p => eigene[p.Id].Count))
            {
                if (!versucht.Add(p.Id))
                {
                    continue;
                }

                if (platz.TryGetValue(p.Id, out var bisher))
                {
                    if (bisher != posten && Besetzen(bisher, versucht))   // jemand anderes übernimmt den bisherigen Platz
                    {
                        platz[p.Id] = posten;
                        return true;
                    }
                }
                else if (Abkoemmlich(p.Id, versucht))
                {
                    platz[p.Id] = posten;
                    return true;
                }
            }

            return false;
        }

        /// <summary>Kann die Person ihre eigenen Posten verlassen? Notfalls kommt dafür jemand anderes vom selben Posten zurück, der sich ersetzen lässt.</summary>
        private bool Abkoemmlich(Guid person, HashSet<Guid> versucht)
        {
            foreach (var q in eigene[person])
            {
                var weg = platz.Keys.Where(k => eigene[k].Contains(q)).ToList();
                if (weg.Count < entbehrlich[q])
                {
                    continue;
                }

                var frei = eigene[person].Count > 1 ? -1 : weg.FindIndex(k => versucht.Add(k) && Besetzen(platz[k], versucht));
                if (frei < 0)
                {
                    return false;
                }

                platz.Remove(weg[frei]);
            }

            return true;
        }
    }
}
