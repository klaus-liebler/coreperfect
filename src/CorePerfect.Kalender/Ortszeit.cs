namespace CorePerfect.Kalender;

/// <summary>
/// Umrechnung zwischen gespeicherten Zeitpunkten (UTC) und der Ortszeit der Instanz (WK-809). „Dienstags 18:00“ bleibt über die Zeitumstellung 18:00,
/// wenn jeder Termin einzeln umgerechnet wird.
/// </summary>
public sealed class Ortszeit(TimeZoneInfo zone)
{
    public TimeZoneInfo Zone { get; } = zone ?? throw new ArgumentNullException(nameof(zone));

    /// <summary>Zeitzone nach IANA- oder Windows-Kennung; leer = Zeitzone des Servers. Eine unbekannte Kennung ist ein Fehler.</summary>
    public static Ortszeit Finden(string? kennung) => new(string.IsNullOrWhiteSpace(kennung) ? TimeZoneInfo.Local : TimeZoneInfo.FindSystemTimeZoneById(kennung.Trim()));

    /// <summary>Ortszeit ohne Kennzeichen.</summary>
    public DateTime Lokal(DateTimeOffset zeitpunkt) => TimeZoneInfo.ConvertTime(zeitpunkt, Zone).DateTime;

    public DateTime Jetzt(TimeProvider uhr)
    {
        ArgumentNullException.ThrowIfNull(uhr);
        return Lokal(uhr.GetUtcNow());
    }

    public DateOnly Heute(TimeProvider uhr) => DateOnly.FromDateTime(Jetzt(uhr));

    /// <summary>
    /// Ortszeit als Zeitpunkt. Was es bei der Umstellung im März nicht gibt (02:30), rückt eine Stunde vor; was es im Oktober zweimal gibt, meint die Normalzeit.
    /// </summary>
    public DateTimeOffset Zeitpunkt(DateTime ortszeit)
    {
        var lokal = DateTime.SpecifyKind(ortszeit, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(lokal))
        {
            lokal = lokal.AddHours(1);
        }

        return new(lokal, Zone.GetUtcOffset(lokal));
    }

    public DateTimeOffset Zeitpunkt(DateOnly tag, TimeOnly uhrzeit) => Zeitpunkt(tag.ToDateTime(uhrzeit));
}
