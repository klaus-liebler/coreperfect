using System.Security.Cryptography;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;

namespace CorePerfect.Stimmgeheimnis;

/// <summary>Schlüsselpaar einer Abstimmung.</summary>
/// <param name="Geheim">PKCS#8. Nur verschlüsselt speichern und mit dem Ende der Abstimmung löschen, dann kann niemand mehr Berechtigungen nachmachen.</param>
/// <param name="Oeffentlich">SubjectPublicKeyInfo. Für das Handy und für die Nachzählung.</param>
public sealed record Stimmschluessel(byte[] Geheim, byte[] Oeffentlich);

/// <summary>
/// Verdeckte Unterschrift nach RFC 9474, Variante RSABSSA-SHA384-PSS-Deterministic (WK-1121). Das Handy würfelt eine Nummer und schickt sie verdeckt; der Server
/// unterschreibt, ohne sie zu sehen. Später kommt die Nummer aufgedeckt mit der Stimme zurück: Die Unterschrift beweist die Berechtigung, verrät aber nicht, wem
/// sie ausgestellt wurde. Die Variante ohne Zusatzzufall genügt, weil die Nummer selbst 32 zufällige Byte hat (RFC 9474, 7.3).
/// </summary>
public static class VerdeckteUnterschrift
{
    public const int Nummernlaenge = 32;

    private const int Schluesselbits = 3072;

    /// <summary>Höchste Länge eines verdeckten Werts oder einer Unterschrift; für Eingangsprüfungen.</summary>
    public const int Unterschriftslaenge = Schluesselbits / 8;

    /// <summary>Ein neues Paar je Abstimmung: So gilt eine Berechtigung nur für diese eine.</summary>
    public static Stimmschluessel Erzeugen()
    {
        using var rsa = RSA.Create(Schluesselbits);
        return new(rsa.ExportPkcs8PrivateKey(), rsa.ExportSubjectPublicKeyInfo());
    }

    /// <summary>
    /// Unterschreibt den verdeckten Wert (BlindSign). Vorher muss die Anwendung geprüft haben, dass die Person stimmberechtigt ist und noch keine Unterschrift hat.
    /// </summary>
    /// <exception cref="ArgumentException">Der Wert passt nicht zum Schlüssel.</exception>
    public static byte[] Unterschreiben(byte[] geheim, byte[] verdeckt)
    {
        ArgumentNullException.ThrowIfNull(verdeckt);
        var schluessel = (RsaPrivateCrtKeyParameters)PrivateKeyFactory.CreateKey(geheim);
        var laenge = (schluessel.Modulus.BitLength + 7) / 8;
        var wert = new Org.BouncyCastle.Math.BigInteger(1, verdeckt);
        if (verdeckt.Length != laenge || wert.SignValue == 0 || wert.CompareTo(schluessel.Modulus) >= 0)
        {
            throw new ArgumentException("Der verdeckte Wert passt nicht zum Schlüssel.", nameof(verdeckt));
        }

        // Rechnet mit zufälliger Blendung gegen Zeitmessung
        var rsa = new RsaBlindedEngine();
        rsa.Init(true, schluessel);
        var ergebnis = rsa.ProcessBlock(verdeckt, 0, laenge);

        // Ein Rechenfehler im CRT würde den geheimen Schlüssel verraten (RFC 9474, 4.3, Schritte 3 und 4)
        if (!new Org.BouncyCastle.Math.BigInteger(1, ergebnis).ModPow(schluessel.PublicExponent, schluessel.Modulus).Equals(wert))
        {
            throw new CryptographicException("Die Unterschrift ist fehlerhaft und wird nicht herausgegeben.");
        }

        var unterschrift = new byte[laenge];
        ergebnis.CopyTo(unterschrift, laenge - ergebnis.Length);
        return unterschrift;
    }

    /// <summary>Prüft Nummer und Unterschrift; falsche Längen gelten als ungültig.</summary>
    public static bool Gueltig(byte[] oeffentlich, byte[] nummer, byte[] unterschrift)
    {
        ArgumentNullException.ThrowIfNull(nummer);
        ArgumentNullException.ThrowIfNull(unterschrift);
        if (nummer.Length != Nummernlaenge)
        {
            return false;
        }

        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(oeffentlich, out _);
        return unterschrift.Length == rsa.KeySize / 8 && rsa.VerifyData(nummer, unterschrift, HashAlgorithmName.SHA384, RSASignaturePadding.Pss);
    }
}

/// <summary>Prüfcode aus der Nummer: Wer abgestimmt hat, findet ihn nach dem Ende in der Liste und weiß, dass die Stimme mitgezählt wurde. Aus dem Code folgt die Nummer nicht.</summary>
public static class Pruefcode
{
    // Ohne I, L, O und U: beim Vorlesen und Abtippen nicht zu verwechseln
    private const string Zeichen = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>Acht Zeichen, z. B. „7K2M-Q9XD“; das Handy rechnet ihn genauso aus (stimmzettel.js).</summary>
    public static string Aus(byte[] nummer)
    {
        var h = SHA256.HashData(nummer);
        var wert = ((ulong)h[0] << 32) | ((ulong)h[1] << 24) | ((ulong)h[2] << 16) | ((ulong)h[3] << 8) | h[4];
        var code = string.Create(8, wert, (z, w) =>
        {
            for (var i = 7; i >= 0; i--, w >>= 5)
            {
                z[i] = Zeichen[(int)(w & 31)];
            }
        });
        return $"{code[..4]}-{code[4..]}";
    }
}
