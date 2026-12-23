using System.Net;
using CorePerfect.Ablauf;
using CorePerfect.Gestaltung;

namespace CorePerfect.Post;

/// <summary>Wie ein Rundschreiben die Empfänger anspricht.</summary>
public enum Anredestil
{
    /// <summary>„Guten Tag Kim Beispiel“.</summary>
    Neutral,

    /// <summary>„Hallo Kim“.</summary>
    Freundlich,

    /// <summary>„Sehr geehrte Frau Beispiel“.</summary>
    Foermlich,

    /// <summary>Für alle gleich, z. B. „Liebe Helferinnen und Helfer“.</summary>
    Gemeinsam,
}

/// <param name="Weiblich"><c>null</c>, wenn weder „Frau“ noch „Herr“ passt oder nichts bekannt ist; dann ist auch die förmliche Anrede ohne.</param>
public sealed record Angesprochen(string Vorname, string Nachname, bool? Weiblich = null, string? Titel = null);

public static class Anreden
{
    /// <summary>Anrede ohne Komma.</summary>
    public static string Fuer(Anredestil stil, Angesprochen person, string? gemeinsam = null)
    {
        ArgumentNullException.ThrowIfNull(person);
        var name = string.Join(' ', new[] { person.Titel, person.Nachname }.Where(t => !string.IsNullOrWhiteSpace(t)));
        return stil switch
        {
            Anredestil.Gemeinsam => gemeinsam!.Trim().TrimEnd(','),
            Anredestil.Freundlich => $"Hallo {person.Vorname}",
            Anredestil.Foermlich when person.Weiblich is { } w => w ? $"Sehr geehrte Frau {name}" : $"Sehr geehrter Herr {name}",
            _ => $"Guten Tag {string.Join(' ', new[] { person.Titel, person.Vorname, person.Nachname }.Where(t => !string.IsNullOrWhiteSpace(t)))}",
        };
    }
}

/// <summary>Was jemand schreibt.</summary>
/// <param name="Text">Markdown aus dem Texteditor.</param>
/// <param name="Bilder">Neu eingefügte Bilder nach ihrer vorläufigen Adresse im Text.</param>
public sealed record Rundschreibenangabe(string Betreff, string Text, Anredestil Anrede, string? GemeinsameAnrede, IReadOnlyDictionary<string, byte[]> Bilder)
{
    public const int BetreffZeichen = 120;

    public const int TextZeichen = 10_000;

    public const int AnredeZeichen = 80;

    public const int HoechstensBilder = 10;

    /// <summary>Ohne überflüssige Zeichen und ohne Bilder, die nicht mehr im Text stehen.</summary>
    public Rundschreibenangabe Bereinigt()
    {
        var text = (Text ?? "").ReplaceLineEndings("\n").Trim();
        var adressen = Gestaltungstext.Bildadressen(text);
        return this with
        {
            Betreff = (Betreff ?? "").Trim(), Text = text, GemeinsameAnrede = Anrede == Anredestil.Gemeinsam ? GemeinsameAnrede?.Trim() : null,
            Bilder = Bilder.Where(b => adressen.Contains(b.Key)).ToDictionary(b => b.Key, b => b.Value),
        };
    }

    public Freigabe Pruefen() =>
        Betreff.Length is 0 or > BetreffZeichen || Betreff.Any(char.IsControl) ? Freigabe.Nein("NACHRICHT_UNVOLLSTAENDIG", $"Bitte einen Betreff angeben (höchstens {BetreffZeichen} Zeichen).")
        : Text.Length is 0 or > TextZeichen ? Freigabe.Nein("NACHRICHT_UNVOLLSTAENDIG", $"Bitte einen Text schreiben (höchstens {TextZeichen:N0} Zeichen).")
        : Anrede == Anredestil.Gemeinsam && (string.IsNullOrWhiteSpace(GemeinsameAnrede) || GemeinsameAnrede.Length > AnredeZeichen || GemeinsameAnrede.Any(char.IsControl))
            ? Freigabe.Nein("ANREDE_FEHLT", "Bitte die gemeinsame Anrede angeben, z. B. „Liebe Helferinnen und Helfer“.")
        : Gestaltungstext.Bildadressen(Text).Count > HoechstensBilder ? Freigabe.Nein("ZU_VIELE_BILDER", $"Bitte höchstens {HoechstensBilder} Bilder.")
        : Freigabe.Ja;
}

/// <summary>Woraus ein neues Rundschreiben entstehen kann: gepflegte Vorlage oder ein früher gesendetes.</summary>
/// <param name="Gruppe">Überschrift in der Auswahl, z. B. „Vorlagen“ oder „Früher gesendet“.</param>
public sealed record Rundschreibenmuster(string Gruppe, string Name, string Betreff, string Text, Anredestil Anrede = Anredestil.Neutral, string? GemeinsameAnrede = null);

/// <param name="An">Person, für die die Vorschau gilt.</param>
/// <param name="Html">Fertiger Inhalt mit Anrede und Gruß; Bilder unter ihrer Adresse im Text.</param>
/// <param name="Empfaenger">So viele Personen bekommen es, jede einmal.</param>
/// <param name="Unerreichbar">Namen der Ausgewählten, für die niemand erreichbar ist.</param>
public sealed record Rundschreibenvorschau(string An, string Betreff, string Html, int Empfaenger, IReadOnlyList<string> Unerreichbar);

/// <summary>Setzt Anrede, Text und Gruß zusammen.</summary>
public static class Rundschreibentext
{
    public static string Klartext(string anrede, string markdown, string? gruss) =>
        string.Join("\n\n", new[] { $"{anrede},", Gestaltungstext.Klartext(markdown), gruss }.Where(t => !string.IsNullOrWhiteSpace(t)));

    /// <summary>
    /// Anrede eines Textes aus <see cref="Klartext"/>, ohne Komma: Im Postausgang steht je Person nur der Klartext, das HTML entsteht daraus und aus dem
    /// Rundschreiben, statt es je Person ein zweites Mal zu speichern.
    /// </summary>
    public static string AnredeAus(string klartext)
    {
        ArgumentNullException.ThrowIfNull(klartext);
        return klartext.IndexOf(",\n\n", StringComparison.Ordinal) is >= 0 and var ende ? klartext[..ende] : "";
    }

    /// <param name="anrede">Anrede ohne Komma; leer = keine.</param>
    /// <param name="markdown">Text.</param>
    /// <param name="gruss">Zeilen unter dem Text; leer = keine.</param>
    /// <param name="bild">Quelle je Bildadresse, siehe <see cref="Gestaltungstext.Html"/>.</param>
    public static string Html(string anrede, string markdown, string? gruss, Func<string, string?> bild) =>
        $"{(string.IsNullOrEmpty(anrede) ? "" : $"<p>{WebUtility.HtmlEncode(anrede)},</p>")}{Gestaltungstext.Html(markdown, bild)}{(string.IsNullOrWhiteSpace(gruss) ? "" : $"<p>{WebUtility.HtmlEncode(gruss.Trim()).Replace("\n", "<br>", StringComparison.Ordinal)}</p>")}";

    /// <summary>Rahmen für Mailprogramme: lesbare Schrift und Breite, Bilder nie breiter als der Text.</summary>
    public static string Mailrahmen(string html) =>
        $"<div style=\"max-width:640px;font-family:Arial,Helvetica,sans-serif;font-size:16px;line-height:1.5;color:#1a1a1a\">{html.Replace("<img ", "<img style=\"max-width:100%;height:auto\" ", StringComparison.Ordinal)}</div>";
}
