namespace CorePerfect.Personen.Tests;

public class ZusammenfuehrungTests
{
    private sealed record Angabe(string Bereich, DateOnly Von, DateOnly? Bis);

    private static DateOnly J(int jahr) => new(jahr, 1, 1);

    private static IReadOnlyList<Uebernahme<Angabe>> Luecken(Angabe[] doppelt, params Angabe[] bleibend) =>
        Zusammenfuehrung.Luecken(doppelt, bleibend, (d, b) => d.Bereich == b.Bereich, a => new Zeitspanne(a.Von, a.Bis));

    [Fact]
    public void Der_bleibende_hat_recht_der_doppelte_fuellt_die_Luecken()
    {
        var u = Luecken([new("Fußball", J(2010), null)], new("Fußball", J(2020), null), new("Fußball", J(2012), J(2015))).Single();
        u.Zeitraeume.ShouldBe([new(J(2010), J(2012)), new(J(2015), J(2020))]);
        (u.Vollstaendig, u.Entfaellt).ShouldBe((false, false));
    }

    [Fact]
    public void Gleicher_Zeitraum_entfaellt_anderer_Gegenstand_geht_ganz_ueber()
    {
        var u = Luecken([new("Fußball", J(2020), null), new("Tennis", J(2020), J(2022))], new Angabe("Fußball", J(2020), null));
        u[0].Entfaellt.ShouldBeTrue();
        u[1].Vollstaendig.ShouldBeTrue();
    }

    [Fact]
    public void Bis_gehoert_nicht_mehr_dazu()
    {
        Zusammenfuehrung.Ohne(new(J(2010), J(2012)), [new(J(2012), null)]).ShouldBe([new(J(2010), J(2012))]);
        Zusammenfuehrung.Ohne(new(J(2010), null), [new(J(2005), J(2011))]).ShouldBe([new(J(2011), null)]);
        // überlappende Belegungen (verschiedene Gegenstände zusammengefasst) kürzen das Ende nie wieder ein
        Zusammenfuehrung.Ohne(new(J(2010), J(2020)), [new(J(2010), J(2018)), new(J(2011), J(2012))]).ShouldBe([new(J(2018), J(2020))]);
    }

    [Fact]
    public void Kette_fuehrt_zum_heute_gueltigen_Eintrag()
    {
        var kette = new Dictionary<string, string> { ["a"] = "b", ["b"] = "c", ["x"] = "c" };
        Zusammenfuehrung.Bleibend("a", kette).ShouldBe("c");
        Zusammenfuehrung.Bleibend("c", kette).ShouldBe("c");
        Zusammenfuehrung.Aufgegangen("c", kette).ShouldBe(["a", "b", "x"], ignoreOrder: true);
        Zusammenfuehrung.Aufgegangen("b", kette).ShouldBe(["a"]);
        Zusammenfuehrung.Aufgegangen("a", kette).ShouldBeEmpty();
        Should.Throw<InvalidOperationException>(() => Zusammenfuehrung.Bleibend("a", new Dictionary<string, string> { ["a"] = "b", ["b"] = "a" }));
    }
}
