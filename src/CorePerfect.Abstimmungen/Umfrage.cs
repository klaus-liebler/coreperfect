using System.ComponentModel;
using CorePerfect.Ablauf;

namespace CorePerfect.Abstimmungen;

public enum Umfrageart
{
    [Description("Termin finden")]
    Termin,
    [Description("Eine Antwort wählen")]
    Auswahl,
    [Description("Mehrere Antworten wählen")]
    Mehrfach,
}

/// <summary>„Vielleicht“ gibt es nur bei der Terminfindung („wenn es sein muss“).</summary>
public enum Umfragewahl
{
    Ja,
    Vielleicht,
    Nein,
}

/// <param name="Kreis">Wer gefragt wird, eine Kennung aus <see cref="Umfragenuebersicht.Kreise"/>.</param>
/// <param name="Titel">Die Frage.</param>
/// <param name="Beschreibung">Mehr dazu, freiwillig.</param>
/// <param name="Art">Termin, eine oder mehrere Antworten.</param>
/// <param name="Anonym">Niemand sieht, wer was geantwortet hat, auch nicht die fragende Person.</param>
/// <param name="Frist">Letzter Tag zum Antworten.</param>
/// <param name="Antworten">Bei <see cref="Umfrageart.Termin"/> leer.</param>
/// <param name="Termine">Nur bei <see cref="Umfrageart.Termin"/>, in Ortszeit.</param>
public sealed record Umfrageentwurf(Guid Kreis, string Titel, string? Beschreibung, Umfrageart Art, bool Anonym, DateOnly Frist, IReadOnlyList<string> Antworten, IReadOnlyList<DateTime> Termine);

/// <summary>Wählbare Antwort: ein Text oder ein Zeitpunkt.</summary>
public sealed record Umfrageoption(Guid Id, string? Text, DateTime? Termin);

/// <param name="Option">Antwort.</param>
/// <param name="Ja">Zahl der Zusagen oder Stimmen.</param>
/// <param name="Vielleicht">Nur bei der Terminfindung.</param>
/// <param name="Nein">Bei der Terminfindung und bei mehreren Antworten.</param>
/// <param name="Namen">Wer was gesagt hat; leer, wenn die Person das nicht sehen darf.</param>
public sealed record Umfragestand(Umfrageoption Option, int Ja, int Vielleicht, int Nein, IReadOnlyList<(string Name, Umfragewahl Wahl)> Namen);

/// <summary>Für wen die angemeldete Person antworten darf, mit der bisherigen Antwort. Bei anonymen Umfragen ist nur bekannt, dass geantwortet wurde.</summary>
public sealed record Umfrageperson(Guid Id, string Name, bool Ich, bool Beantwortet, IReadOnlyDictionary<Guid, Umfragewahl> Antworten);

/// <param name="Fehlt">Eigene Antwort oder die für ein Kind steht noch aus.</param>
/// <param name="Gefragt">Zahl der Gefragten, nur solange die Umfrage läuft.</param>
public sealed record Umfragezeile(Guid Id, string Titel, string Kreis, Umfrageart Art, bool Anonym, DateOnly Frist, bool Beendet, bool Fehlt, int Antworten, int? Gefragt, string Von);

/// <param name="Ergebnis">Leer, solange es nicht zu sehen ist; <paramref name="Hinweis"/> sagt, warum.</param>
/// <param name="Offen">Wer noch nicht geantwortet hat; nur für die Leitung.</param>
/// <param name="Festgelegt">Der Termin, für den sich die Leitung entschieden hat.</param>
/// <param name="Geheim">Bei anonymen Umfragen: Antworten nur über den geheimen Stimmzettel (WK-1121). Ohne Angabe laufen sie über die angemeldete Verbindung.</param>
public sealed record Umfrageansicht(Umfragezeile Kopf, string? Beschreibung, IReadOnlyList<Umfrageoption> Optionen, IReadOnlyList<Umfrageperson> Personen, IReadOnlyList<Umfragestand> Ergebnis, string? Hinweis,
    IReadOnlyList<string> Offen, Guid? Festgelegt, bool Leiten, Geheimstimme? Geheim = null)
{
    /// <summary>Gefragte ohne eigenen Zugang, für die die Leitung eintragen darf, was sie mündlich oder auf Papier gesagt haben; bei anonymen Umfragen leer.</summary>
    public IReadOnlyList<Umfrageperson> OhneZugang { get; init; } = [];
}

/// <param name="Schluessel">Öffentlicher Schlüssel der Umfrage.</param>
/// <param name="Adresse">Nimmt die Antworten ohne Anmeldung an.</param>
public sealed record Geheimstimme(byte[] Schluessel, string Adresse);

/// <param name="Kreise">Wen die Person fragen darf; leer = sie darf keine Umfrage anlegen.</param>
public sealed record Umfragenuebersicht(IReadOnlyList<Umfragezeile> Zeilen, IReadOnlyList<Umfragekreis> Kreise);

/// <param name="Personen">Zahl der Gefragten; darunter ist eine anonyme Umfrage unter Umständen nicht möglich.</param>
public sealed record Umfragekreis(Guid Id, string Name, int Personen);

/// <summary>Speicher und Rechte in der Anwendung (WK-1120). Jede Methode prüft die Rechte der angemeldeten Person.</summary>
public interface IUmfragequelle
{
    Task<Umfragenuebersicht> UmfragenAsync(CancellationToken abbruch = default);

    Task<Umfrageansicht> UmfrageAsync(Guid id, CancellationToken abbruch = default);

    Task<NaechsteSchritte> UmfrageAnlegenAsync(Umfrageentwurf entwurf, CancellationToken abbruch = default);

    /// <summary>Antwort für sich oder ein Kind; nicht anonyme lassen sich bis zur Frist ändern.</summary>
    Task<NaechsteSchritte> UmfrageBeantwortenAsync(Guid id, Guid person, IReadOnlyDictionary<Guid, Umfragewahl> antworten, CancellationToken abbruch = default);

    /// <summary>Unterschreibt bei einer anonymen Umfrage den verdeckten Wert für sich oder ein Kind, höchstens einen je Person (WK-1121). Nötig, sobald <see cref="Umfrageansicht.Geheim"/> gesetzt ist.</summary>
    Task<byte[]> StimmzettelAusgebenAsync(Guid id, Guid person, byte[] verdeckt, CancellationToken abbruch = default) => throw new NotSupportedException();

    /// <summary>Vor der Frist beenden; bei der Terminfindung auch danach den Termin festlegen. Alle Gefragten erfahren den Termin.</summary>
    Task<NaechsteSchritte> UmfrageBeendenAsync(Guid id, Guid? termin, CancellationToken abbruch = default);

    Task<NaechsteSchritte> UmfrageEntfernenAsync(Guid id, CancellationToken abbruch = default);
}

/// <summary>Regeln für Umfragen und Terminfindung (WK-1120). Verbindliche Abstimmungen und Wahlen sind etwas anderes: dafür <see cref="Mehrheitsregel"/>.</summary>
public static class Umfrageregeln
{
    /// <summary>Darunter verrät schon die Zahl, wer was geantwortet hat.</summary>
    public const int MindestensAnonym = 5;

    public const int HoechstensOptionen = 20, HoechstlaengeTitel = 200, HoechstlaengeAntwort = 200, HoechstlaengeBeschreibung = 2000, HoechstensTage = 365;

    /// <summary>Prüft und bereinigt: ohne leere und doppelte Antworten, Termine in zeitlicher Reihenfolge.</summary>
    /// <param name="e">Eingaben.</param>
    /// <param name="jetzt">Ortszeit.</param>
    /// <param name="gefragte">Zahl der Gefragten.</param>
    public static Umfrageentwurf Pruefen(Umfrageentwurf e, DateTime jetzt, int gefragte)
    {
        ArgumentNullException.ThrowIfNull(e);
        var titel = e.Titel?.Trim() ?? string.Empty;
        var beschreibung = string.IsNullOrWhiteSpace(e.Beschreibung) ? null : e.Beschreibung.ReplaceLineEndings("\n").Trim();
        if (titel.Length is 0 or > HoechstlaengeTitel || beschreibung?.Length > HoechstlaengeBeschreibung || !Enum.IsDefined(e.Art))
        {
            throw new FachlicherFehler("UMFRAGE_UNVOLLSTAENDIG", "Bitte eine Frage angeben.");
        }

        var heute = DateOnly.FromDateTime(jetzt);
        if (e.Frist < heute || e.Frist > heute.AddDays(HoechstensTage))
        {
            throw new FachlicherFehler("FRIST_UNGUELTIG", "Die Frist liegt zwischen heute und in einem Jahr.");
        }

        var termin = e.Art == Umfrageart.Termin;
        var antworten = termin ? [] : (e.Antworten ?? []).Select(a => a?.Trim() ?? string.Empty).Where(a => a.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();
        var termine = termin ? (e.Termine ?? []).Distinct().Order().ToList() : [];
        if (antworten.Count + termine.Count is < 2 or > HoechstensOptionen || antworten.Any(a => a.Length > HoechstlaengeAntwort))
        {
            throw new FachlicherFehler("OPTIONEN_FEHLEN", termin ? "Bitte 2 bis 20 verschiedene Termine vorschlagen." : "Bitte 2 bis 20 verschiedene Antworten angeben.");
        }

        if (termine.Any(t => t <= jetzt) || (termine.Count > 0 && DateOnly.FromDateTime(termine[0]) < e.Frist))
        {
            throw new FachlicherFehler("TERMIN_VOR_FRIST", "Alle Termine müssen nach der Frist liegen, sonst kommt das Ergebnis zu spät.");
        }

        if (e.Anonym && termin)
        {
            throw new FachlicherFehler("TERMIN_ANONYM", "Eine Terminfindung geht nicht anonym: Es muss zu sehen sein, wer wann kann.");
        }

        if (e.Anonym && gefragte < MindestensAnonym)
        {
            throw new FachlicherFehler("ZU_WENIGE", "Anonym geht erst ab 5 Gefragten, sonst verrät das Ergebnis, wer was geantwortet hat.");
        }

        return e with { Titel = titel, Beschreibung = beschreibung, Antworten = antworten, Termine = termine };
    }

    /// <summary>Ergänzt eine Antwort um ein Nein für alles Ausgelassene, wo „keine davon“ eine Antwort ist; wirft bei unpassenden Angaben.</summary>
    public static IReadOnlyDictionary<Guid, Umfragewahl> Antwort(Umfrageart art, IReadOnlyCollection<Guid> optionen, IReadOnlyDictionary<Guid, Umfragewahl> antworten)
    {
        ArgumentNullException.ThrowIfNull(optionen);
        ArgumentNullException.ThrowIfNull(antworten);
        var ja = antworten.Where(a => a.Value == Umfragewahl.Ja).Select(a => a.Key).ToList();
        if (antworten.Keys.Any(k => !optionen.Contains(k)) || antworten.Values.Any(v => !Enum.IsDefined(v) || (v == Umfragewahl.Vielleicht && art != Umfrageart.Termin)) || (art == Umfrageart.Auswahl && ja.Count != 1))
        {
            throw new FachlicherFehler("ANTWORT_UNGUELTIG", art == Umfrageart.Auswahl ? "Bitte genau eine Antwort wählen." : "Diese Antwort passt nicht zur Umfrage.");
        }

        if (art == Umfrageart.Termin && antworten.Count < optionen.Count)
        {
            throw new FachlicherFehler("ANTWORT_UNVOLLSTAENDIG", "Bitte zu jedem Termin etwas sagen.");
        }

        return art == Umfrageart.Auswahl ? new Dictionary<Guid, Umfragewahl> { [ja[0]] = Umfragewahl.Ja } : optionen.ToDictionary(o => o, o => antworten.GetValueOrDefault(o, Umfragewahl.Nein));
    }

    /// <summary>
    /// Was vorne liegt: die meisten Zusagen, dann die wenigsten Absagen. Bei Gleichstand alle; ohne eine einzige Zusage keines. Entscheiden muss ein Mensch.
    /// </summary>
    public static IReadOnlySet<Guid> Vorne(IReadOnlyCollection<Umfragestand> ergebnis)
    {
        ArgumentNullException.ThrowIfNull(ergebnis);
        return ergebnis.Where(s => s.Ja > 0).GroupBy(s => (s.Ja, s.Nein)).OrderByDescending(g => g.Key.Ja).ThenBy(g => g.Key.Nein).FirstOrDefault()?.Select(s => s.Option.Id).ToHashSet() ?? [];
    }
}
