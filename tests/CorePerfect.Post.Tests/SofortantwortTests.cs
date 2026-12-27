namespace CorePerfect.Post.Tests;

public sealed class SofortantwortTests
{
    private static readonly DateTimeOffset Jetzt = new(2027, 1, 9, 18, 0, 0, TimeSpan.Zero);

    private static Antwortstand<bool> Stand(bool? antwort, int sekunden, bool ausMail) => new(antwort, Jetzt.AddSeconds(-sekunden), ausMail);

    [Fact]
    public void Verweis_aus_der_Mail_traegt_nur_die_erste_Antwort_ein()
    {
        Sofortantwort.Folge(true, null, true, Jetzt).ShouldBe(Antwortfolge.Eintragen);
        Sofortantwort.Folge(true, Stand(true, 10, true), true, Jetzt).ShouldBe(Antwortfolge.Unveraendert);
        Sofortantwort.Folge(false, Stand(true, 120, true), true, Jetzt).ShouldBe(Antwortfolge.Unveraendert);   // später Prüflauf wirft nichts um
        Sofortantwort.Folge(true, Stand(null, 10, true), true, Jetzt).ShouldBe(Antwortfolge.Unveraendert);     // nach dem Widerspruch entscheidet nur die Seite
    }

    [Fact]
    public void Gegenantwort_kurz_danach_nimmt_nur_eine_Antwort_aus_der_Mail_zurueck()
    {
        Sofortantwort.Folge(false, Stand(true, 119, true), true, Jetzt).ShouldBe(Antwortfolge.Zuruecknehmen);
        Sofortantwort.Folge(false, Stand(true, 10, false), true, Jetzt).ShouldBe(Antwortfolge.Unveraendert);
    }

    [Fact]
    public void Schaltflaeche_gilt_immer_und_macht_eine_Antwort_aus_der_Mail_fest()
    {
        Sofortantwort.Folge(false, Stand(true, 10, true), false, Jetzt).ShouldBe(Antwortfolge.Eintragen);
        Sofortantwort.Folge(true, Stand(true, 10, true), false, Jetzt).ShouldBe(Antwortfolge.Eintragen);
        Sofortantwort.Folge(true, Stand(null, 10, true), false, Jetzt).ShouldBe(Antwortfolge.Eintragen);
        Sofortantwort.Folge(true, Stand(true, 10, false), false, Jetzt).ShouldBe(Antwortfolge.Unveraendert);
    }

    [Fact]
    public void Wege_folgen_der_Wahl_und_ohne_Geraet_geht_immer_eine_Mail()
    {
        var (lang, kurz) = (TimeSpan.FromDays(5), TimeSpan.FromHours(47));
        Zustellwahlregel.Wege(Zustellwahl.Beides, true, lang).ShouldBe((true, true));
        Zustellwahlregel.Wege(Zustellwahl.Beides, false, lang).ShouldBe((false, true));
        Zustellwahlregel.Wege(Zustellwahl.Mail, true, lang).ShouldBe((false, true));
        Zustellwahlregel.Wege(Zustellwahl.Mitteilung, true, lang).ShouldBe((true, false));
        Zustellwahlregel.Wege(Zustellwahl.Mitteilung, false, lang).ShouldBe((false, true));
        Zustellwahlregel.Wege(Zustellwahl.Mitteilung, true, kurz).ShouldBe((true, true));
    }

    [Fact]
    public void Mail_folgt_wenn_kein_Geraet_erreichbar_ist_oder_die_Antwort_ausbleibt()
    {
        var (kurz, lang) = (TimeSpan.FromHours(1), TimeSpan.FromHours(24));
        Zustellwahlregel.MailNachholen([Zustellstand.Zugestellt, Zustellstand.Fehlgeschlagen], kurz, false).ShouldBeFalse();
        Zustellwahlregel.MailNachholen([Zustellstand.Fehlgeschlagen, Zustellstand.Fehlgeschlagen], kurz, false).ShouldBeTrue();
        Zustellwahlregel.MailNachholen([Zustellstand.Wartet], kurz, false).ShouldBeFalse();
        Zustellwahlregel.MailNachholen([Zustellstand.Zugestellt], lang, false).ShouldBeTrue();
        Zustellwahlregel.MailNachholen([Zustellstand.Fehlgeschlagen], lang, true).ShouldBeFalse();
    }
}
