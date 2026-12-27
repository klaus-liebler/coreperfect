using CorePerfect.Suche;

namespace CorePerfect.Kataloge;

/// <summary>
/// Suche im Katalog der Deutschen Nationalbibliothek über die offene SRU-Schnittstelle, ohne Anmeldung; die Titeldaten stehen unter CC0. Übertragen werden nur die Suchwörter. Der Aufrufer stellt am
/// <see cref="HttpClient"/> Frist und Höchstgröße ein, dazu einen allgemeinen Programmnamen ohne Kontaktadresse.
/// </summary>
public sealed class DnbKatalog(HttpClient http)
{
    /// <summary>So viele Datensätze liefert die Schnittstelle höchstens je Abfrage.</summary>
    private const int Hoechstens = 100;

    private const int WoerterHoechstens = 8;

    private static readonly Uri Basis = new("https://services.dnb.de/sru/");

    /// <summary>
    /// Sucht zuerst nach den Wortanfängen des Titels, ohne Treffer nach gekürzten Wörtern und zuletzt mit einem Tippfehler in einem der Wörter. Der beste Treffer steht vorn.
    /// </summary>
    /// <exception cref="KatalogException">Nicht erreichbar oder unerwartete Antwort.</exception>
    public async Task<IReadOnlyList<Katalogtreffer>> SuchenAsync(Katalogbestand bestand, string titel, string? urheber = null, CancellationToken abbruch = default)
    {
        foreach (var abfrage in Abfragen(bestand, titel, urheber))
        {
            var treffer = (await LadenAsync(bestand, abfrage, abbruch)).Select(t => (Treffer: t, Wert: Bewerten(titel, t))).Where(t => t.Wert > 0).OrderByDescending(t => t.Wert).Select(t => t.Treffer).ToList();
            if (treffer.Count > 0)
            {
                return treffer;
            }
        }

        return [];
    }

    /// <summary>Abfragen in CQL, von genau nach großzügig. Nur Buchstaben und Ziffern der Eingabe kommen hinein.</summary>
    public static IReadOnlyList<string> Abfragen(Katalogbestand bestand, string titel, string? urheber)
    {
        var worte = Worte(titel);
        if (worte.Count == 0)
        {
            return [];
        }

        var rest = string.Concat(Worte(urheber).Select(w => $" and per={w}*")) + (bestand == Katalogbestand.Noten ? " and mat=scores" : " and mat=books");
        string Alle(IEnumerable<string> anfaenge) => string.Join(" and ", anfaenge.Select(a => $"tit={a}*"));
        List<string> abfragen = [Alle(worte) + rest, Alle(worte.Select(w => w[..Math.Min(w.Length, Math.Max(4, w.Length / 2))])) + rest];
        if (worte.Count > 1)
        {
            abfragen.Add($"({string.Join(" or ", worte.Select((_, i) => $"({Alle(worte.Select((w, j) => i == j ? w[..2] : w))})"))}){rest}");
        }

        return abfragen.Distinct().ToList();
    }

    private static List<string> Worte(string? text)
    {
        var alle = string.Concat((text ?? "").Normalize(System.Text.NormalizationForm.FormC).ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : ' ')).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return alle.Where(w => w.Length > 1).Distinct().Take(WoerterHoechstens).ToList();
    }

    /// <summary>Der Titel zählt vor dem Untertitel („nach Motiven aus …“). Auch zusammen geschrieben: „Bergsteigermarsch“ findet „Bergsteiger-Marsch“.</summary>
    private static int Bewerten(string titel, Katalogtreffer t)
    {
        static string Zusammen(string text) => string.Concat(Unscharf.Woerter(text));
        var eingabe = string.Join(' ', Worte(titel));
        // Gleich gute Wörter: Der kürzere Titel ist näher an der Eingabe
        var laenge = Math.Min(9, Math.Abs(t.Titel.Length - titel.Length) / 4);
        if (Math.Max(Unscharf.Bewertung(eingabe, t.Titel), Unscharf.Bewertung(Zusammen(titel), Zusammen(t.Titel))) is > 0 and var imTitel)
        {
            return 2000 + imTitel * 10 - laenge;
        }

        return Unscharf.Bewertung(eingabe, $"{t.Titel} {t.Untertitel}") is > 0 and var auchUntertitel ? auchUntertitel * 10 - laenge : 0;
    }

    private async Task<IReadOnlyList<Katalogtreffer>> LadenAsync(Katalogbestand bestand, string abfrage, CancellationToken abbruch)
    {
        var ziel = new Uri(Basis, $"{(bestand == Katalogbestand.Noten ? "dnb.dma" : "dnb")}?version=1.1&operation=searchRetrieve&recordSchema=MARC21-xml&maximumRecords={Hoechstens}&query={Uri.EscapeDataString(abfrage)}");
        try
        {
            using var antwort = await http.GetAsync(ziel, abbruch);
            antwort.EnsureSuccessStatusCode();
            await using var inhalt = await antwort.Content.ReadAsStreamAsync(abbruch);
            return Marcleser.Lesen(inhalt, bestand);
        }
        catch (Exception e) when (e is HttpRequestException or IOException || (e is TaskCanceledException && !abbruch.IsCancellationRequested))
        {
            throw new KatalogException("Der Katalog ist gerade nicht erreichbar.", e);
        }
    }
}
