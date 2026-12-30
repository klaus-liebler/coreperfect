using CorePerfect.Abstimmungen;

namespace CorePerfect.Abstimmungen.Tests;

public class WahlauswertungTests
{
    private static readonly Guid[] P = [.. Enumerable.Range(1, 5).Select(i => new Guid(i, 0, 0, new byte[8]))];

    private static List<Personenstimmen> S(params int[] stimmen) => [.. stimmen.Select((s, i) => new Personenstimmen(P[i], s))];

    [Theory]
    [InlineData(Mehrheit.Einfach, 5, 5, false)]
    [InlineData(Mehrheit.Einfach, 6, 5, true)]
    [InlineData(Mehrheit.Einfach, 0, 0, false)]
    [InlineData(Mehrheit.ZweiDrittel, 2, 1, true)]
    [InlineData(Mehrheit.ZweiDrittel, 65, 34, false)]
    [InlineData(Mehrheit.DreiViertel, 3, 1, true)]
    [InlineData(Mehrheit.DreiViertel, 74, 26, false)]
    [InlineData(Mehrheit.Einstimmig, 9, 0, true)]
    [InlineData(Mehrheit.Einstimmig, 9, 1, false)]
    public void Mehrheiten(Mehrheit m, int ja, int nein, bool erreicht) => Mehrheitsregel.Erreicht(m, ja, nein).ShouldBe(erreicht);

    [Fact]
    public void Ein_Sitz_braucht_mehr_als_die_Haelfte_sonst_Stichwahl()
    {
        Wahlauswertung.Auswerten(S(5, 4)).Gewaehlt.ShouldBe([P[0]]);
        Wahlauswertung.Auswerten(S(5, 4), weitereGueltige: 3).ShouldSatisfyAllConditions(e => e.Gewaehlt.ShouldBeEmpty(), e => e.Strittig.ShouldBe([P[0], P[1]]), e => e.OffeneSitze.ShouldBe(1));
        Wahlauswertung.Auswerten(S(3, 4, 3)).Strittig.ShouldBe([P[1], P[0], P[2]]);   // Gleichstand auf Platz zwei: alle dort
        Wahlauswertung.Auswerten(S(4, 3, 1)).Strittig.ShouldBe([P[0], P[1]]);
    }

    [Fact]
    public void Relativ_genuegt_die_hoechste_Zahl_Gleichstand_bleibt_offen()
    {
        Wahlauswertung.Auswerten(S(4, 3, 3), relativ: true).Gewaehlt.ShouldBe([P[0]]);
        Wahlauswertung.Auswerten(S(4, 4, 1), relativ: true).Strittig.ShouldBe([P[0], P[1]]);
        Wahlauswertung.Auswerten(S(0, 0), relativ: true).Strittig.Count.ShouldBe(2);
    }

    [Fact]
    public void Bei_mehreren_Sitzen_geht_es_nur_um_die_strittigen_weiter()
    {
        Wahlauswertung.Auswerten(S(9, 7, 5, 2), 3).ShouldSatisfyAllConditions(e => e.Gewaehlt.ShouldBe([P[0], P[1], P[2]]), e => e.OffeneSitze.ShouldBe(0));
        var e = Wahlauswertung.Auswerten(S(9, 5, 5, 5, 1), 3);
        (e.Gewaehlt.Single(), e.OffeneSitze).ShouldBe((P[0], 2));
        e.Strittig.ShouldBe([P[1], P[2], P[3]]);
        Wahlauswertung.Auswerten(S(9, 0, 0), 2).ShouldSatisfyAllConditions(x => x.Gewaehlt.ShouldBe([P[0]]), x => x.OffeneSitze.ShouldBe(1));
    }

    [Fact]
    public void Unsinnige_Angaben_sind_ein_Fehler()
    {
        Should.Throw<ArgumentException>(() => Wahlauswertung.Auswerten(S(-1)));
        Should.Throw<ArgumentException>(() => Wahlauswertung.Auswerten(S(1), 0));
    }

    [Fact]
    public void Listen_bekommen_Sitze_nach_Hoechstzahlen_in_ihrer_Reihenfolge()
    {
        Guid[] a = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()], b = [Guid.NewGuid(), Guid.NewGuid()], c = [Guid.NewGuid()];
        // 60 / 30 / 10 auf 5 Sitze: Höchstzahlen 60, 30, 20, 12, dann 10 (B und C gleichauf)
        var e = Wahlauswertung.NachListen([new(60, a), new(30, b), new(10, c)], 4);
        e.Gewaehlt.ShouldBe([a[0], b[0], a[1], a[2]]);
        (e.Strittig.Count, e.OffeneSitze).ShouldBe((0, 0));
        e = Wahlauswertung.NachListen([new(60, a), new(30, b), new(10, c)], 5);
        (e.Gewaehlt.Count, e.OffeneSitze).ShouldBe((4, 1));
        e.Strittig.ShouldBe([b[1], c[0]]);
        Wahlauswertung.NachListen([new(60, a), new(30, b), new(10, c)], 6).Gewaehlt.Count.ShouldBe(6);
    }

    [Fact]
    public void Zu_kurze_Listen_und_Listen_ohne_Stimme()
    {
        Guid[] a = [Guid.NewGuid()], b = [Guid.NewGuid(), Guid.NewGuid()], c = [Guid.NewGuid()];
        var e = Wahlauswertung.NachListen([new(90, a), new(10, b), new(0, c)], 4);
        e.Gewaehlt.ShouldBe([a[0], b[0], b[1]]);
        (e.Strittig.Count, e.OffeneSitze).ShouldBe((0, 1));
        Wahlauswertung.NachListen([new(0, a)], 1).Gewaehlt.ShouldBeEmpty();
    }
}
