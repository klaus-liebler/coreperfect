using System.Collections.Concurrent;
using System.Net;
using System.Net.WebSockets;
using System.Text;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CorePerfect.Mandanten.Tests;

/// <summary>Mit echtem Kestrel, weil gerade dessen Wiederverwendung von Verbindungen die Trennung gefährden könnte.</summary>
public sealed class MandantenbetriebTests
{
    private const string A = "a.example.org", B = "b.example.org";

    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    private static (string, string) Host(string kennung) => ($"{kennung}.json", $$"""{ "Anwendung": { "Adresse": "https://{{kennung[0]}}.example.org" } }""");

    [Fact]
    public async Task Trennt_nach_Hostname_auch_ueber_dieselbe_Verbindung()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), Host("b1")]);
        // Eine einzige Keep-alive-Verbindung, abwechselnd beide Mandanten; Kestrel nennt für alle dieselbe Verbindung
        var verbindung = await s.TextAsync(A, "/verbindung");
        for (var i = 1; i <= 5; i++)
        {
            (await s.TextAsync(A, "/wer")).ShouldBe($"a1|a1|{i}|a1|");
            (await s.TextAsync(B, "/wer")).ShouldBe($"b1|b1|{i}|b1|");
            (await s.TextAsync(B, "/verbindung")).ShouldBe(verbindung);
        }
    }

    [Fact]
    public async Task Trennt_nach_Pfad_und_die_laengste_Basis_gewinnt()
    {
        await using var s = await Stand.StartenAsync([("a1.json", """{ "Anwendung": { "Adresse": "https://a.example.org/x" } }"""),
            ("b1.json", """{ "Anwendung": { "Adresse": "https://a.example.org/x/v" } }""")]);
        (await s.TextAsync(A, "/x/wer")).ShouldBe("a1|a1|1|a1|/x");
        (await s.TextAsync(A, "/x/v/wer")).ShouldBe("b1|b1|1|b1|/x/v");
        (await s.TextAsync(A, "/x/vw/wer", HttpStatusCode.NotFound)).ShouldBe("", "Segmentgrenze: gehört zu a1, der die Seite nicht hat");
        (await s.TextAsync(A, "/xv/wer", HttpStatusCode.NotFound)).ShouldBe("Nicht gefunden.");
    }

    [Fact]
    public async Task Hintergrunddienste_Einstellungen_und_Protokoll_gehoeren_je_einem_Mandanten()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), Host("b1")], gemeinsam: new() { ["Zahlung:Schluessel"] = "streng-geheim", ["Proxy:Netze"] = "10.0.0.0/8" });
        s.Hintergrund.Order().ShouldBe(["a1", "b1"]);
        (await s.TextAsync(A, "/einstellung?name=Zahlung:Schluessel")).ShouldBe("");
        (await s.TextAsync(A, "/einstellung?name=PATH")).ShouldBe("");
        (await s.TextAsync(A, "/einstellung?name=Proxy:Netze")).ShouldBe("10.0.0.0/8");
        s.Protokoll.ShouldContain(z => z.StartsWith("[a1] Dienst beginnt", StringComparison.Ordinal));
        s.Protokoll.ShouldContain(z => z.Contains("Zahlung:Schluessel", StringComparison.Ordinal));
        s.Protokoll.ShouldNotContain(z => z.Contains("streng-geheim", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Ein_geschuetzter_Wert_von_A_gilt_bei_B_nicht()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), Host("b1")]);
        var wert = await s.TextAsync(A, "/schuetzen");
        (await s.TextAsync(A, $"/pruefen?wert={wert}")).ShouldBe("gilt");
        (await s.TextAsync(B, $"/pruefen?wert={wert}")).ShouldBe("ungültig");
    }

    [Fact]
    public async Task WebSockets_gehen_durch_die_Weiche_und_enden_mit_der_Anwendung()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), Host("b1")]);
        using var ws = new ClientWebSocket();
        ws.Options.SetRequestHeader("Host", B);
        await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{s.Port}/ws"), Abbruch);
        var puffer = new byte[64];
        var n = await ws.ReceiveAsync(puffer.AsMemory(), Abbruch);
        Encoding.UTF8.GetString(puffer, 0, n.Count).ShouldBe("b1");

        var beginn = TimeProvider.System.GetTimestamp();
        var ende = s.App.StopAsync(Abbruch);
        (await ws.ReceiveAsync(puffer.AsMemory(), Abbruch)).MessageType.ShouldBe(WebSocketMessageType.Close);
        await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, Abbruch);
        await ende;
        TimeProvider.System.GetElapsedTime(beginn).ShouldBeLessThan(TimeSpan.FromSeconds(10), "die offene Verbindung darf das Ende nicht bis zur Frist aufhalten");
        s.Beendet.Order().ShouldBe(["a1", "b1"]);
    }

    [Fact]
    public async Task Ein_fehlerhafter_Mandant_haelt_die_anderen_nicht_auf()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), Host("b1")], scheitert: "a1", warten: false);
        await s.WartenAsync(async () => (await s.AntwortAsync(B, "/wer")).StatusCode == HttpStatusCode.OK);
        (await s.TextAsync(A, "/wer", HttpStatusCode.ServiceUnavailable)).ShouldNotContain("a1");
        (await s.TextAsync("127.0.0.1", "/gesund", HttpStatusCode.ServiceUnavailable)).ShouldNotContain("a1");
        (await s.TextAsync("fremd.example.org", "/", HttpStatusCode.NotFound)).ShouldBe("Nicht gefunden.");
    }

    [Fact]
    public async Task Ein_gescheiterter_Start_wird_wiederholt()
    {
        await using var s = await Stand.StartenAsync([Host("a1")], scheitert: "a1", scheitertBis: 1);
        (await s.TextAsync(A, "/wer")).ShouldStartWith("a1");
        s.Protokoll.ShouldContain(z => z.Contains("[a1] Mandant ist ausgefallen", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Wer_sich_selbst_beendet_kommt_wieder_ohne_die_anderen_zu_stoeren()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), Host("b1")]);
        await s.TextAsync(A, "/beenden");
        await s.WartenAsync(async () => (await s.AntwortAsync(A, "/wer")).StatusCode == HttpStatusCode.ServiceUnavailable);
        (await s.TextAsync(B, "/wer")).ShouldStartWith("b1");
        await s.WartenAsync(async () => (await s.AntwortAsync(A, "/wer")).StatusCode == HttpStatusCode.OK);
        s.App.Lifetime.ApplicationStopping.IsCancellationRequested.ShouldBeFalse();
    }

    [Fact]
    public async Task Doppelte_Adresse_startet_keinen_der_beiden()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), ("a2.json", Host("a1").Item2), Host("b1")], warten: false);
        await s.WartenAsync(async () => (await s.AntwortAsync(B, "/wer")).StatusCode == HttpStatusCode.OK);
        await s.TextAsync(A, "/wer", HttpStatusCode.ServiceUnavailable);
        s.Hintergrund.ShouldBe(["b1"]);
    }

    [Fact]
    public async Task Zustand_ist_gesund_wenn_alle_laufen_und_nennt_keine_Namen()
    {
        await using var s = await Stand.StartenAsync([Host("a1"), Host("b1")], gemeinsam: new() { ["PathBase"] = "/app" });
        (await s.TextAsync("127.0.0.1", "/app/gesund")).ShouldBe("gesund");
    }

    private sealed class Zaehler
    {
        private int stand;

        public int Weiter() => Interlocked.Increment(ref stand);
    }

    private sealed record Wer(string Kennung);

    private sealed class Dienst(Wer wer, Stand stand, ILogger<Dienst> log) : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            stand.Hintergrund.Add(wer.Kennung);
            log.LogInformation("Dienst beginnt");
            return Task.CompletedTask;
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            stand.Beendet.Add(wer.Kennung);
            return base.StopAsync(cancellationToken);
        }
    }

    private sealed class Mitschrift(ConcurrentQueue<string> zeilen) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => zeilen.Enqueue(formatter(state, exception));

        public void Dispose()
        {
        }
    }

    private sealed class Stand : IAsyncDisposable
    {
        private readonly HttpClient http = new(new SocketsHttpHandler { UseCookies = false, MaxConnectionsPerServer = 1 });
        private Testordner ordner = null!;
        private int versuche;

        public WebApplication App { get; private set; } = null!;

        public int Port { get; private set; }

        public ConcurrentBag<string> Hintergrund { get; } = [];

        public ConcurrentBag<string> Beendet { get; } = [];

        public ConcurrentQueue<string> Protokoll { get; } = [];

        public static async Task<Stand> StartenAsync((string, string)[] dateien, Dictionary<string, string?>? gemeinsam = null, string? scheitert = null, int scheitertBis = int.MaxValue, bool warten = true)
        {
            var s = new Stand { ordner = new(dateien) };
            var bauer = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = s.ordner.Stamm });
            bauer.Configuration.AddInMemoryCollection(s.ordner.Gemeinsam.Concat(gemeinsam ?? []).Append(new("urls", "http://127.0.0.1:0")));
            bauer.Logging.ClearProviders().AddProvider(new Mitschrift(s.Protokoll));
            var verzeichnis = Mandantenverzeichnis.Laden(bauer.Configuration, s.ordner.Stamm, Testordner.Vorgaben);
            bauer.AddMandanten(verzeichnis, Testordner.Vorgaben, (b, m) =>
                m.Kennung == scheitert && Interlocked.Increment(ref s.versuche) <= scheitertBis ? throw new InvalidOperationException("Absicht") : Task.FromResult(s.Anwendung(b, m)));
            s.App = bauer.Build();
            await s.App.StartAsync(Abbruch);
            s.Port = new Uri(s.App.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single()).Port;
            if (warten)
            {
                var basis = gemeinsam?.GetValueOrDefault("PathBase");
                await s.WartenAsync(async () => (await s.AntwortAsync("127.0.0.1", $"{basis}/gesund")).StatusCode == HttpStatusCode.OK);
            }

            return s;
        }

        private WebApplication Anwendung(WebApplicationBuilder b, Mandant m)
        {
            b.Services.AddSingleton<Zaehler>().AddSingleton(new Wer(m.Kennung)).AddSingleton(this).AddHostedService<Dienst>().AddHttpContextAccessor();
            b.Services.AddDataProtection().SetApplicationName("Test." + m.Kennung).PersistKeysToFileSystem(new(b.Configuration["Speicher:Schluessel"]!));
            var app = b.Build();
            app.UsePathBase(app.Configuration["PathBase"]);
            app.UseRouting();
            app.UseWebSockets();
            app.MapGet("/wer", (HttpContext k, Zaehler z, IHttpContextAccessor zugriff) => string.Join("|",
                app.Configuration[Mandant.Kennungsschluessel], k.RequestServices.GetRequiredService<Wer>().Kennung, z.Weiter(),
                zugriff.HttpContext!.RequestServices.GetRequiredService<Wer>().Kennung, k.Request.PathBase));
            app.MapGet("/verbindung", (HttpContext k) => k.Connection.Id);
            app.MapGet("/einstellung", (string name) => app.Configuration[name] ?? "");
            app.MapGet("/schuetzen", (IDataProtectionProvider p) => p.CreateProtector("x").Protect("geheim"));
            app.MapGet("/pruefen", (string wert, IDataProtectionProvider p) =>
            {
                try
                {
                    return p.CreateProtector("x").Unprotect(wert) == "geheim" ? "gilt" : "falsch";
                }
                catch (System.Security.Cryptography.CryptographicException)
                {
                    return "ungültig";
                }
            });
            app.MapGet("/beenden", () => app.Lifetime.StopApplication());
            app.Map("/ws", async (HttpContext k) =>
            {
                using var ws = await k.WebSockets.AcceptWebSocketAsync();
                await ws.SendAsync(Encoding.UTF8.GetBytes(m.Kennung), WebSocketMessageType.Text, true, default);
                await Task.Delay(Timeout.Infinite, app.Lifetime.ApplicationStopping).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                await ws.CloseAsync(WebSocketCloseStatus.EndpointUnavailable, null, default);
            });
            return app;
        }

        public async Task<HttpResponseMessage> AntwortAsync(string host, string pfad)
        {
            using var anfrage = new HttpRequestMessage(HttpMethod.Get, $"http://127.0.0.1:{Port}{pfad}") { Headers = { Host = host } };
            return await http.SendAsync(anfrage, Abbruch).WaitAsync(TimeSpan.FromSeconds(20), Abbruch);
        }

        public async Task<string> TextAsync(string host, string pfad, HttpStatusCode erwartet = HttpStatusCode.OK)
        {
            using var antwort = await AntwortAsync(host, pfad);
            antwort.StatusCode.ShouldBe(erwartet);
            return await antwort.Content.ReadAsStringAsync(Abbruch);
        }

        public async Task WartenAsync(Func<Task<bool>> bedingung)
        {
            for (var i = 0; !await bedingung(); i++)
            {
                i.ShouldBeLessThan(400, "Zeit abgelaufen. Protokoll:\n" + string.Join("\n", Protokoll));
                await Task.Delay(50, Abbruch);
            }
        }

        public async ValueTask DisposeAsync()
        {
            http.Dispose();
            await App.StopAsync(CancellationToken.None);
            await App.DisposeAsync();
            ordner.Dispose();
        }
    }
}
