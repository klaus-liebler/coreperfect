namespace CorePerfect.Auswertung.Tests;

public sealed class AuswertungTests
{
    private static readonly DateOnly Heute = new(2026, 12, 22);
    private static readonly Dictionary<string, IReadOnlyList<string>> Ohne = [];

    private static Auswertungskatalog Katalog(bool einzeln = false) => new(
        [
            new("eintritte", "Eintritte", "Personen", "Mitgliederentwicklung", Zusammenfassung.Personen, ["gruppe", "geschlecht", "monat", "jahr", "wochentag"], EinzelnSichtbar: einzeln),
            new("stunden", "Stunden", "Stunden", "Planung", Zusammenfassung.Summe, ["gruppe", "monat"], Personenbezug: false),
            new("profil", "Profile", "Personen", "Hilfe", Zusammenfassung.Personen, ["gruppe"], Besonders: true, Stichtag: true),
        ],
        [new("gruppe", "Gruppe", ["Tennis", "Chor", "Schach"], WerteVertraulich: true), new("geschlecht", "Geschlecht", ["weiblich", "männlich", "divers"])]);

    private static Auswertungsbeschreibung B(string kennzahl = "eintritte", string[]? nach = null, Dictionary<string, IReadOnlyList<string>>? filter = null, Zeitraum? z = null, Darstellung d = Darstellung.Tabelle) =>
        new(kennzahl, nach ?? [], filter ?? Ohne, z ?? new(Zeitraumart.LaufendesJahr), d);

    private static IEnumerable<Fakt> F(int anzahl, string gruppe, string geschlecht, string vorsatz = "", DateOnly? tag = null) =>
        Enumerable.Range(0, anzahl).Select(i => new Fakt($"{vorsatz}{gruppe}{geschlecht}{i}", tag ?? new(2026, 3, 2), new Dictionary<string, string> { ["gruppe"] = gruppe, ["geschlecht"] = geschlecht }));

    private static Auswertungsergebnis Rechnen(IEnumerable<Fakt> fakten, params string[] nach) => Auswertungsrechner.Rechnen([.. fakten], B(nach: nach), Katalog(), 5);

    private static string Bild(Auswertungsergebnis e) => string.Join("; ", e.Zellen.Select(z => $"{string.Join('/', z.Schluessel)}={z.Wert?.ToString() ?? "x"}"));

    [Fact]
    public void Werte_stehen_in_der_Reihenfolge_des_Katalogs_und_ohne_Angabe_zuletzt()
    {
        var e = Rechnen([.. F(5, "Schach", "divers"), .. F(6, "Tennis", "divers"), .. F(7, "Boule", "divers"), .. Enumerable.Range(0, 8).Select(i => new Fakt($"o{i}", null, new Dictionary<string, string>()))], "gruppe");
        Bild(e).ShouldBe("Tennis=6; Schach=5; Boule=7; ohne Angabe=8");
        e.Gesamt.ShouldBe(26);
    }

    [Fact]
    public void Eine_kleine_Gruppe_nimmt_die_naechstkleinere_mit()
    {
        var e = Rechnen([.. F(4, "Tennis", "divers"), .. F(9, "Chor", "divers"), .. F(6, "Schach", "divers")], "gruppe");
        Bild(e).ShouldBe("Tennis=x; Chor=9; Schach=x");
        e.Gesamt.ShouldBe(19);
        e.Verdeckte.ShouldBe(2);
    }

    [Fact]
    public void Zwei_kleine_Gruppen_mit_zusammen_zu_wenigen_Personen_reichen_nicht()
    {
        // Gesamtsumme minus Chor ergäbe 3 Personen
        Bild(Rechnen([.. F(1, "Tennis", "divers"), .. F(9, "Chor", "divers"), .. F(2, "Schach", "divers")], "gruppe")).ShouldBe("Tennis=x; Chor=x; Schach=x");
    }

    [Fact]
    public void Verdecktes_laesst_sich_auch_mit_der_groeberen_Auswertung_nicht_zurueckrechnen()
    {
        // „Nach Gruppe“ zeigt Tennis=22; darum darf in der Zeile Tennis nicht nur ein Wert fehlen. Dasselbe gilt je Geschlecht.
        var fakten = F(2, "Tennis", "divers").Concat(F(10, "Tennis", "weiblich")).Concat(F(10, "Tennis", "männlich"))
            .Concat(F(8, "Chor", "divers")).Concat(F(20, "Chor", "weiblich")).Concat(F(20, "Chor", "männlich")).ToList();
        var e = Rechnen(fakten, "gruppe", "geschlecht");
        foreach (var i in new[] { 0, 1 })
        {
            foreach (var teil in e.Zellen.GroupBy(z => z.Schluessel[i]))
            {
                teil.Count(z => z.Verdeckt).ShouldNotBe(1, $"{teil.Key}: {Bild(e)}");
            }
        }

        e.Zellen.Count(z => !z.Verdeckt).ShouldBe(2);
    }

    [Fact]
    public void Stehen_insgesamt_zu_wenige_dahinter_fehlt_auch_die_Summe()
    {
        var e = Rechnen(F(4, "Tennis", "divers"));
        e.GesamtVerdeckt.ShouldBeTrue();
        e.Zellen.ShouldAllBe(z => z.Verdeckt);
        Rechnen([]).Gesamt.ShouldBe(0);
    }

    [Fact]
    public void Wer_mehrfach_vorkommt_zaehlt_in_der_Summe_einmal()
    {
        var beide = Enumerable.Range(0, 6).SelectMany(i => new[] { "Tennis", "Chor" }.Select(g => new Fakt($"p{i}", new(2026, 1, 1), new Dictionary<string, string> { ["gruppe"] = g })));
        var e = Rechnen(beide, "gruppe");
        Bild(e).ShouldBe("Tennis=6; Chor=6");
        e.Gesamt.ShouldBe(6);
    }

    [Fact]
    public void Ohne_Personenbezug_wird_nichts_verdeckt_mit_Personenbezug_ist_die_Person_Pflicht()
    {
        Fakt[] fakten = [new(null, new(2026, 1, 5), new Dictionary<string, string> { ["gruppe"] = "Chor" }, 1.5m)];
        Auswertungsrechner.Rechnen(fakten, B("stunden", ["monat"]), Katalog(), 5).Zellen.Single().ShouldSatisfyAllConditions(z => z.Schluessel.ShouldBe(["2026-01"]), z => z.Wert.ShouldBe(1.5m));
        Should.Throw<InvalidOperationException>(() => Rechnen(fakten));
    }

    [Fact]
    public void Pruefung_erklaert_was_nicht_geht()
    {
        string Fehler(Auswertungsbeschreibung b) => string.Join(" ", b.Pruefen(Katalog(), Heute));
        Fehler(B(nach: ["gruppe", "monat"], d: Darstellung.Linie)).ShouldBeEmpty();
        Fehler(B("gehalt")).ShouldContain("gibt es nicht, oder Sie dürfen");
        Fehler(B(nach: ["name"])).ShouldContain("Nach einzelnen Personen");
        Fehler(B("stunden", ["geschlecht"])).ShouldContain("lässt sich nicht nach „Geschlecht“");
        Fehler(B(nach: ["gruppe", "gruppe"])).ShouldContain("nur einmal");
        Fehler(B(nach: ["gruppe", "geschlecht", "monat", "jahr"])).ShouldContain("Höchstens 3");
        Fehler(B(filter: new() { ["geschlecht"] = ["lila"] })).ShouldContain("„lila“ ist kein Wert");
        Fehler(B(filter: new() { ["geschlecht"] = [] })).ShouldContain("hat keinen Wert");
        Fehler(B(filter: new() { ["monat"] = ["2026-01"] })).ShouldContain("lässt sich nicht filtern");
        Fehler(B(z: Zeitraum.Fest(new(2026, 2, 1), new(2026, 1, 1)))).ShouldContain("endet vor");
        Fehler(B(z: Zeitraum.Fest(new(2000, 1, 1), new(2026, 1, 1)))).ShouldContain("zu lang");
        Fehler(B(z: new(Zeitraumart.Fest))).ShouldContain("Anfang und Ende");
        Fehler(B("profil", z: new(Zeitraumart.Fest, Bis: Heute))).ShouldBeEmpty();
        Fehler(B(nach: ["gruppe"], d: Darstellung.Linie)).ShouldContain("Eine Linie braucht");
        Fehler(B(d: Darstellung.Balken)).ShouldContain("Balken brauchen");
        Fehler(B(nach: ["gruppe", "geschlecht", "monat"], d: Darstellung.Balken)).ShouldContain("Balken brauchen");
    }

    [Fact]
    public void Mitlaufende_Zeitraeume_und_Verlauf()
    {
        new Zeitraum(Zeitraumart.ZwoelfMonate).Tage(Heute).ShouldBe((new(2025, 12, 23), Heute));
        new Zeitraum(Zeitraumart.Vorjahr).Tage(Heute).ShouldBe((new(2025, 1, 1), new(2025, 12, 31)));
        Zeitdimension.Verlauf(Zeitdimension.Monat, new(2025, 11, 30), new(2026, 2, 1)).ShouldBe(["2025-11", "2025-12", "2026-01", "2026-02"]);
        Zeitdimension.Verlauf(Zeitdimension.Jahr, new(2024, 5, 1), new(2026, 2, 1)).ShouldBe(["2024", "2025", "2026"]);
        Zeitdimension.Wert(Zeitdimension.Wochentag, new(2026, 12, 20)).ShouldBe("Sonntag");
    }

    [Fact]
    public async Task Abfragen_mit_kleinem_Unterschied_werden_abgelehnt_Wiederholungen_nicht()
    {
        var quelle = new Quelle([.. F(10, "Tennis", "weiblich"), .. F(3, "Tennis", "divers")]);
        var dienst = new Auswertungsdienst(quelle, quelle);
        (await dienst.AusfuehrenAsync(B())).Ergebnis!.Gesamt.ShouldBe(13);

        var nurFrauen = B(filter: new() { ["geschlecht"] = ["weiblich"] });
        var abgelehnt = await dienst.AusfuehrenAsync(nurFrauen);
        abgelehnt.Ergebnis.ShouldBeNull();
        abgelehnt.Fehler.Single().ShouldContain("weniger als 5 Personen");
        quelle.Laeufe[^1].Ablehnung.ShouldNotBeNull();

        // Es kommt jemand dazu: dieselbe Frage, anders aufgeteilt, bleibt erlaubt
        quelle.Fakten.AddRange(F(1, "Chor", "weiblich"));
        (await dienst.AusfuehrenAsync(B(nach: ["geschlecht"]))).Ergebnis.ShouldNotBeNull();

        // Wer die Einzelnen ohnehin sieht, wird nicht aufgehalten; Kleines bleibt verdeckt
        quelle.Einzeln = true;
        (await dienst.AusfuehrenAsync(nurFrauen)).Ergebnis!.Gesamt.ShouldBe(11);
        (await dienst.AusfuehrenAsync(B(filter: new() { ["geschlecht"] = ["divers"] }))).Ergebnis!.GesamtVerdeckt.ShouldBeTrue();
    }

    [Fact]
    public async Task Besondere_Daten_brauchen_zehn_und_Optionen_koennen_nur_verschaerfen()
    {
        var quelle = new Quelle([.. F(9, "Tennis", "weiblich")]);
        (await new Auswertungsdienst(quelle, quelle, new(1, 1)).AusfuehrenAsync(B("profil"))).Ergebnis!.ShouldSatisfyAllConditions(e => e.GesamtVerdeckt.ShouldBeTrue(), e => e.Mindestens.ShouldBe(10));
        (await new Auswertungsdienst(quelle, quelle, new(12)).AusfuehrenAsync(B())).Ergebnis!.GesamtVerdeckt.ShouldBeTrue();
    }

    [Fact]
    public async Task Probelauf_ruehrt_weder_Daten_noch_Protokoll_an()
    {
        var quelle = new Quelle([]);
        var antwort = await new Auswertungsdienst(quelle, quelle).ProbierenAsync(B(nach: ["gruppe"]));
        antwort.Probe.ShouldBeTrue();
        antwort.Ergebnis!.Zellen.Select(z => z.Schluessel[0]).ShouldBe(["Gruppe 1", "Gruppe 2", "Gruppe 3", "Gruppe 4", "Gruppe 5"]);
        (quelle.Gelesen, quelle.Laeufe.Count).ShouldBe((0, 0));
    }

    [Fact]
    public async Task Speichern_prueft_Titel_und_Beschreibung()
    {
        var quelle = new Quelle([]);
        var dienst = new Auswertungsdienst(quelle, quelle);
        (await dienst.SpeichernAsync(null, " ", B(), false, false)).Fehler.ShouldNotBeEmpty();
        (await dienst.SpeichernAsync(null, "Titel", B("gehalt"), false, false)).Fehler.ShouldNotBeEmpty();
        (await dienst.SpeichernAsync(null, "Titel", B(), false, false)).Id.ShouldNotBeNull();
    }

    [Fact]
    public void KI_sieht_den_Katalog_aber_keine_Werte_der_Einrichtung()
    {
        var aufgabe = KiEntwurf.Aufgabe(Katalog(), Heute);
        aufgabe.ShouldContain("\"eintritte\"");
        aufgabe.ShouldContain("weiblich");
        aufgabe.ShouldNotContain("Tennis");
    }

    [Fact]
    public void Antwort_der_KI_wird_auch_im_Codeblock_gelesen()
    {
        var b = KiEntwurf.Lesen("""
            Gern:
            ```json
            { "kennzahl": "eintritte", "dimensionen": ["monat"], "filter": { "geschlecht": "weiblich" }, "zeitraum": "Fest", "von": "2026-01-01", "bis": "2026-06-30", "darstellung": "linie" }
            ```
            """)!;
        b.Pruefen(Katalog(), Heute).ShouldBeEmpty();
        b.Darstellung.ShouldBe(Darstellung.Linie);
        b.Zeitraum.ShouldBe(Zeitraum.Fest(new(2026, 1, 1), new(2026, 6, 30)));
        b.Filter["geschlecht"].ShouldBe(["weiblich"]);
        KiEntwurf.Lesen("""{ "kennzahl": "eintritte", "zeitraum": "ewig" }""").ShouldBeNull();
        KiEntwurf.Lesen("Das kann ich nicht.").ShouldBeNull();
        KiEntwurf.Lesen("{ kaputt }").ShouldBeNull();
        KiEntwurf.Lesen(null).ShouldBeNull();
    }

    [Fact]
    public void Katalog_mit_Fehlern_faellt_beim_Bauen_auf()
    {
        Should.Throw<ArgumentException>(() => new Auswertungskatalog([new("a", "A", "", "", Zusammenfassung.Anzahl, ["fehlt"])], []));
        Should.Throw<ArgumentException>(() => new Auswertungskatalog([new("a", "A", "", "", Zusammenfassung.Anzahl, ["monat"], Stichtag: true)], []));
    }

    private sealed class Quelle(List<Fakt> fakten) : IAuswertungsquelle, IAuswertungsspeicher
    {
        public List<Fakt> Fakten => fakten;

        public List<(Auswertungsbeschreibung Beschreibung, string? Ablehnung)> Laeufe { get; } = [];

        public bool Einzeln { get; set; }

        public int Gelesen { get; private set; }

        public DateOnly Heute => AuswertungTests.Heute;

        public Task<Auswertungskatalog> KatalogAsync(CancellationToken abbruch = default) => Task.FromResult(Katalog(Einzeln));

        public Task<IReadOnlyList<Fakt>> FaktenAsync(Kennzahl kennzahl, DateOnly von, DateOnly bis, CancellationToken abbruch = default)
        {
            Gelesen++;
            return Task.FromResult<IReadOnlyList<Fakt>>([.. fakten.Where(f => kennzahl.Stichtag || (f.Tag >= von && f.Tag <= bis))]);
        }

        public Task<IReadOnlyList<GespeicherteAuswertung>> ListeAsync(CancellationToken abbruch = default) => Task.FromResult<IReadOnlyList<GespeicherteAuswertung>>([]);

        public Task<Guid> SpeichernAsync(Guid? id, string titel, Auswertungsbeschreibung beschreibung, bool geteilt, bool kachel, CancellationToken abbruch = default) => Task.FromResult(Guid.NewGuid());

        public Task EntfernenAsync(Guid id, CancellationToken abbruch = default) => Task.CompletedTask;

        public Task<IReadOnlyList<Auswertungsbeschreibung>> FruehereAsync(string kennzahl, int tage, CancellationToken abbruch = default) =>
            Task.FromResult<IReadOnlyList<Auswertungsbeschreibung>>([.. Laeufe.Where(l => l.Ablehnung is null && l.Beschreibung.Kennzahl == kennzahl).Select(l => l.Beschreibung)]);

        public Task FesthaltenAsync(Auswertungsbeschreibung beschreibung, string? ablehnung, CancellationToken abbruch = default)
        {
            Laeufe.Add((beschreibung, ablehnung));
            return Task.CompletedTask;
        }
    }
}
