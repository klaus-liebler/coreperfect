namespace CorePerfect.Post.Tests;

public sealed class VersandTests
{
    private static CancellationToken A => TestContext.Current.CancellationToken;

    private static Sendung Neu(Zustellweg weg = Zustellweg.Mail) => new(Guid.NewGuid(), weg, "Betreff", "Text", "Anlass") { Adresse = "a@example.org", Empfaengerkennung = "Person 1" };

    private sealed class Speicher(params Sendung[] wartend) : IPostspeicher
    {
        public List<(Sendung Sendung, string Kanal, Zustellergebnis Ergebnis)> Versuche { get; } = [];

        public Task<IReadOnlyList<Sendung>> WartendeAsync(IReadOnlyList<Zustellweg> wege, int hoechstens, CancellationToken abbruch = default) =>
            Task.FromResult<IReadOnlyList<Sendung>>([.. wartend.Where(s => wege.Contains(s.Weg))]);

        public Task FesthaltenAsync(Sendung sendung, string kanal, Zustellergebnis ergebnis, CancellationToken abbruch = default)
        {
            Versuche.Add((sendung, kanal, ergebnis));
            return Task.CompletedTask;
        }
    }

    private sealed class Adapter(Func<Sendung, Zustellergebnis> tun) : IZustellung
    {
        public string Name => "Test";

        public IReadOnlyList<Zustellweg> Wege => [Zustellweg.Mail, Zustellweg.Push];

        public Task<Zustellergebnis> ZustellenAsync(Sendung sendung, CancellationToken abbruch = default) => Task.FromResult(tun(sendung));
    }

    [Theory]
    [InlineData(0, false, false, Zustellstand.Wartet)]
    [InlineData(4, false, false, Zustellstand.Wartet)]
    [InlineData(5, false, false, Zustellstand.Fehlgeschlagen)]
    [InlineData(1, false, true, Zustellstand.Fehlgeschlagen)]
    [InlineData(6, true, false, Zustellstand.Zugestellt)]
    public void Stand_folgt_aus_den_Versuchen(int versuche, bool gelungen, bool endgueltig, Zustellstand stand) => Zustellregel.Stand(versuche, gelungen, endgueltig).ShouldBe(stand);

    [Fact]
    public async Task Ein_Fehler_haelt_die_uebrigen_nicht_auf_und_verraet_keine_Adresse()
    {
        var (erste, zweite) = (Neu(), Neu());
        var speicher = new Speicher(erste, zweite);
        (await Versand.DurchlaufAsync(speicher, new Adapter(s => s == erste ? throw new InvalidOperationException("a@example.org unbekannt") : new(true, null)), A)).ShouldBe(2);
        speicher.Versuche.Select(v => (v.Ergebnis.Erfolgreich, v.Ergebnis.Bemerkung)).ShouldBe([(false, "InvalidOperationException"), (true, null)]);
    }

    [Fact]
    public async Task Ein_abgemeldetes_Geraet_bekommt_keinen_Versuch()
    {
        var speicher = new Speicher(Neu(Zustellweg.Push));
        await Versand.DurchlaufAsync(speicher, new Adapter(_ => throw new InvalidOperationException("nie aufrufen")), A);
        speicher.Versuche.ShouldHaveSingleItem().Ergebnis.EmpfaengerWeg.ShouldBeTrue();
    }

    [Fact]
    public async Task Umleitung_gilt_auch_fuer_die_gestaltete_Fassung()
    {
        var versand = new Merkversand();
        await new MailZustellung(versand, new("test@example.org", null)).ZustellenAsync(Neu() with { Html = "<p>Hallo</p>", Empfaengerkennung = "<b>" }, A);
        var mail = versand.Mails.ShouldHaveSingleItem();
        mail.An.ShouldBe("test@example.org");
        mail.Html!.ShouldContain("Eigentlich an: a@example.org (&lt;b&gt;)");
        mail.Html!.ShouldEndWith("<hr><p>Hallo</p>");
    }

    private sealed class Merkversand : IMailversand
    {
        public string Name => "Merk";

        public List<Mail> Mails { get; } = [];

        public Task SendenAsync(Mail mail, CancellationToken abbruch = default)
        {
            Mails.Add(mail);
            return Task.CompletedTask;
        }
    }

    [Theory]
    [InlineData("Siehe https://verein.example.org/karten/bestellung/aB3dE5fG7hJ9kL. Danke", "Siehe https://verein.example.org/karten/bestellung/… [Zugangscode ausgeblendet] Danke")]
    [InlineData("https://verein.example.org/konto?code=1234567890abc", "https://verein.example.org/konto?code=… [Zugangscode ausgeblendet]")]
    [InlineData("https://verein.example.org/lauf/start/AbCdEfGhIjKl", "https://verein.example.org/lauf/start/… [Zugangscode ausgeblendet]")]
    [InlineData("https://verein.example.org/veranstaltungen/kalender", "https://verein.example.org/veranstaltungen/kalender")]
    [InlineData("https://verein.example.org", "https://verein.example.org")]
    public void Zugangscodes_stehen_nicht_in_der_Anzeige(string text, string gezeigt) => new Postinhalt("", text).OhneZugangscodes().ShouldBe(gezeigt);

    [Fact]
    public void Abfrage_sucht_alle_Woerter_filtert_und_sortiert()
    {
        var zeilen = new[]
        {
            new Postzeile { Id = Guid.NewGuid(), Empfaenger = "Anna Beispiel", Betreff = "B", Anlass = "X", Stand = Zustellstand.Wartet },
            new Postzeile { Id = Guid.NewGuid(), Empfaenger = "Anna Muster", Betreff = "A", Anlass = "X", Stand = Zustellstand.Zugestellt },
            new Postzeile { Id = Guid.NewGuid(), Empfaenger = "Anna Beispiel", Betreff = "A", Anlass = "Y", Stand = Zustellstand.Wartet },
        }.AsQueryable();
        new Postabfrage("BEISPIEL anna").Treffer(zeilen).Count().ShouldBe(2);
        new Postabfrage(Stand: [Zustellstand.Zugestellt], Anlass: ["X"]).Treffer(zeilen).ShouldHaveSingleItem().Betreff.ShouldBe("A");
        new Postabfrage(Sortierung: [(Postspalte.Anlass, true), (Postspalte.Betreff, false)], Anzahl: 2).Ausschnitt(zeilen).Select(z => z.Anlass + z.Betreff).ShouldBe(["YA", "XA"]);
    }
}
