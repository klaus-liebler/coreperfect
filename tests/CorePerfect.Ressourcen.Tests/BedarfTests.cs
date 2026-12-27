namespace CorePerfect.Ressourcen.Tests;

public sealed class BedarfTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    private static Bedarfsperson P(Zusagestand stand, Guid[]? fest = null, Guid[]? ersatz = null, Guid[]? kann = null) => new(Guid.NewGuid(), stand, fest ?? [], ersatz ?? [], kann ?? []);

    private static Bedarfsperson Ja(Guid[]? fest = null, Guid[]? ersatz = null, Guid[]? kann = null) => P(Zusagestand.Kommt, fest, ersatz, kann);

    [Fact]
    public void Beispiel_aus_der_Spezifikation()
    {
        var springt = Ja([A], kann: [B]);
        var stand = Bedarfsregeln.Pruefen([new(A, 2, 3), new(B, 2, 3), new(C, 2, 3)],
            [Ja([A]), Ja([A]), springt, Ja([B]), P(Zusagestand.Offen, [B]), P(Zusagestand.Abgesagt, [B]), Ja([C]), Ja([C]), P(Zusagestand.Offen, [C]), P(Zusagestand.Offen, [C])]);
        stand.Select(s => (s.Zugesagt, s.Offen, s.Abgesagt, s.Stufe, s.MitOffenen)).ShouldBe(
        [
            (3, 0, 0, Bedarfsstufe.Gut, Bedarfsstufe.Gut), (1, 1, 1, Bedarfsstufe.Fehlt, Bedarfsstufe.Knapp), (2, 2, 0, Bedarfsstufe.Knapp, Bedarfsstufe.Gut),
        ]);
        stand[1].Vorschlaege.ShouldBe([springt.Id]);
    }

    [Fact]
    public void Wer_kann_zaehlt_nicht_von_selbst_und_ohne_Zusage_gibt_es_keinen_Vorschlag()
    {
        var s = Bedarfsregeln.Pruefen([new(A)], [P(Zusagestand.Offen, kann: [A]), P(Zusagestand.Abgesagt, kann: [A])]).Single();
        (s.Zugesagt, s.Stufe, s.MitOffenen, s.Vorschlaege.Count).ShouldBe((0, Bedarfsstufe.Fehlt, Bedarfsstufe.Fehlt, 0));
    }

    [Fact]
    public void Ersatz_zaehlt_erst_wenn_die_feste_Person_absagt()
    {
        Bedarfsregeln.Pruefen([new(A)], [Ja([A]), Ja(ersatz: [A])]).Single().Zugesagt.ShouldBe(1);
        Bedarfsregeln.Pruefen([new(A)], [P(Zusagestand.Abgesagt, [A]), Ja(ersatz: [A]), Ja(ersatz: [A])]).Single().Zugesagt.ShouldBe(1);
        Bedarfsregeln.Pruefen([new(A)], [Ja(ersatz: [A])]).Single().Zugesagt.ShouldBe(1);   // sonst niemand vorgesehen
        Bedarfsregeln.Pruefen([new(A)], [P(Zusagestand.Offen, [A]), Ja(ersatz: [A])]).Single().Stufe.ShouldBe(Bedarfsstufe.Fehlt);
    }

    [Fact]
    public void Doppelrolle_zaehlt_in_jeder_Rolle() =>
        Bedarfsregeln.Pruefen([new(A), new(B)], [Ja([A, B])]).ShouldAllBe(s => s.Stufe == Bedarfsstufe.Gut);

    [Fact]
    public void Der_eigene_Posten_faellt_nicht_unter_die_Mindestzahl()
    {
        Bedarfsregeln.Pruefen([new(A), new(B)], [Ja([A], kann: [B])])[1].Vorschlaege.ShouldBeEmpty();
        // Zwei könnten gehen, aber nur eine Person ist entbehrlich
        Bedarfsregeln.Pruefen([new(A), new(B), new(C)], [Ja([A], kann: [B]), Ja([A], kann: [C])]).Sum(s => s.Vorschlaege.Count).ShouldBe(1);
    }

    [Fact]
    public void Jede_Person_springt_nur_einmal_ein_und_es_werden_moeglichst_viele_Luecken_gefuellt()
    {
        var (beides, nurA) = (Ja(kann: [A, B]), Ja(kann: [A]));
        foreach (var personen in new[] { new[] { beides, nurA }, [nurA, beides] })
        {
            var s = Bedarfsregeln.Pruefen([new(A), new(B)], personen);
            s[0].Vorschlaege.ShouldBe([nurA.Id]);
            s[1].Vorschlaege.ShouldBe([beides.Id]);
        }

        // Umplanen auch dann, wenn der Weg über einen gemeinsamen eigenen Posten führt: Eine Person aus C ist entbehrlich, für A gibt es sonst noch jemanden
        var (c1, c2, frei) = (Ja([C], kann: [A]), Ja([C], kann: [B]), Ja([C], kann: []));
        var ohneEigenen = Ja([Guid.NewGuid()], kann: [A]);
        Bedarfsregeln.Pruefen([new(A), new(B), new(C, 2)], [c1, c2, frei, ohneEigenen]).Take(2).ShouldAllBe(s => s.Vorschlaege.Count == 1);
    }

    [Fact]
    public void Mindestzahlen_gehen_vor_Wunschzahlen()
    {
        var p = Ja(kann: [A, B]);
        var s = Bedarfsregeln.Pruefen([new(A, 1, 2), new(B)], [Ja([A]), p]);
        s[0].Vorschlaege.ShouldBeEmpty();
        s[1].Vorschlaege.ShouldBe([p.Id]);
    }
}
