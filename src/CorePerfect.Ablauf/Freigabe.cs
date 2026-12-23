namespace CorePerfect.Ablauf;

/// <summary>
/// Prüfergebnis eines Dienstes (WK-904): erlaubt ja/nein, Grundcode, Text, wer darf, Abhilfe als Sprungziel. Die Oberfläche zeigt nur das Ergebnis,
/// als gesperrte Schaltfläche mit Grund.
/// </summary>
public sealed record Freigabe(bool Erlaubt, string Grundcode, string Text, string? WerDarf = null, Sprungziel? Abhilfe = null)
{
    public static readonly Freigabe Ja = new(true, "OK", string.Empty);

    public static Freigabe Nein(string grundcode, string text, string? werDarf = null, Sprungziel? abhilfe = null) => new(false, grundcode, text, werDarf, abhilfe);

    /// <summary>Erste Sperre aus mehreren Prüfungen, sonst erlaubt.</summary>
    public static Freigabe Alle(params Freigabe[] pruefungen) => pruefungen.FirstOrDefault(p => !p.Erlaubt) ?? Ja;

    /// <summary>Wirft einen <see cref="FachlicherFehler"/>, wenn nicht erlaubt: Dienste prüfen selbst.</summary>
    public void Sicherstellen()
    {
        if (!Erlaubt)
        {
            throw new FachlicherFehler(Grundcode, Text, WerDarf, Abhilfe);
        }
    }

    /// <summary>Vollständiger Text für Tooltip und Bildschirmleser.</summary>
    public string Erklaerung => Erlaubt ? string.Empty
        : string.Join(" ", new[] { Text, WerDarf is null ? null : $"Wer darf: {WerDarf}.", Abhilfe is null ? null : $"Abhilfe: {Abhilfe.Text}." }.Where(t => t is not null));
}

/// <summary>Ziel in der Oberfläche, in dem etwas erledigt wird.</summary>
public sealed record Sprungziel(string Text, string Adresse);

/// <summary>Fachliche Ablehnung mit Grund; die Oberfläche zeigt sie als erklärte Meldung, nie als technischen Fehler.</summary>
public sealed class FachlicherFehler(string grundcode, string text, string? werDarf = null, Sprungziel? abhilfe = null) : Exception(text)
{
    public string Grundcode { get; } = grundcode;

    public string? WerDarf { get; } = werDarf;

    public Sprungziel? Abhilfe { get; } = abhilfe;

    public Freigabe AlsFreigabe => Freigabe.Nein(Grundcode, Message, WerDarf, Abhilfe);
}
