using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

using CorePerfect.Auswertung;
using CorePerfect.Oberflaeche.Auswertungen;
using CorePerfect.Oberflaeche.Components;
using CorePerfect.Oberflaeche.Sprache;

namespace CorePerfect.Oberflaeche.Tests;

public sealed class AuswertungsdiagrammTests
{
    private static readonly DateOnly Heute = new(2026, 12, 22);

    private static readonly Auswertungskatalog Katalog = new(
        [
            new("eintritte", "Eintritte", "Personen", "Entwicklung", Zusammenfassung.Personen, ["gruppe", "geschlecht", "monat"]),
            new("saldo", "Saldo", "Euro", "Planung", Zusammenfassung.Summe, ["gruppe", "monat"], Personenbezug: false),
            new("mittel", "Mittel", "Tage", "Planung", Zusammenfassung.Mittel, ["monat"], Personenbezug: false),
        ],
        [new("gruppe", "Gruppe", ["Tennis", "Chor"]), new("geschlecht", "Geschlecht", ["weiblich", "männlich"])]);

    private static Auswertungsantwort Antwort(string kennzahl, string[] nach, Darstellung d, params Fakt[] fakten)
    {
        var b = new Auswertungsbeschreibung(kennzahl, nach, new Dictionary<string, IReadOnlyList<string>>(), new(Zeitraumart.LaufendesJahr), d);
        b.Pruefen(Katalog, Heute).ShouldBeEmpty();
        return new(b, Katalog.Kennzahl(kennzahl), Auswertungsrechner.Rechnen(fakten, b, Katalog, 5), [], new(2026, 1, 1), Heute, false);
    }

    [Fact]
    public void Geld_steht_immer_mit_zwei_Nachkommastellen()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        var k = Katalog.Kennzahl("saldo")!;
        Auswertungstexte.Zahl(2310.5m, k).ShouldBe("2.310,5");
        Auswertungstexte.Zahl(2310.5m, k with { Nachkommastellen = 2 }).ShouldBe("2.310,50");
        Auswertungstexte.Zahl(174m, k with { Nachkommastellen = 2 }).ShouldBe("174,00");
    }

    private static Fakt[] Personen(int anzahl, string gruppe, int monat, string geschlecht = "weiblich") =>
        [.. Enumerable.Range(0, anzahl).Select(i => new Fakt($"{gruppe}{monat}{geschlecht}{i}", new(2026, monat, 3), new Dictionary<string, string> { ["gruppe"] = gruppe, ["geschlecht"] = geschlecht }))];

    private static Fakt Betrag(string gruppe, decimal wert, int monat = 1) => new(null, new(2026, monat, 3), new Dictionary<string, string> { ["gruppe"] = gruppe }, wert);

    private static async Task<string> ZeichnenAsync<T>(Dictionary<string, object?> parameter) where T : IComponent
    {
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
        await using var dienste = new ServiceCollection().AddLogging().AddCorePerfectSprachen().AddSingleton<NavigationManager, Adresse>().AddSingleton<IJSRuntime, KeinSkript>().BuildServiceProvider();
        await using var zeichner = new HtmlRenderer(dienste, dienste.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());
        var html = await zeichner.Dispatcher.InvokeAsync(async () => (await zeichner.RenderComponentAsync<T>(ParameterView.FromDictionary(parameter))).ToHtmlString());
        html.ShouldNotContain("style=");
        return System.Net.WebUtility.HtmlDecode(html);
    }

    private static Task<string> DiagrammAsync(Auswertungsantwort a) => ZeichnenAsync<Auswertungsdiagramm>(new() { ["Antwort"] = a });

    private static int Zahl(string html, string teil) => html.Split(teil).Length - 1;

    [Fact]
    public async Task Balken_haben_laenge_nach_wert_und_verdecktes_keinen_balken()
    {
        var html = await DiagrammAsync(Antwort("eintritte", ["gruppe"], Darstellung.Balken, [.. Personen(20, "Tennis", 1), .. Personen(10, "Chor", 1)]));
        html.ShouldContain("width=\"100%\"");
        html.ShouldContain("width=\"50%\"");
        html = await DiagrammAsync(Antwort("eintritte", ["gruppe"], Darstellung.Balken, [.. Personen(20, "Tennis", 1), .. Personen(10, "Turnen", 1), .. Personen(2, "Chor", 1)]));
        html.ShouldContain("<5");
        html.ShouldNotContain(">2<");
    }

    [Fact]
    public async Task Negative_Balken_gehen_von_der_Null_nach_links()
    {
        var html = await DiagrammAsync(Antwort("saldo", ["gruppe"], Darstellung.Balken, Betrag("Tennis", 100), Betrag("Chor", -100)));
        html.ShouldContain("x=\"50%\" width=\"50%\"");
        html.ShouldContain("x=\"0%\" width=\"50%\"");
    }

    [Fact]
    public async Task Linie_zeigt_monate_ohne_fakten_als_null_und_verdeckte_als_luecke()
    {
        var html = await DiagrammAsync(Antwort("eintritte", ["monat"], Darstellung.Linie, [.. Personen(10, "Tennis", 1), .. Personen(10, "Tennis", 3)]));
        html.ShouldContain("M0 0 L9.09 100 L18.18 0 L27.27 100");
        html.ShouldContain("Jan 2026");
        html.ShouldContain("Dez 2026");
        html = await DiagrammAsync(Antwort("eintritte", ["monat"], Darstellung.Linie, [.. Personen(10, "Tennis", 1), .. Personen(3, "Tennis", 2), .. Personen(3, "Tennis", 3), .. Personen(10, "Tennis", 4)]));
        html.ShouldContain("M0 0 M27.27 0");
        html.ShouldContain("Lücken in der Linie");
    }

    [Fact]
    public async Task Ein_Durchschnitt_ohne_Fakten_ist_keine_Null()
    {
        var html = await DiagrammAsync(Antwort("mittel", ["monat"], Darstellung.Linie, new Fakt(null, new(2026, 1, 3), new Dictionary<string, string>(), 4), new Fakt(null, new(2026, 3, 3), new Dictionary<string, string>(), 4)));
        html.ShouldContain("d=\"M0 0 M18.18 0\"");
        html.ShouldNotContain("Lücken");
    }

    [Fact]
    public async Task Zwei_Aufteilungen_geben_Reihen_mit_Legende_in_Katalogfolge()
    {
        var html = await DiagrammAsync(Antwort("eintritte", ["gruppe", "geschlecht"], Darstellung.Balken, [.. Personen(6, "Chor", 1, "männlich"), .. Personen(9, "Tennis", 1), .. Personen(8, "Tennis", 1, "männlich"), .. Personen(7, "Chor", 1)]));
        html.IndexOf("coreperfect-reihe-1", StringComparison.Ordinal).ShouldBeLessThan(html.IndexOf("weiblich", StringComparison.Ordinal));
        html.IndexOf("weiblich", StringComparison.Ordinal).ShouldBeLessThan(html.IndexOf("männlich", StringComparison.Ordinal));
        Zahl(html, "coreperfect-balken-zeile").ShouldBe(4);
    }

    [Fact]
    public async Task Zu_viele_Reihen_werden_nicht_gezeichnet_sondern_erklaert()
    {
        var html = await DiagrammAsync(Antwort("saldo", ["monat", "gruppe"], Darstellung.Linie, [.. Enumerable.Range(0, 7).Select(i => Betrag($"Gruppe {i}", 5))]));
        html.ShouldNotContain("<svg");
        html.ShouldContain("höchstens 6");
    }

    [Fact]
    public async Task Verdeckte_Stunden_heissen_nicht_kleiner_als_fuenf()
    {
        var k = new Kennzahl("stunden", "Stunden", "Stunden", "Planung", Zusammenfassung.Summe, ["gruppe"]);
        var katalog = new Auswertungskatalog([k], [new("gruppe", "Gruppe", ["Tennis", "Chor"])]);
        var b = new Auswertungsbeschreibung("stunden", ["gruppe"], new Dictionary<string, IReadOnlyList<string>>(), new(Zeitraumart.LaufendesJahr), Darstellung.Balken);
        var a = new Auswertungsantwort(b, k, Auswertungsrechner.Rechnen([.. Personen(2, "Tennis", 1).Select(f => f with { Wert = 40 })], b, katalog, 5), [], new(2026, 1, 1), Heute, true);
        var html = await ZeichnenAsync<Auswertungsanzeige>(new() { ["Antwort"] = a });
        html.ShouldContain("verdeckt");
        html.ShouldContain("Kein Diagramm");
        html.ShouldNotContain("<5");
        html.ShouldNotContain("80");
    }

    [Fact]
    public async Task Baukasten_zeigt_nur_was_der_Dienst_freigibt()
    {
        var voll = await ZeichnenAsync<Auswertungsbaukasten>(new() { ["Dienst"] = new Auswertungsdienst(new Quelle(Katalog), new Speicher()) });
        voll.ShouldContain(">Eintritte</option>");
        voll.ShouldContain("Mit KI entwerfen");
        voll.ShouldContain("Fremde");
        voll.ShouldNotContain("data-coreperfect-rueckfrage");   // geteilte Auswertung anderer: ansehen, nicht löschen
        (await ZeichnenAsync<Auswertungsbaukasten>(new() { ["Dienst"] = new Auswertungsdienst(new Quelle(new([], [])), new Speicher()) })).ShouldContain("keine Kennzahlen freigegeben");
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

    private sealed class Quelle(Auswertungskatalog katalog) : IAuswertungsquelle
    {
        public DateOnly Heute => AuswertungsdiagrammTests.Heute;

        public Task<Auswertungskatalog> KatalogAsync(CancellationToken abbruch = default) => Task.FromResult(katalog);

        public Task<IReadOnlyList<Fakt>> FaktenAsync(Kennzahl kennzahl, DateOnly von, DateOnly bis, CancellationToken abbruch = default) => Task.FromResult<IReadOnlyList<Fakt>>([]);
    }

    private sealed class Speicher : IAuswertungsspeicher
    {
        public Task<IReadOnlyList<GespeicherteAuswertung>> ListeAsync(CancellationToken abbruch = default) => Task.FromResult<IReadOnlyList<GespeicherteAuswertung>>(
            [new(Guid.NewGuid(), "Fremde", new("eintritte", ["gruppe"], new Dictionary<string, IReadOnlyList<string>>(), new(Zeitraumart.LaufendesJahr), Darstellung.Balken), true, false, false)]);

        public Task<Guid> SpeichernAsync(Guid? id, string titel, Auswertungsbeschreibung beschreibung, bool geteilt, bool kachel, CancellationToken abbruch = default) => throw new NotSupportedException();

        public Task EntfernenAsync(Guid id, CancellationToken abbruch = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<Auswertungsbeschreibung>> FruehereAsync(string kennzahl, int tage, CancellationToken abbruch = default) => Task.FromResult<IReadOnlyList<Auswertungsbeschreibung>>([]);

        public Task FesthaltenAsync(Auswertungsbeschreibung beschreibung, string? ablehnung, CancellationToken abbruch = default) => Task.CompletedTask;
    }
}
