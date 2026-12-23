using CorePerfect.Ablauf;

namespace CorePerfect.Auslagen;

/// <summary>Stand einer Auslage; er ergibt sich aus dem, was geschehen ist, und wird nicht gespeichert (<see cref="Auslagenregeln.Stand"/>).</summary>
public enum Auslagenstand
{
    Eingereicht,
    Freigegeben,
    InErstattung,
    Erstattet,
    Zurueckgegeben,
    Zurueckgezogen,
}

/// <summary>Wohin die Ausgabe gehört, z. B. Abteilung, Projekt oder Kasse.</summary>
public sealed record Auslagenziel(Guid Id, string Name);

/// <summary>Hochgeladener Beleg, noch ungeprüft.</summary>
public sealed record Belegdatei(string Dateiname, byte[] Inhalt);

public sealed record Belegverweis(Guid Id, string Dateiname);

/// <summary>Was jemand einreicht.</summary>
public sealed record Auslagenangabe(DateOnly Tag, string Zweck, long BetragCent, Guid ZielId, IReadOnlyList<Belegdatei> Belege);

/// <summary>Auslage zum Anzeigen. Was die lesende Person damit tun darf, hat die Anwendung schon geprüft.</summary>
/// <param name="Grund">Bei zurückgegebenen Auslagen: was nicht stimmt.</param>
/// <param name="ErstattungAm">Tag der Überweisung oder Barzahlung.</param>
public sealed record Auslagenzeile(Guid Id, Guid PersonId, string Person, DateOnly Tag, string Zweck, long BetragCent, string Ziel, Auslagenstand Stand, string? Grund,
    string? FreigegebenVon, DateOnly? ErstattungAm, IReadOnlyList<Belegverweis> Belege);

/// <param name="Einreichen">Gesperrt mit Grund, wenn diese Person nichts einreichen kann.</param>
/// <param name="Hinweis">Was noch fehlt, damit erstattet werden kann, z. B. eine Bankverbindung.</param>
public sealed record MeineAuslagen(IReadOnlyList<Auslagenzeile> Zeilen, IReadOnlyList<Auslagenziel> Ziele, Freigabe Einreichen, Sprungziel? Hinweis = null);

/// <summary>
/// Zugang der Bausteine zu den Auslagen der Anwendung. Tabellen, Zuständigkeit, Bankverbindung, Erstattung und Buchung gehören der Anwendung; sie prüft
/// jeden Aufruf selbst und benutzt dafür <see cref="Auslagenregeln"/> und <see cref="Belegpruefung"/>.
/// </summary>
public interface IAuslagenquelle
{
    Task<MeineAuslagen> MeineAuslagenAsync(CancellationToken abbruch = default);

    Task<NaechsteSchritte> AuslageEinreichenAsync(Auslagenangabe angabe, CancellationToken abbruch = default);

    Task<NaechsteSchritte> AuslageZurueckziehenAsync(Guid id, CancellationToken abbruch = default);

    /// <summary>Eingereichte Auslagen, die diese Person freigeben darf, nie die eigenen.</summary>
    Task<IReadOnlyList<Auslagenzeile>> AuslagenZurFreigabeAsync(CancellationToken abbruch = default);

    Task<NaechsteSchritte> AuslageFreigebenAsync(Guid id, CancellationToken abbruch = default);

    Task<NaechsteSchritte> AuslageZurueckgebenAsync(Guid id, string? grund, CancellationToken abbruch = default);
}
