namespace CorePerfect.Personen;

/// <summary>Was das Zusammenführen zweier Einträge täte, bevor es jemand bestätigt. Alles fertig lesbar, z. B. „Mitgliedschaft (2)“.</summary>
/// <param name="Uebernommen">Geht auf den bleibenden Eintrag über.</param>
/// <param name="Entfaellt">Hat der bleibende schon, seine Angabe gilt; die andere steht nur noch in der Historie.</param>
/// <param name="Verbleibt">Bleibt beim alten Eintrag, weil es davon nur eines geben kann.</param>
/// <param name="Hinweise">Was sich sonst ändert, z. B. eine Anmeldung, die nicht mehr geht.</param>
public sealed record Zusammenfuehrungsvorschau(string Doppelt, string Bleibt, IReadOnlyList<string> Uebernommen, IReadOnlyList<string> Entfaellt,
    IReadOnlyList<string> Verbleibt, IReadOnlyList<string> Hinweise);

/// <summary>Zeitraum in Tagen: <paramref name="Von"/> gehört dazu, <paramref name="Bis"/> nicht mehr; leer = offen.</summary>
public readonly record struct Zeitspanne(DateOnly Von, DateOnly? Bis)
{
    public bool Ueberschneidet(Zeitspanne andere) => (andere.Bis is null || Von < andere.Bis) && (Bis is null || andere.Von < Bis);
}

/// <summary>Was mit einer Angabe des doppelten Eintrags geschieht: Sie gilt beim bleibenden in diesen Zeiträumen; ohne Zeitraum entfällt sie.</summary>
public sealed record Uebernahme<T>(T Quelle, IReadOnlyList<Zeitspanne> Zeitraeume, bool Vollstaendig)
{
    public bool Entfaellt => Zeitraeume.Count == 0;
}

/// <summary>
/// Regeln beim Zusammenführen doppelter Einträge mit Historie, ohne Datenbank. Der bleibende Eintrag hat immer recht; der doppelte füllt nur,
/// was dort fehlt. So kommen nie zwei Angaben für denselben Tag zusammen, und nichts wird stillschweigend überschrieben.
/// </summary>
public static class Zusammenfuehrung
{
    /// <summary>
    /// Verteilt die Angaben des doppelten Eintrags auf die Lücken des bleibenden, je Gegenstand (z. B. Mitgliedschaft in derselben Abteilung).
    /// </summary>
    /// <param name="dasselbe">Meinen die Angabe des doppelten (zuerst) und die des bleibenden Eintrags dasselbe, sodass nur eine zugleich gelten kann?</param>
    public static IReadOnlyList<Uebernahme<T>> Luecken<T>(IEnumerable<T> doppelt, IReadOnlyCollection<T> bleibend, Func<T, T, bool> dasselbe, Func<T, Zeitspanne> zeit)
    {
        ArgumentNullException.ThrowIfNull(doppelt);
        ArgumentNullException.ThrowIfNull(bleibend);
        return [.. doppelt.Select(d =>
        {
            var ganz = zeit(d);
            var frei = Ohne(ganz, bleibend.Where(b => dasselbe(d, b)).Select(zeit));
            return new Uebernahme<T>(d, frei, frei is [var einzig] && einzig == ganz);
        })];
    }

    /// <summary>Die Teile eines Zeitraums, die keiner der anderen belegt, in zeitlicher Folge.</summary>
    public static IReadOnlyList<Zeitspanne> Ohne(Zeitspanne zeitraum, IEnumerable<Zeitspanne> belegt)
    {
        ArgumentNullException.ThrowIfNull(belegt);
        var frei = new List<Zeitspanne>();
        DateOnly? ab = zeitraum.Von;
        foreach (var b in belegt.Where(b => b.Ueberschneidet(zeitraum)).OrderBy(b => b.Von))
        {
            if (ab is not { } von)
            {
                break;
            }

            if (von < b.Von)
            {
                frei.Add(new(von, b.Von));
            }

            ab = b.Bis is null ? null : b.Bis > von ? b.Bis : von;
        }

        if (ab is { } rest && (zeitraum.Bis is null || rest < zeitraum.Bis))
        {
            frei.Add(new(rest, zeitraum.Bis));
        }

        return frei;
    }

    /// <summary>Folgt einer Kette von Zusammenführungen (A in B, B in C) bis zum Eintrag, der heute gilt.</summary>
    /// <param name="aufgegangenIn">Doppelter Eintrag und der, in dem er aufging.</param>
    public static T Bleibend<T>(T id, IReadOnlyDictionary<T, T> aufgegangenIn) where T : notnull => Weg(id, aufgegangenIn) is [.., var letzter] ? letzter : id;

    /// <summary>Alle Einträge, die in diesem aufgegangen sind, auch über mehrere Stufen; ohne ihn selbst.</summary>
    public static IReadOnlyList<T> Aufgegangen<T>(T id, IReadOnlyDictionary<T, T> aufgegangenIn) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(aufgegangenIn);
        return [.. aufgegangenIn.Keys.Where(k => Weg(k, aufgegangenIn).Contains(id))];
    }

    private static List<T> Weg<T>(T id, IReadOnlyDictionary<T, T> aufgegangenIn) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(aufgegangenIn);
        var weg = new List<T>();
        while (aufgegangenIn.TryGetValue(id, out var weiter))
        {
            if (weg.Contains(weiter))
            {
                throw new InvalidOperationException("Die Zusammenführungen bilden einen Kreis.");
            }

            weg.Add(id = weiter);
        }

        return weg;
    }
}
