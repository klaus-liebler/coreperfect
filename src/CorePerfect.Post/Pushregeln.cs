using System.Buffers.Text;

namespace CorePerfect.Post;

/// <summary>Regeln für die Anmeldung eines Geräts.</summary>
public static class Pushregeln
{
    public const int HoechstensGeraete = 10;

    public const int HoechstlaengeEndpunkt = 2000;

    private static readonly string[] Dienste =
        ["fcm.googleapis.com", "push.services.mozilla.com", "notify.windows.com", "push.apple.com"];

    /// <summary>
    /// Nur Push-Dienste der Browserhersteller (Google, Mozilla, Microsoft, Apple): Der Server ruft die Adresse später selbst auf, sie kommt aber
    /// vom Gerät. Ohne diese Liste ließe er sich auf beliebige, auch interne Adressen ansetzen.
    /// </summary>
    public static bool ZulaessigerEndpunkt(string? endpunkt) =>
        endpunkt is { Length: > 0 and <= HoechstlaengeEndpunkt } && Uri.TryCreate(endpunkt, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps
        && u.IsDefaultPort && u.UserInfo.Length == 0
        && Dienste.Any(d => u.Host.Equals(d, StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));

    /// <summary>Öffentlicher Schlüssel: unkomprimierter Punkt (65 Byte, beginnt mit 4); Geheimnis: 16 Byte.</summary>
    public static bool GueltigeSchluessel(string? p256dh, string? auth) =>
        Bytes(p256dh) is { Length: 65 } p && p[0] == 4 && Bytes(auth) is { Length: 16 };

    /// <summary>Grobe Bezeichnung aus der Browserkennung, damit man seine Geräte in der Liste wiedererkennt.</summary>
    public static string Geraetename(string? kennung)
    {
        var k = kennung ?? string.Empty;
        bool Hat(string s) => k.Contains(s, StringComparison.OrdinalIgnoreCase);
        var browser = Hat("Edg") ? "Edge" : Hat("SamsungBrowser") ? "Samsung Internet" : Hat("Firefox") || Hat("FxiOS") ? "Firefox"
            : Hat("Chrome") || Hat("CriOS") ? "Chrome" : Hat("Safari") || Hat("iPhone") || Hat("iPad") ? "Safari" : "Browser";
        var system = Hat("iPhone") ? "iPhone" : Hat("iPad") ? "iPad" : Hat("Android") ? "Android" : Hat("Windows") ? "Windows" : Hat("Mac OS") ? "Mac"
            : Hat("Linux") ? "Linux" : null;
        return system is null ? browser : $"{browser} auf {system}";
    }

    private static byte[]? Bytes(string? text) =>
        text is null || text.Length > 200 || !Base64Url.IsValid(text) ? null : Base64Url.DecodeFromChars(text);
}
