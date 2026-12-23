using CorePerfect.Oberflaeche.Components;

namespace CorePerfect.Oberflaeche.Tests;

public class KalendersichtTests
{
    private static readonly DateOnly Mo = new(2026, 12, 21);

    private static Kalenderposten E(string name, int tag, string von, string bis) =>
        new(name, Mo.AddDays(tag).ToDateTime(TimeOnly.Parse(von)), Mo.AddDays(tag).ToDateTime(TimeOnly.Parse(bis)), name);

    [Fact]
    public void Monat_zeigt_ganze_Wochen()
    {
        Assert.Equal((new DateOnly(2026, 11, 30), new DateOnly(2027, 1, 3)), Kalendersicht.Zeitraum(Kalenderansicht.Monat, new(2026, 12, 24)));
        Assert.Equal((Mo, Mo.AddDays(6)), Kalendersicht.Zeitraum(Kalenderansicht.Woche, new(2026, 12, 27)));
        Assert.Equal(new DateOnly(2027, 2, 28), Kalendersicht.Blaettern(Kalenderansicht.Monat, new(2027, 1, 31), 1));
    }

    [Fact]
    public void Gleichzeitiges_steht_nebeneinander_der_Rest_ueber_die_ganze_Breite()
    {
        var plan = Kalendersicht.Raster([E("a", 0, "17:00", "18:30"), E("b", 0, "17:15", "18:00"), E("c", 0, "18:00", "19:00"), E("d", 0, "19:00", "20:00"), E("e", 1, "17:00", "18:00")], Mo);
        Assert.Equal([("a", 0, 2), ("b", 1, 2), ("c", 1, 2), ("d", 0, 1)], plan.Select(p => (p.Eintrag.Titel, p.Spur, p.Spuren)));
        Assert.Equal((68, 6), (plan[0].Beginn, plan[0].Dauer));
        Assert.Equal((8, 20), Kalendersicht.Stunden(plan));
        Assert.Equal((6, 22), Kalendersicht.Stunden(Kalendersicht.Raster([E("früh", 0, "06:15", "07:00"), E("spät", 0, "21:00", "21:50")], Mo)));
    }

    [Fact]
    public void Ueber_Mitternacht_und_ganztags()
    {
        var nacht = new Kalenderposten("n", Mo.ToDateTime(new(22, 0)), Mo.AddDays(1).ToDateTime(new(1, 0)), "Nacht");
        Assert.Equal(88, Kalendersicht.Raster([nacht], Mo).Single().Beginn);
        Assert.Equal((0, 4), (Kalendersicht.Raster([nacht], Mo.AddDays(1)).Single().Beginn, Kalendersicht.Raster([nacht], Mo.AddDays(1)).Single().Dauer));
        Assert.False(new Kalenderposten("x", Mo.ToDateTime(new(22, 0)), Mo.AddDays(1).ToDateTime(TimeOnly.MinValue), "bis 24 Uhr").AmTag(Mo.AddDays(1)));
        var lager = new Kalenderposten("l", Mo.ToDateTime(TimeOnly.MinValue), Mo.AddDays(2).ToDateTime(TimeOnly.MinValue), "Zeltlager", Ganztags: true);
        Assert.True(lager.AmTag(Mo.AddDays(2)));
        Assert.Empty(Kalendersicht.Raster([lager], Mo));
        Assert.Equal(["Zeltlager", "Nacht"], Kalendersicht.AmTag([nacht, lager], Mo).Select(e => e.Titel));
    }
}
