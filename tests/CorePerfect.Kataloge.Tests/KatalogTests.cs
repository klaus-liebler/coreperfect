using System.Net;
using System.Text;

namespace CorePerfect.Kataloge.Tests;

public class KatalogTests
{
    private static string Satz(string art, string kennung, string felder) =>
        $"""<record><recordData><record xmlns="http://www.loc.gov/MARC21/slim"><leader>00000{art}  a2200000 c 4500</leader><controlfield tag="001">{kennung}</controlfield>{felder}</record></recordData></record>""";

    private static string Feld(string nummer, string ind1, string ind2, params (string Code, string Wert)[] teile) =>
        $"""<datafield tag="{nummer}" ind1="{ind1}" ind2="{ind2}">{string.Concat(teile.Select(t => $"<subfield code=\"{t.Code}\">{t.Wert}</subfield>"))}</datafield>""";

    private static string Antwort(params string[] saetze) => $"""<searchRetrieveResponse xmlns="http://www.loc.gov/zing/srw/"><numberOfRecords>{saetze.Length}</numberOfRecords><records>{string.Concat(saetze)}</records></searchRetrieveResponse>""";

    private static Stream Strom(string text) => new MemoryStream(Encoding.UTF8.GetBytes(text));

    private static readonly string Traum = Satz("ncm", "1", Feld("100", "1", " ", ("a", "Beispiel, Nele"), ("4", "cmp")) + Feld("700", "1", " ", ("a", "Muster, Ole"), ("4", "arr")) + Feld("700", "1", " ", ("a", "Sammler"), ("4", "edt"))
        + Feld("245", "0", "0", ("a", "Auentaler Tra\u0075\u0308me"), ("b", "Polka"), ("c", "Nele Beispiel. Arr.: Ole Muster")) + Feld("264", " ", "4", ("c", "© 2018")) + Feld("264", " ", "1", ("b", "\u0098Der\u009c Notenverlag]"), ("c", "[2018?]"))
        + Feld("028", "3", "2", ("a", "No. 2216 : EUR 62.00")) + Feld("024", "2", " ", ("a", "9790000000001")) + Feld("300", " ", " ", ("a", "1 Partitur, 26 Stimmen")) + Feld("338", " ", " ", ("b", "nc")) + Feld("500", " ", " ", ("a", "Für Blasorchester.")));

    [Fact]
    public void Datensatz_wird_mit_allen_Angaben_gelesen()
    {
        var t = Marcleser.Lesen(Strom(Antwort(Traum)), Katalogbestand.Noten).Single();
        (t.Kennung, t.Titel, t.Untertitel, t.Verlag, t.Verlagsnummer, t.Jahr, t.Standardnummer, t.Umfang).ShouldBe(("1", "Auentaler Traüme", "Polka", "Der Notenverlag", "2216", 2018, "9790000000001", "1 Partitur, 26 Stimmen"));
        t.Personen.ShouldBe([new("Beispiel", "Nele", Katalogrolle.Komposition), new("Muster", "Ole", Katalogrolle.Bearbeitung), new("Sammler", null, Katalogrolle.Sonstiges)]);
        t.Hinweise.ShouldBe(["Für Blasorchester."]);
    }

    [Fact]
    public void Aufnahmen_Dateien_und_andere_Bestaende_fallen_weg()
    {
        var titel = Feld("245", "0", "0", ("a", "Auental"));
        var xml = Antwort(Satz("njm", "2", titel), Satz("ncm", "3", titel + Feld("338", " ", " ", ("b", "cr"))), Satz("nam", "4", titel), Satz("ncm", "5", titel), Satz("ncm", "6", ""));
        Marcleser.Lesen(Strom(xml), Katalogbestand.Noten).Select(t => t.Kennung).ShouldBe(["5"]);
        Marcleser.Lesen(Strom(xml), Katalogbestand.Texte).Select(t => t.Kennung).ShouldBe(["4"]);
    }

    [Theory]
    [InlineData("kein xml")]
    [InlineData("<!DOCTYPE a [<!ENTITY b \"c\">]><a>&b;</a>")]
    [InlineData("<a><diagnostics><diagnostic/></diagnostics></a>")]
    public void Unlesbares_wird_gemeldet(string antwort) => Should.Throw<KatalogException>(() => Marcleser.Lesen(Strom(antwort), Katalogbestand.Noten));

    [Fact]
    public void Abfrage_enthaelt_nur_Buchstaben_und_Ziffern()
    {
        DnbKatalog.Abfragen(Katalogbestand.Noten, "Böhmischer \"Traum\") or d'a", "Beispiel, N").ShouldBe([
            "tit=böhmischer* and tit=traum* and tit=or* and per=beispiel* and mat=scores",
            "tit=böhmi* and tit=trau* and tit=or* and per=beispiel* and mat=scores",
            "((tit=bö* and tit=traum* and tit=or*) or (tit=böhmischer* and tit=tr* and tit=or*) or (tit=böhmischer* and tit=traum* and tit=or*)) and per=beispiel* and mat=scores"]);
        DnbKatalog.Abfragen(Katalogbestand.Texte, " ?! ", null).ShouldBeEmpty();
        DnbKatalog.Abfragen(Katalogbestand.Texte, "Krug", null).ShouldBe(["tit=krug* and mat=books"]);
    }

    private sealed class Attrappe(Func<string, HttpResponseMessage> antwort) : HttpMessageHandler
    {
        public List<string> Anfragen { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Anfragen.Add(Uri.UnescapeDataString(request.RequestUri!.ToString()));
            return Task.FromResult(antwort(Anfragen[^1]));
        }
    }

    private static HttpResponseMessage Xml(string text) => new(HttpStatusCode.OK) { Content = new StreamContent(Strom(text)) };

    [Fact]
    public async Task Tippfehler_und_zusammen_Geschriebenes_finden_das_Stueck()
    {
        string Noten(string kennung, string titel) => Satz("ncm", kennung, Feld("245", "0", "0", ("a", titel)));
        using var tippfehler = new Attrappe(u => Xml(u.Contains("tit=au*", StringComparison.Ordinal) ? Antwort(Noten("7", "Ausflug im Traum"), Noten("8", "Neuer Auentaler Traum im Mai"), Noten("9", "Auentaler Traum")) : Antwort()));
        using var client = new HttpClient(tippfehler);
        (await new DnbKatalog(client).SuchenAsync(Katalogbestand.Noten, "Auentaller Traum")).Select(t => t.Kennung).ShouldBe(["9", "8"]);
        tippfehler.Anfragen.Count.ShouldBe(3);
        tippfehler.Anfragen[0].ShouldStartWith("https://services.dnb.de/sru/dnb.dma?");

        using var ableger = new Attrappe(_ => Xml(Antwort(Satz("ncm", "12", Feld("245", "0", "0", ("a", "Auental Swing"), ("b", "nach Auentaler Traum"))), Noten("13", "Ein ganz langer Auentaler Traum für alle"))));
        using var dritter = new HttpClient(ableger);
        (await new DnbKatalog(dritter).SuchenAsync(Katalogbestand.Noten, "Auentaler Traum")).Select(t => t.Kennung).ShouldBe(["13", "12"]);

        using var zusammen = new Attrappe(u => Xml(u.Contains("tit=bergstei*", StringComparison.Ordinal) ? Antwort(Noten("10", "Auentaler Bergsteiger-Marsch"), Noten("11", "Bergsteiger-Marsch")) : Antwort()));
        using var zweiter = new HttpClient(zusammen);
        (await new DnbKatalog(zweiter).SuchenAsync(Katalogbestand.Noten, "Bergsteigermarsch"))[0].Kennung.ShouldBe("11");
    }

    [Fact]
    public async Task Stoerung_wird_zur_Meldung()
    {
        using var kaputt = new Attrappe(_ => new(HttpStatusCode.ServiceUnavailable));
        using var client = new HttpClient(kaputt);
        await Should.ThrowAsync<KatalogException>(() => new DnbKatalog(client).SuchenAsync(Katalogbestand.Noten, "Auental"));
    }
}
