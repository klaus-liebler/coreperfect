using CorePerfect.Ablauf;

namespace CorePerfect.Ablauf.Tests;

public class AbwesenheitTests
{
    private static readonly DateOnly Tag = new(2027, 3, 10);
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    private static Abwesenheitszeit Zeit(Guid wer, Guid? vertretung) => new(wer, Tag.AddDays(-1), Tag.AddDays(1), vertretung);

    [Fact]
    public void Vertretung_geht_weiter_und_endet_bei_einem_Kreis()
    {
        Assert.Null(Abwesenheitsregeln.Vertretung(A, Tag, []));
        Assert.Equal(B, Abwesenheitsregeln.Vertretung(A, Tag, [Zeit(A, B)]));
        Assert.Null(Abwesenheitsregeln.Vertretung(A, Tag.AddDays(2), [Zeit(A, B)]));
        Assert.Equal(C, Abwesenheitsregeln.Vertretung(A, Tag, [Zeit(A, B), Zeit(B, C)]));
        Assert.Null(Abwesenheitsregeln.Vertretung(A, Tag, [Zeit(A, B), Zeit(B, A)]));
        Assert.Null(Abwesenheitsregeln.Vertretung(A, Tag, [Zeit(A, B), Zeit(B, null)]));
        Assert.True(Abwesenheitsregeln.VertrittAm(C, Tag, [Zeit(A, B), Zeit(B, C)]).SetEquals([A, B]));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(-3, 2, true)]
    [InlineData(2, 1, false)]
    [InlineData(-5, -1, false)]
    [InlineData(0, 400, false)]
    public void Zeitraum_wird_geprueft(int von, int bis, bool erlaubt) =>
        Assert.Equal(erlaubt, Abwesenheitsregeln.Pruefen(Tag.AddDays(von), Tag.AddDays(bis), Tag).Erlaubt);

    [Fact]
    public void Kette_fragt_nacheinander()
    {
        var jetzt = new DateTimeOffset(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var beginn = jetzt.AddDays(9);
        (Kettenstand, Guid?) Stand(DateTimeOffset wann, params Kettenanfrage[] anfragen) => Anfragekette.Stand([A, B, C], anfragen, p => p != B, wann, beginn);

        Assert.Equal((Kettenstand.Fragen, A), Stand(jetzt));
        Assert.Equal((Kettenstand.Wartet, null), Stand(jetzt.AddHours(23), new Kettenanfrage(A, jetzt, null)));
        // B kann an dem Tag nicht und wird übersprungen
        Assert.Equal((Kettenstand.Fragen, C), Stand(jetzt.AddHours(25), new Kettenanfrage(A, jetzt, null)));
        Assert.Equal((Kettenstand.Fragen, C), Stand(jetzt.AddMinutes(5), new Kettenanfrage(A, jetzt, false)));
        Assert.Equal((Kettenstand.Gefunden, null), Stand(jetzt.AddHours(30), new Kettenanfrage(A, jetzt, true), new Kettenanfrage(C, jetzt, null)));
        Assert.Equal((Kettenstand.Erschoepft, null), Stand(jetzt.AddHours(1), new Kettenanfrage(A, jetzt, false), new Kettenanfrage(C, jetzt, false)));
    }

    [Fact]
    public void Kurz_vor_dem_Termin_wird_schneller_weitergefragt()
    {
        var beginn = new DateTimeOffset(2027, 3, 10, 18, 0, 0, TimeSpan.Zero);
        Assert.Equal(TimeSpan.FromDays(1), Anfragekette.Wartezeit(beginn.AddDays(-7), beginn));
        Assert.Equal(TimeSpan.FromHours(4), Anfragekette.Wartezeit(beginn.AddDays(-2), beginn));
        Assert.Equal(TimeSpan.FromHours(1), Anfragekette.Wartezeit(beginn.AddHours(-10), beginn));
    }
}
