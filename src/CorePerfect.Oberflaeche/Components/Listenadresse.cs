using Microsoft.AspNetCore.Components;

namespace CorePerfect.Oberflaeche.Components;

/// <summary>
/// Zustand einer Liste in der Adresse: Er lässt sich teilen, und „Zurück“ stellt ihn wieder her. Suchtexte nach Personen gehören nicht hinein,
/// Adressen stehen im Verlauf und in Protokollen.
/// </summary>
public static class Listenadresse
{
    /// <summary>Relative Adresse; leere Werte fallen weg.</summary>
    public static string Bilden(string pfad, params (string Name, string? Wert)[] werte)
    {
        ArgumentNullException.ThrowIfNull(pfad);
        ArgumentNullException.ThrowIfNull(werte);
        var teile = werte.Where(w => !string.IsNullOrWhiteSpace(w.Wert)).Select(w => $"{Uri.EscapeDataString(w.Name)}={Uri.EscapeDataString(w.Wert!.Trim())}").ToList();
        return teile.Count == 0 ? pfad : $"{pfad}?{string.Join('&', teile)}";
    }

    /// <summary>Ersetzt den aktuellen Eintrag im Verlauf, ohne die Seite neu zu laden.</summary>
    public static void Setzen(NavigationManager navigation, string adresse)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        if (navigation.ToAbsoluteUri(adresse).ToString() != navigation.Uri)
        {
            navigation.NavigateTo(adresse, new NavigationOptions { ReplaceHistoryEntry = true });
        }
    }
}
