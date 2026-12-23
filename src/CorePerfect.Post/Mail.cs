using System.Net;

namespace CorePerfect.Post;

/// <param name="Umleitung">Testmodus: Jede Mail geht an diese eine Adresse; leer = an die Empfänger.</param>
/// <param name="AntwortAn">Antwortadresse (Reply-To) aller Mails; leer = keine.</param>
public sealed record Mailoptionen(string? Umleitung, string? AntwortAn);

/// <summary>Fertige Mail für einen Versandweg.</summary>
public sealed record Mail(Guid Id, string An, string Betreff, string Text, string? AntwortAn, string? Html = null)
{
    public IReadOnlyList<Mailbild> Bilder { get; init; } = [];
}

/// <summary>Port für den technischen Versand, z. B. SMTP. Bekommt nur, was <see cref="MailZustellung"/> freigibt.</summary>
public interface IMailversand
{
    string Name { get; }

    /// <summary>Wirft, wenn die Mail nicht angenommen wurde; der Postausgang versucht es dann später noch einmal.</summary>
    Task SendenAsync(Mail mail, CancellationToken abbruch = default);
}

public enum Mailbetriebsart
{
    /// <summary>Es geht nichts hinaus.</summary>
    Scheinbar,

    /// <summary>Testmodus: Alles geht an die Umleitungsadresse.</summary>
    Umgeleitet,

    Echt,
}

/// <summary>Wie Mails gerade hinausgehen, für die Anzeige im Postausgang; ohne Adressen.</summary>
public sealed record Mailbetrieb(Mailbetriebsart Art, string? Hinweis = null);

/// <summary>
/// Einziger Weg vom Postausgang zu einem echten Versand. Umleitung und Antwortadresse gelten deshalb für jeden Anbieter gleich. Der Postausgang behält die
/// eigentliche Adresse.
/// </summary>
public sealed class MailZustellung(IMailversand versand, Mailoptionen optionen) : IZustellung
{
    public string Name => versand.Name;

    public IReadOnlyList<Zustellweg> Wege => [Zustellweg.Mail];

    public async Task<Zustellergebnis> ZustellenAsync(Sendung sendung, CancellationToken abbruch = default)
    {
        ArgumentNullException.ThrowIfNull(sendung);
        await versand.SendenAsync(Aufbereiten(sendung), abbruch);
        return new(true, optionen.Umleitung is null ? null : "Testmodus: an die Umleitungsadresse");
    }

    private Mail Aufbereiten(Sendung s)
    {
        if (optionen.Umleitung is not { } umleitung)
        {
            return new(s.Id, s.Adresse!, s.Betreff, s.Text, optionen.AntwortAn, s.Html) { Bilder = s.Bilder };
        }

        string[] kopf = ["TESTMODUS: Diese Mail wurde umgeleitet.", $"Eigentlich an: {s.Adresse} ({s.Empfaengerkennung})", $"Anlass: {s.Anlass}"];
        return new(s.Id, umleitung, $"[Test → {s.Empfaengerkennung}] {s.Betreff}", $"{string.Join('\n', kopf)}\n----------------------------------------\n\n{s.Text}", optionen.AntwortAn,
            s.Html is null ? null : $"<p>{string.Join("<br>", kopf.Select(WebUtility.HtmlEncode))}</p><hr>{s.Html}") { Bilder = s.Bilder };
    }
}
