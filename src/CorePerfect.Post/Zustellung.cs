namespace CorePerfect.Post;

/// <summary>Weg einer Nachricht.</summary>
public enum Zustellweg
{
    Mail,
    Push,
}

public enum Zustellstand
{
    Wartet,
    Zugestellt,
    Fehlgeschlagen,

    /// <summary>Nur festgehalten, bewusst nie verschickt.</summary>
    Unterdrueckt,
}

public static class Zustellregel
{
    public const int HoechstVersuche = 5;

    /// <summary>Stand aus den Versuchen: zugestellt, sobald einer gelang; fehlgeschlagen nach <see cref="HoechstVersuche"/> Fehlschlägen oder einem endgültigen.</summary>
    public static Zustellstand Stand(int versuche, bool gelungen, bool endgueltig) => gelungen ? Zustellstand.Zugestellt
        : versuche >= HoechstVersuche || endgueltig ? Zustellstand.Fehlgeschlagen : Zustellstand.Wartet;
}

/// <summary>Gerät, auf dem eine Person Mitteilungen erlaubt hat: Adresse beim Push-Dienst und Schlüssel (base64url).</summary>
public sealed record Pushziel(string Endpunkt, string P256dh, string Auth);

/// <summary>Bild im Text einer Mail; <paramref name="Kennung"/> steht im HTML als <c>src="cid:Kennung"</c>.</summary>
public sealed record Mailbild(string Kennung, string Typ, byte[] Inhalt);

/// <summary>Eine Nachricht, wie der Postausgang der Anwendung sie zum Versand herausgibt.</summary>
/// <param name="Id">Id des Eintrags im Postausgang, bei jeder Wiederholung dieselbe.</param>
public sealed record Sendung(Guid Id, Zustellweg Weg, string Betreff, string Text, string Anlass)
{
    /// <summary>Mailadresse, wie sie beim Einstellen galt; leer bei Push.</summary>
    public string? Adresse { get; init; }

    /// <summary>Wen die Nachricht betrifft, ohne Namen (z. B. „Person 3fa9c1“), für den Testmodus.</summary>
    public string Empfaengerkennung { get; init; } = "unbekannt";

    /// <summary>Gerät bei Push; leer, wenn es inzwischen abgemeldet ist.</summary>
    public Pushziel? Geraet { get; init; }

    /// <summary>Seite, die eine Mitteilung beim Antippen öffnet (Pfad ohne führenden Schrägstrich).</summary>
    public string? Link { get; init; }

    /// <summary>Gestaltete Fassung einer Mail; <see cref="Text"/> bleibt für Programme ohne HTML dabei.</summary>
    public string? Html { get; init; }

    public IReadOnlyList<Mailbild> Bilder { get; init; } = [];

    /// <summary>Schaltflächen einer Mitteilung. Safari zeigt keine; deshalb muss dasselbe auch hinter <see cref="Link"/> gehen.</summary>
    public IReadOnlyList<Pushaktion> Aktionen { get; init; } = [];
}

/// <summary>Schaltfläche in einer Mitteilung, die ohne Öffnen der App antwortet (WK-1122).</summary>
/// <param name="Titel">Beschriftung, z. B. „Zusagen“.</param>
/// <param name="Adresse">Wohin der Service Worker die Antwort schickt (POST, Pfad ohne führenden Schrägstrich).</param>
/// <param name="Erledigt">Text der Bestätigung, z. B. „Zugesagt“.</param>
public sealed record Pushaktion(string Titel, string Adresse, string Erledigt);

/// <summary>Ergebnis eines Versuchs. Mit <paramref name="EmpfaengerWeg"/> gibt es keinen weiteren; ein Gerät meldet die Anwendung dann ab.</summary>
public sealed record Zustellergebnis(bool Erfolgreich, string? Bemerkung, bool EmpfaengerWeg = false);

/// <summary>Port zur Zustellung. Echte Adapter erst nach Prüfung; Entwicklung und Demo nehmen <see cref="ScheinbareZustellung"/> (WK-1105).</summary>
public interface IZustellung
{
    string Name { get; }

    /// <summary>Wofür der Adapter zuständig ist; andere Nachrichten bekommt er nicht.</summary>
    IReadOnlyList<Zustellweg> Wege { get; }

    Task<Zustellergebnis> ZustellenAsync(Sendung sendung, CancellationToken abbruch = default);
}

/// <summary>Die Tabellen des Postausgangs in der Anwendung. Sie stellt Nachrichten in derselben Transaktion ein wie ihre fachliche Änderung (WK-1104).</summary>
public interface IPostspeicher
{
    /// <summary>Was noch hinaus muss: nicht unterdrückt, Stand <see cref="Zustellstand.Wartet"/>, die ältesten zuerst.</summary>
    Task<IReadOnlyList<Sendung>> WartendeAsync(IReadOnlyList<Zustellweg> wege, int hoechstens, CancellationToken abbruch = default);

    /// <summary>Versuch festhalten und sofort speichern; bei <see cref="Zustellergebnis.EmpfaengerWeg"/> auch das Gerät abmelden.</summary>
    Task FesthaltenAsync(Sendung sendung, string kanal, Zustellergebnis ergebnis, CancellationToken abbruch = default);
}

public static class Versand
{
    /// <summary>Ein Durchlauf: alle wartenden Nachrichten, für die der Adapter zuständig ist; liefert die Zahl der Versuche.</summary>
    public static async Task<int> DurchlaufAsync(IPostspeicher speicher, IZustellung zustellung, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(speicher);
        ArgumentNullException.ThrowIfNull(zustellung);
        var wartend = await speicher.WartendeAsync(zustellung.Wege, 100, abbruch);
        foreach (var s in wartend)
        {
            Zustellergebnis ergebnis;
            try
            {
                ergebnis = s is { Weg: Zustellweg.Push, Geraet: null }
                    ? new(false, "Gerät ist abgemeldet", EmpfaengerWeg: true)
                    : await zustellung.ZustellenAsync(s, abbruch);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !abbruch.IsCancellationRequested)   // auch Zeitüberschreitung
            {
                ergebnis = new(false, ex.GetType().Name);   // die Meldung könnte Adressen enthalten
            }

            await speicher.FesthaltenAsync(s, zustellung.Name, ergebnis, abbruch);   // je Nachricht: ein Abbruch verschickt höchstens die laufende doppelt
        }

        return wartend.Count;
    }
}

/// <summary>
/// Zustellung ohne Versand für Entwicklung, Demo und Tests: Sie merkt sich die letzten Nachrichten. Adressen unter der reservierten Endung <c>.invalid</c>
/// kommen wie eine unbekannte Adresse zurück.
/// </summary>
/// <param name="wege">Wege, für die es keinen echten Adapter gibt.</param>
/// <param name="melden">Zum Protokollieren, ohne Personendaten.</param>
public sealed class ScheinbareZustellung(IReadOnlyList<Zustellweg> wege, Action<Sendung>? melden = null) : IZustellung
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<Sendung> zugestellt = new();

    public string Name => "Mock";

    public IReadOnlyList<Zustellweg> Wege => wege;

    public IReadOnlyCollection<Sendung> Zugestellt => zugestellt;

    public Task<Zustellergebnis> ZustellenAsync(Sendung sendung, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(sendung);
        if (sendung.Adresse?.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase) == true)
        {
            return Task.FromResult(new Zustellergebnis(false, "Adresse unbekannt, Mail kam zurück", EmpfaengerWeg: true));
        }

        zugestellt.Enqueue(sendung);
        while (zugestellt.Count > 200)
        {
            zugestellt.TryDequeue(out _);
        }

        melden?.Invoke(sendung);
        return Task.FromResult(new Zustellergebnis(true, "nicht versandt (Mock)"));
    }
}
