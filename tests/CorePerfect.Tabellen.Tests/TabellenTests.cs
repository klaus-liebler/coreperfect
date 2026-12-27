using System.Text;
using ClosedXML.Excel;
using CorePerfect.Tabellen;

namespace CorePerfect.Tabellen.Tests;

public class TabellenTests
{
    private static readonly DateOnly Heute = new(2026, 12, 21);

    private static Tabelle Csv(string text, Encoding? zeichensatz = null) => Tabellenleser.Lesen("liste.csv", (zeichensatz ?? new UTF8Encoding(false)).GetBytes(text));

    [Fact]
    public void Csv_mit_Anfuehrungszeichen_Umbruch_im_Feld_und_kurzen_Zeilen()
    {
        var t = Csv("Vorname;Nachname;Notiz\r\nAnna;\"Müller; geb. \"\"Kurz\"\"\";\"zwei\r\nZeilen\"\r\n\r\nBen;Ott\r\n");
        t.Spalten.ShouldBe(["Vorname", "Nachname", "Notiz"]);
        t.Zeilen.Select(z => z.Nummer).ShouldBe([2, 4]);
        t.Zeilen[0].Werte.ShouldBe(["Anna", "Müller; geb. \"Kurz\"", "zwei\r\nZeilen"]);
        t.Zeilen[1].Werte.ShouldBe(["Ben", "Ott", ""]);
    }

    [Fact]
    public void Zeichensatz_und_Trennzeichen_werden_erkannt()
    {
        var alt = Csv("Name\tOrt\nJäger\tKöln €\n", CodePagesEncodingProvider.Instance.GetEncoding(1252)!);
        alt.Zeilen[0].Werte.ShouldBe(["Jäger", "Köln €"]);
        alt.Herkunft.ShouldBe("CSV, Trennzeichen Tabulator, Windows-1252");
        Tabellenleser.Lesen("a.csv", [.. Encoding.UTF8.Preamble, .. "Name,Ort\n\"Jäger, Ida\",Köln"u8]).Spalten[0].ShouldBe("Name");
        Tabellenleser.Lesen("a.csv", [.. Encoding.Unicode.Preamble, .. Encoding.Unicode.GetBytes("Name;Ort\nJäger;Köln")]).Zeilen[0].Werte[1].ShouldBe("Köln");
    }

    [Fact]
    public void Titel_ueber_der_Tabelle_wird_uebersprungen()
    {
        var t = Csv("Mitgliederliste;;;\nStand 01.12.2026;;;\nNr;Vorname;Nachname;Ort\n1;Anna;Ott;Greven\n");
        t.Spalten.ShouldBe(["Nr", "Vorname", "Nachname", "Ort"]);
        t.Zeilen.Single().Nummer.ShouldBe(4);
    }

    [Fact]
    public void Excel_liefert_Datum_Postleitzahl_lange_Nummern_und_Formelergebnisse()
    {
        using var mappe = new XLWorkbook();
        mappe.AddWorksheet("leer");
        var b = mappe.AddWorksheet("Mitglieder");
        string[] kopf = ["Name", "Geboren", "PLZ", "Kundennummer", "Beitrag", "Aktiv", ""];
        for (var i = 0; i < kopf.Length; i++)
        {
            b.Cell(1, i + 1).Value = kopf[i];
        }

        b.Cell(2, 1).Value = " Anna Ott ";
        b.Cell(2, 2).Value = new DateTime(1980, 4, 3);
        b.Cell(2, 3).Value = 1067;
        b.Cell(2, 3).Style.NumberFormat.Format = "00000";
        b.Cell(2, 4).Value = 123456789012;
        b.Cell(2, 5).FormulaA1 = "2.5*2";
        b.Cell(2, 6).Value = true;
        b.Cell(2, 7).Value = "Rest";
        using var strom = new MemoryStream();
        mappe.SaveAs(strom, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        var t = Tabellenleser.Lesen("m.xlsx", strom.ToArray());
        t.Herkunft.ShouldBe("Excel, Blatt „Mitglieder“");
        t.Spalten[^1].ShouldBe("Spalte G");
        t.Zeilen.Single().Werte.ShouldBe(["Anna Ott", "03.04.1980", "01067", "123456789012", "5", "ja", "Rest"]);
    }

    [Fact]
    public void Excel_Dauern_und_Uhrzeiten_stehen_ohne_Datum_da()
    {
        using var mappe = new XLWorkbook();
        var b = mappe.AddWorksheet("Stücke");
        (b.Cell(1, 1).Value, b.Cell(1, 2).Value, b.Cell(1, 3).Value) = ("Dauer", "Beginn", "Lang");
        b.Cell(2, 1).Value = 0.15625;   // 3:45 eingetippt
        b.Cell(2, 1).Style.NumberFormat.Format = "h:mm";
        b.Cell(2, 2).Value = new TimeSpan(0, 3, 45);
        b.Cell(2, 3).Value = new TimeSpan(26, 0, 0);
        b.Cell(2, 3).Style.NumberFormat.Format = "[h]:mm:ss";
        using var strom = new MemoryStream();
        mappe.SaveAs(strom);
        Tabellenleser.Lesen("s.xlsx", strom.ToArray()).Zeilen.Single().Werte.ShouldBe(["03:45:00", "00:03:45", "26:00:00"]);
    }

    [Fact]
    public void Unlesbares_wird_verstaendlich_abgelehnt()
    {
        Should.Throw<Tabellenfehler>(() => Csv(" \n;;\n")).Message.ShouldBe("Die Datei ist leer.");
        Should.Throw<Tabellenfehler>(() => Tabellenleser.Lesen("a.xls", [0xD0, 0xCF, 0x11, 0xE0, 1])).Message.ShouldContain(".xlsx");
        Should.Throw<Tabellenfehler>(() => Tabellenleser.Lesen("a.zip", [0x50, 0x4B, 3, 4, 0, 0]));
        Should.Throw<Tabellenfehler>(() => Tabellenleser.Lesen("a.bin", [1, 0, 2, 0]));
        Should.Throw<Tabellenfehler>(() => Tabellenleser.Lesen("a.csv", new byte[20], new Tabellengrenzen(Bytes: 10))).Message.ShouldContain("zu groß");
    }

    private enum Feld { Keins, Vorname, Nachname, Mail, Abteilung }

    [Fact]
    public void Spalten_werden_an_ihren_Bezeichnungen_erkannt()
    {
        var bezeichnungen = new Dictionary<Feld, string[]>
        {
            [Feld.Vorname] = ["Vorname"], [Feld.Nachname] = ["Nachname", "Name"], [Feld.Mail] = ["E-Mail", "E-Mail-Adresse"], [Feld.Abteilung] = ["Abteilung", "Sparte"],
        };
        Zuordnung.Vorschlagen(["Name", "NACHNAME", "vorname ", "eMail Adresse", "Sparte", "Abteilung", "Farbe"], bezeichnungen, Feld.Abteilung)
            .ShouldBe([Feld.Keins, Feld.Nachname, Feld.Vorname, Feld.Mail, Feld.Abteilung, Feld.Abteilung, Feld.Keins]);
    }

    [Theory]
    [InlineData("3.4.1980", "1980-04-03")]
    [InlineData("1980-04-03 00:00:00", "1980-04-03")]
    [InlineData("03.04.80", "1980-04-03")]
    [InlineData("03.04.12", "2012-04-03")]
    [InlineData("31.12.26", "1926-12-31")]
    [InlineData("31.02.1980", null)]
    [InlineData("unbekannt", null)]
    [InlineData("", null)]
    public void Datum_in_ueblichen_Schreibweisen(string text, string? erwartet) =>
        Zuordnung.Datum(text, Heute).ShouldBe(erwartet is null ? null : DateOnly.Parse(erwartet, System.Globalization.CultureInfo.InvariantCulture));

    [Fact]
    public void Geschriebenes_laesst_sich_wieder_lesen_und_Texte_bleiben_Texte()
    {
        var datei = Tabellenschreiber.Excel("Mitglieder am 21.12.2026: alle [1]", ["Name", "Seit", "Beitrag"], [["=1+1", Heute, 12.5m], ["Ott", null, null]]);
        var t = Tabellenleser.Lesen("a.xlsx", datei);
        t.Spalten.ShouldBe(["Name", "Seit", "Beitrag"]);
        t.Zeilen[0].Werte[0].ShouldBe("=1+1");
        Zuordnung.Datum(t.Zeilen[0].Werte[1], Heute).ShouldBe(Heute);
    }
}
