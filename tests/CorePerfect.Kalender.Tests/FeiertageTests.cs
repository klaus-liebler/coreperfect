namespace CorePerfect.Kalender.Tests;

public class FeiertageTests
{
    [Theory]
    [InlineData(2008, 3, 23)]
    [InlineData(2019, 4, 21)]
    [InlineData(2024, 3, 31)]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2038, 4, 25)]
    public void Ostersonntag(int jahr, int monat, int tag) => Feiertage.Ostersonntag(jahr).ShouldBe(new DateOnly(jahr, monat, tag));

    /// <summary>Landesweite Feiertage 2027 einschließlich derer, die auf einen Sonntag fallen.</summary>
    [Theory]
    [InlineData(Bundesland.BadenWuerttemberg, 12)]
    [InlineData(Bundesland.Bayern, 12)]
    [InlineData(Bundesland.Berlin, 10)]
    [InlineData(Bundesland.Brandenburg, 12)]
    [InlineData(Bundesland.Bremen, 10)]
    [InlineData(Bundesland.Hamburg, 10)]
    [InlineData(Bundesland.Hessen, 10)]
    [InlineData(Bundesland.MecklenburgVorpommern, 11)]
    [InlineData(Bundesland.Niedersachsen, 10)]
    [InlineData(Bundesland.NordrheinWestfalen, 11)]
    [InlineData(Bundesland.RheinlandPfalz, 11)]
    [InlineData(Bundesland.Saarland, 12)]
    [InlineData(Bundesland.Sachsen, 11)]
    [InlineData(Bundesland.SachsenAnhalt, 11)]
    [InlineData(Bundesland.SchleswigHolstein, 10)]
    [InlineData(Bundesland.Thueringen, 11)]
    public void Anzahl_je_Land(Bundesland land, int anzahl) => Feiertage.Fuer(2027, land).Count(f => f.Landesweit).ShouldBe(anzahl);

    [Fact]
    public void Nordrhein_Westfalen_2027() => Feiertage.Fuer(2027, Bundesland.NordrheinWestfalen).Select(f => (f.Datum.Month, f.Datum.Day, f.Name)).ShouldBe(
    [
        (1, 1, "Neujahr"), (3, 26, "Karfreitag"), (3, 29, "Ostermontag"), (5, 1, "Tag der Arbeit"), (5, 6, "Christi Himmelfahrt"), (5, 17, "Pfingstmontag"),
        (5, 27, "Fronleichnam"), (10, 3, "Tag der Deutschen Einheit"), (11, 1, "Allerheiligen"), (12, 25, "1. Weihnachtstag"), (12, 26, "2. Weihnachtstag"),
    ]);

    [Theory]
    [InlineData(2022, 16)]   // der 23. ist selbst ein Mittwoch: eine Woche davor
    [InlineData(2023, 22)]
    [InlineData(2026, 18)]
    public void Buss_und_Bettag_ist_der_Mittwoch_vor_dem_23_November(int jahr, int tag) =>
        Feiertage.Fuer(jahr, Bundesland.Sachsen).Single(f => f.Name == "Buß- und Bettag").Datum.ShouldBe(new DateOnly(jahr, 11, tag));

    [Fact]
    public void Sonderfaelle()
    {
        Feiertage.Am(new(2022, 3, 8), Bundesland.MecklenburgVorpommern).ShouldBeNull();
        Feiertage.Am(new(2023, 3, 8), Bundesland.MecklenburgVorpommern)!.Name.ShouldBe("Internationaler Frauentag");
        Feiertage.Am(new(2025, 5, 8), Bundesland.Berlin).ShouldNotBeNull();
        Feiertage.Am(new(2025, 5, 8), Bundesland.Hamburg).ShouldBeNull();
        Feiertage.Am(new(2026, 5, 8), Bundesland.Berlin).ShouldBeNull();
        Feiertage.Am(new(2027, 8, 15), Bundesland.Saarland)!.Landesweit.ShouldBeTrue();
        Feiertage.Am(new(2027, 8, 15), Bundesland.Bayern)!.Landesweit.ShouldBeFalse();
        Feiertage.Am(new(2017, 1, 1), Bundesland.Bayern).ShouldBeNull();
        Should.Throw<ArgumentOutOfRangeException>(() => Feiertage.Fuer(2017, Bundesland.Bayern));
        Bundesland.Thueringen.Name().ShouldBe("Thüringen");
    }
}
