using System.Text;

using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace CorePerfect.Mandanten;

/// <summary>Die Anwendung eines Mandanten ohne ihren Typparameter; ASP.NET Core gibt den Kontexttyp nicht nach außen.</summary>
internal abstract class InnereAnwendung
{
    public abstract object Beginnen(IFeatureCollection merkmale);

    public abstract Task BearbeitenAsync(object kontext);

    public abstract void Beenden(object kontext, Exception? fehler);

    public sealed class Mit<TContext>(IHttpApplication<TContext> anwendung) : InnereAnwendung
        where TContext : notnull
    {
        public override object Beginnen(IFeatureCollection merkmale) => anwendung.CreateContext(merkmale);

        public override Task BearbeitenAsync(object kontext) => anwendung.ProcessRequestAsync((TContext)kontext);

        public override void Beenden(object kontext, Exception? fehler) => anwendung.DisposeContext((TContext)kontext, fehler);
    }
}

/// <summary>
/// Server eines Mandanten ohne eigenen Port: Er merkt sich beim Start nur die Anwendung, die Anfragen reicht ihm die <see cref="Weiche"/>. Beim
/// Anhalten nimmt er nichts Neues mehr an und wartet, bis die laufenden Anfragen und Blazor-Verbindungen fertig sind.
/// </summary>
internal sealed class Mandantenserver : IServer
{
    private volatile InnereAnwendung? anwendung;
    private int laufend;

    public IFeatureCollection Features { get; } = new FeatureCollection();

    public Task StartAsync<TContext>(IHttpApplication<TContext> application, CancellationToken cancellationToken)
        where TContext : notnull
    {
        anwendung = new InnereAnwendung.Mit<TContext>(application);
        return Task.CompletedTask;
    }

    /// <summary>Belegt einen Platz für eine Anfrage; <c>null</c>, solange der Mandant nicht läuft. Jeder Platz wird mit <see cref="Verlassen"/> frei.</summary>
    public InnereAnwendung? Betreten()
    {
        // Erst zählen, dann nachsehen: Sonst könnte das Anhalten zwischen beiden Schritten eine Anfrage übersehen
        Interlocked.Increment(ref laufend);
        if (anwendung is { } a)
        {
            return a;
        }

        Verlassen();
        return null;
    }

    public void Verlassen() => Interlocked.Decrement(ref laufend);

    public void Schliessen() => anwendung = null;

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Schliessen();
        while (Volatile.Read(ref laufend) > 0 && !cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(20, CancellationToken.None);
        }
    }

    public void Dispose() => Schliessen();
}

/// <summary>Wohin eine Anfrage gehört. Der Server ist <c>null</c>, solange der Mandant steht.</summary>
internal sealed class Ziel(Mandant mandant)
{
    public Mandant Mandant { get; } = mandant;

    public volatile Mandantenserver? Server;

    public volatile IServiceProvider? Dienste;
}

/// <summary>Eine Anfrage in der Weiche: entweder an einen Mandanten übergeben oder hier beantwortet.</summary>
internal sealed record Weichenkontext(IFeatureCollection Roh, Mandantenserver? Server, InnereAnwendung? Anwendung, object? Innen, int Status, bool Zustand);

/// <summary>
/// Wählt unterhalb von ASP.NET Core den Mandanten nach Host-Kopf und Pfad (längste Pfad-Basis gewinnt). Es entsteht dabei kein äußerer
/// <see cref="HttpContext"/>, sonst sähe der Mandant den fremden Dienstcontainer. Der Mandant bekommt eine frische Sammlung über den Merkmalen von
/// Kestrel: Kestrels eigene merkt sich den Kontext der vorigen Anfrage derselben Verbindung, und die kann einem anderen Mandanten gegolten haben.
/// </summary>
internal sealed class Weiche(IReadOnlyList<Ziel> ziele, string zustandspfad, Func<CancellationToken, Task<bool>> gesund) : IHttpApplication<Weichenkontext>
{
    private readonly ILookup<string, (PathString Pfad, Ziel Ziel)> wege = ziele
        .SelectMany(z => z.Mandant.Adressen.Select(a => (a.Host, a.Pfad, Ziel: z))).OrderByDescending(x => x.Pfad.Length)
        .ToLookup(x => x.Host, x => (new PathString(x.Pfad), x.Ziel), StringComparer.Ordinal);

    public Weichenkontext CreateContext(IFeatureCollection contextFeatures)
    {
        var anfrage = contextFeatures.GetRequiredFeature<IHttpRequestFeature>();
        var pfad = new PathString(anfrage.PathBase).Add(anfrage.Path.StartsWith('/') ? new PathString(anfrage.Path) : PathString.Empty);
        if (Finden(anfrage.Headers.Host.ToString(), pfad) is not { } ziel)
        {
            var zustand = pfad.Equals(zustandspfad, StringComparison.OrdinalIgnoreCase);
            return new(contextFeatures, null, null, null, StatusCodes.Status404NotFound, zustand);
        }

        if (ziel.Server is not { } server || server.Betreten() is not { } anwendung)
        {
            return new(contextFeatures, null, null, null, StatusCodes.Status503ServiceUnavailable, false);
        }

        try
        {
            return new(contextFeatures, server, anwendung, anwendung.Beginnen(new FeatureCollection(contextFeatures)), 0, false);
        }
        catch
        {
            server.Verlassen();
            throw;
        }
    }

    internal Ziel? Finden(string? hostkopf, PathString pfad)
    {
        foreach (var (basis, ziel) in wege[Mandantenverzeichnis.HostnameAusKopf(hostkopf)])
        {
            if (!basis.HasValue || pfad.StartsWithSegments(basis, StringComparison.OrdinalIgnoreCase))
            {
                return ziel;
            }
        }

        return null;
    }

    public async Task ProcessRequestAsync(Weichenkontext context)
    {
        if (context.Anwendung is { } anwendung)
        {
            await anwendung.BearbeitenAsync(context.Innen!);
            return;
        }

        var status = !context.Zustand ? context.Status
            : await gesund(context.Roh.Get<IHttpRequestLifetimeFeature>()?.RequestAborted ?? default) ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable;
        var text = Encoding.UTF8.GetBytes(status switch
        {
            StatusCodes.Status200OK => "gesund",
            StatusCodes.Status404NotFound => "Nicht gefunden.",
            _ => "Zurzeit nicht verfügbar. Bitte später erneut versuchen.",
        });
        var antwort = context.Roh.GetRequiredFeature<IHttpResponseFeature>();
        antwort.StatusCode = status;
        antwort.Headers.ContentType = "text/plain; charset=utf-8";
        antwort.Headers.ContentLength = text.Length;
        antwort.Headers.CacheControl = "no-store";
        antwort.Headers.XContentTypeOptions = "nosniff";
        if (status == StatusCodes.Status503ServiceUnavailable)
        {
            antwort.Headers.RetryAfter = "30";
        }

        if (!HttpMethods.IsHead(context.Roh.GetRequiredFeature<IHttpRequestFeature>().Method))
        {
            await context.Roh.GetRequiredFeature<IHttpResponseBodyFeature>().Writer.WriteAsync(text);
        }
    }

    public void DisposeContext(Weichenkontext context, Exception? exception)
    {
        if (context.Anwendung is not { } anwendung)
        {
            return;
        }

        try
        {
            anwendung.Beenden(context.Innen!, exception);
        }
        finally
        {
            context.Server!.Verlassen();
        }
    }
}

/// <summary>Umhüllt den echten Server und setzt ihm statt der äußeren Anwendung die <see cref="Weiche"/> vor.</summary>
internal sealed class Weichenserver(IServer aussen, Weiche weiche) : IServer
{
    public IFeatureCollection Features => aussen.Features;

    public Task StartAsync<TContext>(IHttpApplication<TContext> application, CancellationToken cancellationToken)
        where TContext : notnull => aussen.StartAsync(weiche, cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => aussen.StopAsync(cancellationToken);

    public void Dispose() => aussen.Dispose();
}
