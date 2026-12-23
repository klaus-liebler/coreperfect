namespace CorePerfect.Ablauf;

/// <summary>Ein Termin, für den jemand gesucht wird. <paramref name="Name"/>: wer vertritt oder gerade gefragt ist.</summary>
public sealed record Vertretungsstand(string Titel, string Adresse, Kettenstand Stand, string? Name = null);

/// <param name="Wer">Vorname, wenn nicht die angemeldete Person selbst.</param>
/// <param name="Vertretung">Wer die Aufgaben sieht.</param>
/// <param name="Abgesagt">Zahl der dabei abgesagten Termine.</param>
public sealed record Abwesenheitszeile(Guid Id, string? Wer, DateOnly Von, DateOnly Bis, string? Vertretung, int Abgesagt, IReadOnlyList<Vertretungsstand> Vertretungen);

/// <param name="Zeilen">Laufende und geplante, die nächste zuerst.</param>
/// <param name="Personen">Für wen gemeldet werden darf; zuerst die angemeldete Person selbst.</param>
/// <param name="Vertretungen">Wer die Aufgaben übernehmen kann; leer = die Frage entfällt.</param>
public sealed record MeineAbwesenheiten(IReadOnlyList<Abwesenheitszeile> Zeilen, IReadOnlyList<Vertretungsvorschlag> Personen, IReadOnlyList<Vertretungsvorschlag> Vertretungen);

/// <summary>Speicher und Folgen in der Anwendung (WK-1118). Jede Methode prüft die Rechte der angemeldeten Person.</summary>
public interface IAbwesenheitsquelle
{
    Task<MeineAbwesenheiten> MeineAbwesenheitenAsync(CancellationToken abbruch = default);

    /// <summary>Was sich ändern würde; ändert nichts (WK-1103).</summary>
    Task<Abwesenheitsvorschau> AbwesenheitVorschauAsync(IReadOnlyList<Guid> personen, DateOnly von, DateOnly bis, CancellationToken abbruch = default);

    Task<NaechsteSchritte> AbwesenheitMeldenAsync(Abwesenheitsangabe angabe, CancellationToken abbruch = default);

    /// <summary>„Doch da“: Absagen und Anfragen aus dieser Meldung zurücknehmen, soweit die Termine noch bevorstehen.</summary>
    Task<NaechsteSchritte> AbwesenheitZurueckziehenAsync(Guid id, CancellationToken abbruch = default);
}
