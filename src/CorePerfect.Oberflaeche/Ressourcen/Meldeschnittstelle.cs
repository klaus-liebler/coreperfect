using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using CorePerfect.Oberflaeche.Botschutz;
using CorePerfect.Ressourcen;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Ressourcen;

/// <param name="Aufgabe">Neue Rechenaufgabe, wenn die alte nicht mehr gilt; der Browser löst sie beim nächsten Absenden.</param>
public sealed record Meldeantwort(bool Ok, string Text, string? Aufgabe = null);

/// <summary>
/// Nimmt Mangelmeldungen aus <c>&lt;Mangelmeldung /&gt;</c> an, auch ohne Anmeldung: Honigtopf, Rechenaufgabe, Obergrenze je Adresse und Stunde, nur vom eigenen
/// Ursprung, Fotos geprüft und ohne Standort. Speichern und Benachrichtigen macht das System in seinem Rückruf.
/// </summary>
public static class Meldeschnittstelle
{
    public const int HoechstensFotos = 3, HoechstensBytes = 3 * 1024 * 1024;

    /// <summary>Ohne Anmeldung je Adresse; Angemeldete kennt das System mit Namen.</summary>
    public const int JeStunde = 10;

    private const long Koerper = HoechstensFotos * HoechstensBytes + 64 * 1024;

    /// <param name="melden">Bekommt den Code aus der Adresse (Platzhalter <c>code</c>); fachliche Fehler meldet er als <c>Ok = false</c>.</param>
    public static IEndpointConventionBuilder MapMangelmeldung(this IEndpointRouteBuilder app, string muster, Func<string, Mangelentwurf, HttpContext, Task<Meldeantwort>> melden)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(melden);
        return app.MapPost(muster, async (string code, HttpContext kontext) =>
        {
            kontext.Response.Headers.CacheControl = "no-store";
            var antwort = await AnnehmenAsync(kontext, e => melden(code, e, kontext));
            return Results.Json(antwort, statusCode: antwort.Ok ? StatusCodes.Status200OK : StatusCodes.Status422UnprocessableEntity);
        }).AllowAnonymous().DisableAntiforgery().WithMetadata(new Koerpergrenze());
    }

    public static async Task<Meldeantwort> AnnehmenAsync(HttpContext kontext, Func<Mangelentwurf, Task<Meldeantwort>> melden)
    {
        ArgumentNullException.ThrowIfNull(kontext);
        ArgumentNullException.ThrowIfNull(melden);
        var (aufgaben, merker) = (kontext.RequestServices.GetRequiredService<Rechenaufgaben>(), kontext.RequestServices.GetRequiredService<IMemoryCache>());
        var T = kontext.RequestServices.GetService<Texte>() ?? Texte.Aktuell;
        if (kontext.Request.Headers["Sec-Fetch-Site"].ToString() is not ("" or "same-origin" or "none"))
        {
            return new(false, T["Diese Meldung kam von einer fremden Website."]);
        }

        IFormCollection f;
        try
        {
            f = await kontext.Request.ReadFormAsync(kontext.RequestAborted);
        }
        catch (Exception e) when (e is BadHttpRequestException or InvalidDataException or InvalidOperationException)
        {
            return new(false, T["Die Meldung ist zu groß oder unvollständig angekommen."]);
        }

        if (!string.IsNullOrEmpty(f["website"]))
        {
            return new(true, T["Danke!"]);   // Honigtopf: Menschen sehen das Feld nicht, Automaten sollen nichts lernen
        }

        var aufgabe = f["aufgabe"].ToString();
        if (aufgaben.Pruefen(aufgabe, f["loesung"]) is { } grund)
        {
            return new(false, T[grund.Text], grund.Code == "ZU_SCHNELL" ? null : aufgaben.Stellen());
        }

        Meldeantwort Nein(string text)
        {
            aufgaben.Freigeben(aufgabe);
            return new(false, text);
        }

        var fotos = new List<byte[]>();
        if (f.Files.Count > HoechstensFotos)
        {
            return Nein(T["Bitte höchstens {0} Fotos.", HoechstensFotos]);
        }

        foreach (var datei in f.Files)
        {
            using var inhalt = new MemoryStream();
            if (datei.Length <= HoechstensBytes)
            {
                await datei.CopyToAsync(inhalt, kontext.RequestAborted);
            }

            if (Fotos.Bereinigen(inhalt.ToArray()) is not { } foto)
            {
                return Nein(T["Bitte nur Fotos als JPG oder PNG mit höchstens {0} MB.", HoechstensBytes / 1024 / 1024]);
            }

            fotos.Add(foto);
        }

        if (kontext.User.Identity?.IsAuthenticated != true && !Zaehlen(merker, kontext.Connection.RemoteIpAddress?.ToString() ?? "?"))
        {
            return Nein(T["Von hier kamen gerade schon viele Meldungen. Bitte später noch einmal versuchen oder anmelden."]);
        }

        var antwort = await melden(new(f["text"].ToString(), Enum.TryParse<Dringlichkeit>(f["dringlichkeit"], out var d) && Enum.IsDefined(d) ? d : Dringlichkeit.Normal, f["nichtBenutzen"] == "true", fotos,
            string.IsNullOrWhiteSpace(f["kontakt"]) ? null : f["kontakt"].ToString().Trim()));
        if (!antwort.Ok)
        {
            aufgaben.Freigeben(aufgabe);
            return antwort;
        }

        return antwort with { Aufgabe = aufgaben.Stellen() };
    }

    private static bool Zaehlen(IMemoryCache merker, string adresse)
    {
        lock (merker)
        {
            var bisher = merker.GetOrCreate($"coreperfect-meldungen|{adresse}", e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return new int[1];
            })!;
            return ++bisher[0] <= JeStunde;
        }
    }

    private sealed class Koerpergrenze : IRequestSizeLimitMetadata
    {
        public long? MaxRequestBodySize => Koerper;
    }
}
