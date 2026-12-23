using System.Numerics;
using System.Security.Cryptography;

namespace CorePerfect.Stimmgeheimnis.Tests;

public sealed class VerdeckteUnterschriftTests
{
    private static readonly Stimmschluessel Schluessel = VerdeckteUnterschrift.Erzeugen();

    private static BigInteger Zahl(byte[] b) => new(b, isUnsigned: true, isBigEndian: true);

    private static byte[] Byte(BigInteger z, int laenge)
    {
        var kurz = z.ToByteArray(isUnsigned: true, isBigEndian: true);
        return [.. new byte[laenge - kurz.Length], .. kurz];
    }

    /// <summary>Schlüssel des RFC aus p, q und d.</summary>
    private static RSA Rfcschluessel()
    {
        var (p, q, d) = (Zahl(Rfc9474.P), Zahl(Rfc9474.Q), Zahl(Rfc9474.D));
        var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters
        {
            Modulus = Byte(p * q, 512), Exponent = [1, 0, 1], D = Byte(d, 512), P = Rfc9474.P, Q = Rfc9474.Q,
            DP = Byte(d % (p - 1), 256), DQ = Byte(d % (q - 1), 256), InverseQ = Byte(BigInteger.ModPow(q, p - 2, p), 256),
        });
        return rsa;
    }

    [Fact]
    public void Unterschreibt_wie_der_Pruefwert_im_Rfc()
    {
        using var rsa = Rfcschluessel();
        VerdeckteUnterschrift.Unterschreiben(rsa.ExportPkcs8PrivateKey(), Rfc9474.Verdeckt).ShouldBe(Rfc9474.VerdeckteUnterschrift);

        // Aufgedeckt ist es eine gewöhnliche PSS-Unterschrift über die Nachricht
        var n = Zahl(Rfc9474.P) * Zahl(Rfc9474.Q);
        Byte(Zahl(Rfc9474.VerdeckteUnterschrift) * Zahl(Rfc9474.Kehrwert) % n, 512).ShouldBe(Rfc9474.Unterschrift);
        rsa.VerifyData(Rfc9474.Nachricht, Rfc9474.Unterschrift, HashAlgorithmName.SHA384, RSASignaturePadding.Pss).ShouldBeTrue();
    }

    [Fact]
    public void Gueltig_ist_nur_die_eigene_Nummer_mit_dem_eigenen_Schluessel()
    {
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(Schluessel.Geheim, out _);
        var nummer = RandomNumberGenerator.GetBytes(VerdeckteUnterschrift.Nummernlaenge);
        var unterschrift = rsa.SignData(nummer, HashAlgorithmName.SHA384, RSASignaturePadding.Pss);
        unterschrift.Length.ShouldBe(VerdeckteUnterschrift.Unterschriftslaenge);

        VerdeckteUnterschrift.Gueltig(Schluessel.Oeffentlich, nummer, unterschrift).ShouldBeTrue();
        VerdeckteUnterschrift.Gueltig(Schluessel.Oeffentlich, RandomNumberGenerator.GetBytes(32), unterschrift).ShouldBeFalse();
        VerdeckteUnterschrift.Gueltig(Schluessel.Oeffentlich, nummer[..31], unterschrift).ShouldBeFalse();
        VerdeckteUnterschrift.Gueltig(Schluessel.Oeffentlich, nummer, unterschrift[..^1]).ShouldBeFalse();
        VerdeckteUnterschrift.Gueltig(Schluessel.Oeffentlich, nummer, []).ShouldBeFalse();
        VerdeckteUnterschrift.Gueltig(VerdeckteUnterschrift.Erzeugen().Oeffentlich, nummer, unterschrift).ShouldBeFalse();
    }

    [Fact]
    public void Unpassende_Werte_werden_nicht_unterschrieben()
    {
        foreach (var wert in new[] { [], new byte[384], new byte[383], Enumerable.Repeat((byte)255, 384).ToArray() })
        {
            Should.Throw<ArgumentException>(() => VerdeckteUnterschrift.Unterschreiben(Schluessel.Geheim, wert));
        }
    }

    [Fact]
    public void Verdecken_und_Aufdecken_wie_der_Browser()
    {
        var geraet = new Stimmgeraet(Schluessel.Oeffentlich);
        var verdeckt = VerdeckteUnterschrift.Unterschreiben(Schluessel.Geheim, geraet.Verdeckt);
        var offen = geraet.Aufdecken(verdeckt);
        VerdeckteUnterschrift.Gueltig(Schluessel.Oeffentlich, geraet.Nummer, offen).ShouldBeTrue();
        offen.ShouldNotBe(verdeckt);
        Should.Throw<CryptographicException>(() => new Stimmgeraet(Schluessel.Oeffentlich).Aufdecken(verdeckt));
    }

    [Fact]
    public void Pruefcode_ist_kurz_und_haengt_nur_an_der_Nummer()
    {
        // SHA-256 von 32 Nullbyte beginnt mit 66 68 7a ad f8; das Handy muss auf dasselbe kommen
        Pruefcode.Aus(new byte[32]).ShouldBe("CSM7-NBFR");
        var codes = Enumerable.Range(0, 1000).Select(_ => Pruefcode.Aus(RandomNumberGenerator.GetBytes(32))).ToList();
        codes.Distinct().Count().ShouldBe(1000);
        codes.ShouldAllBe(c => c.Length == 9 && c[4] == '-');
    }
}
