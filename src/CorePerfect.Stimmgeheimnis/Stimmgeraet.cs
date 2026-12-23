using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;

namespace CorePerfect.Stimmgeheimnis;

/// <summary>
/// Rechnet wie der Browser (stimmzettel.js), aber auf dem Server: nur für Tests und erfundene Vorführdaten. Bei echten Stimmen darf der Server die Nummer
/// vor der Abgabe nie kennen.
/// </summary>
public sealed class Stimmgeraet
{
    private readonly RsaBlindingParameters blende;
    private readonly byte[] oeffentlich;

    public Stimmgeraet(byte[] oeffentlich)
    {
        this.oeffentlich = oeffentlich;
        var schluessel = (RsaKeyParameters)PublicKeyFactory.CreateKey(oeffentlich);
        var faktor = new RsaBlindingFactorGenerator();
        faktor.Init(schluessel);
        blende = new(schluessel, faktor.GenerateBlindingFactor());
        var pss = new PssSigner(new RsaBlindingEngine(), new Sha384Digest(), 48);
        pss.Init(true, blende);
        pss.BlockUpdate(Nummer, 0, Nummer.Length);
        Verdeckt = Auffuellen(pss.GenerateSignature());
    }

    public byte[] Nummer { get; } = RandomNumberGenerator.GetBytes(VerdeckteUnterschrift.Nummernlaenge);

    /// <summary>Diesen Wert unterschreibt der Server.</summary>
    public byte[] Verdeckt { get; }

    /// <summary>Macht aus der Unterschrift des Servers die zur <see cref="Nummer"/>.</summary>
    public byte[] Aufdecken(byte[] unterschrift)
    {
        ArgumentNullException.ThrowIfNull(unterschrift);
        var rechner = new RsaBlindingEngine();
        rechner.Init(false, blende);
        var offen = Auffuellen(rechner.ProcessBlock(unterschrift, 0, unterschrift.Length));
        return VerdeckteUnterschrift.Gueltig(oeffentlich, Nummer, offen) ? offen : throw new CryptographicException("Die Unterschrift passt nicht.");
    }

    private static byte[] Auffuellen(byte[] wert) => [.. new byte[VerdeckteUnterschrift.Unterschriftslaenge - wert.Length], .. wert];
}
