using CorePerfect.Oberflaeche.Components;

namespace CorePerfect.Oberflaeche.Tests;

public sealed class ListenadresseTests
{
    [Fact]
    public void Leere_Werte_fallen_weg_und_Sonderzeichen_werden_geschuetzt()
    {
        Listenadresse.Bilden("veranstaltungen", ("q", "  "), ("status", null)).ShouldBe("veranstaltungen");
        Listenadresse.Bilden("veranstaltungen", ("q", "Fest & Spiele"), ("status", null), ("programm", "Versammlung")).ShouldBe("veranstaltungen?q=Fest%20%26%20Spiele&programm=Versammlung");
    }
}
