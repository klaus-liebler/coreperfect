using CorePerfect.Ablauf;

namespace CorePerfect.Ablage;

/// <summary>Ein Ordner, den die Person lesen darf. Die obersten Ordner legt die Anwendung fest (z. B. je Abteilung), darunter legen Schreibberechtigte eigene an.</summary>
/// <param name="Art">Kurze Einordnung in den Worten der Anwendung, z. B. „Gremium“.</param>
/// <param name="Schreiben">Darf hier hochladen, ändern und löschen.</param>
/// <param name="Vertraulich">Sieht nur, wer schreiben darf; gilt auch für alles darunter.</param>
public sealed record Ablageordner(Guid Id, string Name, Guid? UeberId, string? Art, bool Schreiben, bool Vertraulich, int Dateien);

/// <param name="Weg">Vom obersten Ordner bis zu diesem.</param>
/// <param name="Unterordner">Beim Einstieg die obersten Ordner.</param>
/// <param name="Ziele">Wohin sich eine Datei von hier verschieben lässt.</param>
/// <param name="ImPapierkorb">Zahl der gelöschten Dateien dieses Ordners, nur für Schreibberechtigte.</param>
public sealed record Ablageansicht(IReadOnlyList<Ablageordner> Weg, IReadOnlyList<Ablageordner> Unterordner, IReadOnlyList<Ablagezeile> Dateien, IReadOnlyList<Ablageziel> Ziele, int ImPapierkorb)
{
    /// <summary>Der geöffnete Ordner, beim Einstieg leer.</summary>
    public Ablageordner? Ordner => Weg.Count == 0 ? null : Weg[^1];

    /// <summary>Belegter Platz der ganzen Ablage; leer = wird hier nicht gezeigt.</summary>
    public Ablagespeicher? Speicher { get; init; }
}

/// <param name="Belegt">Bytes aller Fassungen, auch im Papierkorb.</param>
/// <param name="Grenze">Bytes, ab denen nichts mehr hineinpasst.</param>
public sealed record Ablagespeicher(long Belegt, long Grenze)
{
    public int Prozent => Grenze <= 0 ? 100 : (int)Math.Min(100, Belegt * 100 / Grenze);
}

/// <param name="Pfad">Ordner mit allen darüber.</param>
/// <param name="Ausschnitt">Text um die Fundstelle, wenn der Inhalt passt.</param>
public sealed record Ablagetreffer(Guid Id, string Name, Guid Ordner, string Pfad, string? Ausschnitt);

/// <summary>Link, über den jemand ohne Zugang genau eine Datei öffnet.</summary>
/// <param name="Bis">Letzter Tag.</param>
/// <param name="Abrufe">So oft wurde die Datei darüber geöffnet.</param>
public sealed record Ablagefreigabe(Guid Id, DateOnly Bis, string Von, DateTimeOffset Am, int Abrufe);

public sealed record Ablageziel(Guid Id, string Pfad);

/// <param name="Am">Zeitpunkt der letzten Version.</param>
/// <param name="GeloeschtAm">Liegt seitdem im Papierkorb.</param>
public sealed record Ablagezeile(Guid Id, string Name, int Version, long Groesse, string Von, DateTimeOffset Am, DateTimeOffset? GeloeschtAm = null)
{
    /// <summary>Zahl der gültigen Freigabelinks.</summary>
    public int Freigaben { get; init; }
}

public sealed record Ablageversion(int Nummer, DateTimeOffset Am, string Von, long Groesse);

/// <summary>Hochgeladene Datei, noch ungeprüft.</summary>
public sealed record Ablagedatei(string Name, byte[] Inhalt);

/// <summary>
/// Was die Anwendung zur Ablage liefert. Jeder Aufruf prüft die Rechte selbst und wirft sonst einen <see cref="FachlicherFehler"/>; einen fremden Ordner meldet sie wie einen, den es
/// nicht gibt.
/// </summary>
public interface IAblagequelle
{
    Task<Ablageansicht> AblageAsync(Guid? ordner, CancellationToken abbruch = default);

    Task<IReadOnlyList<Ablagezeile>> PapierkorbAsync(Guid ordner, CancellationToken abbruch = default);

    /// <summary>Alle Fassungen, die neueste zuerst.</summary>
    Task<IReadOnlyList<Ablageversion>> VersionenAsync(Guid datei, CancellationToken abbruch = default);

    /// <summary>Legt ab; heißt eine Datei im Ordner schon so, ist es deren neue Version.</summary>
    Task<NaechsteSchritte> HochladenAsync(Guid ordner, IReadOnlyList<Ablagedatei> dateien, CancellationToken abbruch = default);

    Task<NaechsteSchritte> OrdnerAnlegenAsync(Guid ueber, string name, bool vertraulich, CancellationToken abbruch = default);

    Task<NaechsteSchritte> OrdnerUmbenennenAsync(Guid ordner, string name, CancellationToken abbruch = default);

    /// <summary>Nur ein leerer Ordner; Dateien verschwinden nie nebenbei.</summary>
    Task<NaechsteSchritte> OrdnerEntfernenAsync(Guid ordner, CancellationToken abbruch = default);

    Task<NaechsteSchritte> DateiAendernAsync(Guid datei, string name, Guid ordner, CancellationToken abbruch = default);

    Task<NaechsteSchritte> InPapierkorbAsync(Guid datei, CancellationToken abbruch = default);

    Task<NaechsteSchritte> WiederherstellenAsync(Guid datei, CancellationToken abbruch = default);

    /// <summary>Lesbare Dateien, deren Name oder Inhalt passt (<see cref="Dateitext"/>); <c>null</c> = die Anwendung bietet hier keine Suche an.</summary>
    Task<IReadOnlyList<Ablagetreffer>?> SuchenAsync(string text, CancellationToken abbruch = default) => Task.FromResult<IReadOnlyList<Ablagetreffer>?>(null);

    /// <summary>Gültige Links nach außen.</summary>
    Task<IReadOnlyList<Ablagefreigabe>> FreigabenAsync(Guid datei, CancellationToken abbruch = default) => Task.FromResult<IReadOnlyList<Ablagefreigabe>>([]);

    /// <summary>Legt einen Link nach außen an und liefert seine vollständige Adresse. Sie wird nur jetzt gezeigt; speichern soll die Anwendung nur den Hash.</summary>
    Task<string> FreigebenAsync(Guid datei, DateOnly bis, CancellationToken abbruch = default) => throw new FachlicherFehler("KEINE_FREIGABE", "Links nach außen gibt es hier nicht.");

    Task<NaechsteSchritte> FreigabeWiderrufenAsync(Guid freigabe, CancellationToken abbruch = default) => throw new FachlicherFehler("KEINE_FREIGABE", "Links nach außen gibt es hier nicht.");
}
