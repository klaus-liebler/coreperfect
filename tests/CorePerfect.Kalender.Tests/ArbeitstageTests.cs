using Shouldly;
using Xunit;

namespace CorePerfect.Kalender.Tests;

public class ArbeitstageTests
{
    [Theory]
    [InlineData("2026-12-23", 1, "2026-12-24")]    // Heiligabend ist kein Feiertag
    [InlineData("2026-12-24", 1, "2026-12-28")]    // Freitag und Samstag Weihnachten, dann Sonntag
    [InlineData("2026-12-24", 5, "2027-01-04")]    // auch über den Jahreswechsel
    [InlineData("2026-12-28", -1, "2026-12-24")]
    [InlineData("2026-12-26", 0, "2026-12-26")]
    public void Arbeitstage_ueberspringen_Wochenende_und_Feiertage(string von, int anzahl, string bis) =>
        Arbeitstage.Verschieben(DateOnly.Parse(von), anzahl, Bundesland.NordrheinWestfalen).ShouldBe(DateOnly.Parse(bis));

    [Fact]
    public void Feiertage_richten_sich_nach_dem_Land()
    {
        var fronleichnam = new DateOnly(2027, 5, 27);
        Arbeitstage.Ist(fronleichnam, Bundesland.NordrheinWestfalen).ShouldBeFalse();
        Arbeitstage.Ist(fronleichnam, Bundesland.Berlin).ShouldBeTrue();
        Arbeitstage.Ist(new(2026, 12, 25), null).ShouldBeTrue();
        Arbeitstage.Ist(new(2026, 12, 27), null).ShouldBeFalse();
    }
}
