using CorePerfect.Suche;

namespace CorePerfect.Oberflaeche.Components;

/// <summary>Eintrag eines <see cref="Auswahlfeld"/>s. Der Zusatz (Ort, Jahrgang, Gruppe) unterscheidet gleiche Namen und wird mitdurchsucht.</summary>
public sealed record Auswahleintrag(Guid Id, string Text, string? Zusatz = null);

/// <summary>Welche Einträge ein <see cref="Auswahlfeld"/> anbietet.</summary>
public static class Auswahlvorschlaege
{
    /// <summary>Beste Treffer zuerst; ohne Eingabe die ersten Einträge in der gegebenen Reihenfolge.</summary>
    public static IReadOnlyList<Auswahleintrag> Finden(IEnumerable<Auswahleintrag> eintraege, string? eingabe, int hoechstens)
    {
        ArgumentNullException.ThrowIfNull(eintraege);
        var anfrage = new Suchanfrage(eingabe);
        return anfrage.Leer
            ? [.. eintraege.Take(hoechstens)]
            : [.. eintraege.Select(e => (Eintrag: e, Wert: anfrage.Bewerten(e.Text, e.Zusatz))).Where(x => x.Wert > 0).OrderByDescending(x => x.Wert).Take(hoechstens).Select(x => x.Eintrag)];
    }

    /// <summary>Was im Feld steht, sobald der Eintrag gewählt ist: der Zusatz nur, wenn der Name mehrfach vorkommt.</summary>
    public static string Feldtext(IEnumerable<Auswahleintrag> eintraege, Auswahleintrag eintrag)
    {
        ArgumentNullException.ThrowIfNull(eintraege);
        ArgumentNullException.ThrowIfNull(eintrag);
        return eintrag.Zusatz is { Length: > 0 } z && eintraege.Any(e => e.Id != eintrag.Id && e.Text == eintrag.Text) ? $"{eintrag.Text} ({z})" : eintrag.Text;
    }

    /// <summary>Der gemeinte Eintrag, wenn die Eingabe genau einen Namen trifft; sonst null. Geraten wird nicht.</summary>
    public static Auswahleintrag? Genau(IEnumerable<Auswahleintrag> eintraege, string? eingabe)
    {
        ArgumentNullException.ThrowIfNull(eintraege);
        static string Schluessel(string? text) => string.Join(' ', Unscharf.Woerter(text).Order(StringComparer.Ordinal));   // „Ute Hoffmann“ = „Hoffmann, Ute“
        var gesucht = Schluessel(eingabe);
        var gleich = gesucht.Length == 0 ? [] : eintraege.Where(e => Schluessel(e.Text) == gesucht || (e.Zusatz is { Length: > 0 } z && Schluessel($"{e.Text} {z}") == gesucht)).Take(2).ToList();
        return gleich.Count == 1 ? gleich[0] : null;
    }
}
