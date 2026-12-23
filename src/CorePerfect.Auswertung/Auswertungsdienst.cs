namespace CorePerfect.Auswertung;

/// <summary>Was die Anwendung beisteuert: ihre Kennzahlen und die Daten dazu. Rechte stecken im Katalog, er enthält nur Erlaubtes.</summary>
public interface IAuswertungsquelle
{
    DateOnly Heute { get; }

    Task<Auswertungskatalog> KatalogAsync(CancellationToken abbruch = default);

    /// <summary>Alle Fakten des Zeitraums (beide Tage eingeschlossen); bei Kennzahlen zum Stichtag der Stand am letzten Tag. Filtern übernimmt der Rechner.</summary>
    Task<IReadOnlyList<Fakt>> FaktenAsync(Kennzahl kennzahl, DateOnly von, DateOnly bis, CancellationToken abbruch = default);
}

/// <param name="Eigen">Gehört der fragenden Person; nur dann lässt sie sich ändern und entfernen.</param>
/// <param name="Kachel">Steht als Kachel auf der Startseite ihres Besitzers.</param>
public sealed record GespeicherteAuswertung(Guid Id, string Titel, Auswertungsbeschreibung Beschreibung, bool Geteilt, bool Kachel, bool Eigen);

/// <summary>Ablage je Person. Die Anwendung kennt die handelnde Person, prüft, was ihr gehört, und schreibt ihr Protokoll.</summary>
public interface IAuswertungsspeicher
{
    /// <summary>Eigene und mit der Person geteilte, nach Titel.</summary>
    Task<IReadOnlyList<GespeicherteAuswertung>> ListeAsync(CancellationToken abbruch = default);

    /// <param name="id">Leer = neu anlegen.</param>
    Task<Guid> SpeichernAsync(Guid? id, string titel, Auswertungsbeschreibung beschreibung, bool geteilt, bool kachel, CancellationToken abbruch = default);

    Task EntfernenAsync(Guid id, CancellationToken abbruch = default);

    /// <summary>Was die Person in den letzten <paramref name="tage"/> Tagen zu dieser Kennzahl gesehen hat (ohne Abgelehntes).</summary>
    Task<IReadOnlyList<Auswertungsbeschreibung>> FruehereAsync(string kennzahl, int tage, CancellationToken abbruch = default);

    /// <summary>Hält einen Lauf fest. Nur die Beschreibung, nie Ergebnis oder gezählte Personen.</summary>
    Task FesthaltenAsync(Auswertungsbeschreibung beschreibung, string? ablehnung, CancellationToken abbruch = default);
}

/// <summary>Mindestgruppen (WK-1212). Kleinere Werte als die Vorgaben sind nicht möglich.</summary>
public sealed record Auswertungsoptionen(int Mindestens = Auswertungsoptionen.Personen, int MindestensBesonders = Auswertungsoptionen.Besonders)
{
    public const int Personen = 5;

    public const int Besonders = 10;

    public int Fuer(Kennzahl k)
    {
        ArgumentNullException.ThrowIfNull(k);
        return k.Besonders ? Math.Max(MindestensBesonders, Besonders) : Math.Max(Mindestens, Personen);
    }
}

/// <param name="Ergebnis">Leer, wenn abgelehnt; warum, steht in <paramref name="Fehler"/>.</param>
/// <param name="Von">Erster Tag des ausgewerteten Zeitraums.</param>
/// <param name="Probe">Mit erfundenen Zahlen gerechnet.</param>
public sealed record Auswertungsantwort(Auswertungsbeschreibung Beschreibung, Kennzahl? Kennzahl, Auswertungsergebnis? Ergebnis, IReadOnlyList<string> Fehler, DateOnly Von, DateOnly Bis, bool Probe = false);

/// <summary>Prüft, rechnet und hält fest. Jeder Lauf prüft neu, auch bei gespeicherten Auswertungen: Rechte und Katalog können sich geändert haben.</summary>
public sealed class Auswertungsdienst(IAuswertungsquelle quelle, IAuswertungsspeicher speicher, Auswertungsoptionen? optionen = null)
{
    public const int Vergleichstage = 90;

    public const int HoechstlaengeTitel = 100;

    private readonly Auswertungsoptionen optionen = optionen ?? new();

    public DateOnly Heute => quelle.Heute;

    public Task<Auswertungskatalog> KatalogAsync(CancellationToken abbruch = default) => quelle.KatalogAsync(abbruch);

    public async Task<Auswertungsantwort> AusfuehrenAsync(Auswertungsbeschreibung b, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(b);
        var katalog = await quelle.KatalogAsync(abbruch);
        var (von, bis) = b.Zeitraum.Tage(quelle.Heute);
        var k = katalog.Kennzahl(b.Kennzahl);
        var fehler = b.Pruefen(katalog, quelle.Heute);
        Auswertungsergebnis? ergebnis = null;
        if (fehler.Count == 0)
        {
            var mindestens = optionen.Fuer(k!);
            var fakten = await quelle.FaktenAsync(k!, von, bis, abbruch);
            if (k!.Personenbezug && !k.EinzelnSichtbar && await DifferenzgefahrAsync(b, k, Auswertungsrechner.Grundgesamtheit(fakten, b), mindestens, abbruch))
            {
                fehler = [$"Zusammen mit einer Ihrer früheren Abfragen ließe sich auf weniger als {mindestens} Personen schließen. Bitte gröber auswählen."];
            }
            else
            {
                ergebnis = Auswertungsrechner.Rechnen(fakten, b, katalog, mindestens);
            }
        }

        // Was der Katalog gar nicht kennt, ist kein Lauf, sondern ein Tippfehler oder ein entzogenes Recht
        if (k is not null)
        {
            await speicher.FesthaltenAsync(b, fehler.Count == 0 ? null : string.Join(" ", fehler), abbruch);
        }

        return new(b, k, ergebnis, fehler, von, bis);
    }

    /// <summary>Dieselbe Beschreibung mit erfundenen Zahlen, ohne die Daten der Einrichtung zu berühren.</summary>
    public async Task<Auswertungsantwort> ProbierenAsync(Auswertungsbeschreibung b, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(b);
        var katalog = await quelle.KatalogAsync(abbruch);
        var (von, bis) = b.Zeitraum.Tage(quelle.Heute);
        var fehler = b.Pruefen(katalog, quelle.Heute);
        var k = katalog.Kennzahl(b.Kennzahl);
        return new(b, k, fehler.Count > 0 ? null : Auswertungsrechner.Rechnen(Probedaten.Fakten(katalog, k!, von, bis), b, katalog, optionen.Fuer(k!)), fehler, von, bis, true);
    }

    public Task<IReadOnlyList<GespeicherteAuswertung>> GespeicherteAsync(CancellationToken abbruch = default) => speicher.ListeAsync(abbruch);

    /// <returns>Die Kennung, oder warum es nicht ging.</returns>
    public async Task<(Guid? Id, IReadOnlyList<string> Fehler)> SpeichernAsync(Guid? id, string titel, Auswertungsbeschreibung b, bool geteilt, bool kachel, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(b);
        titel = titel?.Trim() ?? "";
        if (titel.Length is 0 or > HoechstlaengeTitel)
        {
            return (null, [$"Bitte einen Titel mit höchstens {HoechstlaengeTitel} Zeichen angeben."]);
        }

        var fehler = b.Pruefen(await quelle.KatalogAsync(abbruch), quelle.Heute);
        return fehler.Count > 0 ? (null, fehler) : (await speicher.SpeichernAsync(id, titel, b, geteilt, kachel, abbruch), []);
    }

    public Task EntfernenAsync(Guid id, CancellationToken abbruch = default) => speicher.EntfernenAsync(id, abbruch);

    /// <summary>
    /// Frühere Abfragen werden mit den heutigen Daten nachgerechnet: So muss niemand speichern, wer gezählt wurde, und eine wiederholte Auswertung
    /// wird nicht abgelehnt, nur weil inzwischen jemand dazugekommen ist.
    /// </summary>
    private async Task<bool> DifferenzgefahrAsync(Auswertungsbeschreibung b, Kennzahl k, IReadOnlySet<string> neu, int mindestens, CancellationToken abbruch)
    {
        var fruehere = (await speicher.FruehereAsync(k.Schluessel, Vergleichstage, abbruch)).Where(f => f.Auswahl != b.Auswahl).DistinctBy(f => f.Auswahl);
        foreach (var zeitraum in fruehere.GroupBy(f => f.Zeitraum.Tage(quelle.Heute)))
        {
            var fakten = await quelle.FaktenAsync(k, zeitraum.Key.Von, zeitraum.Key.Bis, abbruch);
            if (zeitraum.Any(f => Auswertungsrechner.Differenzgefahr(neu, Auswertungsrechner.Grundgesamtheit(fakten, f), mindestens)))
            {
                return true;
            }
        }

        return false;
    }
}
