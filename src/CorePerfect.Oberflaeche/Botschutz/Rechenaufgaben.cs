using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Botschutz;

/// <summary>
/// Bot-Schutz ohne Drittanbieter: Der Browser sucht eine Zahl, sodass SHA-256(Aufgabe + ":" + Zahl) mit <see cref="Nullbits"/> Null-Bits beginnt – für Menschen
/// unmerklich, für Massenversand teuer. Im Browser rechnet <c>coreperfect.js</c>.
/// </summary>
public static class Rechenaufgabe
{
    public const int Nullbits = 16;

    public static bool Geloest(string aufgabe, string loesung, int nullbits = Nullbits)
    {
        ArgumentNullException.ThrowIfNull(aufgabe);
        ArgumentNullException.ThrowIfNull(loesung);
        if (loesung.Length is 0 or > 20)
        {
            return false;
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(aufgabe + ":" + loesung));
        return Enumerable.Range(0, nullbits).All(i => (hash[i / 8] & (0x80 >> (i % 8))) == 0);
    }

    /// <summary>Löst die Aufgabe (für Tests und Werkzeuge).</summary>
    public static string Loesen(string aufgabe, int nullbits = Nullbits)
    {
        for (long n = 0; ; n++)
        {
            var loesung = n.ToString(CultureInfo.InvariantCulture);
            if (Geloest(aufgabe, loesung, nullbits))
            {
                return loesung;
            }
        }
    }
}

/// <summary>
/// Schutz öffentlicher Formulare ohne Captcha und ohne Drittanbieter, barrierearm: Die Aufgabe ist signiert und 30 Minuten gültig, jede gilt nur einmal, und zwischen
/// Abruf und Absenden liegen mindestens drei Sekunden.
/// </summary>
public sealed class Rechenaufgaben(IDataProtectionProvider schutz, IMemoryCache verbraucht, TimeProvider zeit)
{
    public static readonly TimeSpan Gueltigkeit = TimeSpan.FromMinutes(30);

    public static readonly TimeSpan Mindestzeit = TimeSpan.FromSeconds(3);

    private readonly IDataProtector schuetzer = schutz.CreateProtector("CorePerfect.Rechenaufgabe");

    public string Stellen() =>
        schuetzer.Protect(Convert.ToHexString(RandomNumberGenerator.GetBytes(12)) + "|" + zeit.GetUtcNow().ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));

    /// <summary>
    /// Prüft Signatur, Ablauf, Mindestzeit, Lösung und Einmaligkeit und reserviert die Aufgabe; <c>null</c> heißt in Ordnung, sonst Code und Grund.
    /// Scheitert das Formular danach fachlich (z. B. fehlende Angabe), gibt <see cref="Freigeben"/> die Aufgabe für den nächsten Versuch frei.
    /// </summary>
    public (string Code, string Text)? Pruefen(string? aufgabe, string? loesung)
    {
        if (string.IsNullOrEmpty(aufgabe) || aufgabe.Length > 1000 || string.IsNullOrEmpty(loesung))
        {
            return ("PRUEFUNG", Texte.N("Das Formular ist unvollständig geladen. Bitte die Seite neu laden."));
        }

        string inhalt;
        try
        {
            inhalt = schuetzer.Unprotect(aufgabe);
        }
        catch (CryptographicException)
        {
            return ("PRUEFUNG", Texte.N("Die Sicherheitsprüfung ist fehlgeschlagen; bitte noch einmal absenden."));
        }

        var alter = zeit.GetUtcNow() - DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(inhalt[(inhalt.IndexOf('|', StringComparison.Ordinal) + 1)..], CultureInfo.InvariantCulture));
        if (alter > Gueltigkeit)
        {
            return ("PRUEFUNG", Texte.N("Das Formular war lange offen; bitte noch einmal absenden."));
        }

        if (alter < Mindestzeit)
        {
            return ("ZU_SCHNELL", Texte.N("Das ging sehr schnell. Bitte einen Moment warten und erneut absenden."));
        }

        if (!Rechenaufgabe.Geloest(aufgabe, loesung))
        {
            return ("PRUEFUNG", Texte.N("Die Sicherheitsprüfung ist fehlgeschlagen; bitte noch einmal absenden."));
        }

        lock (verbraucht)
        {
            if (verbraucht.TryGetValue(aufgabe, out _))
            {
                return ("DOPPELT", Texte.N("Dieses Formular wurde schon abgeschickt."));
            }

            verbraucht.Set(aufgabe, true, Gueltigkeit);
        }

        return null;
    }

    public void Freigeben(string aufgabe) => verbraucht.Remove(aufgabe);
}

public static class BotschutzErweiterungen
{
    /// <summary>Braucht Data Protection; laufen mehrere Instanzen, müssen sie sich deren Schlüssel teilen.</summary>
    public static IServiceCollection AddBotschutz(this IServiceCollection dienste)
    {
        dienste.AddMemoryCache();
        dienste.AddDataProtection();
        dienste.TryAddSingleton(TimeProvider.System);
        dienste.TryAddSingleton<Rechenaufgaben>();
        return dienste;
    }
}
