using System.Globalization;

namespace CorePerfect.Zahlungen;

/// <summary>IBAN und Gläubiger-ID prüfen (ISO 13616, Prüfziffern nach ISO 7064, Modulo 97) und lesbar oder verdeckt anzeigen.</summary>
public static class Iban
{
    private static readonly Dictionary<string, int> Laengen = new(StringComparer.Ordinal)
    {
        ["DE"] = 22, ["AT"] = 20, ["CH"] = 21, ["NL"] = 18, ["BE"] = 16, ["FR"] = 27, ["IT"] = 27, ["ES"] = 24, ["PL"] = 28, ["LU"] = 20, ["DK"] = 18,
    };

    /// <summary>Ohne Leer- und Trennzeichen, in Großbuchstaben: so wird gespeichert und verglichen.</summary>
    public static string Normalisieren(string? eingabe) => new string((eingabe ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    /// <summary><c>null</c> bei gültiger IBAN, sonst eine verständliche Begründung.</summary>
    public static string? Fehler(string? eingabe)
    {
        var s = Normalisieren(eingabe);
        if (s.Length is < 15 or > 34 || !s.All(char.IsAsciiLetterOrDigit) || !char.IsAsciiLetter(s[0]) || !char.IsAsciiLetter(s[1]) || !char.IsAsciiDigit(s[2]) || !char.IsAsciiDigit(s[3]))
        {
            return "Eine IBAN beginnt mit dem Ländercode und zwei Prüfziffern, z. B. DE12 3456 …";
        }

        if (Laengen.TryGetValue(s[..2], out var laenge) && s.Length != laenge)
        {
            return $"Eine IBAN aus {s[..2]} hat {laenge} Zeichen, eingegeben wurden {s.Length}.";
        }

        if (s.StartsWith("DE", StringComparison.Ordinal) && !s.Skip(2).All(char.IsAsciiDigit))
        {
            return "Eine deutsche IBAN enthält nach „DE“ nur Ziffern.";
        }

        return Rest(s[4..] + s[..4]) == 1 ? null : "Die Prüfziffer passt nicht. Bitte die IBAN vergleichen (Zahlendreher?).";
    }

    public static bool Gueltig(string? iban) => Fehler(iban) is null;

    /// <summary>Gläubiger-ID, z. B. DE98ZZZ09999999999; die Geschäftsbereichskennung (Stellen 5 bis 7) zählt bei der Prüfziffer nicht mit.</summary>
    public static bool GlaeubigerIdGueltig(string? id)
    {
        var s = Normalisieren(id);
        return s.Length is >= 8 and <= 35 && s.All(char.IsAsciiLetterOrDigit) && (!s.StartsWith("DE", StringComparison.Ordinal) || s.Length == 18) && Rest(s[7..] + s[..4]) == 1;
    }

    /// <summary>In Vierergruppen: DE12 3456 7890 …</summary>
    public static string Lesbar(string? iban) => string.Join(' ', Normalisieren(iban).Chunk(4).Select(c => new string(c)));

    /// <summary>Nur Land und letzte vier Stellen, für Listen, Mails und Protokoll: DE… 3000.</summary>
    public static string Verdeckt(string? iban)
    {
        var s = Normalisieren(iban);
        return s.Length < 8 ? "…" : $"{s[..2]}… {s[^4..]}";
    }

    /// <summary>Gültige deutsche IBAN aus Bankleitzahl und Kontonummer, für Testdaten.</summary>
    public static string AusBlzUndKonto(string blz, string konto)
    {
        ArgumentNullException.ThrowIfNull(blz);
        ArgumentNullException.ThrowIfNull(konto);
        var bban = blz.PadLeft(8, '0') + konto.PadLeft(10, '0');
        return string.Create(CultureInfo.InvariantCulture, $"DE{98 - Rest(bban + "DE00"):00}{bban}");
    }

    private static int Rest(string s) => s.Aggregate(0, (rest, c) => char.IsAsciiDigit(c) ? ((rest * 10) + (c - '0')) % 97 : ((rest * 100) + (c - 'A' + 10)) % 97);
}
