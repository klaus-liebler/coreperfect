using CorePerfect.Ablauf;

namespace CorePerfect.Auslagen.Tests;

public class AuslagenTests
{
    private static readonly DateOnly Heute = new(2026, 5, 20);

    private static readonly Belegdatei Pdf = new("kasse/../bon.pdf", [.. "%PDF-1.7"u8]);

    private static Auslagenangabe Angabe => new(Heute, "Kabelbinder", 1250, Guid.NewGuid(), [Pdf]);

    [Fact]
    public void Unvollstaendige_Angaben_nennen_den_Grund()
    {
        var r = new Auslagenregeln(50_000, 90);
        r.Pruefen(Angabe, Heute).Erlaubt.ShouldBeTrue();
        r.Pruefen(Angabe with { Zweck = " " }, Heute).Grundcode.ShouldBe("ZWECK_FEHLT");
        r.Pruefen(Angabe with { BetragCent = 0 }, Heute).Grundcode.ShouldBe("BETRAG_UNGUELTIG");
        r.Pruefen(Angabe with { BetragCent = 50_001 }, Heute).Grundcode.ShouldBe("BETRAG_ZU_HOCH");
        r.Pruefen(Angabe with { Tag = Heute.AddDays(1) }, Heute).Grundcode.ShouldBe("TAG_UNGUELTIG");
        r.Pruefen(Angabe with { Tag = Heute.AddDays(-91) }, Heute).Grundcode.ShouldBe("ZU_ALT");
        r.Pruefen(Angabe with { Belege = [] }, Heute).Grundcode.ShouldBe("BELEG_FEHLT");
    }

    [Fact]
    public void Stand_folgt_aus_dem_Geschehenen()
    {
        Auslagenregeln.Stand(false, false, false, false, false).ShouldBe(Auslagenstand.Eingereicht);
        Auslagenregeln.Stand(false, false, true, false, false).ShouldBe(Auslagenstand.Freigegeben);
        Auslagenregeln.Stand(false, false, true, true, false).ShouldBe(Auslagenstand.InErstattung);
        Auslagenregeln.Stand(false, false, true, true, true).ShouldBe(Auslagenstand.Erstattet);
        Auslagenregeln.Stand(true, false, false, false, false).ShouldBe(Auslagenstand.Zurueckgegeben);
        Auslagenregeln.Stand(false, true, true, false, false).ShouldBe(Auslagenstand.Zurueckgezogen);
        Auslagenregeln.Stand(false, false, true, false, false, true).ShouldBe(Auslagenstand.Freigegeben);
        Auslagenregeln.Stand(false, false, true, false, true, true).ShouldBe(Auslagenstand.Gespendet);
        Enum.GetValues<Auslagenstand>().Where(Auslagenregeln.Zurueckziehbar).ShouldBe([Auslagenstand.Eingereicht, Auslagenstand.Freigegeben]);
    }

    [Fact]
    public void Verzichten_geht_nur_zeitnah_und_solange_kein_Geld_unterwegs_ist()
    {
        var r = new Auslagenregeln();
        r.Verzichten(Auslagenstand.Eingereicht, Heute, false, Heute).Erlaubt.ShouldBeTrue();
        r.Verzichten(Auslagenstand.Freigegeben, Heute.AddMonths(-3), false, Heute).Erlaubt.ShouldBeTrue();
        r.Verzichten(Auslagenstand.Freigegeben, Heute.AddMonths(-3).AddDays(-1), false, Heute).Grundcode.ShouldBe("VERZICHT_ZU_SPAET");
        r.Verzichten(Auslagenstand.Freigegeben, Heute, true, Heute).Grundcode.ShouldBe("SCHON_VERZICHTET");
        foreach (var stand in new[] { Auslagenstand.InErstattung, Auslagenstand.Erstattet, Auslagenstand.Zurueckgegeben, Auslagenstand.Zurueckgezogen, Auslagenstand.Gespendet })
        {
            r.Verzichten(stand, Heute, false, Heute).Grundcode.ShouldBe("NICHT_MOEGLICH");
        }
    }

    [Fact]
    public void Niemand_gibt_die_eigene_Auslage_frei()
    {
        var (ich, andere) = (Guid.NewGuid(), Guid.NewGuid());
        Auslagenregeln.Entscheiden(ich, ich, true, Auslagenstand.Eingereicht, "Vorstand").Grundcode.ShouldBe("EIGENE_AUSLAGE");
        Auslagenregeln.Entscheiden(ich, andere, false, Auslagenstand.Eingereicht, "Vorstand").Grundcode.ShouldBe("KEINE_FREIGABE");
        Auslagenregeln.Entscheiden(ich, andere, true, Auslagenstand.Freigegeben, "Vorstand").Grundcode.ShouldBe("SCHON_ENTSCHIEDEN");
        Auslagenregeln.Entscheiden(ich, andere, true, Auslagenstand.Eingereicht, "Vorstand").Erlaubt.ShouldBeTrue();
        Should.Throw<FachlicherFehler>(() => Auslagenregeln.Grund(" ")).Grundcode.ShouldBe("GRUND_FEHLT");
    }

    [Fact]
    public void Beleg_zaehlt_nach_dem_Inhalt_nicht_nach_dem_Namen()
    {
        var pdf = Belegpruefung.Pruefen([Pdf]).ShouldHaveSingleItem();
        (pdf.Dateiname, pdf.Medientyp).ShouldBe(("bon.pdf", "application/pdf"));
        Should.Throw<FachlicherFehler>(() => Belegpruefung.Pruefen([new("bon.jpg", [.. "MZ"u8])])).Grundcode.ShouldBe("BELEG_UNLESBAR");
        Should.Throw<FachlicherFehler>(() => Belegpruefung.Pruefen([new("x.pdf", new byte[Belegpruefung.HoechstensBytes + 1])])).Grundcode.ShouldBe("BELEG_ZU_GROSS");
        Should.Throw<FachlicherFehler>(() => Belegpruefung.Pruefen([.. Enumerable.Repeat(Pdf, 6)])).Grundcode.ShouldBe("ZU_VIELE_BELEGE");
    }
}
