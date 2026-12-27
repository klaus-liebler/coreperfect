using System.Globalization;
using System.Text;

namespace CorePerfect.Kalender;

/// <summary>Termin für eine Kalenderdatei. <c>Kennung</c> bleibt über Änderungen gleich, sonst steht der Termin nach dem Abruf doppelt im Kalender.</summary>
public sealed record Kalendertermin
{
    private Kalendertermin(string kennung, string titel) => (Kennung, Titel) = (kennung, titel);

    public string Kennung { get; }

    public string Titel { get; }

    public DateTimeOffset? Beginn { get; private init; }

    public DateTimeOffset? Ende { get; private init; }

    public DateOnly? Von { get; private init; }

    public DateOnly? Bis { get; private init; }

    public string? Ort { get; init; }

    /// <summary>Reiner Text, Zeilenumbrüche erlaubt.</summary>
    public string? Beschreibung { get; init; }

    /// <summary>Abgesagtes bleibt im Abo stehen und wird als abgesagt gemeldet.</summary>
    public bool Abgesagt { get; init; }

    /// <summary>Steht der Termin fest (<c>true</c>) oder ist er nur vorgemerkt (<c>false</c>)? Leer = keine Angabe. Abgesagt geht vor.</summary>
    public bool? Fest { get; init; }

    public static Kalendertermin Um(string kennung, string titel, DateTimeOffset beginn, DateTimeOffset ende) => new(kennung, titel) { Beginn = beginn, Ende = ende };

    /// <param name="kennung">Bleibt über Änderungen gleich.</param>
    /// <param name="titel">Anzeige im Kalender.</param>
    /// <param name="von">Erster Tag.</param>
    /// <param name="bis">Letzter Tag, einschließlich.</param>
    public static Kalendertermin Ganztaegig(string kennung, string titel, DateOnly von, DateOnly bis) => new(kennung, titel) { Von = von, Bis = bis };
}

/// <param name="Produkt">Herkunft der Datei, z. B. „-//Anwendung//Kalender//DE“.</param>
/// <param name="Name">Name des Kalenders in der App.</param>
/// <param name="Zeitzone">IANA-Kennung für die Anzeige; die Zeiten selbst stehen in UTC.</param>
/// <param name="Abrufabstand">So oft soll ein Abo neu abgerufen werden.</param>
public sealed record Kalenderkopf(string Produkt, string? Name = null, string? Zeitzone = null, TimeSpan? Abrufabstand = null);

/// <summary>Schreibt Kalenderdateien (iCalendar, RFC 5545) für Download und Abo.</summary>
public static class Kalenderausgabe
{
    private const int HoechstensOktette = 75;

    /// <summary>Termine in der übergebenen Reihenfolge.</summary>
    public static string Erzeugen(Kalenderkopf kopf, IEnumerable<Kalendertermin> termine, DateTimeOffset jetzt)
    {
        ArgumentNullException.ThrowIfNull(kopf);
        ArgumentNullException.ThrowIfNull(termine);
        var sb = new StringBuilder();
        Zeile(sb, "BEGIN:VCALENDAR");
        Zeile(sb, "VERSION:2.0");
        Zeile(sb, "PRODID:" + Text(kopf.Produkt));
        Zeile(sb, "CALSCALE:GREGORIAN");
        Zeile(sb, "METHOD:PUBLISH");
        Wenn(sb, "X-WR-CALNAME:", kopf.Name);
        Wenn(sb, "X-WR-TIMEZONE:", kopf.Zeitzone);
        if (kopf.Abrufabstand is { } abstand)
        {
            var dauer = System.Xml.XmlConvert.ToString(abstand);
            Zeile(sb, "REFRESH-INTERVAL;VALUE=DURATION:" + dauer);
            Zeile(sb, "X-PUBLISHED-TTL:" + dauer);
        }

        foreach (var t in termine)
        {
            Zeile(sb, "BEGIN:VEVENT");
            Zeile(sb, "UID:" + Text(t.Kennung));
            Zeile(sb, "DTSTAMP:" + Utc(jetzt));
            if (t.Beginn is { } beginn)
            {
                Zeile(sb, "DTSTART:" + Utc(beginn));
                Zeile(sb, "DTEND:" + Utc(t.Ende!.Value));
            }
            else
            {
                Zeile(sb, "DTSTART;VALUE=DATE:" + Tag(t.Von!.Value));
                Zeile(sb, "DTEND;VALUE=DATE:" + Tag(t.Bis!.Value.AddDays(1)));   // DTEND zählt nicht mit
            }

            Zeile(sb, "SUMMARY:" + Text(t.Titel));
            Wenn(sb, "LOCATION:", t.Ort);
            Wenn(sb, "DESCRIPTION:", t.Beschreibung);
            if (t.Abgesagt || t.Fest is not null)
            {
                Zeile(sb, "STATUS:" + (t.Abgesagt ? "CANCELLED" : t.Fest == true ? "CONFIRMED" : "TENTATIVE"));
            }

            Zeile(sb, "END:VEVENT");
        }

        Zeile(sb, "END:VCALENDAR");
        return sb.ToString();
    }

    private static void Wenn(StringBuilder sb, string feld, string? wert)
    {
        if (!string.IsNullOrWhiteSpace(wert))
        {
            Zeile(sb, feld + Text(wert));
        }
    }

    private static string Utc(DateTimeOffset z) => z.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string Tag(DateOnly d) => d.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private static string Text(string s) => s.ReplaceLineEndings("\n").Replace("\\", "\\\\", StringComparison.Ordinal).Replace(";", "\\;", StringComparison.Ordinal)
        .Replace(",", "\\,", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    /// <summary>Faltet nach höchstens 75 Oktetten (UTF-8), nie mitten in einem Zeichen.</summary>
    private static void Zeile(StringBuilder sb, string zeile)
    {
        var oktette = 0;
        foreach (var r in zeile.EnumerateRunes())
        {
            if (oktette + r.Utf8SequenceLength > HoechstensOktette)
            {
                sb.Append("\r\n ");
                oktette = 1;
            }

            sb.Append(r.ToString());
            oktette += r.Utf8SequenceLength;
        }

        sb.Append("\r\n");
    }
}
