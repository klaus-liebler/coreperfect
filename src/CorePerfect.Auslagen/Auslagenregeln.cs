using CorePerfect.Ablauf;

namespace CorePerfect.Auslagen;

/// <summary>Regeln ohne Fachbezug: vollständige Angaben, vier Augen, was in welchem Stand noch geht. Grenzen stellt die Anwendung ein.</summary>
/// <param name="HoechstTage">So lange nach dem Kauf kann eingereicht werden.</param>
public sealed record Auslagenregeln(long HoechstbetragCent = 10_000_00, int HoechstTage = 365)
{
    public const int ZweckZeichen = 200;

    public const int GrundZeichen = 400;

    /// <summary>Prüft die Angaben; die Belege prüft <see cref="Belegpruefung"/>.</summary>
    public Freigabe Pruefen(Auslagenangabe angabe, DateOnly heute)
    {
        ArgumentNullException.ThrowIfNull(angabe);
        return string.IsNullOrWhiteSpace(angabe.Zweck) || angabe.Zweck.Trim().Length > ZweckZeichen ? Freigabe.Nein("ZWECK_FEHLT", $"Bitte kurz angeben, wofür (höchstens {ZweckZeichen} Zeichen).")
            : angabe.BetragCent <= 0 ? Freigabe.Nein("BETRAG_UNGUELTIG", "Bitte den Betrag vom Beleg angeben.")
            : angabe.BetragCent > HoechstbetragCent ? Freigabe.Nein("BETRAG_ZU_HOCH", $"Über {HoechstbetragCent / 100:N0} € bitte vorher absprechen und als Rechnung bezahlen lassen.")
            : angabe.Tag > heute ? Freigabe.Nein("TAG_UNGUELTIG", "Der Tag liegt in der Zukunft.")
            : angabe.Tag < heute.AddDays(-HoechstTage) ? Freigabe.Nein("ZU_ALT", $"Einreichen geht bis {HoechstTage} Tage nach dem Kauf.")
            : angabe.Belege.Count == 0 ? Freigabe.Nein("BELEG_FEHLT", "Ohne Beleg gibt es keine Erstattung. Bitte ein Foto oder PDF anhängen.")
            : Freigabe.Ja;
    }

    /// <param name="zurueckgegeben">Von der prüfenden Person beendet.</param>
    /// <param name="zurueckgezogen">Von der einreichenden Person beendet.</param>
    /// <param name="freigegeben">Zweite Person hat freigegeben.</param>
    /// <param name="inErstattung">In einer Überweisung enthalten.</param>
    /// <param name="erstattet">Geld ist geflossen.</param>
    public static Auslagenstand Stand(bool zurueckgegeben, bool zurueckgezogen, bool freigegeben, bool inErstattung, bool erstattet) =>
        zurueckgegeben ? Auslagenstand.Zurueckgegeben : zurueckgezogen ? Auslagenstand.Zurueckgezogen : erstattet ? Auslagenstand.Erstattet
            : inErstattung ? Auslagenstand.InErstattung : freigegeben ? Auslagenstand.Freigegeben : Auslagenstand.Eingereicht;

    /// <summary>Zurückziehen kann die einreichende Person, solange kein Geld unterwegs ist.</summary>
    public static bool Zurueckziehbar(Auslagenstand stand) => stand is Auslagenstand.Eingereicht or Auslagenstand.Freigegeben;

    /// <summary>Vier Augen: zuständig, nicht die eigene, noch nicht entschieden. Gilt für Freigeben und Zurückgeben.</summary>
    public static Freigabe Entscheiden(Guid ich, Guid einreichende, bool zustaendig, Auslagenstand stand, string werDarf) =>
        ich == einreichende ? Freigabe.Nein("EIGENE_AUSLAGE", "Die eigene Auslage gibt immer eine zweite Person frei.", werDarf)
            : !zustaendig ? Freigabe.Nein("KEINE_FREIGABE", "Für diese Auslage sind Sie nicht zuständig.", werDarf)
            : stand != Auslagenstand.Eingereicht ? Freigabe.Nein("SCHON_ENTSCHIEDEN", "Über diese Auslage ist schon entschieden.")
            : Freigabe.Ja;

    /// <summary>Beim Zurückgeben ist der Grund Pflicht, sonst weiß niemand, was zu tun ist.</summary>
    public static string Grund(string? grund) => string.IsNullOrWhiteSpace(grund) || grund.Trim().Length > GrundZeichen
        ? throw new FachlicherFehler("GRUND_FEHLT", $"Bitte kurz schreiben, was nicht stimmt (höchstens {GrundZeichen} Zeichen).") : grund.Trim();
}
