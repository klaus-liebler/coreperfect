namespace CorePerfect.Personen;

/// <summary>
/// Eine Rolle einer Person, so wie sie jemand sieht: Mitglied einer Abteilung, Kursleitung, Klassenleitung, Mandat. Eine Person hat beliebig viele
/// zugleich; jede gilt von … bis … Welche Rollen es gibt und welche Rechte daran hängen, bestimmt die Anwendung.
/// </summary>
/// <param name="Bereich">Wofür die Rolle gilt, z. B. die Abteilung oder der Kurs.</param>
/// <param name="Bis">Erster Tag, an dem sie nicht mehr gilt; leer = offen.</param>
/// <param name="Ziel">Adresse in der Oberfläche.</param>
public sealed record Personenrolle(string Bezeichnung, string? Bereich, DateOnly Von, DateOnly? Bis = null, string? Zusatz = null, string? Ziel = null)
{
    public bool GiltAm(DateOnly tag) => Von <= tag && (Bis is null || tag < Bis);
}

/// <summary>Eine Beziehung zu einer anderen Person, aus Sicht der gezeigten: „Anna Beispiel, Mutter, gemeinsames Sorgerecht“.</summary>
/// <param name="Art">Was die andere Person für die gezeigte ist, z. B. „Kind“ oder „Notfallkontakt“.</param>
/// <param name="Rechte">Was daraus am Stichtag wirklich folgt, fertig als Text (<see cref="Befugnisregel.Wirksam"/>).</param>
/// <param name="Hinweis">Etwa eine Sperre; nur füllen, wenn der Betrachter sie sehen darf.</param>
public sealed record Personenbeziehung(string Name, string Art, IReadOnlyList<string> Rechte, string? Ziel = null, string? Hinweis = null);

/// <summary>Eine Person im Vergleich zweier möglicher Dubletten: Überschrift und Angaben in fester Reihenfolge.</summary>
public sealed record Personenblatt(Guid Id, string Name, string? Ziel, IReadOnlyList<Personenangabe> Angaben);

/// <summary>Eine Zeile im Vergleich, z. B. „Mail“ mit allen Adressen; ohne Werte leer.</summary>
public sealed record Personenangabe(string Bezeichnung, IReadOnlyList<string> Werte)
{
    public static Personenangabe Mit(string bezeichnung, params string?[] werte) => new(bezeichnung, [.. werte.Where(w => !string.IsNullOrWhiteSpace(w)).Select(w => w!)]);
}
