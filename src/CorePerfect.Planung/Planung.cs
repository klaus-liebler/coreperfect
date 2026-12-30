namespace CorePerfect.Planung;

public enum Geldseite
{
    Einnahme,
    Ausgabe,
}

public enum Geldart
{
    /// <summary>Beschlossen oder festgelegt.</summary>
    Plan,

    /// <summary>Geflossen und gebucht.</summary>
    Ist,

    /// <summary>Zugesagt oder erwartet, aber noch nicht geflossen.</summary>
    Vorgemerkt,
}

/// <summary>Wonach geplant, gefiltert und zusammengefasst wird, z. B. Kategorie oder Abteilung. Werte in der Reihenfolge der Anzeige.</summary>
public sealed record Planmerkmal(string Id, string Titel, IReadOnlyList<Merkmalswert> Werte)
{
    public string Name(string schluessel) => Werte.FirstOrDefault(w => w.Schluessel == schluessel)?.Name ?? schluessel;
}

/// <param name="Schluessel">Bleibt gleich, auch wenn sich der Name ändert; leer = ohne Zuordnung, z. B. „ganzer Verein“.</param>
public sealed record Merkmalswert(string Schluessel, string Name);

/// <summary>Ein Betrag mit seinen Merkmalen. Alle Merkmale zusammen und die Seite bilden den Posten.</summary>
/// <param name="BetragCent">Auf beiden Seiten positiv; negativ nur bei Rückläufern, z. B. nach einem Storno.</param>
/// <param name="Posten">
/// Nur wenn der Betrag feiner zugeordnet ist, als geplant wurde: Schlüssel des Postens, gegen den er rechnet, z. B. der Eintritt eines Konzerts gegen
/// „Eintritte“ ohne Veranstaltung. Sonst zählte er in der Voraussicht zusätzlich zum Plan. Leer = alle Merkmale zusammen.
/// </param>
public sealed record Geldfakt(Geldart Art, Geldseite Seite, long BetragCent, IReadOnlyDictionary<string, string> Merkmale, string? Posten = null)
{
    /// <summary>Schlüssel eines Postens aus seinen Merkmalen.</summary>
    public static string Schluessel(IReadOnlyDictionary<string, string> merkmale) =>
        string.Join('\u001f', merkmale.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => $"{m.Key}\u001e{m.Value}"));
}

public enum Planlage
{
    /// <summary>Es fließt Geld, für das nichts geplant ist.</summary>
    OhnePlan,

    ImPlan,

    /// <summary>Ausgabe: mindestens 90 % sind verbraucht oder vorgemerkt.</summary>
    Knapp,

    /// <summary>Ausgabe: mehr verbraucht und vorgemerkt als geplant.</summary>
    UeberPlan,

    /// <summary>Einnahme: der Plan ist erreicht.</summary>
    Erreicht,

    /// <summary>Einnahme: im laufenden Jahr noch nicht erreicht.</summary>
    FehltNoch,

    /// <summary>Einnahme: das Jahr ist vorbei und der Plan nicht erreicht.</summary>
    UnterPlan,
}

/// <summary>Zusammengefasste Beträge einer Seite.</summary>
/// <param name="Schluessel">Wert des Merkmals, nach dem zusammengefasst wurde.</param>
/// <param name="PlanCent">Leer, wenn für keinen der enthaltenen Posten etwas geplant ist; 0 heißt: geplant ist nichts auszugeben.</param>
/// <param name="VoraussichtCent">Erwarteter Betrag am Jahresende (<see cref="Planrechner"/>).</param>
public sealed record Budgetzeile(string Schluessel, Geldseite Seite, long? PlanCent, long IstCent, long VorgemerktCent, long VoraussichtCent, Planlage Lage)
{
    /// <summary>Was vom Plan noch übrig ist, nach Abzug des Vorgemerkten. Bei Einnahmen: was noch fehlt.</summary>
    public long? RestCent => PlanCent - IstCent - VorgemerktCent;
}

/// <summary>Summen über alle betrachteten Posten.</summary>
public sealed record Planbild(IReadOnlyList<Budgetzeile> Zeilen, Budgetzeile Einnahmen, Budgetzeile Ausgaben)
{
    public long PlanCent => (Einnahmen.PlanCent ?? 0) - (Ausgaben.PlanCent ?? 0);

    public long IstCent => Einnahmen.IstCent - Ausgaben.IstCent;

    public long VoraussichtCent => Einnahmen.VoraussichtCent - Ausgaben.VoraussichtCent;
}

/// <summary>Unterschied eines Postens zwischen zwei Fassungen eines Plans; leer = der Posten fehlt in dieser Fassung.</summary>
public sealed record Planaenderung<TPosten>(TPosten Posten, long? AltCent, long? NeuCent)
{
    public long DifferenzCent => (NeuCent ?? 0) - (AltCent ?? 0);
}

/// <summary>Zugesagtes oder erwartetes Geld aus einem anderen Teil der Anwendung, z. B. eine freigegebene Auslage.</summary>
/// <param name="Tag">Wann das Geld voraussichtlich fließt.</param>
/// <param name="Herkunft">Woher die Vormerkung kommt, z. B. „Auslage“.</param>
/// <param name="Adresse">Wo sie sich ansehen lässt.</param>
public sealed record OffenerBetrag(Geldseite Seite, long BetragCent, DateOnly Tag, string Text, string Herkunft, string? Adresse, IReadOnlyDictionary<string, string> Merkmale);

/// <summary>
/// Anschluss für Vormerkungen: Jeder Teil der Anwendung, der Geld zusagt, meldet seine offenen Beträge. Sobald das Geld gebucht ist, meldet er den Betrag
/// nicht mehr, sonst zählte er doppelt.
/// </summary>
public interface IVormerkungsquelle
{
    Task<IReadOnlyList<OffenerBetrag>> OffeneBetraegeAsync(DateOnly von, DateOnly bis, CancellationToken abbruch = default);
}
