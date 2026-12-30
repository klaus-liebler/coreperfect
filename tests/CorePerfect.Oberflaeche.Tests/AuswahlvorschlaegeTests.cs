using CorePerfect.Oberflaeche.Components;

namespace CorePerfect.Oberflaeche.Tests;

public class AuswahlvorschlaegeTests
{
    private static readonly Auswahleintrag[] Alle =
    [
        new(Guid.NewGuid(), "Bergmann, Ole", "Jahrgang 2015"), new(Guid.NewGuid(), "Brinkmann, Anna", "Greven"), new(Guid.NewGuid(), "Brinkmann, Jonas", "Handorf"), new(Guid.NewGuid(), "Hoffmann, Ute"),
        new(Guid.NewGuid(), "Meyer, Jan", "1980"), new(Guid.NewGuid(), "Meyer, Jan", "2012"),
    ];

    private static string[] Finden(string? text, int hoechstens = 10) => [.. Auswahlvorschlaege.Finden(Alle, text, hoechstens).Select(e => e.Text)];

    [Fact]
    public void Findet_mit_Tippfehler_und_Zusatz_und_begrenzt()
    {
        Finden("Hofman").ShouldBe(["Hoffmann, Ute"]);
        Finden("anna brinkman").ShouldBe(["Brinkmann, Anna"]);
        Finden("Brinkmann Handorf").ShouldBe(["Brinkmann, Jonas"]);
        Finden(null, 2).ShouldBe(["Bergmann, Ole", "Brinkmann, Anna"]);
        Finden("xyz").ShouldBeEmpty();
    }

    [Fact]
    public void Beim_Verlassen_gilt_nur_ein_eindeutiger_Name()
    {
        Auswahlvorschlaege.Genau(Alle, " hoffmann ute ").ShouldBe(Alle[3]);
        Auswahlvorschlaege.Genau(Alle, "Hoffmann").ShouldBeNull();
        Auswahlvorschlaege.Genau(Alle, "Meyer, Jan").ShouldBeNull();   // zwei Personen: nicht raten
        Auswahlvorschlaege.Genau(Alle, "Meyer, Jan (2012)").ShouldBe(Alle[5]);
        Auswahlvorschlaege.Genau(Alle, "  ").ShouldBeNull();
    }

    [Fact]
    public void Im_Feld_steht_der_Zusatz_nur_bei_gleichen_Namen()
    {
        Auswahlvorschlaege.Feldtext(Alle, Alle[5]).ShouldBe("Meyer, Jan (2012)");
        Auswahlvorschlaege.Feldtext(Alle, Alle[1]).ShouldBe("Brinkmann, Anna");
    }
}
