using CorePerfect.Ablauf;

namespace CorePerfect.Ablauf.Tests;

public class AutomatikTests
{
    private static readonly DateOnly Heute = new(2026, 5, 20);

    [Theory]
    [InlineData(-1, false, Verzugsstufe.Keiner)]
    [InlineData(0, false, Verzugsstufe.Keiner)]
    [InlineData(0, true, Verzugsstufe.Keiner)]
    [InlineData(1, false, Verzugsstufe.Erinnern)]
    [InlineData(6, false, Verzugsstufe.Erinnern)]
    [InlineData(7, false, Verzugsstufe.Weitergeben)]
    [InlineData(1, true, Verzugsstufe.Weitergeben)]
    public void Verzug_erst_erinnern_dann_weitergeben(int tageUeberfaellig, bool ohne, Verzugsstufe erwartet) =>
        Assert.Equal(erwartet, new Verzugsregel().Stufe(Heute.AddDays(-tageUeberfaellig), Heute, ohne));

    [Fact]
    public void Ohne_Frist_kein_Verzug() => Assert.Equal(Verzugsstufe.Keiner, new Verzugsregel().Stufe(null, Heute, true));

    [Fact]
    public void Gleiche_Laeufe_stehen_einmal_da_das_Neueste_zuerst()
    {
        var tag = Heute.ToDateTime(new TimeOnly(8, 0));
        var g = Automatikuebersicht.Zusammenfassen([new("Erinnert", tag, "Vortag"), new("Gelöscht", tag.AddHours(1), "Frist", "3 Dateien"), new("Erinnert", tag.AddHours(2), "Vortag")]);
        Assert.Equal(2, g.Count);
        Assert.Equal(("Erinnert", 2, tag.AddHours(2), 1), (g[0].Was, g[0].Laeufe, g[0].Zuletzt, g[0].Regeln.Count));
        Assert.Equal("3 Dateien", g[1].Umfaenge[0]);
    }
}
