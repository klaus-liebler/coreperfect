namespace CorePerfect.Oberflaeche.Components;

/// <summary>
/// Zurück zur Liste an dieselbe Stelle. Ein Verweis mit diesem Attribut führt auf die zuletzt gesehene Fassung der Liste (Filter, Suchtext,
/// Bildlauf), die geöffnete Zeile wird hervorgehoben. <c>coreperfect.js</c> merkt sich das nur in diesem Browserfenster (sessionStorage);
/// ohne Skript ist es ein gewöhnlicher Verweis. Beim Anmelden wird alles Gemerkte gelöscht.
/// </summary>
public static class Rueckweg
{
    /// <summary>Für <c>@attributes</c> am Verweis zurück.</summary>
    public static IReadOnlyDictionary<string, object> Attribute { get; } = new Dictionary<string, object> { ["data-coreperfect-zurueck"] = "" };
}
