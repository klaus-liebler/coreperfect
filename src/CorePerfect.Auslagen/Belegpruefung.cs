using CorePerfect.Ablauf;
using CorePerfect.Ressourcen;

namespace CorePerfect.Auslagen;

/// <summary>Geprüfter Beleg: Art nach dem Inhalt, Fotos ohne Aufnahmeort und Gerät.</summary>
public sealed record Beleg(string Dateiname, string Medientyp, byte[] Inhalt);

public static class Belegpruefung
{
    public const int HoechstensBytes = 5 * 1024 * 1024;

    /// <summary>So viele Dateien je Auslage, z. B. Vorder- und Rückseite.</summary>
    public const int HoechstensDateien = 5;

    /// <summary>Prüft und bereinigt alle Belege einer Auslage; wirft einen <see cref="FachlicherFehler"/> mit dem Namen der Datei, die nicht passt.</summary>
    public static IReadOnlyList<Beleg> Pruefen(IReadOnlyList<Belegdatei> dateien)
    {
        ArgumentNullException.ThrowIfNull(dateien);
        return dateien.Count > HoechstensDateien ? throw new FachlicherFehler("ZU_VIELE_BELEGE", $"Bitte höchstens {HoechstensDateien} Dateien.") : [.. dateien.Select((d, i) => Pruefen(d, i + 1))];
    }

    private static Beleg Pruefen(Belegdatei datei, int nummer)
    {
        var name = Name(datei.Dateiname, nummer);
        if (datei.Inhalt.Length > HoechstensBytes)
        {
            throw new FachlicherFehler("BELEG_ZU_GROSS", $"„{name}“ ist größer als {HoechstensBytes / 1024 / 1024} MB.");
        }

        if (datei.Inhalt.AsSpan().StartsWith("%PDF-"u8))
        {
            return new(name, "application/pdf", datei.Inhalt);
        }

        var foto = Fotos.Bereinigen(datei.Inhalt) ?? throw new FachlicherFehler("BELEG_UNLESBAR", $"„{name}“ ist kein lesbares Foto (JPG, PNG) und kein PDF.");
        return new(name, foto[0] == 0xFF ? "image/jpeg" : "image/png", foto);
    }

    private static string Name(string? dateiname, int nummer)
    {
        var name = new string([.. (dateiname ?? "").Split('/', '\\')[^1].Where(c => !char.IsControl(c) && c != '"')]).Trim();
        return name.Length == 0 ? $"Beleg {nummer}" : name[^Math.Min(name.Length, 200)..];
    }
}
