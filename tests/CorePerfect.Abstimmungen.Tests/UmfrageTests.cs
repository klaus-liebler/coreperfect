using CorePerfect.Ablauf;
using CorePerfect.Abstimmungen;

namespace CorePerfect.Abstimmungen.Tests;

public class UmfrageTests
{
    private static readonly DateTime Jetzt = new(2027, 3, 1, 12, 0, 0);
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid();

    private static Umfrageentwurf Entwurf(Umfrageart art, bool anonym = false, string[]? antworten = null, DateTime[]? termine = null) =>
        new(Guid.NewGuid(), " Wann? ", " ", art, anonym, new(2027, 3, 10), antworten ?? [], termine ?? []);

    private static string Code(Action a) => Assert.Throws<FachlicherFehler>(a).Grundcode;

    [Fact]
    public void Antworten_ohne_leere_und_doppelte()
    {
        var e = Umfrageregeln.Pruefen(Entwurf(Umfrageart.Auswahl, antworten: ["Rot", " rot ", "", "Blau"]), Jetzt, 3);
        Assert.Equal(["Rot", "Blau"], e.Antworten);
        Assert.Equal(("Wann?", null), (e.Titel, e.Beschreibung));
        Assert.Equal("OPTIONEN_FEHLEN", Code(() => Umfrageregeln.Pruefen(Entwurf(Umfrageart.Mehrfach, antworten: ["Rot", "rot"]), Jetzt, 3)));
    }

    [Fact]
    public void Anonym_nur_mit_genug_Gefragten_und_nie_bei_Terminen()
    {
        Assert.Equal("ZU_WENIGE", Code(() => Umfrageregeln.Pruefen(Entwurf(Umfrageart.Auswahl, true, ["Ja", "Nein"]), Jetzt, 4)));
        Umfrageregeln.Pruefen(Entwurf(Umfrageart.Auswahl, true, ["Ja", "Nein"]), Jetzt, 5);
        Assert.Equal("TERMIN_ANONYM", Code(() => Umfrageregeln.Pruefen(Entwurf(Umfrageart.Termin, true, termine: [new(2027, 3, 12), new(2027, 3, 13)]), Jetzt, 50)));
    }

    [Fact]
    public void Termine_liegen_nach_der_Frist_und_in_Reihenfolge()
    {
        Assert.Equal([new(2027, 3, 12), new(2027, 3, 13)], Umfrageregeln.Pruefen(Entwurf(Umfrageart.Termin, termine: [new(2027, 3, 13), new(2027, 3, 12)]), Jetzt, 3).Termine);
        Assert.Equal("TERMIN_VOR_FRIST", Code(() => Umfrageregeln.Pruefen(Entwurf(Umfrageart.Termin, termine: [new(2027, 3, 9), new(2027, 3, 12)]), Jetzt, 3)));
    }

    [Fact]
    public void Antwort_passt_zur_Art()
    {
        Assert.Equal(Umfragewahl.Nein, Umfrageregeln.Antwort(Umfrageart.Mehrfach, [A, B], new Dictionary<Guid, Umfragewahl> { [A] = Umfragewahl.Ja })[B]);
        Assert.Equal(2, Umfrageregeln.Antwort(Umfrageart.Mehrfach, [A, B], new Dictionary<Guid, Umfragewahl>()).Count);
        Assert.Equal("ANTWORT_UNGUELTIG", Code(() => Umfrageregeln.Antwort(Umfrageart.Auswahl, [A, B], new Dictionary<Guid, Umfragewahl> { [A] = Umfragewahl.Ja, [B] = Umfragewahl.Ja })));
        Assert.Equal("ANTWORT_UNGUELTIG", Code(() => Umfrageregeln.Antwort(Umfrageart.Mehrfach, [A], new Dictionary<Guid, Umfragewahl> { [B] = Umfragewahl.Ja })));
        Assert.Equal("ANTWORT_UNVOLLSTAENDIG", Code(() => Umfrageregeln.Antwort(Umfrageart.Termin, [A, B], new Dictionary<Guid, Umfragewahl> { [A] = Umfragewahl.Vielleicht })));
    }

    [Fact]
    public void Vorne_liegt_was_am_besten_passt()
    {
        static Umfragestand S(Guid id, int ja, int nein) => new(new(id, "x", null), ja, 0, nein, []);
        Assert.Equal([B], Umfrageregeln.Vorne([S(A, 3, 2), S(B, 3, 1)]));
        Assert.Equal(2, Umfrageregeln.Vorne([S(A, 3, 1), S(B, 3, 1)]).Count);
        Assert.Empty(Umfrageregeln.Vorne([S(A, 0, 1)]));
    }
}
