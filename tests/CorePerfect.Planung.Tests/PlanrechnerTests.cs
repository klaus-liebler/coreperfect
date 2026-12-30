namespace CorePerfect.Planung.Tests;

public sealed class PlanrechnerTests
{
    private static readonly Planmerkmal Kategorie = new("kategorie", "Kategorie", [new("miete", "Miete"), new("baelle", "Bälle"), new("beitrag", "Beiträge")]);
    private static readonly Planmerkmal Gruppe = new("gruppe", "Gruppe", [new("", "alle gemeinsam"), new("t", "Tennis"), new("s", "Schach")]);

    private static Geldfakt F(Geldart art, long betrag, string kategorie, string gruppe = "", Geldseite seite = Geldseite.Ausgabe) =>
        new(art, seite, betrag, new Dictionary<string, string> { ["kategorie"] = kategorie, ["gruppe"] = gruppe });

    private static Planbild Rechnen(Planmerkmal nach, bool vorbei, params Geldfakt[] fakten) => Planrechner.Rechnen(fakten, nach, vorbei);

    [Fact]
    public void Rest_ist_Plan_ohne_Ist_und_Vorgemerktes()
    {
        var z = Rechnen(Kategorie, false, F(Geldart.Plan, 1000, "miete"), F(Geldart.Ist, 300, "miete"), F(Geldart.Ist, 200, "miete"), F(Geldart.Vorgemerkt, 100, "miete")).Zeilen.ShouldHaveSingleItem();
        (z.PlanCent, z.IstCent, z.VorgemerktCent, z.RestCent, z.VoraussichtCent, z.Lage).ShouldBe((1000, 500, 100, 400, 1000, Planlage.ImPlan));
    }

    [Fact]
    public void Voraussicht_rechnet_je_Posten_damit_sich_Ueberziehung_und_Rest_nicht_aufheben()
    {
        var b = Rechnen(Kategorie, false, F(Geldart.Plan, 1000, "baelle", "t"), F(Geldart.Ist, 1500, "baelle", "t"), F(Geldart.Plan, 1000, "baelle", "s"));
        b.Ausgaben.VoraussichtCent.ShouldBe(2500);
        b.Ausgaben.RestCent.ShouldBe(500);
    }

    [Fact]
    public void Feiner_Zugeordnetes_rechnet_gegen_den_allgemeinen_Posten()
    {
        var plan = F(Geldart.Plan, 1000, "miete");
        var ist = F(Geldart.Ist, 300, "miete", "t");
        Rechnen(Kategorie, false, plan, ist).Ausgaben.VoraussichtCent.ShouldBe(1300);
        var gemeinsam = ist with { Posten = Geldfakt.Schluessel(plan.Merkmale) };
        Rechnen(Kategorie, false, plan, gemeinsam).Ausgaben.VoraussichtCent.ShouldBe(1000);
        Rechnen(Gruppe, false, plan, gemeinsam).Zeilen.Select(z => (z.Schluessel, z.PlanCent, z.IstCent)).ShouldBe([("", 1000L, 0L), ("t", null, 300L)]);
    }

    [Fact]
    public void Nach_Jahresende_zaehlt_nur_das_Ist()
    {
        var b = Rechnen(Kategorie, true, F(Geldart.Plan, 1000, "miete"), F(Geldart.Ist, 700, "miete"), F(Geldart.Vorgemerkt, 100, "miete"));
        b.Ausgaben.VoraussichtCent.ShouldBe(700);
        b.VoraussichtCent.ShouldBe(-700);
    }

    [Fact]
    public void Ohne_Plan_gibt_es_keinen_Rest_aber_eine_Voraussicht()
    {
        var z = Rechnen(Kategorie, false, F(Geldart.Ist, 300, "miete"), F(Geldart.Vorgemerkt, 50, "miete")).Zeilen.ShouldHaveSingleItem();
        z.PlanCent.ShouldBeNull();
        z.RestCent.ShouldBeNull();
        z.VoraussichtCent.ShouldBe(350);
        z.Lage.ShouldBe(Planlage.OhnePlan);
    }

    [Fact]
    public void Zeilen_folgen_dem_Merkmal_und_trennen_die_Seiten()
    {
        var b = Rechnen(Gruppe, false, F(Geldart.Ist, 1, "miete", "s"), F(Geldart.Ist, 2, "miete", "t"), F(Geldart.Ist, 3, "miete"), F(Geldart.Ist, 9, "beitrag", "s", Geldseite.Einnahme), F(Geldart.Ist, 4, "miete", "fremd"));
        b.Zeilen.Select(z => (z.Schluessel, z.Seite, z.IstCent)).ShouldBe(
            [("s", Geldseite.Einnahme, 9), ("", Geldseite.Ausgabe, 3), ("t", Geldseite.Ausgabe, 2), ("s", Geldseite.Ausgabe, 1), ("fremd", Geldseite.Ausgabe, 4)]);
        b.IstCent.ShouldBe(-1);
    }

    [Theory]
    [InlineData(Geldseite.Ausgabe, 1000L, 899, false, Planlage.ImPlan)]
    [InlineData(Geldseite.Ausgabe, 1000L, 900, false, Planlage.Knapp)]
    [InlineData(Geldseite.Ausgabe, 1000L, 1000, false, Planlage.Knapp)]
    [InlineData(Geldseite.Ausgabe, 1000L, 1001, false, Planlage.UeberPlan)]
    [InlineData(Geldseite.Ausgabe, 0L, 0, false, Planlage.ImPlan)]
    [InlineData(Geldseite.Ausgabe, 0L, 1, false, Planlage.UeberPlan)]
    [InlineData(Geldseite.Einnahme, 1000L, 999, false, Planlage.FehltNoch)]
    [InlineData(Geldseite.Einnahme, 1000L, 999, true, Planlage.UnterPlan)]
    [InlineData(Geldseite.Einnahme, 1000L, 1000, true, Planlage.Erreicht)]
    [InlineData(Geldseite.Einnahme, null, 1000, true, Planlage.OhnePlan)]
    public void Lage(Geldseite seite, long? plan, long gebunden, bool vorbei, Planlage erwartet) => Planrechner.Lage(seite, plan, gebunden, vorbei).ShouldBe(erwartet);

    [Fact]
    public void Filtern_nimmt_nur_passende_und_leer_heisst_ohne_Zuordnung()
    {
        Geldfakt[] alle = [F(Geldart.Ist, 1, "miete"), F(Geldart.Ist, 2, "miete", "t"), F(Geldart.Ist, 4, "beitrag", "t", Geldseite.Einnahme)];
        Planrechner.Filtern(alle, new Dictionary<string, string> { ["gruppe"] = "" }).Sum(f => f.BetragCent).ShouldBe(1);
        Planrechner.Filtern(alle, new Dictionary<string, string> { ["gruppe"] = "t" }).Sum(f => f.BetragCent).ShouldBe(6);
        Planrechner.Filtern(alle, new Dictionary<string, string> { ["gruppe"] = "t" }, Geldseite.Ausgabe).Sum(f => f.BetragCent).ShouldBe(2);
    }

    [Fact]
    public void Vergleich_nennt_Neues_Geaendertes_und_Weggefallenes()
    {
        var a = Planrechner.Vergleichen(new Dictionary<string, long> { ["gleich"] = 5, ["mehr"] = 10, ["weg"] = 7 }, new Dictionary<string, long> { ["neu"] = 3, ["mehr"] = 12, ["gleich"] = 5 });
        a.Select(p => (p.Posten, p.AltCent, p.NeuCent, p.DifferenzCent)).ShouldBe([("neu", null, 3, 3), ("mehr", 10, 12, 2), ("weg", 7, null, -7)]);
    }
}
