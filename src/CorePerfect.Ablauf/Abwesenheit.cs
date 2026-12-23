namespace CorePerfect.Ablauf;

/// <summary>Eine gemeldete Abwesenheit (WK-1118). Tage einschließlich; ein Grund gehört nicht dazu und wird nirgends gefragt.</summary>
/// <param name="VertretungId">Wer in dieser Zeit die Aufgaben sieht.</param>
public sealed record Abwesenheitszeit(Guid PersonId, DateOnly Von, DateOnly Bis, Guid? VertretungId = null)
{
    public bool Umfasst(DateOnly tag) => Von <= tag && tag <= Bis;
}

/// <summary>Was jemand meldet. Leere <paramref name="Reihenfolge"/> = keine Vertretung anfragen.</summary>
/// <param name="Personen">Für wen: man selbst und wen man vertritt, z. B. die eigenen Kinder.</param>
/// <param name="VertretungId">Wer die Aufgaben der meldenden Person sieht.</param>
/// <param name="Absagen">Termine im Zeitraum gleich absagen.</param>
/// <param name="Reihenfolge">Wer nacheinander gefragt wird, eine geleitete Veranstaltung zu übernehmen.</param>
public sealed record Abwesenheitsangabe(IReadOnlyList<Guid> Personen, DateOnly Von, DateOnly Bis, Guid? VertretungId, bool Absagen, IReadOnlyList<Guid> Reihenfolge);

public enum Abwesenheitsfolge
{
    /// <summary>Wird beim Melden abgesagt.</summary>
    Absagen,

    /// <summary>Die Person leitet den Termin und braucht eine Vertretung.</summary>
    Vertreten,

    /// <summary>Kann das System nicht selbst lösen, z. B. eine zugesagte Schicht.</summary>
    VonHand,
}

/// <param name="Wen">Vorname, wenn für mehrere Personen gemeldet wird.</param>
public sealed record BetroffenerTermin(DateOnly Datum, TimeOnly? Beginn, string Titel, string? Wen, Abwesenheitsfolge Folge, string? Adresse);

/// <summary>Wer gefragt werden kann, in der vorgeschlagenen Reihenfolge.</summary>
public sealed record Vertretungsvorschlag(Guid Id, string Name, string? Zusatz = null);

/// <param name="Aufgaben">Offene Aufgaben, die in dieser Zeit bei der Vertretung erscheinen.</param>
/// <param name="Fragbar">Leer, wenn im Zeitraum nichts zu vertreten ist.</param>
public sealed record Abwesenheitsvorschau(IReadOnlyList<BetroffenerTermin> Termine, int Aufgaben, IReadOnlyList<Vertretungsvorschlag> Fragbar);

public static class Abwesenheitsregeln
{
    /// <summary>Länger im Voraus oder am Stück ist meist ein Tippfehler im Jahr.</summary>
    public const int HoechstensTage = 366;

    public static Freigabe Pruefen(DateOnly von, DateOnly bis, DateOnly heute) =>
        bis < von ? Freigabe.Nein("ZEITRAUM_VERKEHRT", "Der letzte Tag liegt vor dem ersten.")
        : bis < heute ? Freigabe.Nein("VERGANGEN", "Der Zeitraum ist schon vorbei.")
        : bis.DayNumber - Math.Max(von.DayNumber, heute.DayNumber) > HoechstensTage || von > heute.AddDays(HoechstensTage)
            ? Freigabe.Nein("ZEITRAUM_LANG", "Bitte höchstens ein Jahr angeben.") : Freigabe.Ja;

    public static bool Abwesend(Guid person, DateOnly tag, IEnumerable<Abwesenheitszeit> zeiten) => zeiten.Any(z => z.PersonId == person && z.Umfasst(tag));

    /// <summary>
    /// Wer an diesem Tag für die Person einspringt. Ist auch die Vertretung abwesend, geht es zu deren Vertretung weiter. Leer: Die Person ist da, hat
    /// niemanden benannt, oder alle in der Kette fehlen; dann bleibt es bei ihr selbst.
    /// </summary>
    public static Guid? Vertretung(Guid person, DateOnly tag, IReadOnlyCollection<Abwesenheitszeit> zeiten)
    {
        var gesehen = new HashSet<Guid> { person };
        for (var wer = person; ;)
        {
            if (zeiten.FirstOrDefault(z => z.PersonId == wer && z.Umfasst(tag)) is not { } z1)
            {
                return wer == person ? null : wer;
            }

            if (z1.VertretungId is not { } naechste || !gesehen.Add(naechste))
            {
                return null;
            }

            wer = naechste;
        }
    }

    /// <summary>Für wen die Person an diesem Tag einspringt.</summary>
    public static IReadOnlySet<Guid> VertrittAm(Guid person, DateOnly tag, IReadOnlyCollection<Abwesenheitszeit> zeiten) =>
        zeiten.Where(z => z.Umfasst(tag)).Select(z => z.PersonId).Distinct().Where(p => Vertretung(p, tag, zeiten) == person).ToHashSet();
}

/// <summary>Eine gestellte Anfrage. <paramref name="Zusage"/> leer = noch keine Antwort.</summary>
public sealed record Kettenanfrage(Guid PersonId, DateTimeOffset Gefragt, bool? Zusage);

public enum Kettenstand
{
    /// <summary>Jemand hat zugesagt.</summary>
    Gefunden,

    /// <summary>Eine Antwort steht noch aus.</summary>
    Wartet,

    /// <summary>Die nächste Person ist zu fragen.</summary>
    Fragen,

    /// <summary>Alle sind gefragt, niemand hat zugesagt: Jetzt muss ein Mensch ran.</summary>
    Erschoepft,
}

/// <summary>
/// Nacheinander fragen statt alle auf einmal (WK-1118): Nach einer Absage oder nach der Wartezeit kommt die nächste Person. Wer noch nicht geantwortet
/// hat, darf weiter zusagen; es gilt, wer zuerst zusagt.
/// </summary>
public static class Anfragekette
{
    /// <summary>Je näher der Termin, desto kürzer: ein Tag, ab drei Tagen vorher vier Stunden, am letzten Tag eine.</summary>
    public static TimeSpan Wartezeit(DateTimeOffset gefragt, DateTimeOffset beginn) => (beginn - gefragt).TotalDays switch
    {
        > 3 => TimeSpan.FromDays(1),
        > 1 => TimeSpan.FromHours(4),
        _ => TimeSpan.FromHours(1),
    };

    /// <param name="reihenfolge">Wer gefragt werden soll, der Reihe nach.</param>
    /// <param name="anfragen">Was schon gefragt wurde, auch Erledigtes.</param>
    /// <param name="fragbar">Wer an diesem Termin überhaupt kann; die anderen werden übersprungen.</param>
    /// <param name="jetzt">Jetzt.</param>
    /// <param name="beginn">Beginn des Termins.</param>
    public static (Kettenstand Stand, Guid? Naechste) Stand(IEnumerable<Guid> reihenfolge, IReadOnlyCollection<Kettenanfrage> anfragen, Func<Guid, bool> fragbar, DateTimeOffset jetzt, DateTimeOffset beginn)
    {
        if (anfragen.Any(a => a.Zusage == true))
        {
            return (Kettenstand.Gefunden, null);
        }

        if (anfragen.Any(a => a.Zusage is null && jetzt < a.Gefragt + Wartezeit(a.Gefragt, beginn)))
        {
            return (Kettenstand.Wartet, null);
        }

        var naechste = reihenfolge.Where(p => anfragen.All(a => a.PersonId != p) && fragbar(p)).Select(p => (Guid?)p).FirstOrDefault();
        return (naechste is null ? Kettenstand.Erschoepft : Kettenstand.Fragen, naechste);
    }
}
