using System.Security.Claims;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using CorePerfect.Oberflaeche.Befehle;
using CorePerfect.Oberflaeche.Suche;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche;

public static class BefehleErweiterungen
{
    /// <summary>
    /// Registriert die Befehle des Systems: <see cref="Befehlsregister"/> (Singleton) und <see cref="BefehlsSuche"/> (Scoped).
    /// Ein fehlerhaftes Register (doppeltes Kürzel, Befehl ohne Ziel) fällt hier sofort beim Start auf.
    /// </summary>
    public static IServiceCollection AddBefehle(this IServiceCollection dienste, Action<BefehlsBauer> befehle)
    {
        ArgumentNullException.ThrowIfNull(dienste);
        dienste.AddSingleton(Befehlsregister.Erstellen(befehle));
        dienste.AddScoped<BefehlsSuche>();
        dienste.TryAddSingleton(_ => Texte.Aktuell);   // ohne AddCorePerfectSprachen: alles deutsch
        return dienste;
    }

    /// <summary>
    /// Für Oberflächen ohne Blazor (z. B. eine Single-Page-App): liefert unter <paramref name="pfad"/> die Daten für <c>coreperfect.js</c>
    /// (<see cref="Kuerzeldaten"/>) für den angemeldeten Benutzer. Die Oberfläche legt sie in das Attribut <c>data-coreperfect</c> eines
    /// Elements mit der Id <c>coreperfect-daten</c>. Ohne Anmeldung nur öffentliche Befehle.
    /// </summary>
    public static RouteHandlerBuilder MapCorePerfectKuerzel(this IEndpointRouteBuilder app, string pfad = "/coreperfect/kuerzel")
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.MapGet(pfad, async (HttpContext http, BefehlsSuche suche) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            var erlaubte = await suche.ErlaubteAsync(http.User ?? new ClaimsPrincipal(), http.RequestAborted);
            return Results.Content(Kuerzeldaten.AlsJson(suche.Register, erlaubte), "application/json; charset=utf-8");
        });
    }
}
