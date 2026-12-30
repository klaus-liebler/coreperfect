using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CorePerfect.Mandanten;

/// <summary>
/// Eine Software, getrennte Mandanten: Jeder bekommt eine eigene <see cref="WebApplication"/> mit Dienstcontainer, Konfiguration, Hintergrunddiensten
/// und Schlüsseln; gemeinsam sind nur Prozess und Port (WK-402, WK-816).
/// </summary>
public static class Mandantenbetrieb
{
    /// <summary>Richtet den äußeren Host ein. Er hat keine eigenen Seiten.</summary>
    /// <param name="aufbau">Baut die Anwendung eines Mandanten fertig auf, samt Datenbank und Pipeline, startet sie aber nicht. Läuft nach einem Fehler erneut.</param>
    public static WebApplicationBuilder AddMandanten(this WebApplicationBuilder aussen, Mandantenverzeichnis verzeichnis, Mandantenvorgaben vorgaben,
        Func<WebApplicationBuilder, Mandant, Task<WebApplication>> aufbau)
    {
        ArgumentNullException.ThrowIfNull(aussen);
        ArgumentNullException.ThrowIfNull(verzeichnis);
        ArgumentNullException.ThrowIfNull(vorgaben);
        ArgumentNullException.ThrowIfNull(aufbau);
        var ziele = verzeichnis.Mandanten.Select(m => new Ziel(m)).ToList();
        var zustand = new Gesamtzustand(ziele, vorgaben.Gesund);
        var weiche = new Weiche(ziele, "/" + $"{aussen.Configuration["PathBase"]?.Trim('/')}/{vorgaben.Zustandspfad.Trim('/')}".TrimStart('/'), zustand.GesundAsync);

        var kestrel = aussen.Services.Last(d => d.ServiceType == typeof(IServer) && !d.IsKeyedService);
        aussen.Services.Remove(kestrel);
        aussen.Services.AddSingleton<IServer>(s => new Weichenserver((IServer)(kestrel.ImplementationInstance ?? kestrel.ImplementationFactory?.Invoke(s)
            ?? ActivatorUtilities.CreateInstance(s, kestrel.ImplementationType!)), weiche));
        aussen.Services.AddHostedService(s => new Mandantenfuehrung(ziele, verzeichnis, aufbau, aussen.Environment, s.GetRequiredService<ILoggerFactory>(),
            s.GetRequiredService<IHostApplicationLifetime>()));
        return aussen;
    }

    /// <summary>
    /// Builder für die Anwendung eines Mandanten: nur seine Konfiguration, kein Port, keine Reaktion auf Signale, Protokoll mit „[Kennung]“. Auch für
    /// Befehle ohne Webserver (Vorabprüfung, Zugangslink) gedacht.
    /// </summary>
    public static WebApplicationBuilder Bauer(Mandant mandant, IWebHostEnvironment umgebung, ILoggerFactory protokoll) => Bauer(mandant, umgebung, protokoll, new Mandantenserver());

    internal static WebApplicationBuilder Bauer(Mandant mandant, IWebHostEnvironment umgebung, ILoggerFactory protokoll, IServer server)
    {
        ArgumentNullException.ThrowIfNull(mandant);
        ArgumentNullException.ThrowIfNull(umgebung);
        var bauer = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            // Die gleich verworfenen Quellen sollen keine Dateiwächter anlegen; Linux begrenzt deren Zahl je Benutzer
            Args = ["--hostBuilder:reloadConfigOnChange=false"],
            ApplicationName = umgebung.ApplicationName,
            EnvironmentName = umgebung.EnvironmentName,
            ContentRootPath = umgebung.ContentRootPath,
        });
        ((IConfigurationBuilder)bauer.Configuration).Sources.Clear();   // sonst gälten appsettings, Umgebungsvariablen und user-secrets für jeden Mandanten
        bauer.Configuration.AddInMemoryCollection(mandant.Konfiguration);
        bauer.Services.AddSingleton(server);
        bauer.Services.AddSingleton<IHostLifetime, OhneSignale>();
        bauer.Services.AddSingleton<ILoggerFactory>(new Kennungsprotokoll(protokoll, mandant.Kennung));
        // Kürzer als die 30 Sekunden des äußeren Hosts, damit die Mandanten fertig sind, bevor er aufgibt
        bauer.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(20));
        return bauer;
    }

    /// <summary>Signale des Betriebssystems beachtet nur der äußere Host.</summary>
    private sealed class OhneSignale : IHostLifetime
    {
        public Task WaitForStartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

/// <summary>Protokolliert über die äußere Fabrik und stellt jeder Meldung die Kennung voran.</summary>
internal sealed class Kennungsprotokoll(ILoggerFactory aussen, string kennung) : ILoggerFactory
{
    public ILogger CreateLogger(string categoryName) => new Protokoll(aussen.CreateLogger(categoryName), $"[{kennung}] ");

    public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException("Protokollziele gelten für alle Mandanten und werden außen eingerichtet.");

    public void Dispose()
    {
        // Die äußere Fabrik gehört allen
    }

    private sealed class Protokoll(ILogger innen, string vorsatz) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => innen.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => innen.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            innen.Log(logLevel, eventId, state, exception, (s, e) => vorsatz + formatter(s, e));
    }
}

/// <summary>Gesamtzustand für die Überwachung: gesund nur, wenn jeder eingeschaltete Mandant läuft.</summary>
internal sealed class Gesamtzustand(IReadOnlyList<Ziel> ziele, Func<IServiceProvider, CancellationToken, Task<bool>>? pruefung) : IDisposable
{
    private readonly SemaphoreSlim einzeln = new(1);
    private (bool Gesund, long Bis) letzter;

    /// <summary>Ein Ergebnis gilt zwei Sekunden: Die Abfrage ist ohne Anmeldung erreichbar und soll nicht jedes Mal alle Datenbanken beschäftigen.</summary>
    public async Task<bool> GesundAsync(CancellationToken abbruch)
    {
        await einzeln.WaitAsync(abbruch);
        try
        {
            if (Environment.TickCount64 >= letzter.Bis)
            {
                var alle = await Task.WhenAll(ziele.Select(z => PruefenAsync(z, abbruch)));
                letzter = (Array.TrueForAll(alle, g => g), Environment.TickCount64 + 2000);
            }

            return letzter.Gesund;
        }
        finally
        {
            einzeln.Release();
        }
    }

    private async Task<bool> PruefenAsync(Ziel ziel, CancellationToken abbruch)
    {
        if (ziel.Dienste is not { } dienste)
        {
            return false;
        }

        try
        {
            return pruefung is null || await pruefung(dienste, abbruch);
        }
        catch (Exception) when (!abbruch.IsCancellationRequested)
        {
            return false;   // z. B. gerade angehalten; den Grund protokolliert der Mandant
        }
    }

    public void Dispose() => einzeln.Dispose();
}

/// <summary>
/// Startet die Mandanten und hält sie am Laufen, jeden für sich: Wer beim Start scheitert oder sich später selbst beendet, wird mit wachsendem Abstand
/// neu gestartet. Das ersetzt den Neustart durch systemd, der sonst alle anderen mitrisse.
/// </summary>
internal sealed partial class Mandantenfuehrung(IReadOnlyList<Ziel> ziele, Mandantenverzeichnis verzeichnis, Func<WebApplicationBuilder, Mandant, Task<WebApplication>> aufbau,
    IWebHostEnvironment umgebung, ILoggerFactory protokoll, IHostApplicationLifetime aussen) : BackgroundService
{
    internal static readonly TimeSpan KuerzesterAbstand = TimeSpan.FromSeconds(5), LaengsterAbstand = TimeSpan.FromMinutes(5);

    private readonly ILogger log = protokoll.CreateLogger("CorePerfect.Mandanten");
    private readonly SemaphoreSlim startplaetze = new(4);   // neue Datenbanken anzulegen ist teuer

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();   // der Port soll sofort offen sein, startende Mandanten antworten so lange mit 503
        if (verzeichnis.NichtUebernommen.Count > 0)
        {
            NichtUebernommen(log, string.Join(", ", verzeichnis.NichtUebernommen));
        }

        if (verzeichnis.Abgeschaltet.Count > 0)
        {
            Abgeschaltet(log, string.Join(", ", verzeichnis.Abgeschaltet));
        }

        if (ziele.Count == 0)
        {
            Leer(log);
        }

        // Schon beim ersten Zeichen des Endes: Sonst wartete Kestrel auf offene Blazor-Verbindungen, die erst der Mandant schließt
        using var ende = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, aussen.ApplicationStopping);
        await Task.WhenAll(ziele.Select(z => FuehrenAsync(z, ende.Token)));
    }

    private async Task FuehrenAsync(Ziel ziel, CancellationToken ende)
    {
        var kennung = ziel.Mandant.Kennung;
        if (!ziel.Mandant.Startbar)
        {
            Fehlerhaft(log, kennung, string.Join(" ", ziel.Mandant.Fehler));
            return;
        }

        for (var abstand = KuerzesterAbstand; !ende.IsCancellationRequested; abstand = abstand * 2 < LaengsterAbstand ? abstand * 2 : LaengsterAbstand)
        {
            var beginn = TimeProvider.System.GetTimestamp();
            try
            {
                await LaufenAsync(ziel, ende);
                if (ende.IsCancellationRequested)
                {
                    return;
                }

                if (TimeProvider.System.GetElapsedTime(beginn) > LaengsterAbstand * 2)
                {
                    abstand = KuerzesterAbstand;
                }

                Beendet(log, kennung, abstand.TotalSeconds);
            }
            catch (Exception) when (ende.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                Gescheitert(log, e, kennung, abstand.TotalSeconds);
            }

            await Task.Delay(abstand, ende).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Kehrt zurück, wenn der Mandant wieder steht.</summary>
    private async Task LaufenAsync(Ziel ziel, CancellationToken ende)
    {
        using var server = new Mandantenserver();
        WebApplication anwendung;
        await startplaetze.WaitAsync(ende);
        try
        {
            anwendung = await aufbau(Mandantenbetrieb.Bauer(ziel.Mandant, umgebung, protokoll, server), ziel.Mandant);
        }
        finally
        {
            startplaetze.Release();
        }

        await using (anwendung)
        {
            var halt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var selbst = anwendung.Lifetime.ApplicationStopping.Register(() =>
            {
                server.Schliessen();
                halt.TrySetResult();
            });
            using var vonAussen = ende.Register(() => halt.TrySetResult());
            try
            {
                await anwendung.StartAsync(ende);
                (ziel.Dienste, ziel.Server) = (anwendung.Services, server);
                Laeuft(log, ziel.Mandant.Kennung);
                await halt.Task;
            }
            finally
            {
                (ziel.Dienste, ziel.Server) = (null, null);
                await anwendung.StopAsync(CancellationToken.None);
            }
        }
    }

    public override void Dispose()
    {
        startplaetze.Dispose();
        base.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "[{Kennung}] Mandant läuft")]
    private static partial void Laeuft(ILogger log, string kennung);

    [LoggerMessage(Level = LogLevel.Error, Message = "[{Kennung}] Mandant startet nicht: {Gruende}")]
    private static partial void Fehlerhaft(ILogger log, string kennung, string gruende);

    [LoggerMessage(Level = LogLevel.Error, Message = "[{Kennung}] Mandant ist ausgefallen, neuer Versuch in {Sekunden} Sekunden")]
    private static partial void Gescheitert(ILogger log, Exception fehler, string kennung, double sekunden);

    [LoggerMessage(Level = LogLevel.Error, Message = "[{Kennung}] Mandant hat sich selbst beendet, neuer Versuch in {Sekunden} Sekunden")]
    private static partial void Beendet(ILogger log, string kennung, double sekunden);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Diese gemeinsamen Einstellungen bekommt kein Mandant, bei Bedarf gehören sie in seine Datei: {Namen}")]
    private static partial void NichtUebernommen(ILogger log, string namen);

    [LoggerMessage(Level = LogLevel.Information, Message = "Abgeschaltete Mandanten: {Kennungen}")]
    private static partial void Abgeschaltet(ILogger log, string kennungen);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Kein Mandant eingerichtet: Im Ordner aus Mandanten:Ordner liegt keine eingeschaltete Datei.")]
    private static partial void Leer(ILogger log);
}
