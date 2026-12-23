using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

using CorePerfect.Oberflaeche.Components.Planung;
using CorePerfect.Oberflaeche.Sprache;
using CorePerfect.Planung;

namespace CorePerfect.Oberflaeche.Tests;

public sealed class PlantafelTests
{
    private static readonly Planmerkmal[] Merkmale =
        [new("kategorie", "Kategorie", [new("miete", "Miete"), new("beitrag", "Beiträge")]), new("gruppe", "Gruppe", [new("", "alle gemeinsam"), new("t", "Tennis")])];

    private static Geldfakt F(Geldart art, long betrag, string kategorie, string gruppe = "", Geldseite seite = Geldseite.Ausgabe) =>
        new(art, seite, betrag, new Dictionary<string, string> { ["kategorie"] = kategorie, ["gruppe"] = gruppe });

    private static readonly Geldfakt[] Fakten =
        [F(Geldart.Plan, 100_00, "miete"), F(Geldart.Ist, 150_00, "miete"), F(Geldart.Vorgemerkt, 50_00, "miete"), F(Geldart.Ist, 7_00, "miete", "t"), F(Geldart.Ist, 900_00, "beitrag", "t", Geldseite.Einnahme)];

    private static async Task<string> ZeichnenAsync(Planwahl wahl, bool abgeschlossen = false)
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
        await using var dienste = new ServiceCollection().AddLogging().AddCorePerfectSprachen().AddSingleton<NavigationManager, Adresse>().AddSingleton<IJSRuntime, KeinSkript>().BuildServiceProvider();
        await using var zeichner = new HtmlRenderer(dienste, dienste.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());
        var html = await zeichner.Dispatcher.InvokeAsync(async () => (await zeichner.RenderComponentAsync<Plantafel>(ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Merkmale"] = Merkmale, ["Fakten"] = Fakten, ["Wahl"] = wahl, ["Abgeschlossen"] = abgeschlossen,
            ["Detailadresse"] = (Func<Planstelle, string?>)(s => $"liste?{s.Art}&{s.Seite}&{string.Join('&', s.Filter.OrderBy(f => f.Key).Select(f => $"{f.Key}={f.Value}"))}"),
        }))).ToHtmlString());
        html.ShouldNotContain("style=");
        return System.Net.WebUtility.HtmlDecode(html);
    }

    [Fact]
    public async Task Zeigt_summen_lage_und_sprung_zu_den_betraegen()
    {
        var html = await ZeichnenAsync(Planwahl.Alles);
        html.ShouldContain("157,00 €");          // Ausgaben gesamt
        html.ShouldContain("743,00 €");          // Ergebnis
        html.ShouldContain("über Plan");
        html.ShouldContain("ohne Plan");
        html.ShouldContain("href=\"liste?Ist&Ausgabe&kategorie=miete\"");
        html.ShouldContain("href=\"liste?Vorgemerkt&Ausgabe&kategorie=miete\"");
        html.ShouldContain("Aufschlüsseln nach Gruppe");
        html.ShouldContain("Voraussichtlich am Jahresende");
    }

    [Fact]
    public async Task Filter_gilt_fuer_summen_zeilen_und_sprung()
    {
        var html = await ZeichnenAsync(Planwahl.Alles.MitFilter("gruppe", "t") with { Seite = Geldseite.Ausgabe }, abgeschlossen: true);
        html.ShouldContain("href=\"liste?Ist&Ausgabe&gruppe=t&kategorie=miete\"");
        html.ShouldNotContain("900,00");
        html.ShouldNotContain("Ergebnis");
        html.ShouldNotContain("Aufschlüsseln");
        html.ShouldNotContain("Jahresende");
    }

    [Fact]
    public async Task Balken_bleibt_im_rahmen_und_markiert_den_plan()
    {
        var html = await ZeichnenAsync(Planwahl.Alles.MitFilter("gruppe", ""));
        html.ShouldContain("width=\"75%\"");     // 150 von 200
        html.ShouldContain("width=\"25%\"");
        html.ShouldContain("class=\"coreperfect-plan-marke\" x=\"50%\"");
    }

    private sealed class Adresse : NavigationManager
    {
        public Adresse() => Initialize("http://localhost/", "http://localhost/auswertungen");
    }

    private sealed class KeinSkript : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}
