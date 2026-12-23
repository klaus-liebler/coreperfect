namespace CorePerfect.Ressourcen;

/// <summary>Was einen Raum oder Gegenstand belegt.</summary>
public enum Belegungsart
{
    /// <summary>Fester Termin: Kurs, Training, Unterricht.</summary>
    Termin,

    Reservierung,

    /// <summary>Beantragt und noch nicht freigegeben; hält den Zeitraum trotzdem frei.</summary>
    Anfrage,

    /// <summary>Nicht benutzbar: Mangel, Bauarbeiten, geschlossen.</summary>
    Sperre,

    /// <summary>Fällt aus; steht nur zur Information im Plan und belegt nichts.</summary>
    Ausfall,
}

/// <summary>Ein Eintrag im Belegungsplan. Das System rechnet ihn aus seinen eigenen Tabellen aus; gespeichert wird er nicht.</summary>
/// <param name="Schluessel">Eindeutig im Plan.</param>
/// <param name="Ressource">Raum, Platz oder Gegenstand.</param>
/// <param name="Von">Ortszeit.</param>
/// <param name="Bis">Ortszeit, ausschließlich.</param>
/// <param name="Titel">Wer oder was, z. B. „Tischtennis“.</param>
/// <param name="Ziel">Adresse der Einzelansicht, ohne führenden Schrägstrich.</param>
/// <param name="Hinweis">Kurzer Zusatz, z. B. der Grund einer Sperre.</param>
/// <param name="Gemeinsam">Einträge mit demselben Wert dürfen sich überschneiden, z. B. zwei Teile desselben Kurses.</param>
public sealed record Belegungseintrag(string Schluessel, Guid Ressource, DateTime Von, DateTime Bis, string Titel, Belegungsart Art = Belegungsart.Termin, string? Ziel = null,
    string? Hinweis = null, string? Gemeinsam = null)
{
    public bool Belegt => Art != Belegungsart.Ausfall;
}

public static class Belegungsregeln
{
    /// <summary>Halboffene Zeiträume: Wer um 18 Uhr anfängt, stört nicht, wer um 18 Uhr aufhört.</summary>
    public static bool Ueberschneidet(DateTime vonA, DateTime bisA, DateTime vonB, DateTime bisB) => vonA < bisB && vonB < bisA;

    /// <summary>Alle Paare, die sich im selben Raum oder in Raum und Teil zeitlich überschneiden, nach Beginn geordnet. Zwei Sperren stören sich nicht.</summary>
    public static IReadOnlyList<(Belegungseintrag A, Belegungseintrag B)> Konflikte(IEnumerable<Belegungseintrag> eintraege, Raumbaum baum)
    {
        ArgumentNullException.ThrowIfNull(eintraege);
        ArgumentNullException.ThrowIfNull(baum);
        var liste = eintraege.Where(e => e.Belegt && e.Von < e.Bis).OrderBy(e => e.Von).ThenBy(e => e.Schluessel, StringComparer.Ordinal).ToList();
        return liste.SelectMany((a, i) => liste.Skip(i + 1).TakeWhile(b => b.Von < a.Bis).Where(b => Stoeren(a, b, baum)).Select(b => (a, b))).ToList();
    }

    /// <summary>Was einer neuen Belegung im Weg steht, nach Beginn geordnet; leer = frei.</summary>
    public static IReadOnlyList<Belegungseintrag> ImWeg(Belegungseintrag neu, IEnumerable<Belegungseintrag> vorhandene, Raumbaum baum)
    {
        ArgumentNullException.ThrowIfNull(neu);
        ArgumentNullException.ThrowIfNull(baum);
        return vorhandene.Where(v => v.Belegt && v.Schluessel != neu.Schluessel && Ueberschneidet(v.Von, v.Bis, neu.Von, neu.Bis) && Stoeren(neu, v, baum)).OrderBy(v => v.Von).ToList();
    }

    private static bool Stoeren(Belegungseintrag a, Belegungseintrag b, Raumbaum baum) =>
        !(a.Art == Belegungsart.Sperre && b.Art == Belegungsart.Sperre) && (a.Gemeinsam is null || a.Gemeinsam != b.Gemeinsam) && baum.Ueberschneidet(a.Ressource, b.Ressource);
}
