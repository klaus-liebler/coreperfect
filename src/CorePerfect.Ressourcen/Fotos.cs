using System.Buffers.Binary;

namespace CorePerfect.Ressourcen;

/// <summary>Am Inhalt erkanntes Bildformat mit Pixelmaßen.</summary>
public sealed record Bildformat(string Typ, string Endung, int Breite, int Hoehe);

/// <summary>
/// Prüft hochgeladene Fotos und nimmt heraus, was nicht ins Bild gehört: Standort, Gerät, Aufnahmezeit, Vorschaubilder und Angehängtes. Die Bildpunkte bleiben
/// unverändert, die Drehung bleibt erhalten. Ohne Bildbibliothek; verkleinert wird schon im Browser (<c>coreperfect.js</c>).
/// </summary>
public static class Fotos
{
    /// <summary>Bereinigtes JPEG oder PNG; <c>null</c> = keines von beiden oder beschädigt.</summary>
    public static byte[]? Bereinigen(byte[] inhalt)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        return inhalt.AsSpan().StartsWith(Png) ? AusPng(inhalt)
            : inhalt is [0xFF, 0xD8, ..] ? AusJpeg(inhalt) : null;
    }

    /// <summary>Wie <see cref="Bereinigen"/>, nimmt aber auch GIF und WebP an. SVG nie: Es kann Skripte enthalten.</summary>
    public static byte[]? BildBereinigen(byte[] inhalt)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        return IstGif(inhalt) ? AusGif(inhalt) : IstWebp(inhalt) ? AusWebp(inhalt) : Bereinigen(inhalt);
    }

    /// <summary>Format und Maße aus den Kopfdaten, nicht aus der Dateiendung; <c>null</c> = kein JPEG, PNG, GIF oder WebP.</summary>
    public static Bildformat? Erkennen(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 24 && b.StartsWith(Png) && b[12..].StartsWith("IHDR"u8))
        {
            return Format("image/png", ".png", BinaryPrimitives.ReadInt32BigEndian(b[16..]), BinaryPrimitives.ReadInt32BigEndian(b[20..]));
        }

        if (b.Length >= 10 && IstGif(b))
        {
            return Format("image/gif", ".gif", BinaryPrimitives.ReadUInt16LittleEndian(b[6..]), BinaryPrimitives.ReadUInt16LittleEndian(b[8..]));
        }

        if (b.Length >= 30 && IstWebp(b))
        {
            return b[12..].StartsWith("VP8X"u8) ? Format("image/webp", ".webp", 1 + (b[24] | (b[25] << 8) | (b[26] << 16)), 1 + (b[27] | (b[28] << 8) | (b[29] << 16)))
                : b[12..].StartsWith("VP8 "u8) ? Format("image/webp", ".webp", BinaryPrimitives.ReadUInt16LittleEndian(b[26..]) & 0x3FFF, BinaryPrimitives.ReadUInt16LittleEndian(b[28..]) & 0x3FFF)
                : b[12..].StartsWith("VP8L"u8) && b[20] == 0x2F && BinaryPrimitives.ReadUInt32LittleEndian(b[21..]) is var bits
                    ? Format("image/webp", ".webp", (int)(bits & 0x3FFF) + 1, (int)((bits >> 14) & 0x3FFF) + 1) : null;
        }

        if (b.Length < 4 || b[0] != 0xFF || b[1] != 0xD8)
        {
            return null;
        }

        for (var i = 2; i + 9 < b.Length && b[i] == 0xFF;)
        {
            var marke = b[i + 1];
            if (marke == 0xFF)
            {
                i++;
                continue;
            }

            // Bildkopf (SOF); C4, C8 und CC sind andere Tabellen
            if (marke is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                return Format("image/jpeg", ".jpg", BinaryPrimitives.ReadUInt16BigEndian(b[(i + 7)..]), BinaryPrimitives.ReadUInt16BigEndian(b[(i + 5)..]));
            }

            i += 2 + BinaryPrimitives.ReadUInt16BigEndian(b[(i + 2)..]);
        }

        return null;
    }

    private static Bildformat? Format(string typ, string endung, int breite, int hoehe) =>
        breite is > 0 and <= 30000 && hoehe is > 0 and <= 30000 ? new(typ, endung, breite, hoehe) : null;

    private static bool IstGif(ReadOnlySpan<byte> b) => b.StartsWith("GIF87a"u8) || b.StartsWith("GIF89a"u8);

    private static bool IstWebp(ReadOnlySpan<byte> b) => b.Length >= 12 && b.StartsWith("RIFF"u8) && b[8..].StartsWith("WEBP"u8);

    private static byte[]? AusGif(ReadOnlySpan<byte> quelle)
    {
        static int Palette(byte angaben) => (angaben & 0x80) == 0 ? 0 : 3 << ((angaben & 7) + 1);

        // Ende einer Kette von Teilblöcken, -1 = abgeschnitten
        static int Ende(ReadOnlySpan<byte> b, int i)
        {
            while (i < b.Length && b[i] != 0)
            {
                i += b[i] + 1;
            }

            return i < b.Length ? i + 1 : -1;
        }

        if (quelle.Length < 13 || 13 + Palette(quelle[10]) is var i && i > quelle.Length)
        {
            return null;
        }

        var ziel = new MemoryStream(quelle.Length);
        ziel.Write(quelle[..i]);
        while (i < quelle.Length)
        {
            var anfang = i;
            var behalten = true;
            switch (quelle[i])
            {
                case 0x3B:
                    ziel.WriteByte(0x3B);
                    return ziel.ToArray();
                case 0x2C when i + 10 < quelle.Length:
                    i = Ende(quelle, i + 11 + Palette(quelle[i + 9]));
                    break;
                case 0x21 when i + 2 < quelle.Length:
                    // Kommentare und Anwendungsblöcke (XMP) fallen weg, nur die Wiederholung einer Animation bleibt
                    behalten = quelle[i + 1] is not (0xFE or 0xFF) || quelle[(i + 2)..].StartsWith("\u000BNETSCAPE2.0"u8);
                    i = Ende(quelle, i + 2);
                    break;
                default:
                    return null;
            }

            if (i < 0)
            {
                return null;
            }

            if (behalten)
            {
                ziel.Write(quelle[anfang..i]);
            }
        }

        return null;
    }

    private static readonly string[] WebpErlaubt = ["VP8X", "VP8 ", "VP8L", "ALPH", "ANIM", "ANMF", "ICCP"];

    private static byte[]? AusWebp(ReadOnlySpan<byte> quelle)
    {
        var ende = BinaryPrimitives.ReadUInt32LittleEndian(quelle[4..]) + 8L;
        if (ende > quelle.Length)
        {
            return null;
        }

        var ziel = new MemoryStream(quelle.Length);
        ziel.Write(quelle[..12]);
        var bild = false;
        for (var i = 12; i + 8 <= ende;)
        {
            var laenge = BinaryPrimitives.ReadUInt32LittleEndian(quelle[(i + 4)..]);
            var gesamt = 8L + laenge + (laenge & 1);
            if (i + gesamt > ende)
            {
                return null;
            }

            var art = System.Text.Encoding.ASCII.GetString(quelle.Slice(i, 4));
            if (WebpErlaubt.Contains(art))
            {
                var block = quelle.Slice(i, (int)gesamt).ToArray();
                if (art == "VP8X" && laenge > 0)
                {
                    block[8] &= 0xF3;   // Hinweise auf EXIF und XMP löschen
                }

                ziel.Write(block);
                bild |= art is "VP8 " or "VP8L" or "ANMF";
            }

            i += (int)gesamt;
        }

        var ergebnis = ziel.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(ergebnis.AsSpan(4), (uint)(ergebnis.Length - 8));
        return bild ? ergebnis : null;
    }

    private static ReadOnlySpan<byte> Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static readonly string[] Erlaubt = ["IHDR", "PLTE", "IDAT", "IEND", "tRNS", "gAMA", "cHRM", "sRGB", "iCCP", "sBIT", "bKGD", "pHYs"];

    private static byte[]? AusPng(ReadOnlySpan<byte> quelle)
    {
        var ziel = new MemoryStream(quelle.Length);
        ziel.Write(Png);
        for (var i = Png.Length; i + 12 <= quelle.Length;)
        {
            var laenge = BinaryPrimitives.ReadUInt32BigEndian(quelle[i..]);
            if (laenge > quelle.Length - i - 12)
            {
                return null;
            }

            var art = System.Text.Encoding.ASCII.GetString(quelle.Slice(i + 4, 4));
            var block = quelle.Slice(i, (int)laenge + 12);
            if (i == Png.Length && art != "IHDR")
            {
                return null;
            }

            if (Erlaubt.Contains(art))
            {
                ziel.Write(block);
            }

            if (art == "IEND")
            {
                return ziel.ToArray();   // was dahinter hängt, fällt weg
            }

            i += block.Length;
        }

        return null;
    }

    private static byte[]? AusJpeg(ReadOnlySpan<byte> quelle)
    {
        var ziel = new MemoryStream(quelle.Length);
        ziel.Write([0xFF, 0xD8]);
        var (drehung, bild) = (1, false);
        for (var i = 2; i + 1 < quelle.Length;)
        {
            if (quelle[i] != 0xFF)
            {
                return null;
            }

            var marke = quelle[i + 1];
            if (marke == 0xFF)
            {
                i++;   // Füllbyte
                continue;
            }

            if (marke == 0xD9)
            {
                ziel.Write([0xFF, 0xD9]);
                return bild ? ziel.ToArray() : null;
            }

            if (i + 4 > quelle.Length || BinaryPrimitives.ReadUInt16BigEndian(quelle[(i + 2)..]) is var laenge && (laenge < 2 || i + 2 + laenge > quelle.Length))
            {
                return null;
            }

            var segment = quelle.Slice(i, 2 + laenge);
            var daten = segment[4..];
            i += segment.Length;
            if (marke == 0xE1 && daten.StartsWith("Exif\0\0"u8))
            {
                drehung = Drehung(daten[6..]);
            }

            // Farbprofil und Adobe-Farbangabe braucht die Anzeige; alles andere in APPn und COM ist Beiwerk
            if (marke is (< 0xE0 or > 0xEF) and not 0xFE || marke is 0xE0 or 0xEE || marke == 0xE2 && daten.StartsWith("ICC_PROFILE\0"u8))
            {
                if (drehung != 1 && marke is < 0xE0 or > 0xEF)
                {
                    ziel.Write(NurDrehung(drehung));
                    drehung = 1;
                }

                ziel.Write(segment);
            }

            if (marke != 0xDA)
            {
                continue;
            }

            // Bilddaten bis zur nächsten echten Marke; FF 00 und Neustartmarken gehören dazu
            bild = true;
            var anfang = i;
            while (i + 1 < quelle.Length && (quelle[i] != 0xFF || quelle[i + 1] is 0x00 or (>= 0xD0 and <= 0xD7)))
            {
                i++;
            }

            ziel.Write(quelle[anfang..i]);
        }

        return null;
    }

    private static int Drehung(ReadOnlySpan<byte> tiff)
    {
        if (tiff.Length < 8)
        {
            return 1;
        }

        var klein = tiff[0] == 'I';
        ushort Kurz(ReadOnlySpan<byte> s) => klein ? BinaryPrimitives.ReadUInt16LittleEndian(s) : BinaryPrimitives.ReadUInt16BigEndian(s);
        var ab = klein ? BinaryPrimitives.ReadUInt32LittleEndian(tiff[4..]) : BinaryPrimitives.ReadUInt32BigEndian(tiff[4..]);
        if (ab > tiff.Length - 2)
        {
            return 1;
        }

        var verzeichnis = tiff[(int)ab..];
        for (int n = Kurz(verzeichnis), p = 2; n > 0 && p + 12 <= verzeichnis.Length; n--, p += 12)
        {
            if (Kurz(verzeichnis[p..]) == 0x0112)
            {
                return Kurz(verzeichnis[(p + 8)..]) is >= 1 and <= 8 and var d ? d : 1;
            }
        }

        return 1;
    }

    private static byte[] NurDrehung(int d) =>
    [
        0xFF, 0xE1, 0, 34, (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0, (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8,
        0, 1, 0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, (byte)d, 0, 0, 0, 0, 0, 0,
    ];
}
