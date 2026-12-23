namespace CorePerfect.Ressourcen;

public enum Pruefzustand
{
    InOrdnung,

    /// <summary>Innerhalb des Vorlaufs fällig.</summary>
    Bald,

    Ueberfaellig,

    /// <summary>Die letzte Prüfung wurde nicht bestanden; nur eine bestandene Nachprüfung gibt wieder frei.</summary>
    NichtBestanden,
}

/// <summary>Durchgeführte Prüfung. Die Reihenfolge am selben Tag gibt das System vor (spätere zuletzt).</summary>
public readonly record struct Pruefergebnis(DateOnly Am, bool Bestanden);

/// <summary>Wiederkehrende Prüfung oder Wartung.</summary>
/// <param name="Monate">Abstand in Monaten.</param>
/// <param name="ErstesMal">Fällig, solange nichts eingetragen ist; bei festen Stichtagen zugleich der Anfang des Rasters.</param>
/// <param name="FesterStichtag">
/// Falsch: der Abstand zählt ab der letzten bestandenen Prüfung. Wahr: die Termine liegen fest („jedes Jahr am 1. März“), auch wenn etwas früher oder später
/// geprüft wird.
/// </param>
public readonly record struct Pruefintervall(int Monate, DateOnly ErstesMal, bool FesterStichtag = false)
{
    public const int HoechstensMonate = 240;

    /// <summary>So früh steht eine Prüfung an und so früh zählt sie bei festen Stichtagen schon für den nächsten.</summary>
    public const int VorlaufTage = 30;

    public bool Gueltig => Monate is >= 1 and <= HoechstensMonate;

    /// <summary>Nächster Prüftag. Eine nicht bestandene Prüfung verlängert nichts.</summary>
    public DateOnly Faellig(IEnumerable<Pruefergebnis> pruefungen)
    {
        if (!Gueltig)
        {
            throw new InvalidOperationException($"Der Abstand muss zwischen 1 und {HoechstensMonate} Monaten liegen.");
        }

        var letzte = pruefungen.Where(p => p.Bestanden).Select(p => (DateOnly?)p.Am).Max();
        if (letzte is not { } am)
        {
            return ErstesMal;
        }

        if (!FesterStichtag)
        {
            return am.AddMonths(Monate);
        }

        // Immer vom ersten Termin aus rechnen, sonst wandert der 31. auf den 28.
        var gedeckt = am.AddDays(Math.Min(VorlaufTage, Monate * 15));
        var n = 0;
        while (ErstesMal.AddMonths(n * Monate) <= gedeckt)
        {
            n++;
        }

        return ErstesMal.AddMonths(n * Monate);
    }

    public Pruefzustand Zustand(IReadOnlyList<Pruefergebnis> pruefungen, DateOnly heute)
    {
        ArgumentNullException.ThrowIfNull(pruefungen);
        if (pruefungen.Count > 0 && !pruefungen.OrderBy(p => p.Am).Last().Bestanden)
        {
            return Pruefzustand.NichtBestanden;
        }

        var faellig = Faellig(pruefungen);
        return faellig < heute ? Pruefzustand.Ueberfaellig : faellig <= heute.AddDays(VorlaufTage) ? Pruefzustand.Bald : Pruefzustand.InOrdnung;
    }
}
