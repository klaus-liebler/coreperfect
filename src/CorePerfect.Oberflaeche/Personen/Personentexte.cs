using CorePerfect.Personen;
using CorePerfect.Sprache;

namespace CorePerfect.Oberflaeche.Personen;

/// <summary>Texte zu den Regeln aus <c>CorePerfect.Personen</c> in der Sprache des Benutzers.</summary>
public static class Personentexte
{
    /// <summary>Warum zwei Einträge dieselbe Person sein könnten.</summary>
    public static string Grund(Texte T, Vergleichsgrund grund)
    {
        ArgumentNullException.ThrowIfNull(T);
        return grund switch
        {
            Vergleichsgrund.NameUndGeburtstag => T["gleicher Name und Geburtstag"],
            Vergleichsgrund.NameOhneGeburtstag => T["gleicher Name, Geburtstag fehlt"],
            Vergleichsgrund.GeburtstagVertippt => T["gleicher Name, Geburtstag fast gleich"],
            Vergleichsgrund.NameVertauscht => T["Vor- und Nachname vertauscht"],
            Vergleichsgrund.AndererNachname => T["gleicher Vorname und Geburtstag, anderer Nachname"],
            Vergleichsgrund.AehnlicherName => T["ähnlicher Name, gleicher Geburtstag"],
            _ => string.Empty,
        };
    }
}
