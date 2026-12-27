using System.Text;
using CorePerfect.Kalender;

namespace CorePerfect.Kalender.Tests;

public class OrtszeitTests
{
    private static readonly Ortszeit Berlin = Ortszeit.Finden("Europe/Berlin");

    private static readonly DateTimeOffset Jetzt = new(2026, 5, 23, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Wiederkehrende_Termine_behalten_ihre_Uhrzeit()
    {
        Berlin.Zeitpunkt(new(2026, 7, 7), new(18, 0)).UtcDateTime.Hour.ShouldBe(16);
        Berlin.Zeitpunkt(new(2026, 12, 8), new(18, 0)).UtcDateTime.Hour.ShouldBe(17);
        Berlin.Lokal(new(2026, 12, 31, 23, 30, 0, TimeSpan.Zero)).ShouldBe(new(2027, 1, 1, 0, 30, 0));
    }

    [Fact]
    public void Umstellung_im_Maerz_rueckt_vor_im_Oktober_gilt_die_Normalzeit()
    {
        Berlin.Zeitpunkt(new(2026, 3, 29), new(2, 30)).UtcDateTime.ShouldBe(new(2026, 3, 29, 1, 30, 0));
        Berlin.Zeitpunkt(new(2026, 10, 25), new(2, 30)).UtcDateTime.ShouldBe(new(2026, 10, 25, 1, 30, 0));
        Should.Throw<TimeZoneNotFoundException>(() => Ortszeit.Finden("Europa/Berlin"));
        Ortszeit.Finden(" ").Zone.ShouldBe(TimeZoneInfo.Local);
    }

    [Fact]
    public void Kalenderausgabe_maskiert_und_faltet_nach_Oktetten()
    {
        var titel = "Cup; Halle, Süd\\Nord " + string.Concat(Enumerable.Repeat("ÄÖ😀", 40));
        var text = Kalenderausgabe.Erzeugen(new("-//Test//DE", "Name; eins", "Europe/Berlin", TimeSpan.FromHours(4)),
            [Kalendertermin.Ganztaegig("1@test", titel, new(2026, 12, 30), new(2026, 12, 31)) with { Beschreibung = "eins\r\nEND:VCALENDAR", Abgesagt = true }], Jetzt);
        text.Split("\r\n").ShouldAllBe(z => Encoding.UTF8.GetByteCount(z) <= 75);
        text.ShouldContain("SUMMARY:Cup\\; Halle\\, Süd\\\\Nord ");
        text.Replace("\r\n ", "", StringComparison.Ordinal).ShouldContain(string.Concat(Enumerable.Repeat("ÄÖ😀", 40)) + "\r\n");
        text.ShouldContain("DTSTART;VALUE=DATE:20261230\r\nDTEND;VALUE=DATE:20270101\r\n");
        text.ShouldContain("DESCRIPTION:eins\\nEND:VCALENDAR\r\n");
        text.ShouldContain("STATUS:CANCELLED\r\n");
        text.ShouldContain("REFRESH-INTERVAL;VALUE=DURATION:PT4H\r\n");
        text.ShouldContain("X-WR-CALNAME:Name\\; eins\r\n");
        text.Split("\r\n").Count(z => z == "END:VCALENDAR").ShouldBe(1);
    }

    [Theory]
    [InlineData(true, false, "CONFIRMED")]
    [InlineData(false, false, "TENTATIVE")]
    [InlineData(false, true, "CANCELLED")]
    [InlineData(null, false, null)]
    public void Kalenderausgabe_unterscheidet_feste_und_vorgemerkte_Termine(bool? fest, bool abgesagt, string? stand)
    {
        var text = Kalenderausgabe.Erzeugen(new("-//Test//DE", "Name", "Europe/Berlin", TimeSpan.FromHours(4)),
            [Kalendertermin.Ganztaegig("1@test", "Turnier", new(2026, 12, 30), new(2026, 12, 30)) with { Fest = fest, Abgesagt = abgesagt }], Jetzt);
        text.Split("\r\n").Where(z => z.StartsWith("STATUS:", StringComparison.Ordinal)).ShouldBe(stand is null ? [] : [$"STATUS:{stand}"]);
    }

    [Fact]
    public void Kalenderausgabe_mit_Uhrzeit_in_UTC_und_vom_Ferienkalender_lesbar()
    {
        var text = Kalenderausgabe.Erzeugen(new("-//Test//DE"), [
            Kalendertermin.Um("1@test", "Sitzung", Berlin.Zeitpunkt(new(2026, 6, 6), new(10, 0)), Berlin.Zeitpunkt(new(2026, 6, 6), new(11, 0))),
            Kalendertermin.Ganztaegig("2@test", "Herbst", new(2026, 10, 17), new(2026, 10, 31)),
        ], Jetzt);
        text.ShouldContain("DTSTAMP:20260523T090000Z\r\nDTSTART:20260606T080000Z\r\nDTEND:20260606T090000Z\r\nSUMMARY:Sitzung\r\nEND:VEVENT\r\n");
        text.ShouldNotContain("LOCATION");
        var gelesen = Ferienkalender.Lesen(Encoding.UTF8.GetBytes(text)).Zeiten.Single(z => z.Kennung == "2@test");
        (gelesen.Von, gelesen.Bis).ShouldBe((new(2026, 10, 17), new(2026, 10, 31)));
    }
}
