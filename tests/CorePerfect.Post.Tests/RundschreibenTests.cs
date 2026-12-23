namespace CorePerfect.Post.Tests;

public class RundschreibenTests
{
    private static readonly Angesprochen Kim = new("Kim", "Beispiel"), Eva = new("Eva", "Muster", true, "Dr."), Max = new("Max", "Muster", false);

    private static Rundschreibenangabe Angabe(string betreff = "Hallo", string text = "Text", Anredestil anrede = Anredestil.Neutral, string? gemeinsam = null) =>
        new(betreff, text, anrede, gemeinsam, new Dictionary<string, byte[]> { ["blob:a"] = [1], ["blob:b"] = [2] });

    [Fact]
    public void Anrede_je_Stil_und_ohne_Geschlecht_neutral()
    {
        Anreden.Fuer(Anredestil.Neutral, Eva).ShouldBe("Guten Tag Dr. Eva Muster");
        Anreden.Fuer(Anredestil.Freundlich, Kim).ShouldBe("Hallo Kim");
        Anreden.Fuer(Anredestil.Foermlich, Eva).ShouldBe("Sehr geehrte Frau Dr. Muster");
        Anreden.Fuer(Anredestil.Foermlich, Max).ShouldBe("Sehr geehrter Herr Muster");
        Anreden.Fuer(Anredestil.Foermlich, Kim).ShouldBe("Guten Tag Kim Beispiel");
        Anreden.Fuer(Anredestil.Gemeinsam, Kim, " Liebe Eltern, liebe Kinder, ").ShouldBe("Liebe Eltern, liebe Kinder");
    }

    [Fact]
    public void Nur_Bilder_im_Text_bleiben() =>
        Angabe(text: "x ![](blob:b)").Bereinigt().Bilder.Keys.ShouldBe(["blob:b"]);

    [Theory]
    [InlineData("", "Text", Anredestil.Neutral, null, "NACHRICHT_UNVOLLSTAENDIG")]
    [InlineData("a\nb", "Text", Anredestil.Neutral, null, "NACHRICHT_UNVOLLSTAENDIG")]
    [InlineData("Hallo", "", Anredestil.Neutral, null, "NACHRICHT_UNVOLLSTAENDIG")]
    [InlineData("Hallo", "Text", Anredestil.Gemeinsam, " ", "ANREDE_FEHLT")]
    [InlineData("Hallo", "Text", Anredestil.Gemeinsam, "Liebe Alle", null)]
    public void Pruefung_nennt_was_fehlt(string betreff, string text, Anredestil anrede, string? gemeinsam, string? grund)
    {
        var f = Angabe(betreff, text, anrede, gemeinsam).Pruefen();
        (f.Erlaubt ? null : f.Grundcode).ShouldBe(grund);
    }

    [Fact]
    public void Html_und_Klartext_haben_denselben_Inhalt()
    {
        var klar = Rundschreibentext.Klartext("Liebe Eltern, liebe Kinder", "**Bitte** kommen.", "Viele Grüße\nKim & Co");
        klar.ShouldBe("Liebe Eltern, liebe Kinder,\n\nBitte kommen.\n\nViele Grüße\nKim & Co");
        Rundschreibentext.Html(Rundschreibentext.AnredeAus(klar), "**Bitte** kommen.", "Viele Grüße\nKim & Co", _ => null)
            .ShouldBe("<p>Liebe Eltern, liebe Kinder,</p><p><strong>Bitte</strong> kommen.</p><p>Viele Gr&#252;&#223;e<br>Kim &amp; Co</p>");
        Rundschreibentext.AnredeAus("").ShouldBe("");
    }
}
