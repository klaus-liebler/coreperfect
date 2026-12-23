namespace CorePerfect.Personen.Tests;

public class PersonenvergleichTests
{
    [Theory]
    [InlineData("Anna", "Meier", "2010-05-03", "Anna", "Meier", "2010-05-03", Uebereinstimmung.Sicher, Vergleichsgrund.NameUndGeburtstag)]
    [InlineData("Anna Maria", "Müller", "2010-05-03", "anna", "Mueller", "2010-05-03", Uebereinstimmung.Sicher, Vergleichsgrund.NameUndGeburtstag)]
    [InlineData("Anna", "Schmidt-Lange", "2010-05-03", "Anna", "Schmidt Lange", "2010-05-03", Uebereinstimmung.Sicher, Vergleichsgrund.NameUndGeburtstag)]
    [InlineData("Anna", "Meier", null, "Anna", "Meier", "2010-05-03", Uebereinstimmung.Moeglich, Vergleichsgrund.NameOhneGeburtstag)]
    [InlineData("Anna", "Meier", "2010-05-03", "Anna", "Meier", "2010-03-05", Uebereinstimmung.Moeglich, Vergleichsgrund.GeburtstagVertippt)]
    [InlineData("Anna", "Meier", "2010-05-03", "Anna", "Meier", "1982-11-20", Uebereinstimmung.Keine, Vergleichsgrund.Keiner)]
    [InlineData("Meier", "Anna", "2010-05-03", "Anna", "Meier", "2010-05-03", Uebereinstimmung.Moeglich, Vergleichsgrund.NameVertauscht)]
    [InlineData("Meier", "Anna", null, "Anna", "Meier", null, Uebereinstimmung.Moeglich, Vergleichsgrund.NameVertauscht)]
    [InlineData("Anna", "Meier", "2010-05-03", "Anna", "Kortmann", "2010-05-03", Uebereinstimmung.Moeglich, Vergleichsgrund.AndererNachname)]
    [InlineData("Anna Maria", "Meier", "2010-05-03", "Anna Lena", "Meier", "2010-05-03", Uebereinstimmung.Moeglich, Vergleichsgrund.AehnlicherName)]
    [InlineData("Stefan", "Meyer", "2010-05-03", "Stephan", "Maier", "2010-05-03", Uebereinstimmung.Moeglich, Vergleichsgrund.AehnlicherName)]
    [InlineData("Tim", "Meier", "2010-05-03", "Tom", "Meier", "2010-05-03", Uebereinstimmung.Keine, Vergleichsgrund.Keiner)]
    [InlineData("", "Meier", "2010-05-03", "", "Meier", "2010-05-03", Uebereinstimmung.Keine, Vergleichsgrund.Keiner)]
    public void Vergleich_nennt_Stand_und_Grund_in_beiden_Richtungen(string va, string na, string? ga, string vb, string nb, string? gb, Uebereinstimmung stand, Vergleichsgrund grund)
    {
        var (a, b) = (new Personenangaben(va, na, Tag(ga)), new Personenangaben(vb, nb, Tag(gb)));
        Personenvergleich.Vergleichen(a, b).ShouldBe(new(stand, grund));
        Personenvergleich.Vergleichen(b, a).ShouldBe(new(stand, grund));
    }

    [Fact]
    public void Fremde_Schriften_ohne_Klangschluessel_gelten_nicht_als_aehnlich() =>
        Personenvergleich.Vergleichen(new("Олена", "Шевченко", new(2010, 5, 3)), new("Тарас", "Бондаренко", new(2010, 5, 3))).Stand.ShouldBe(Uebereinstimmung.Keine);

    [Fact]
    public void Paare_finden_jedes_Paar_einmal_sichere_zuerst_und_ohne_Entschiedene()
    {
        (int, Personenangaben)[] personen =
        [
            (1, new("Lena", "Kemper", new(1990, 1, 2))), (2, new("Kemper", "Lena", null)), (3, new("Tim", "Voss", new(2012, 6, 1))),
            (4, new("Tim", "Voß", new(2012, 6, 1))), (5, new("Ute", "Brandt", new(1970, 3, 4))),
        ];
        var paare = Personenindex<int>.Paare(personen);
        paare.Select(p => (p.A, p.B)).ShouldBe([(3, 4), (1, 2)]);
        Personenindex<int>.Paare(personen, (a, b) => (a, b) == (4, 3)).Select(p => (p.A, p.B)).ShouldBe([(1, 2)]);
    }

    [Fact]
    public void Bester_nimmt_den_sicheren_vor_dem_moeglichen()
    {
        var index = new Personenindex<int>();
        index.Aufnehmen(new("Lena", "Kemper", null), 1);
        index.Aufnehmen(new("Lena", "Kemper", new(1990, 1, 2)), 2);
        index.Bester(new("Lena", "Kemper", new(1990, 1, 2)))!.Value.Wert.ShouldBe(2);
        index.Bester(new("Ute", "Brandt", null)).ShouldBeNull();
    }

    private static DateOnly? Tag(string? s) => s is null ? null : DateOnly.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
}
