using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using CorePerfect.Oberflaeche.Botschutz;
using CorePerfect.Oberflaeche.Ressourcen;
using CorePerfect.Ressourcen;

namespace CorePerfect.Oberflaeche.Tests;

public class MeldeschnittstelleTests
{
    private sealed class Uhr : TimeProvider
    {
        public DateTimeOffset Jetzt { get; set; } = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Jetzt;
    }

    private readonly Uhr uhr = new();
    private readonly ServiceProvider dienste;
    private readonly Rechenaufgaben aufgaben;
    private readonly List<Mangelentwurf> gemeldet = [];

    public MeldeschnittstelleTests()
    {
        dienste = new ServiceCollection().AddSingleton<TimeProvider>(uhr).AddLogging().AddBotschutz().BuildServiceProvider();
        aufgaben = dienste.GetRequiredService<Rechenaufgaben>();
    }

    private async Task<Meldeantwort> SendenAsync(string? aufgabe, bool gelingt = true, string website = "", byte[]? foto = null, string? herkunft = null)
    {
        var kontext = new DefaultHttpContext { RequestServices = dienste };
        if (herkunft is not null)
        {
            kontext.Request.Headers["Sec-Fetch-Site"] = herkunft;
        }

        var dateien = new FormFileCollection();
        if (foto is not null)
        {
            dateien.Add(new FormFile(new MemoryStream(foto), 0, foto.Length, "fotos", "foto.jpg"));
        }

        kontext.Request.ContentType = "multipart/form-data";
        kontext.Request.Form = new FormCollection(new()
        {
            ["text"] = "Lampe flackert", ["dringlichkeit"] = "Hoch", ["website"] = website, ["aufgabe"] = aufgabe, ["loesung"] = aufgabe is null ? "" : Rechenaufgabe.Loesen(aufgabe),
        }, dateien);
        return await Meldeschnittstelle.AnnehmenAsync(kontext, e =>
        {
            gemeldet.Add(e);
            return Task.FromResult(new Meldeantwort(gelingt, gelingt ? "Danke" : "Fachlich falsch"));
        });
    }

    private string Aufgabe()
    {
        var a = aufgaben.Stellen();
        uhr.Jetzt = uhr.Jetzt.AddSeconds(5);
        return a;
    }

    [Fact]
    public async Task Ohne_Anmeldung_geht_es_mit_geloester_Aufgabe_genau_einmal()
    {
        var a = Aufgabe();
        (await SendenAsync(null)).Ok.ShouldBeFalse();
        (await SendenAsync(a, herkunft: "cross-site")).Ok.ShouldBeFalse();
        (await SendenAsync(a, gelingt: false)).Ok.ShouldBeFalse();
        (await SendenAsync(a)).Ok.ShouldBeTrue();   // nach fachlichem Fehler wieder frei
        (await SendenAsync(a)).Ok.ShouldBeFalse();
        gemeldet.Count.ShouldBe(2);
        gemeldet[1].Dringlichkeit.ShouldBe(Dringlichkeit.Hoch);
    }

    [Fact]
    public async Task Honigtopf_und_falsche_Dateien_kommen_nicht_an()
    {
        (await SendenAsync(null, website: "http://spam")).Ok.ShouldBeTrue();
        (await SendenAsync(Aufgabe(), foto: [.. "<svg/>"u8])).Ok.ShouldBeFalse();
        gemeldet.ShouldBeEmpty();
    }

    [Fact]
    public async Task Zu_viele_Meldungen_je_Stunde_werden_gebremst()
    {
        for (var i = 0; i < Meldeschnittstelle.JeStunde; i++)
        {
            (await SendenAsync(Aufgabe())).Ok.ShouldBeTrue();
        }

        (await SendenAsync(Aufgabe())).Ok.ShouldBeFalse();
    }
}
