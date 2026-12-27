using System.IO.Compression;
using ClosedXML.Excel;

namespace CorePerfect.Tabellen.Tests;

public class ExcelvorlageTests
{
    /// <summary>Kopf in Zeile 1, offen sind A2 bis C3; Zeile 4 ist offen, aber verborgen.</summary>
    private static byte[] Vorlage()
    {
        using var mappe = new XLWorkbook();
        var b = mappe.AddWorksheet("Liste");
        (b.Cell("A1").Value, b.Cell("B1").Value, b.Cell("C1").Value, b.Cell("AA1").Value) = ("Titel", "Dauer", "Art", "Live");
        b.Range("A2:C4").Style.Protection.SetLocked(false);
        b.Range("B2:B4").Style.NumberFormat.Format = "@";
        b.Row(4).Hide();
        b.Range("C2:C3").CreateDataValidation().List("$AA$1:$AA$2");
        b.Protect("geheim");
        return Bytes(mappe);
    }

    private static byte[] Bytes(XLWorkbook mappe)
    {
        using var strom = new MemoryStream();
        mappe.SaveAs(strom);
        return strom.ToArray();
    }

    private static Dictionary<string, byte[]> Teile(byte[] datei)
    {
        using var zip = new ZipArchive(new MemoryStream(datei));
        return zip.Entries.ToDictionary(e => e.FullName, e =>
        {
            using var ziel = new MemoryStream();
            using var quelle = e.Open();
            quelle.CopyTo(ziel);
            return ziel.ToArray();
        });
    }

    [Fact]
    public void Fuellt_nur_die_genannten_Zellen_und_laesst_alles_andere_stehen()
    {
        var alt = Vorlage();
        var v = Excelvorlage.Oeffnen(alt, "Liste");
        v.Text("A", 1).ShouldBe("Titel");
        v.Text("Z", 9).ShouldBe("");
        (v.Ausfuellbar("A", 1), v.Ausfuellbar("A", 2), v.Ausfuellbar("C", 3), v.Ausfuellbar("A", 4), v.Ausfuellbar("D", 2)).ShouldBe((false, true, true, false, false));

        var neu = v.Fuellen([new("A", 2, "=1+1 & <Größe>\u0001"), new("B", 2, "03:45"), new("C", 3, "Live"), new("A", 3, null, 24)]);
        using var mappe = new XLWorkbook(new MemoryStream(neu));
        var b = mappe.Worksheet("Liste");
        (b.Cell("A2").HasFormula, b.Cell("A2").GetString(), b.Cell("B2").Value.IsText, b.Cell("B2").GetString()).ShouldBe((false, "=1+1 & <Größe>", true, "03:45"));
        (b.Cell("B2").Style.NumberFormat.Format, b.Cell("A3").Value.GetNumber(), b.Cell("C3").GetString()).ShouldBe(("@", 24, "Live"));
        b.Protection.IsProtected.ShouldBeTrue();
        b.Protection.IsPasswordProtected.ShouldBeTrue();
        b.DataValidations.Single().Value.ShouldBe("$AA$1:$AA$2");

        var (vorher, nachher) = (Teile(alt), Teile(neu));
        nachher.Keys.ShouldBe(vorher.Keys);
        vorher.Keys.Where(k => !vorher[k].SequenceEqual(nachher[k])).ShouldBe(["xl/worksheets/sheet1.xml", "xl/sharedStrings.xml"], ignoreOrder: true);
        v.Fuellen([]).Length.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Lehnt_Unpassendes_ab()
    {
        Should.Throw<Tabellenfehler>(() => Excelvorlage.Oeffnen("Titel;Dauer"u8.ToArray(), "Liste")).Message.ShouldContain("keine Excel-Arbeitsmappe");
        Should.Throw<Tabellenfehler>(() => Excelvorlage.Oeffnen([0x50, 0x4B, 1, 2, 3], "Liste")).Message.ShouldContain("nicht lesen");
        Should.Throw<Tabellenfehler>(() => Excelvorlage.Oeffnen(Vorlage(), "Andere")).Message.ShouldContain("fehlt das Blatt „Andere“");
        Should.Throw<Tabellenfehler>(() => Excelvorlage.Oeffnen(Vorlage(), "Liste", new(Bytes: 100))).Message.ShouldContain("zu groß");
        Should.Throw<Tabellenfehler>(() => Excelvorlage.Oeffnen(Vorlage(), "Liste", new(EntpacktBytes: 2000))).Message.ShouldContain("entpackt zu groß");
        Should.Throw<Tabellenfehler>(() => Excelvorlage.Oeffnen(Vorlage(), "Liste").Fuellen([new("A", 1, "x")])).Message.ShouldContain("A1 ist in der Vorlage gesperrt");

        using var strom = new MemoryStream();
        strom.Write(Vorlage());
        using (var zip = new ZipArchive(strom, ZipArchiveMode.Update, leaveOpen: true))
        {
            zip.CreateEntry("xl/vbaProject.bin");
        }

        Should.Throw<Tabellenfehler>(() => Excelvorlage.Oeffnen(strom.ToArray(), "Liste")).Message.ShouldContain("Makros");
    }
}
