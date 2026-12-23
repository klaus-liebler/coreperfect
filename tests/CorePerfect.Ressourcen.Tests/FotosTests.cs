using CorePerfect.Ressourcen;

namespace CorePerfect.Ressourcen.Tests;

public class FotosTests
{
    private static readonly byte[] Sos = [0xFF, 0xDA, 0, 3, 1, 0x11, 0xFF, 0x00, 0x22, 0xFF, 0xD0, 0x33];

    private static byte[] Segment(byte marke, params byte[] daten) => [0xFF, marke, (byte)((daten.Length + 2) >> 8), (byte)(daten.Length + 2), .. daten];

    private static byte[] Exif(byte drehung) => Segment(0xE1, [.. "Exif\0\0"u8, .. "II"u8, 42, 0, 8, 0, 0, 0, 1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0, drehung, 0, 0, 0, 0, 0, 0, 0, .. "GPS 52.09 N"u8]);

    private static bool Enthaelt(byte[] ganzes, ReadOnlySpan<byte> teil) => ganzes.AsSpan().IndexOf(teil) >= 0;

    [Fact]
    public void Aus_einem_JPEG_verschwinden_Standort_Kommentar_und_Angehaengtes_die_Drehung_bleibt()
    {
        byte[] jpeg = [0xFF, 0xD8, .. Segment(0xE0, 1), .. Exif(6), .. Segment(0xFE, [.. "geheim"u8]), .. Segment(0xE2, [.. "MPF\0"u8]), .. Segment(0xDB, 7), .. Sos, 0xFF, 0xD9, .. "Anhang GPS"u8];
        var sauber = Fotos.Bereinigen(jpeg).ShouldNotBeNull();
        Enthaelt(sauber, "GPS"u8).ShouldBeFalse();
        Enthaelt(sauber, "geheim"u8).ShouldBeFalse();
        Enthaelt(sauber, "MPF"u8).ShouldBeFalse();
        Enthaelt(sauber, Sos).ShouldBeTrue();
        Enthaelt(sauber, [0x01, 0x12, 0, 3, 0, 0, 0, 1, 0, 6]).ShouldBeTrue();
        Fotos.Bereinigen(sauber).ShouldBe(sauber);
    }

    [Fact]
    public void Beschaedigtes_und_anderes_wird_abgelehnt()
    {
        Fotos.Bereinigen([]).ShouldBeNull();
        Fotos.Bereinigen([.. "<svg onload=x>"u8]).ShouldBeNull();
        Fotos.Bereinigen([0xFF, 0xD8, 0xFF, 0xD9]).ShouldBeNull();
        Fotos.Bereinigen([0xFF, 0xD8, 0xFF, 0xE1, 0xFF, 0xFF, 1]).ShouldBeNull();
        Fotos.Bereinigen([0xFF, 0xD8, .. Sos]).ShouldBeNull();
    }

    [Fact]
    public void Aus_einem_PNG_verschwinden_Textbloecke()
    {
        byte[] Block(string art, params byte[] daten) => [0, 0, 0, (byte)daten.Length, .. System.Text.Encoding.ASCII.GetBytes(art), .. daten, 9, 9, 9, 9];
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. Block("IHDR", 1), .. Block("eXIf", 5), .. Block("tEXt", 6), .. Block("IDAT", 2), .. Block("IEND"), 1, 2];
        Fotos.Bereinigen(png).ShouldBe([.. png[..8], .. Block("IHDR", 1), .. Block("IDAT", 2), .. Block("IEND")]);
    }

    [Fact]
    public void Aus_GIF_und_WebP_verschwinden_Kommentar_XMP_und_EXIF()
    {
        byte[] kopf = [.. "GIF89a"u8, 2, 0, 3, 0, 0x80, 0, 0, 1, 2, 3, 4, 5, 6];
        byte[] schleife = [0x21, 0xFF, 11, .. "NETSCAPE2.0"u8, 3, 1, 0, 0, 0];
        byte[] bild = [0x2C, 0, 0, 0, 0, 2, 0, 3, 0, 0, 2, 2, 0x44, 1, 0];
        byte[] gif = [.. kopf, .. schleife, 0x21, 0xFE, 3, .. "GPS"u8, 0, 0x21, 0xFF, 11, .. "XMP DataXMP"u8, 3, .. "geo"u8, 0, .. bild, 0x3B, .. "Anhang"u8];
        Fotos.BildBereinigen(gif).ShouldBe([.. kopf, .. schleife, .. bild, 0x3B]);
        Fotos.Erkennen(gif).ShouldBe(new("image/gif", ".gif", 2, 3));
        Fotos.Bereinigen(gif).ShouldBeNull();
        Fotos.BildBereinigen(gif[..^8]).ShouldBeNull();

        static byte[] Block(string art, params byte[] d) => [.. System.Text.Encoding.ASCII.GetBytes(art), (byte)d.Length, 0, 0, 0, .. d, .. new byte[d.Length & 1]];
        static byte[] Riff(params byte[] d) => [.. "RIFF"u8, (byte)(d.Length + 4), 0, 0, 0, .. "WEBP"u8, .. d];
        var webp = Riff([.. Block("VP8X", 0x1C, 0, 0, 0, 9, 0, 0, 4, 0, 0), .. Block("VP8L", 0x2F, 1, 2), .. Block("EXIF", [.. "GPS"u8]), .. Block("XMP ", 1)]);
        Fotos.BildBereinigen(webp).ShouldBe(Riff([.. Block("VP8X", 0x10, 0, 0, 0, 9, 0, 0, 4, 0, 0), .. Block("VP8L", 0x2F, 1, 2)]));
        Fotos.Erkennen(webp).ShouldBe(new("image/webp", ".webp", 10, 5));
        Fotos.BildBereinigen(webp[..^3]).ShouldBeNull();
        Fotos.BildBereinigen([.. "<svg onload=x>"u8]).ShouldBeNull();
        Fotos.Erkennen([.. "<svg onload=x>"u8]).ShouldBeNull();
        Fotos.Erkennen([0xFF, 0xD8, .. Exif(1), 0xFF, 0xC0, 0, 11, 8, 1, 0, 2, 0, 1, 1, 0x11, 0]).ShouldBe(new("image/jpeg", ".jpg", 512, 256));
    }

    [Fact]
    public void Objektcode_laesst_sich_abtippen_und_Zustaendig_ist_die_erste_besetzte_Stufe()
    {
        var code = Objektcode.Neu();
        Objektcode.Lesen($" {code.ToLowerInvariant()} ").ShouldBe(code);
        Objektcode.Lesen("ABC").ShouldBeNull();
        Objektcode.Lesen("ABCDEFG0").ShouldBeNull();
        var (a, b) = (Guid.NewGuid(), Guid.NewGuid());
        Zustaendigkeit.Erste([[], [a], [b]]).ShouldBe([a]);
        Zustaendigkeit.Erste([[], []]).ShouldBeEmpty();
    }
}
