namespace CorePerfect.Gestaltung.Tests;

public class GestaltungstextTests
{
    [Theory]
    [InlineData("Hallo\nWelt", "<p>Hallo<br>Welt</p>")]
    [InlineData("Eins\n\nZwei", "<p>Eins</p><p>Zwei</p>")]
    [InlineData("Eins\n\n<br>\n\nZwei", "<p>Eins</p><p>Zwei</p>")]
    [InlineData("# Titel\nText", "<h2>Titel</h2><p>Text</p>")]
    [InlineData("**fett** und *kursiv* und ~~weg~~", "<p><strong>fett</strong> und <em>kursiv</em> und <s>weg</s></p>")]
    [InlineData("***beides***", "<p><strong><em>beides</em></strong></p>")]
    [InlineData("**ganz *innen* fett**", "<p><strong>ganz <em>innen</em> fett</strong></p>")]
    [InlineData("datei_name_neu und 2 * 3 * 4", "<p>datei_name_neu und 2 * 3 * 4</p>")]
    [InlineData(@"\*kein Kursiv\*", "<p>*kein Kursiv*</p>")]
    [InlineData("* a\n* b\n    * c\n* d", "<ul><li>a</li><li>b<ul><li>c</li></ul></li><li>d</li></ul>")]
    [InlineData("1. a\n2. b\n\nEnde", "<ol><li>a</li><li>b</li></ol><p>Ende</p>")]
    [InlineData("3. a\n\n4. b", "<ol start=\"3\"><li>a</li><li>b</li></ol>")]
    [InlineData("Bitte mitbringen:\n- Besen", "<p>Bitte mitbringen:</p><ul><li>Besen</li></ul>")]
    [InlineData("> Zitat\n> weiter\n\n---", "<blockquote><p>Zitat<br>weiter</p></blockquote><hr>")]
    [InlineData("[Seite](https://verein.example.org/a?b=1&c=2)", "<p><a href=\"https://verein.example.org/a?b=1&amp;c=2\" rel=\"noopener noreferrer\">Seite</a></p>")]
    [InlineData("Mehr: https://verein.example.org.", "<p>Mehr: <a href=\"https://verein.example.org\" rel=\"noopener noreferrer\">https://verein.example.org</a>.</p>")]
    public void Html_aus_dem_was_der_Editor_schreibt(string markdown, string html) => Gestaltungstext.Html(markdown).ShouldBe(html);

    [Theory]
    [InlineData("<script>alert(1)</script>", "<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>")]
    [InlineData("[klick](javascript:alert)", "<p><span>klick</span></p>")]
    [InlineData("[k](https://a.example/\"onmouseover=x)", "<p><a href=\"https://a.example/&quot;onmouseover=x\" rel=\"noopener noreferrer\">k</a></p>")]
    [InlineData("![Foto](https://fremd.example/x.png)", "<p>Foto</p>")]
    public void Nichts_wird_ausgefuehrt_und_nichts_Fremdes_geladen(string markdown, string html) => Gestaltungstext.Html(markdown).ShouldBe(html);

    [Fact]
    public void Bilder_gehen_durch_die_Anwendung()
    {
        const string text = "Vorher ![Der Platz](bild/1) nachher ![](bild/2) ![](bild/1)";
        Gestaltungstext.Bildadressen(text).ShouldBe(["bild/1", "bild/2"]);
        Gestaltungstext.Html(text, a => a == "bild/1" ? "cid:eins" : null).ShouldBe("<p>Vorher <img src=\"cid:eins\" alt=\"Der Platz\"> nachher  <img src=\"cid:eins\" alt=\"\"></p>");
    }

    [Fact]
    public void Klartext_bleibt_lesbar() =>
        Gestaltungstext.Klartext("## Hallenputz\n\nBitte **alle** kommen:\n\n* Besen\n* [Plan](https://a.example/p)\n    1. Halle\n\n> Danke\n\n![Lageplan](bild/1)\nBis dann")
            .ShouldBe("Hallenputz\n\nBitte alle kommen:\n\n- Besen\n- Plan (https://a.example/p)\n  1. Halle\n\n> Danke\n\n[Bild: Lageplan]\nBis dann");

    [Fact]
    public void Leeres_und_Boeswilliges_haelt_nicht_auf()
    {
        Gestaltungstext.Html(null).ShouldBe("");
        Gestaltungstext.Html(new string('>', 5000)).ShouldNotBeEmpty();
        Gestaltungstext.Html(new string('*', 5000)).ShouldNotBeEmpty();
        Gestaltungstext.Html(string.Concat(Enumerable.Repeat("[a](", 2000))).ShouldNotBeEmpty();
        Gestaltungstext.Html(string.Concat(Enumerable.Repeat("**a ", 2500))).ShouldNotBeEmpty();
    }
}
