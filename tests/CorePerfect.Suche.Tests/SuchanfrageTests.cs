namespace CorePerfect.Suche.Tests;

public sealed class SuchanfrageTests
{
    [Theory]
    [InlineData("Brinkman", "Jonas Brinkmann")]
    [InlineData("Muller", "Petra Müller")]
    [InlineData("Hofman", "Ute Hoffmann")]
    [InlineData("Hofman ute", "Ute Hoffmann")]
    [InlineData("Turneir", "Turnier der E-Jugend")]
    [InlineData("Yildiz", "Can Yıldız")]
    [InlineData("jhv 2027", "JHV 2027")]
    public void Verzeiht_Tippfehler(string eingabe, string titel) => new Suchanfrage(eingabe).Bewerten(titel).ShouldBeGreaterThan(0);

    [Theory]
    [InlineData("Turnier", "Trainerin Lena")]
    [InlineData("Vorstand", "Vorstellung")]
    [InlineData("Brinkmann Ute", "Jonas Brinkmann")]
    [InlineData("", "Jonas Brinkmann")]
    public void Findet_nicht_zu_viel(string eingabe, string titel) => new Suchanfrage(eingabe).Bewerten(titel).ShouldBe(0);

    [Fact]
    public void Titel_vor_Zusatz_und_genau_vor_aehnlich()
    {
        var s = new Suchanfrage("halle");
        var reihe = new[] { s.Bewerten("Halle Nord"), s.Bewerten("Neue Halle"), s.Bewerten("Sommerfest", "Halle Nord"), new Suchanfrage("hale").Bewerten("Halle Nord") };
        reihe.ShouldBe(reihe.OrderDescending());
        reihe.ShouldAllBe(r => r > 0);
    }

    [Fact]
    public void Woerter_duerfen_sich_auf_Titel_und_Zusatz_verteilen_und_leer_passt_immer()
    {
        new Suchanfrage("sommerfest vereinsheim").Passt("Sommerfest", "Vereinsheim, 6. Juli").ShouldBeTrue();
        new Suchanfrage(" .,").Passt("Sommerfest").ShouldBeTrue();
        new Suchanfrage("winter").Passt("Sommerfest", "Vereinsheim").ShouldBeFalse();
    }

    [Fact]
    public void Zwei_Tippfehler_nur_bei_gleichem_Anfang()
    {
        new Suchanfrage("Kortmann").Passt("Hartmann, Ole").ShouldBeFalse();
        new Suchanfrage("Kordman").Passt("Kortmann, Ole").ShouldBeTrue();
        new Suchanfrage("Vortmann").Passt("Kortmann, Ole").ShouldBeTrue();
    }

    [Fact]
    public void Tippfehler_im_hinteren_Teil_zusammengesetzter_Woerter()
    {
        new Suchanfrage("hauptversamlung").Passt("Jahreshauptversammlung 2027").ShouldBeTrue();
        new Suchanfrage("tunrier").Passt("Pfingstturnier").ShouldBeTrue();
        new Suchanfrage("Hofmann").Passt("Bergmann").ShouldBeFalse();
    }
}
