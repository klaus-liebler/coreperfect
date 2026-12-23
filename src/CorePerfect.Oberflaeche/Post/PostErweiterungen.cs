using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using CorePerfect.Post;

namespace CorePerfect.Oberflaeche.Post;

public static class PostErweiterungen
{
    /// <summary>
    /// Versand im Hintergrund (Takt <c>Postausgang:TaktSekunden</c>, Vorgabe 30) und die Übersicht. Echte Adapter vorher eintragen; Wege ohne echten Adapter stehen in
    /// <paramref name="nurScheinbar"/> und verlassen den Rechner nicht (WK-1105).
    /// </summary>
    /// <typeparam name="TPostausgang">Postausgang der Anwendung über ihren Tabellen; wird je Bereich einmal erzeugt.</typeparam>
    public static IServiceCollection AddPostausgang<TPostausgang>(this IServiceCollection dienste, IReadOnlyList<Zustellweg> nurScheinbar)
        where TPostausgang : class, IPostspeicher, IPostausgangsquelle
    {
        ArgumentNullException.ThrowIfNull(dienste);
        dienste.TryAddScoped<TPostausgang>();
        dienste.AddScoped<IPostspeicher>(s => s.GetRequiredService<TPostausgang>());
        dienste.AddScoped<IPostausgangsquelle>(s => s.GetRequiredService<TPostausgang>());
        dienste.AddSingleton<IZustellung>(s =>
        {
            var log = s.GetRequiredService<ILogger<ScheinbareZustellung>>();
            return new ScheinbareZustellung(nurScheinbar, n => PostMeldungen.Scheinbar(log, n.Weg, n.Anlass, n.Id));
        });
        dienste.AddHostedService<Postversand>();
        return dienste;
    }

    /// <summary>
    /// Schaltet Web Push ein, wenn <c>Push:Art=WebPush</c> gesetzt ist. Das Schlüsselpaar wird einmal erzeugt und in <c>vapid.json</c> im Schlüsselordner abgelegt; geht
    /// es verloren, müssen alle Geräte neu angemeldet werden.
    /// </summary>
    /// <returns>Ob Web Push eingeschaltet ist.</returns>
    public static bool AddWebPush(this IServiceCollection dienste, IConfiguration konfiguration, string schluesselOrdner)
    {
        ArgumentNullException.ThrowIfNull(konfiguration);
        if (!string.Equals(konfiguration["Push:Art"], "WebPush", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var kontakt = konfiguration["Push:Kontakt"];
        if (kontakt is null || !(kontakt.StartsWith("mailto:", StringComparison.Ordinal) || kontakt.StartsWith("https://", StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Push:Kontakt fehlt: Die Push-Dienste verlangen eine Kontaktadresse des Betreibers (mailto:… oder https://…).");
        }

        var s = Schluesselablage.LadenOderErzeugen(Path.Combine(schluesselOrdner, "vapid.json"), () =>
        {
            var (oeffentlich, privat) = WebPush.SchluesselErzeugen();
            return new Schluesseldatei(oeffentlich, privat);
        });
        var vapid = new VapidSchluessel(s.Oeffentlich, s.Privat, kontakt);
        dienste.AddSingleton(vapid);
        dienste.AddSingleton<IZustellung>(a => new WebPushZustellung(
            new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(15) }) { Timeout = TimeSpan.FromSeconds(15) },
            vapid, a.GetRequiredService<TimeProvider>()));
        return true;
    }

    private sealed record Schluesseldatei(string Oeffentlich, string Privat);
}

/// <summary>Verschickt im Takt, was im Postausgang wartet.</summary>
internal sealed class Postversand(IServiceScopeFactory bereiche, IConfiguration k, ILogger<Postversand> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var takt = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(5, k.GetValue("Postausgang:TaktSekunden", 30))));
        do
        {
            try
            {
                await using var bereich = bereiche.CreateAsyncScope();
                var anzahl = 0;
                foreach (var adapter in bereich.ServiceProvider.GetServices<IZustellung>())
                {
                    anzahl += await Versand.DurchlaufAsync(bereich.ServiceProvider.GetRequiredService<IPostspeicher>(), adapter, stoppingToken);
                }

                if (anzahl > 0)
                {
                    PostMeldungen.Versandt(log, anzahl);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                PostMeldungen.Fehler(log, e);
            }
        }
        while (await takt.WaitForNextTickAsync(stoppingToken));
    }
}

internal static partial class PostMeldungen
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Postausgang: {Anzahl} Zustellversuche")]
    public static partial void Versandt(ILogger log, int anzahl);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Postausgang: Versanddurchlauf fehlgeschlagen")]
    public static partial void Fehler(ILogger log, Exception e);

    [LoggerMessage(Level = LogLevel.Information, Message = "Scheinbare Zustellung {Weg} „{Anlass}“ ({Id})")]
    public static partial void Scheinbar(ILogger log, Zustellweg weg, string anlass, Guid id);
}
