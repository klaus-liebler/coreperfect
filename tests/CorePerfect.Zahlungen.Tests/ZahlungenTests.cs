using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using CorePerfect.Zahlungen;

namespace CorePerfect.Zahlungen.Tests;

public class ZahlungenTests
{
    private const string Konto = "DE89370400440532013000";

    private static readonly DateOnly Tag = new(2032, 3, 1);

    private static string Xml(byte[] b) => Encoding.UTF8.GetString(b);

    private static byte[] Bytes(string s) => Encoding.UTF8.GetBytes(s);

    [Theory]
    [InlineData("DE89 3704 0044 0532 0130 00", null)]
    [InlineData("de89-3704-0044-0532-0130-00", null)]
    [InlineData("GB82 WEST 1234 5698 7654 32", null)]
    [InlineData("DE89370400440532013001", "Prüfziffer")]
    [InlineData("DE8937040044053201300", "22 Zeichen")]
    [InlineData("DE89 3704", "Ländercode")]
    [InlineData("DEÄ9370400440532013000", "Ländercode")]
    [InlineData("DE8937040044053201300A", "nur Ziffern")]
    [InlineData("", "Ländercode")]
    [InlineData(null, "Ländercode")]
    public void Iban_wird_geprueft_und_der_Fehler_erklaert(string? iban, string? fehler)
    {
        Iban.Gueltig(iban).ShouldBe(fehler is null);
        (Iban.Fehler(iban) ?? "").ShouldContain(fehler ?? "");
    }

    [Fact]
    public void Iban_anzeigen_verdecken_und_fuer_Testdaten_bilden()
    {
        Iban.Lesbar(Konto).ShouldBe("DE89 3704 0044 0532 0130 00");
        Iban.Verdeckt(Konto).ShouldBe("DE… 3000");
        Iban.Verdeckt(null).ShouldBe("…");
        Iban.AusBlzUndKonto("37040044", "532013000").ShouldBe(Konto);
        Iban.GlaeubigerIdGueltig("DE98ZZZ09999999999").ShouldBeTrue();
        Iban.GlaeubigerIdGueltig("DE98ABC09999999999").ShouldBeTrue();
        Iban.GlaeubigerIdGueltig("DE98ZZZ09999999998").ShouldBeFalse();
        Iban.GlaeubigerIdGueltig("DE98").ShouldBeFalse();
    }

    [Fact]
    public void Bankarbeitstage()
    {
        Bankkalender.Ab(new(2027, 3, 26)).ShouldBe(new(2027, 3, 30));   // Karfreitag bis Ostermontag
        Bankkalender.Ab(new(2026, 12, 25)).ShouldBe(new(2026, 12, 28));
        Bankkalender.Ab(new(2026, 11, 21)).ShouldBe(new(2026, 11, 23));   // Samstag
        Bankkalender.Geschaeftstag(new(2028, 10, 3)).ShouldBeTrue();
    }

    [Fact]
    public void Lastschriften_getrennt_nach_erster_und_folgender_Nutzung()
    {
        Lastschriftposten P(int i, bool erste) => new($"E{i}", 1000 + i, $"M-{i}", new(2026, 1, 2), erste, "Müller & Søn – Łódź", Konto, null, "Beitrag");
        var xml = Xml(SepaDatei.Lastschrift("N-1", new(2026, 11, 15, 10, 0, 0, TimeSpan.FromHours(1)), new(2026, 11, 23), new("Verein", Konto, "COBADEFFXXX", "DE98ZZZ09999999999"), [P(1, false), P(2, true)]));
        XDocument.Parse(xml).Root!.Name.NamespaceName.ShouldBe(SepaDatei.SchemaLastschrift);
        xml.IndexOf("FRST", StringComparison.Ordinal).ShouldBeLessThan(xml.IndexOf("RCUR", StringComparison.Ordinal));
        xml.ShouldContain("<CtrlSum>20.03</CtrlSum>");
        xml.ShouldContain("<CreDtTm>2026-11-15T09:00:00Z</CreDtTm>");
        xml.ShouldContain("Mueller + Son - Lodz");
        xml.ShouldContain("<ReqdColltnDt>2026-11-23</ReqdColltnDt>");
        Should.Throw<ArgumentException>(() => SepaDatei.Lastschrift("N", Tag.ToDateTime(default), Tag, new("Verein", Konto), [P(1, true)]));   // ohne Gläubiger-ID
        Should.Throw<ArgumentException>(() => SepaDatei.Lastschrift("N", Tag.ToDateTime(default), Tag, new("Verein", Konto, null, "DE98ZZZ09999999999"), []));
    }

    [Fact]
    public void Ueberweisung_ohne_Bank_des_Empfaengers()
    {
        var xml = Xml(SepaDatei.Ueberweisung("N-2", Tag.ToDateTime(default), Tag, new("Verein", Konto), [new("E", 13000, "Maria", Konto, null, new string('x', 200))]));
        xml.ShouldContain("<CtrlSum>130.00</CtrlSum>");
        xml.ShouldNotContain("<CdtrAgt>");
        xml.ShouldContain($"<Ustrd>{new string('x', 140)}</Ustrd>");
        Should.Throw<ArgumentException>(() => SepaDatei.Ueberweisung("N", Tag.ToDateTime(default), Tag, new("Verein", Konto), [new("E", 0, "Maria", Konto, null, "x")]));
    }

    [Fact]
    public void Kontoauszug_schreiben_und_wieder_lesen()
    {
        Auszugsumsatz[] umsaetze =
        [
            new(Tag, Tag, 1000, "Anna", Konto, "Beitrag", "e1", "b1"), new(Tag, Tag.AddDays(1), -250, null, null, "Kontoführung"),
            new(Tag, Tag, -1000, "Anna", Konto, "Rückgabe", "e1", null, "AM04"),
        ];
        var a = Kontoauszugsdatei.Lesen(Kontoauszugsdatei.Erzeugen("A-1", Konto, Tag, umsaetze, 5000)).Single();
        (a.Kennung, a.Iban, a.Von, a.Bis, a.AnfangssaldoCent, a.EndsaldoCent).ShouldBe(("A-1", Konto, Tag, Tag, 5000, 4750));
        a.Umsaetze.ShouldBe(umsaetze);
    }

    [Fact]
    public void Sammelbuchung_wird_nur_aufgeteilt_wenn_die_Teile_passen_und_Vorgemerktes_zaehlt_nicht()
    {
        static string Teil(string cent) => $"<TxDtls><Amt Ccy=\"EUR\">{cent}</Amt></TxDtls>";
        static string Eintrag(string teile, string stand = "BOOK") => $"<Ntry><Amt Ccy=\"EUR\">30.00</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts>{stand}</Sts><BookgDt><Dt>2032-03-01</Dt></BookgDt><NtryDtls>{teile}</NtryDtls></Ntry>";
        var leer = Xml(Kontoauszugsdatei.Erzeugen("A", Konto, Tag, [new(Tag, null, 6000, null, null, "x")]));
        var anfang = leer.IndexOf("<Ntry>", StringComparison.Ordinal);
        var ende = leer.IndexOf("</Ntry>", StringComparison.Ordinal) + 7;
        var datei = leer[..anfang] + Eintrag(Teil("10.00") + Teil("20.00")) + Eintrag(Teil("10.00") + Teil("10.00")) + Eintrag(Teil("30.00"), "PDNG") + leer[ende..];
        Kontoauszugsdatei.Lesen(Bytes(datei)).Single().Umsaetze.Select(u => u.BetragCent).ShouldBe([1000, 2000, 3000]);
    }

    [Fact]
    public void Zip_nach_Tag_sortiert_und_Unlesbares_mit_Meldung_abgelehnt()
    {
        using var zip = new MemoryStream();
        using (var archiv = new ZipArchive(zip, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var tag in new[] { Tag.AddDays(1), Tag })
            {
                using var s = archiv.CreateEntry($"{tag:yyyyMMdd}.xml").Open();
                s.Write(Kontoauszugsdatei.Erzeugen($"{tag:yyyyMMdd}", Konto, tag, [new(tag, null, 100, null, null, "")]));
            }
        }

        Kontoauszugsdatei.Lesen(zip.ToArray()).Select(a => a.Kennung).ShouldBe(["20320301", "20320302"]);
        var gut = Xml(Kontoauszugsdatei.Erzeugen("A", Konto, Tag, [new(Tag, null, 100, null, null, "")], 50));
        Meldung(Bytes(gut.Replace(">1.50<", ">1.51<"))).ShouldContain("geht nicht auf");
        Meldung(Bytes(gut.Replace(">1.00<", ">1.001<"))).ShouldContain("nicht lesbar");
        Meldung(Bytes(gut.Replace("EUR", "CHF"))).ShouldContain("Euro");
        Meldung("<!DOCTYPE x [<!ENTITY e \"y\">]><x>&e;</x>"u8.ToArray()).ShouldContain("XML");
        Meldung("<Document/>"u8.ToArray()).ShouldContain("keinen Kontoauszug");
        Meldung("PK kaputt"u8.ToArray()).ShouldContain("beschädigt");
    }

    private static string Meldung(byte[] datei) => Should.Throw<KontoauszugException>(() => Kontoauszugsdatei.Lesen(datei)).Message;
}
