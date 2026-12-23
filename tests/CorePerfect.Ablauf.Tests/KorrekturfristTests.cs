using CorePerfect.Ablauf;

namespace CorePerfect.Ablauf.Tests;

public class KorrekturfristTests
{
    private static readonly DateTimeOffset Um = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(true, false, 30, null, "OK")]
    [InlineData(true, false, 31, null, Korrekturfrist.GrundFehlt)]
    [InlineData(true, false, 31, "  ", Korrekturfrist.GrundFehlt)]
    [InlineData(true, false, 31, "Zahlendreher", "OK")]
    [InlineData(false, true, 1, null, Korrekturfrist.GrundFehlt)]
    [InlineData(false, true, 1, "Zahlendreher", "OK")]
    [InlineData(false, false, 1, "Zahlendreher", Korrekturfrist.KeinRecht)]
    public void Eigene_kurz_ohne_Grund_sonst_mit(bool eigener, bool zustaendig, int minuten, string? grund, string code) =>
        Korrekturfrist.Pruefen(eigener, zustaendig, Um, Um.AddMinutes(minuten), grund, "die eintragende Person").Grundcode.ShouldBe(code);

    [Fact]
    public void Ohne_Zeitpunkt_nie_ohne_Grund_und_die_Frist_ist_einstellbar()
    {
        Korrekturfrist.OhneGrund(true, null, Um).ShouldBeFalse();
        Korrekturfrist.OhneGrund(true, Um, Um.AddMinutes(50), TimeSpan.FromHours(1)).ShouldBeTrue();
        Korrekturfrist.Ende(Um).ShouldBe(Um.AddMinutes(30));
        Korrekturfrist.Pruefen(true, false, Um, Um.AddHours(2), null, "x", TimeSpan.FromHours(1)).Text.ShouldContain("Nach 60 Minuten");
        Korrekturfrist.Grund(" ").ShouldStartWith("Fehleingabe");
        Korrekturfrist.Grund(" weil ").ShouldBe("weil");
    }
}
