using CorePerfect.Ressourcen;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Ressourcen;

/// <summary>Zeile im Wochenplan.</summary>
/// <param name="Ebene">0 = eigenständig, 1 = Teil davon usw.</param>
/// <param name="Ziel">Adresse der Einzelansicht, ohne führenden Schrägstrich.</param>
public sealed record Planzeile(Guid Id, string Name, int Ebene = 0, string? Ziel = null);

/// <summary>Gemeldeter Mangel zur Anzeige.</summary>
/// <param name="Wo">Raum oder Gegenstand; leer auf dessen eigener Seite.</param>
/// <param name="Bilder">Adressen der Fotos, nur wenn die Person sie sehen darf.</param>
/// <param name="Kontakt">Für Rückfragen bei einer Meldung ohne Anmeldung, nur für Zuständige.</param>
public sealed record Mangelposten(Guid Id, string Text, Dringlichkeit Dringlichkeit, Mangelstatus Status, DateOnly Seit, string? Bemerkung = null, bool Gesperrt = false, string? Wo = null,
    string? WoZiel = null, IReadOnlyList<string>? Bilder = null, string? Kontakt = null);

/// <summary>Gewünschter nächster Schritt; ob er geht, prüft der Dienst des Systems mit <see cref="Mangelablauf.Hindernis"/>.</summary>
public sealed record Mangelschrittwunsch(Guid Id, Mangelstatus Nach, string? Bemerkung);

/// <param name="NichtBenutzen">Die meldende Person rät, das Gerät oder den Raum nicht zu benutzen.</param>
/// <param name="Fotos">Geprüftes JPEG oder PNG ohne Standort und Gerätedaten.</param>
/// <param name="Kontakt">Freiwillig bei Meldungen ohne Anmeldung.</param>
public sealed record Mangelentwurf(string Text, Dringlichkeit Dringlichkeit, bool NichtBenutzen, IReadOnlyList<byte[]> Fotos, string? Kontakt = null);

/// <param name="QrBild">Daten-URI des QR-Codes; er führt auf die öffentliche Seite des Objekts.</param>
/// <param name="Text">Zweite Zeile, z. B. Bezeichnung oder Ort.</param>
public sealed record Etikett(string Titel, string Text, string Code, string QrBild);

public sealed record Pruefposten(Guid Id, string Name, Pruefintervall Frist, DateOnly Faellig, Pruefzustand Zustand, Pruefergebnis? Letzte = null, string? Befund = null);

public sealed record Pruefeintrag(Guid Id, DateOnly Am, bool Bestanden, string Befund);

public sealed record Prueffristentwurf(string Name, Pruefintervall Frist);

/// <summary>Bezeichnungen der Stände in der Sprache der Oberfläche.</summary>
public static class Ressourcentexte
{
    public static string Text(Texte T, Dringlichkeit d) => d switch
    {
        Dringlichkeit.Hoch => T["dringend"],
        Dringlichkeit.Gefahr => T["Gefahr: jemand könnte sich verletzen"],
        _ => T["nicht eilig"],
    };

    public static string Text(Texte T, Mangelstatus s) => s switch
    {
        Mangelstatus.InArbeit => T["in Arbeit"],
        Mangelstatus.Weitergegeben => T["weitergegeben"],
        Mangelstatus.Behoben => T["behoben"],
        Mangelstatus.Abgelehnt => T["abgelehnt"],
        _ => T["gemeldet"],
    };

    /// <summary>Uhrzeit eines Eintrags an einem Tag; reicht er darüber hinaus, steht nur der Teil, der auf den Tag fällt.</summary>
    public static string Zeit(Texte T, Belegungseintrag e, DateOnly tag)
    {
        var (anfang, ende) = (tag.ToDateTime(TimeOnly.MinValue), tag.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return (e.Von <= anfang, e.Bis >= ende) switch
        {
            (true, true) => T["ganztags"],
            (true, false) => T["bis {0}", e.Bis.ToString("HH:mm")],
            (false, true) when e.Bis > ende => T["ab {0}", e.Von.ToString("HH:mm")],
            _ => $"{e.Von:HH:mm}–{e.Bis:HH:mm}",
        };
    }
}
