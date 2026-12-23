namespace CorePerfect.Ressourcen.Tests;

public sealed class RessourcenTests
{
    private static readonly Guid Halle = Guid.NewGuid(), A = Guid.NewGuid(), B = Guid.NewGuid(), Platz = Guid.NewGuid();
    private static readonly Raumbaum Baum = new(new Dictionary<Guid, Guid?> { [Halle] = null, [A] = Halle, [B] = Halle, [Platz] = null });
    private static readonly DateTime Montag = new(2026, 12, 21);

    private static Belegungseintrag E(string s, Guid raum, int von, int bis, Belegungsart art = Belegungsart.Termin, string? gemeinsam = null) =>
        new(s, raum, Montag.AddHours(von), Montag.AddHours(bis), s, art, Gemeinsam: gemeinsam);

    [Fact]
    public void Ganzes_und_Teil_belegen_sich_zwei_Teile_nicht_und_Kreise_schaden_nicht()
    {
        Baum.Ueberschneidet(Halle, A).ShouldBeTrue();
        Baum.Ueberschneidet(A, Halle).ShouldBeTrue();
        Baum.Ueberschneidet(A, B).ShouldBeFalse();
        Baum.WaereKreis(Halle, A).ShouldBeTrue();
        Baum.WaereKreis(A, Platz).ShouldBeFalse();
        new Raumbaum(new Dictionary<Guid, Guid?> { [A] = B, [B] = A }).Gehoert(A, Platz).ShouldBeFalse();
    }

    [Fact]
    public void Konflikte_ueber_Mitternacht_mit_Teilflaechen_ohne_Ausfall_und_ohne_Beruehrung()
    {
        string[] Paare(params Belegungseintrag[] e) => Belegungsregeln.Konflikte(e, Baum).Select(k => k.A.Schluessel + k.B.Schluessel).ToArray();
        Paare(E("a", A, 17, 19), E("h", Halle, 18, 20), E("b", B, 17, 19)).ShouldBe(["ah", "bh"]);
        Paare(E("a", A, 17, 18), E("b", A, 18, 19)).ShouldBeEmpty();
        Paare(E("a", A, 22, 25), E("b", A, 24, 26)).ShouldBe(["ab"]);
        Paare(E("a", A, 17, 19, Belegungsart.Ausfall), E("b", A, 17, 19)).ShouldBeEmpty();
        Paare(E("a", A, 17, 19, gemeinsam: "k"), E("b", A, 17, 19, gemeinsam: "k")).ShouldBeEmpty();
        Paare(E("a", A, 0, 24, Belegungsart.Sperre), E("b", Halle, 0, 24, Belegungsart.Sperre), E("c", A, 9, 10)).ShouldBe(["ac", "bc"]);
    }

    [Fact]
    public void Im_Weg_stehen_auch_Anfragen_und_Sperren_aber_nicht_der_Eintrag_selbst()
    {
        var neu = E("neu", A, 17, 19);
        Belegungsregeln.ImWeg(neu, [neu, E("s", Halle, 18, 24, Belegungsart.Sperre), E("f", A, 16, 18, Belegungsart.Anfrage), E("b", B, 17, 19), E("x", A, 17, 19, Belegungsart.Ausfall)], Baum)
            .Select(e => e.Schluessel).ShouldBe(["f", "s"]);
    }

    [Fact]
    public void Pruefung_zaehlt_ab_der_letzten_bestandenen()
    {
        var f = new Pruefintervall(6, new(2026, 3, 1));
        f.Faellig([]).ShouldBe(new(2026, 3, 1));
        Pruefergebnis[] p = [new(new(2026, 2, 1), true), new(new(2026, 5, 1), false)];
        f.Faellig(p).ShouldBe(new(2026, 8, 1));
        f.Zustand(p, new(2026, 5, 2)).ShouldBe(Pruefzustand.NichtBestanden);
        f.Zustand([p[0]], new(2026, 5, 2)).ShouldBe(Pruefzustand.InOrdnung);
        f.Zustand([p[0]], new(2026, 7, 2)).ShouldBe(Pruefzustand.Bald);
        f.Zustand([p[0]], new(2026, 8, 1)).ShouldBe(Pruefzustand.Bald);
        f.Zustand([p[0]], new(2026, 8, 2)).ShouldBe(Pruefzustand.Ueberfaellig);
        new Pruefintervall(0, new(2026, 1, 1)).Gueltig.ShouldBeFalse();
    }

    [Theory]
    [InlineData("2026-02-10", "2027-03-01")]   // etwas früher zählt schon für diesen März
    [InlineData("2026-01-10", "2026-03-01")]   // viel früher nicht
    [InlineData("2026-05-20", "2027-03-01")]   // zu spät verschiebt nichts
    [InlineData("2028-04-01", "2029-03-01")]   // ausgelassene Jahre werden nicht nachgeholt
    public void Fester_Stichtag_bleibt_stehen(string geprueft, string faellig) =>
        new Pruefintervall(12, new(2026, 3, 1), true).Faellig([new(DateOnly.Parse(geprueft), true)]).ShouldBe(DateOnly.Parse(faellig));

    [Fact]
    public void Fester_Stichtag_am_Monatsende_wandert_nicht() =>
        new Pruefintervall(1, new(2026, 1, 31), true).Faellig([new(new(2026, 2, 28), true)]).ShouldBe(new(2026, 3, 31));

    [Fact]
    public void Mangel_geht_nur_erlaubte_Wege_und_verlangt_wo_noetig_eine_Bemerkung()
    {
        Mangelablauf.Hindernis(Mangelstatus.Gemeldet, Mangelstatus.Behoben, null).ShouldBeNull();
        Mangelablauf.Hindernis(Mangelstatus.Gemeldet, Mangelstatus.Weitergegeben, " ").ShouldNotBeNull();
        Mangelablauf.Hindernis(Mangelstatus.Weitergegeben, Mangelstatus.Weitergegeben, "Firma").ShouldBeNull();
        Mangelablauf.Hindernis(Mangelstatus.InArbeit, Mangelstatus.Gemeldet, null).ShouldNotBeNull();
        Mangelablauf.Hindernis(Mangelstatus.Behoben, Mangelstatus.InArbeit, "doch nicht").ShouldBe("Dieser Mangel ist schon erledigt.");
        Enum.GetValues<Mangelstatus>().Where(s => s.Abgeschlossen()).ShouldAllBe(s => s.Weiter().Count == 0);
    }

    [Fact]
    public void Merkmale_pruefen_genau_einen_Wert_ihres_Typs_und_unbekannt_ist_keine_Absage()
    {
        var (rasen, asche) = (Guid.NewGuid(), Guid.NewGuid());
        var boden = new Merkmalsregel("Boden", Merkmalstyp.Auswahl, Auswahl: new Dictionary<Guid, string> { [rasen] = "Kunstrasen", [asche] = "Asche" });
        boden.Fehler(new(Auswahl: rasen)).ShouldBeNull();
        boden.Fehler(new(Auswahl: Guid.NewGuid())).ShouldNotBeNull();
        boden.Fehler(new(Zahl: 3, Auswahl: rasen)).ShouldNotBeNull();
        boden.Fehler(new(Text: "Kunstrasen")).ShouldNotBeNull();
        boden.Anzeige(new(Auswahl: asche)).ShouldBe("Asche");
        boden.Erfuellt(new(Auswahl: rasen), new(Auswahl: asche)).ShouldBe(false);
        var flaeche = new Merkmalsregel("Fläche", Merkmalstyp.Zahl, "m²");
        flaeche.Fehler(new(Zahl: -1)).ShouldNotBeNull();
        flaeche.Fehler(default).ShouldNotBeNull();
        flaeche.Erfuellt(new(Zahl: 400), new(Zahl: 300)).ShouldBe(true);
        flaeche.Erfuellt(null, new(Zahl: 300)).ShouldBeNull();
    }
}
