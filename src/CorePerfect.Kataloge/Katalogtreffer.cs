namespace CorePerfect.Kataloge;

/// <summary>Was gesucht wird.</summary>
public enum Katalogbestand
{
    /// <summary>Gedruckte Noten.</summary>
    Noten,

    /// <summary>Gedruckte Bücher und Texte, auch Theatertexte.</summary>
    Texte,
}

/// <summary>Beitrag einer Person; andere Rollen (Herausgabe, Illustration …) sind <see cref="Sonstiges"/>.</summary>
public enum Katalogrolle
{
    Komposition,
    Bearbeitung,
    Text,
    Uebersetzung,
    Choreografie,
    Sonstiges,
}

public sealed record Katalogperson(string Nachname, string? Vorname, Katalogrolle Rolle);

/// <summary>Titeldaten einer Ausgabe, so wie der Katalog sie nennt; alles außer Kennung und Titel kann fehlen.</summary>
/// <param name="Kennung">Nummer des Datensatzes im Katalog.</param>
/// <param name="Verantwortlich">Wörtliche Angabe der Beteiligten, z. B. „Musik: …; Arrangement: …“. Oft die einzige.</param>
/// <param name="Verlagsnummer">Bestellnummer ohne Preis.</param>
/// <param name="Standardnummer">ISMN oder ISBN.</param>
/// <param name="Umfang">„1 Partitur (8 Seiten), 26 Stimmen“.</param>
/// <param name="Hinweise">„Für Blasorchester.“</param>
public sealed record Katalogtreffer(string Kennung, string Titel, string? Untertitel, string? Verantwortlich, IReadOnlyList<Katalogperson> Personen, string? Verlag, string? Verlagsnummer, int? Jahr,
    string? Standardnummer, string? Umfang, IReadOnlyList<string> Hinweise);

/// <summary>Der Katalog ist nicht erreichbar oder antwortet anders als erwartet. Die Eingabe von Hand muss dann weitergehen.</summary>
public sealed class KatalogException : Exception
{
    public KatalogException()
    {
    }

    public KatalogException(string meldung)
        : base(meldung)
    {
    }

    public KatalogException(string meldung, Exception ursache)
        : base(meldung, ursache)
    {
    }
}
