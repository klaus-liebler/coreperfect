namespace CorePerfect.Mandanten;

/// <summary>
/// Was die Anwendung über ihre Einstellungen weiß. Alles, was hier nicht als gemeinsam genannt ist, gilt nur für den Mandanten, in dessen Datei es
/// steht; so gelangt kein Zahlungsschlüssel und kein Anmeldegeheimnis unbemerkt zu allen (WK-818).
/// </summary>
public sealed class Mandantenvorgaben
{
    /// <summary>Name unter <c>ConnectionStrings</c>, z. B. „Verein“.</summary>
    public required string Verbindung { get; init; }

    /// <summary>Einstellung mit der öffentlichen Adresse, z. B. „Verein:OeffentlicheAdresse“. Daraus entstehen Hostname und Pfad-Basis.</summary>
    public required string OeffentlicheAdresse { get; init; }

    /// <summary>Einstellungen oder ganze Abschnitte, die aus der gemeinsamen Konfiguration übernommen werden (Positivliste).</summary>
    public required IReadOnlyList<string> Gemeinsam { get; init; }

    /// <summary>Abschnitte, die für den ganzen Prozess gelten und deshalb nicht in einer Mandantendatei stehen dürfen.</summary>
    public IReadOnlyList<string> NurGemeinsam { get; init; } = [];

    /// <summary>Einstellungen mit Datenordnern und ihre Vorgabe. Jeder Mandant bekommt darunter einen eigenen Ordner mit seiner Kennung.</summary>
    public IReadOnlyDictionary<string, string> Ordner { get; init; } = new Dictionary<string, string>();

    /// <summary>Einstellungen mit Dateien, die sich zwei Mandanten nicht teilen dürfen (Schlüsseldateien). Es gibt keine Ableitung.</summary>
    public IReadOnlyList<string> EigeneDateien { get; init; } = [];

    /// <summary>Pfad der gemeinsamen Zustandsabfrage, hinter der gemeinsamen <c>PathBase</c>.</summary>
    public string Zustandspfad { get; init; } = "/gesund";

    /// <summary>Prüft einen laufenden Mandanten für die Zustandsabfrage, z. B. ob seine Datenbank erreichbar ist.</summary>
    public Func<IServiceProvider, CancellationToken, Task<bool>>? Gesund { get; init; }
}

/// <summary>Unter dieser Adresse ist ein Mandant erreichbar.</summary>
/// <param name="Host">Hostname in Kleinbuchstaben ohne Port.</param>
/// <param name="Pfad">Pfad-Basis mit führendem und ohne schließenden Schrägstrich; leer für die Wurzel.</param>
public sealed record Mandantenadresse(string Host, string Pfad);

/// <summary>Ein Mandant laut seiner Datei, mit fertig zusammengestellter Konfiguration.</summary>
public sealed class Mandant
{
    /// <summary>Einstellung in der Konfiguration des Mandanten, in der seine Kennung steht. Im Betrieb mit nur einem Mandanten fehlt sie.</summary>
    public const string Kennungsschluessel = "Mandant:Kennung";

    internal Mandant(string kennung) => Kennung = kennung;

    /// <summary>Name der Datei ohne Endung: Teil von Datenbank, Ordnern, Cookies und Protokoll, deshalb später nicht mehr ändern.</summary>
    public string Kennung { get; }

    /// <summary>Vollständige Konfiguration, enthält Geheimnisse und gehört nie ins Protokoll.</summary>
    public IReadOnlyDictionary<string, string?> Konfiguration { get; internal set; } = new Dictionary<string, string?>();

    public IReadOnlyList<Mandantenadresse> Adressen { get; internal set; } = [];

    /// <summary>Warum der Mandant nicht starten darf, ohne Werte aus der Konfiguration.</summary>
    public IReadOnlyList<string> Fehler => fehler;

    public bool Startbar => fehler.Count == 0;

    private readonly List<string> fehler = [];

    internal void Beanstanden(string meldung)
    {
        if (!fehler.Contains(meldung))
        {
            fehler.Add(meldung);
        }
    }
}
