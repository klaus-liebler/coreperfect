using System.IO.Compression;
using System.Text;

namespace CorePerfect.Ablage.Tests;

public class DateitextTests
{
    private static Ablageinhalt Zip(string name, params (string Teil, string Xml)[] teile)
    {
        using var ziel = new MemoryStream();
        using (var zip = new ZipArchive(ziel, ZipArchiveMode.Create, true))
        {
            foreach (var (teil, xml) in teile)
            {
                using var w = new StreamWriter(zip.CreateEntry(teil).Open(), Encoding.UTF8);
                w.Write(xml);
            }
        }

        return new(name, "", ziel.ToArray());
    }

    [Fact]
    public void Word_Excel_OpenDocument_und_Noten_liefern_ihren_Text()
    {
        Dateitext.Lesen(Zip("a.docx", ("word/document.xml", "<w:document xmlns:w='w'><w:p><w:r><w:t>Hallen</w:t></w:r><w:r><w:t>schlüssel</w:t></w:r></w:p><w:p><w:t>bei Kim</w:t></w:p></w:document>"), ("word/styles.xml", "<s>Stil</s>")))
            .ShouldBe("Hallenschlüssel bei Kim");
        Dateitext.Lesen(Zip("a.xlsx", ("xl/sharedStrings.xml", "<sst><si><t>Name</t></si><si><t>Kim</t></si></sst>"), ("xl/worksheets/sheet1.xml", "<s><c><v>17</v></c><c><is><t>direkt</t></is></c></s>"))).ShouldBe("Name Kim direkt");
        Dateitext.Lesen(Zip("a.odt", ("content.xml", "<o xmlns:text='t'><text:h>Titel</text:h><text:p>eins<text:s/>zwei</text:p></o>"))).ShouldBe("Titel eins zwei");
        Dateitext.Lesen(Zip("a.mxl", ("stueck.xml", "<score><work><work-title>Marsch</work-title></work><note><duration>4</duration></note></score>"))).ShouldBe("Marsch");
    }

    [Fact]
    public void Text_auch_aus_alten_Listen_und_PDF_ueber_die_Anwendung()
    {
        Dateitext.Lesen(new("a.csv", "", Encoding.Latin1.GetBytes("Müller;\r\n Kim"))).ShouldBe("Müller; Kim");
        Dateitext.Lesen(new("a.pdf", "", [1])).ShouldBeNull();
        Dateitext.Lesen(new("a.pdf", "", [1]), _ => " Satzung \n").ShouldBe("Satzung");
        Dateitext.Lesen(new("a.jpg", "", [1])).ShouldBeNull();
        Dateitext.Lesen(new("a.txt", "", new byte[Dateitext.HoechstensZeichen + 9].Select(_ => (byte)'a').ToArray()))!.Length.ShouldBe(Dateitext.HoechstensZeichen);
    }

    [Fact]
    public void Kaputtes_und_Aufgeblaehtes_stoert_nicht()
    {
        Dateitext.Lesen(new("a.docx", "", [0x50, 0x4B, 3, 4, 0])).ShouldBeNull();
        Dateitext.Lesen(Zip("a.docx", ("word/document.xml", "<w>offen"))).ShouldBeNull();
        Dateitext.Lesen(Zip("a.docx", ("word/document.xml", $"<w>{new string(' ', 70 * 1024 * 1024)}</w>"))).ShouldBeNull();
    }

    [Fact]
    public void Ausschnitt_zeigt_ganze_Woerter_um_die_Fundstelle()
    {
        var text = string.Join(' ', Enumerable.Range(1, 60).Select(i => $"Wort{i}"));
        var a = Dateitext.Ausschnitt(text, ["wort30"], 20)!;
        a.ShouldContain("Wort30");
        a.ShouldStartWith("… Wort");
        a.ShouldEndWith(" …");
        Dateitext.Ausschnitt("kurz und gut", ["gut"]).ShouldBe("kurz und gut");
        Dateitext.Ausschnitt("kurz", ["lang"]).ShouldBeNull();
    }
}
