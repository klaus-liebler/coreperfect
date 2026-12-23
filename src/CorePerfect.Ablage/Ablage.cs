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
}

public sealed record Ablageziel(Guid Id, string Pfad);

/// <param name="Am">Zeitpunkt der letzten Version.</param>
/// <param name="GeloeschtAm">Liegt seitdem im Papierkorb.</param>
public sealed record Ablagezeile(Guid Id, string Name, int Version, long Groesse, string Von, DateTimeOffset Am, DateTimeOffset? GeloeschtAm = null);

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
}
