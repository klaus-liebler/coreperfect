using System.Text;

namespace CorePerfect.Kalender.Tests;

public class FerienkalenderTests
{
    private static Ferienkalenderinhalt Lesen(params string[] ereignisse) =>
        Ferienkalender.Lesen("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n" + string.Concat(ereignisse.Select(e => $"BEGIN:VEVENT\r\n{e}\r\nEND:VEVENT\r\n")) + "END:VCALENDAR\r\n");

    private static Ferienzeitraum Eine(string ereignis) => Lesen(ereignis).Zeiten.ShouldHaveSingleItem();

    [Fact]
    public void Ganztaegiges_Ende_zaehlt_nicht_mit() =>
        Eine("DTSTART;VALUE=DATE:20270705\r\nDTEND;VALUE=DATE:20270818\r\nSUMMARY:Sommerferien")
            .ShouldBe(new("Sommerferien", new(2027, 7, 5), new(2027, 8, 17)));

    [Theory]
    [InlineData("DTSTART;VALUE=DATE:20270705", 5)]   // ohne Ende: ein Tag
    [InlineData("DTSTART;VALUE=DATE:20270705\r\nDTEND;VALUE=DATE:20270705", 5)]   // falsch, aber häufig: Ende gleich Beginn
    [InlineData("DTSTART;VALUE=DATE:20270705\r\nDURATION:P3D", 7)]
    [InlineData("DTSTART;VALUE=DATE:20270705\r\nDURATION:P1W", 11)]
    [InlineData("DTSTART;TZID=Europe/Berlin:20270705T000000\r\nDTEND;TZID=Europe/Berlin:20270708T000000", 7)]
    [InlineData("DTSTART:20270704T220000Z\r\nDTEND:20270707T215900Z", 7)]   // UTC, deutsche Sommerzeit
    public void Schreibweisen_fuer_das_Ende(string zeit, int letzterTag)
    {
        var z = Eine(zeit + "\r\nSUMMARY:X");
        (z.Von, z.Bis).ShouldBe((new DateOnly(2027, 7, 5), new DateOnly(2027, 7, letzterTag)));
    }

    [Fact]
    public void Gefaltete_und_maskierte_Titel_Alarme_und_Latin1()
    {
        Eine("DTSTART;VALUE=DATE:20270705\r\nSUMMARY;LANGUAGE=de:Ferien\\, Nord\r\n rhein\\nWestfalen\r\nBEGIN:VALARM\r\nSUMMARY:Alarm\r\nEND:VALARM")
            .Name.ShouldBe("Ferien, Nordrhein Westfalen");
        Ferienkalender.Lesen(Encoding.Latin1.GetBytes("BEGIN:VCALENDAR\nBEGIN:VEVENT\nDTSTART:20270705\nSUMMARY:Frühjahr\nEND:VEVENT\nEND:VCALENDAR"))
            .Zeiten.Single().Name.ShouldBe("Frühjahr");
        Eine($"DTSTART;VALUE=DATE:20270705\r\nSUMMARY:{new string('x', 300)}").Name.Length.ShouldBe(Ferienkalender.HoechstlaengeName);
    }

    [Fact]
    public void Serien_Unlesbares_und_Abgesagtes_werden_nicht_uebernommen_Dubletten_nur_einmal()
    {
        var gut = "DTSTART;VALUE=DATE:20270705\r\nSUMMARY:Gut";
        var i = Lesen(gut, gut, "DTSTART;VALUE=DATE:20270101\r\nRRULE:FREQ=YEARLY\r\nSUMMARY:Neujahr", "DTSTART:unsinn\r\nSUMMARY:Kaputt",
            "DTSTART;VALUE=DATE:20270705\r\nDTEND;VALUE=DATE:20270601\r\nSUMMARY:Rückwärts", "DTSTART;VALUE=DATE:20270705\r\nSTATUS:CANCELLED\r\nSUMMARY:Abgesagt");
        i.Zeiten.ShouldHaveSingleItem().Name.ShouldBe("Gut");
        i.Uebersprungen.ShouldBe(["Neujahr: wiederholter Termin", "Kaputt: Beginn nicht lesbar", "Rückwärts: Ende nicht lesbar"]);
    }

    [Fact]
    public void Falsche_und_zu_grosse_Dateien_werden_abgelehnt()
    {
        Should.Throw<KalenderdateiException>(() => Ferienkalender.Lesen("<html>")).Art.ShouldBe(Kalenderfehlerart.KeineKalenderdatei);
        Should.Throw<KalenderdateiException>(() => Ferienkalender.Lesen(new byte[Ferienkalender.HoechstensBytes + 1])).Art.ShouldBe(Kalenderfehlerart.DateiZuGross);
        Should.Throw<KalenderdateiException>(() => Lesen(Enumerable.Repeat("DTSTART:20270705", Ferienkalender.HoechstensEintraege + 1).ToArray())).Art.ShouldBe(Kalenderfehlerart.ZuVieleEintraege);
    }

    [Fact]
    public void Kennung_bleibt_nur_wenn_sie_eindeutig_ist()
    {
        Eine("UID:ost-2027@example.org\r\nDTSTART:20270705\r\nSUMMARY:A").Kennung.ShouldBe("ost-2027@example.org");
        Lesen("UID:x\r\nDTSTART:20270705\r\nSUMMARY:A", "UID:x\r\nDTSTART:20270905\r\nSUMMARY:B").Zeiten.Select(z => z.Kennung).ShouldBe([null, null]);
        Lesen("UID:x\r\nDTSTART:20270705\r\nSUMMARY:A", "UID:x\r\nDTSTART:20270705\r\nSUMMARY:A").Zeiten.ShouldHaveSingleItem().Kennung.ShouldBe("x");
    }

    /// <summary>Selbst geschriebene Datei mit Aufbau und Titeln wie bei der KMK (Zeiträume Nordrhein-Westfalen 2026/2027), keine Datei der KMK.</summary>
    [Fact]
    public void Ferien_eines_Schuljahrs()
    {
        using var datei = typeof(FerienkalenderTests).Assembly.GetManifestResourceStream("ferien-nrw-2026-2027-nachgestellt.ics")!;
        using var speicher = new MemoryStream();
        datei.CopyTo(speicher);
        var inhalt = Ferienkalender.Lesen(speicher.ToArray());
        inhalt.Uebersprungen.ShouldBeEmpty();
        inhalt.Zeiten.Select(z => (z.Name, z.Von, z.Bis)).ShouldBe(
        [
            ("Ferien Herbst (Nordrhein-Westfalen)", new(2026, 10, 17), new(2026, 10, 31)), ("Ferien Weihnachten (Nordrhein-Westfalen)", new(2026, 12, 23), new(2027, 1, 6)),
            ("Ferien Ostern/Frühjahr (Nordrhein-Westfalen)", new(2027, 3, 22), new(2027, 4, 3)), ("Ferien Himmelfahrt/Pfingsten (Nordrhein-Westfalen)", new(2027, 5, 18), new(2027, 5, 18)),
            ("Ferien Sommer (Nordrhein-Westfalen)", new(2027, 7, 19), new(2027, 8, 31)),
        ]);
        inhalt.Zeiten.ShouldAllBe(z => z.Kennung != null);
    }
}
