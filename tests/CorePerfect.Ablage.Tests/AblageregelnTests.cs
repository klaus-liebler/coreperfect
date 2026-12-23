using CorePerfect.Ablauf;

namespace CorePerfect.Ablage.Tests;

public class AblageregelnTests
{
    private static string? Grund(string name, byte[] inhalt) => Should.Throw<FachlicherFehler>(() => Ablageregeln.Pruefen(new(name, inhalt))).Grundcode;

    [Fact]
    public void Art_folgt_aus_Endung_und_Inhalt()
    {
        var d = Ablageregeln.Pruefen(new(@"C:\Ordner\Satzung.PDF", "%PDF-1.7 x"u8.ToArray()));
        (d.Name, d.Medientyp).ShouldBe(("Satzung.PDF", "application/pdf"));
        Ablageregeln.Pruefen(new("Liste.csv", "a;b"u8.ToArray())).Medientyp.ShouldBe("text/csv");
        Ablageregeln.Pruefen(new("Plan.xlsx", [0x50, 0x4B, 3, 4, 0])).Medientyp.ShouldContain("spreadsheetml");
    }

    [Fact]
    public void Gefaehrliches_und_Verkleidetes_bleibt_draussen()
    {
        Grund("Spiel.exe", [0x4D, 0x5A]).ShouldBe("DATEIART");
        Grund("Bild.svg", "<svg/>"u8.ToArray()).ShouldBe("DATEIART");
        Grund("Liste.xlsm", [0x50, 0x4B, 3, 4]).ShouldBe("DATEIART");
        Grund("Seite.html", "<html>"u8.ToArray()).ShouldBe("DATEIART");
        Grund("Satzung.pdf", [0x4D, 0x5A, 0]).ShouldBe("DATEI_UNLESBAR");
        Grund("Foto.jpg", "%PDF-"u8.ToArray()).ShouldBe("DATEI_UNLESBAR");
        Grund("Text.txt", [65, 0, 66]).ShouldBe("DATEI_UNLESBAR");
        Grund("Leer.txt", []).ShouldBe("DATEI_LEER");
        Grund("Gross.txt", new byte[Ablageregeln.HoechstensBytes + 1]).ShouldBe("DATEI_ZU_GROSS");
    }

    [Fact]
    public void Namen_werden_bereinigt_und_behalten_ihre_Endung()
    {
        Ablageregeln.Name("../..\\Kasse: 2026?.").ShouldBe("Kasse 2026");
        Should.Throw<FachlicherFehler>(() => Ablageregeln.Name(" \t/ ")).Grundcode.ShouldBe("NAME_FEHLT");
        Ablageregeln.NeuerName("Alt.pdf", "Neu").ShouldBe("Neu.pdf");
        Ablageregeln.NeuerName("Alt.pdf", "Neu.PDF").ShouldBe("Neu.PDF");
        Ablageregeln.NeuerName("Alt.pdf", "Neu.exe").ShouldBe("Neu.exe.pdf");
    }
}
