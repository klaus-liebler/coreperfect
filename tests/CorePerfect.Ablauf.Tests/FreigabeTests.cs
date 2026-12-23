using CorePerfect.Ablauf;

namespace CorePerfect.Ablauf.Tests;

public sealed class FreigabeTests
{
    [Fact]
    public void Erklaerung_nennt_Grund_wer_darf_und_Abhilfe()
    {
        Freigabe.Ja.Erklaerung.ShouldBeEmpty();
        Freigabe.Nein("X", "Das Jahr ist abgeschlossen.", "Kasse", new("Jahr öffnen", "jahr")).Erklaerung
            .ShouldBe("Das Jahr ist abgeschlossen. Wer darf: Kasse. Abhilfe: Jahr öffnen.");
    }

    [Fact]
    public void Die_erste_Sperre_gilt_und_wird_zum_fachlichen_Fehler()
    {
        var sperre = Freigabe.Alle(Freigabe.Ja, Freigabe.Nein("A", "erste"), Freigabe.Nein("B", "zweite"));
        Should.Throw<FachlicherFehler>(sperre.Sicherstellen).AlsFreigabe.ShouldBe(sperre);
        sperre.Grundcode.ShouldBe("A");
        Should.NotThrow(Freigabe.Alle().Sicherstellen);
    }

    [Fact]
    public void Ohne_Kennzeichnung_ist_der_erste_Schritt_der_Hauptschritt()
    {
        NaechsteSchritte.Mit("Fertig").Hauptschritt.ShouldBeNull();
        NaechsteSchritte.Mit("Fertig", new("a", "a"), new("b", "b")).Hauptschritt!.Text.ShouldBe("a");
        NaechsteSchritte.Mit("Fertig", new("a", "a"), new("b", "b", true)).Hauptschritt!.Text.ShouldBe("b");
    }
}
