using System.Security.Cryptography;

namespace CorePerfect.Ressourcen;

/// <summary>
/// Kurzer öffentlicher Code eines Raums oder Gegenstands für das Etikett (<c>/o/{code}</c>). Zufällig statt fortlaufend, damit niemand den Bestand durchzählt;
/// er ist kein Geheimnis und gibt für sich keine Rechte.
/// </summary>
public static class Objektcode
{
    /// <summary>40 Bit; das System prüft vor dem Vergeben trotzdem, ob es ihn schon gibt.</summary>
    public const int Laenge = 8;

    private const string Zeichen = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";   // ohne 0/O und 1/I: abtippbar

    public static string Neu() => RandomNumberGenerator.GetString(Zeichen, Laenge);

    /// <summary>Wie abgetippt, auch klein geschrieben; <c>null</c> = kann kein Code sein.</summary>
    public static string? Lesen(string? eingabe) =>
        eingabe?.Trim().ToUpperInvariant() is { Length: Laenge } code && code.All(Zeichen.Contains) ? code : null;
}

/// <summary>Wer sich um einen Raum oder Gegenstand kümmert und Mängel gemeldet bekommt.</summary>
public static class Zustaendigkeit
{
    /// <summary>
    /// Die erste Stufe, in der jemand steht. Stufen vom Genauen zum Allgemeinen: das Objekt selbst, das Ganze, zu dem es gehört, sein Bereich oder seine Kategorie,
    /// dann eine Rolle. So bleibt keine Meldung liegen, nur weil am Objekt niemand eingetragen ist.
    /// </summary>
    public static IReadOnlyCollection<Guid> Erste(IEnumerable<IReadOnlyCollection<Guid>> stufen)
    {
        ArgumentNullException.ThrowIfNull(stufen);
        return stufen.FirstOrDefault(s => s.Count > 0) ?? [];
    }
}
