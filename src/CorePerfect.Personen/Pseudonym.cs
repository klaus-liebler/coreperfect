using System.Security.Cryptography;

namespace CorePerfect.Personen;

/// <summary>
/// Kurze Kennung für Protokoll und Log (WK-1205): die ersten 10 Hex-Zeichen des SHA-256-Werts der ganzen Id. Ein Stück der Id selbst taugt nicht: Der Anfang
/// einer UUIDv7 ist nur die Uhrzeit und bei gleichzeitig angelegten Personen gleich. Zum Lesen gedacht, eindeutig ist nur die Id.
/// </summary>
public static class Pseudonym
{
    /// <summary>Länge in Hex-Zeichen (40 Bit).</summary>
    public const int Laenge = 10;

    /// <summary>Kennung einer Id, z. B. „3f9a0c17be“.</summary>
    public static string Kurz(Guid id)
    {
        Span<byte> daten = stackalloc byte[16];
        id.TryWriteBytes(daten, bigEndian: true, out _);
        return Kennung(daten);
    }

    /// <summary>Kennung für einen Zweck, z. B. einen Anbieter: je Zweck eine andere, damit sich Personen nicht über Zwecke hinweg verknüpfen lassen.</summary>
    public static string Kurz(Guid id, Guid zweck)
    {
        Span<byte> daten = stackalloc byte[32];
        id.TryWriteBytes(daten[..16], bigEndian: true, out _);
        zweck.TryWriteBytes(daten[16..], bigEndian: true, out _);
        return Kennung(daten);
    }

    /// <summary>„Person 3f9a0c17be“.</summary>
    public static string Person(Guid id) => $"Person {Kurz(id)}";

    private static string Kennung(ReadOnlySpan<byte> daten)
    {
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(daten, hash);
        return Convert.ToHexStringLower(hash[..(Laenge / 2)]);
    }
}
