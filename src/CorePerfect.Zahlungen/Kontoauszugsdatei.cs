using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace CorePerfect.Zahlungen;

/// <param name="Kennung">Von der Bank vergeben, „ohne“, wenn sie fehlt.</param>
/// <param name="Bis">Tag des Endsaldos.</param>
public sealed record Auszug(string Iban, string Kennung, DateOnly? Von, DateOnly Bis, long AnfangssaldoCent, long EndsaldoCent, IReadOnlyList<Auszugsumsatz> Umsaetze);

/// <param name="BetragCent">Positiv = Eingang, negativ = Ausgang.</param>
/// <param name="EndToEndId">Eigene Referenz aus der SEPA-Datei.</param>
/// <param name="Rueckgabecode">ISO-Code einer Rückgabe, z. B. AM04 = Konto nicht gedeckt.</param>
public sealed record Auszugsumsatz(DateOnly Buchungstag, DateOnly? Wertstellung, long BetragCent, string? Gegenname, string? GegenIban, string Verwendungszweck,
    string? EndToEndId = null, string? Bankreferenz = null, string? Rueckgabecode = null);

/// <summary>Der Auszug lässt sich nicht einlesen; die Meldung ist für Menschen.</summary>
public sealed class KontoauszugException(string meldung) : Exception(meldung);

/// <summary>
/// Liest Kontoauszüge camt.053 (001.02 bis 001.08, Namensraum egal), einzeln oder als ZIP der Bank. Angenommen wird nur, was rechnerisch aufgeht:
/// Anfangssaldo plus gebuchte Umsätze = Endsaldo.
/// </summary>
public static class Kontoauszugsdatei
{
    public const int HoechstensBytes = 10 * 1024 * 1024;

    private const int HoechstensDateien = 400;

    public static IReadOnlyList<Auszug> Lesen(byte[] inhalt)
    {
        ArgumentNullException.ThrowIfNull(inhalt);
        var auszuege = new List<Auszug>();
        if (inhalt.AsSpan().StartsWith("PK"u8))
        {
            foreach (var xml in Auspacken(inhalt))
            {
                auszuege.AddRange(Auszuege(xml));
            }
        }
        else
        {
            auszuege.AddRange(Auszuege(inhalt));
        }

        return auszuege.OrderBy(a => a.Bis).ToList();
    }

    private static List<byte[]> Auspacken(byte[] zip)
    {
        try
        {
            using var archiv = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
            var dateien = archiv.Entries.Where(e => e.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)).ToList();
            if (dateien.Count is 0 or > HoechstensDateien)
            {
                throw Falsch(dateien.Count == 0 ? "Im ZIP liegt keine XML-Datei." : "Im ZIP liegen zu viele Dateien.");
            }

            // Die Größe wird beim Auspacken gezählt; der Angabe im Archiv ist nicht zu trauen.
            var ergebnis = new List<byte[]>();
            var frei = (long)HoechstensBytes * 5;
            var puffer = new byte[81920];
            foreach (var d in dateien)
            {
                using var quelle = d.Open();
                using var ziel = new MemoryStream();
                int n;
                while ((n = quelle.Read(puffer)) > 0)
                {
                    frei -= n;
                    if (frei < 0)
                    {
                        throw Falsch("Das ZIP ist entpackt zu groß. Bitte einen kürzeren Zeitraum wählen.");
                    }

                    ziel.Write(puffer, 0, n);
                }

                ergebnis.Add(ziel.ToArray());
            }

            return ergebnis;
        }
        catch (InvalidDataException)
        {
            throw Falsch("Das ZIP ist beschädigt.");
        }
    }

    private static List<Auszug> Auszuege(byte[] xml)
    {
        XDocument doc;
        try
        {
            using var leser = XmlReader.Create(new MemoryStream(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            doc = XDocument.Load(leser);
        }
        catch (XmlException)
        {
            throw Falsch("Die Datei ist kein lesbares XML.");
        }

        var auszuege = doc.Descendants().Where(e => e.Name.LocalName == "Stmt").ToList();
        if (auszuege.Count == 0)
        {
            throw Falsch("Die Datei enthält keinen Kontoauszug. Bitte im Onlinebanking das Format CAMT.053 wählen.");
        }

        try
        {
            return auszuege.Select(Auszug).ToList();
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            throw Falsch("Ein Betrag oder ein Datum in der Datei ist nicht lesbar.");
        }
    }

    private static Auszug Auszug(XElement s)
    {
        var iban = Iban.Normalisieren(Wert(s, "Acct", "Id", "IBAN"));
        var salden = Alle(s, "Bal").ToLookup(b => Wert(b, "Tp", "CdOrPrtry", "Cd"));
        var anfang = salden["OPBD"].Concat(salden["PRCD"]).FirstOrDefault();
        var ende = salden["CLBD"].LastOrDefault();
        if (iban.Length == 0 || anfang is null || ende is null)
        {
            throw Falsch("Im Kontoauszug fehlen IBAN oder Salden.");
        }

        var umsaetze = Alle(s, "Ntry").Where(n => (Wert(n, "Sts", "Cd") ?? Wert(n, "Sts")) == "BOOK").SelectMany(Umsaetze).Where(u => u.BetragCent != 0).ToList();
        var (von, bis) = (Cent(anfang), Cent(ende));
        if (von + umsaetze.Sum(u => u.BetragCent) != bis)
        {
            throw Falsch($"Der Kontoauszug geht nicht auf: Anfangssaldo {Euro(von)} und Umsätze ergeben nicht den Endsaldo {Euro(bis)}.");
        }

        return new(iban, Kurz(Wert(s, "Id"), 70) ?? "ohne", Zeitraumbeginn(Kind(s, "FrToDt")), Tag(Kind(ende, "Dt")) ?? throw Falsch("Dem Endsaldo fehlt der Tag."), von, bis, umsaetze);
    }

    private static List<Auszugsumsatz> Umsaetze(XElement n)
    {
        var tag = Tag(Kind(n, "BookgDt")) ?? Tag(Kind(n, "ValDt")) ?? throw Falsch("Einem Umsatz fehlt der Buchungstag.");
        var betrag = Cent(n);
        var details = n.Elements().Where(e => e.Name.LocalName == "NtryDtls").SelectMany(d => Alle(d, "TxDtls")).ToList();
        if (details.Count > 1)
        {
            // Sammelbuchung mit Einzelangaben: nur aufteilen, wenn die Teile genau den gebuchten Betrag ergeben.
            var teile = details.Select(d => (Detail: d, Cent: Einzelbetrag(d, betrag < 0))).ToList();
            if (teile.All(t => t.Cent is not null) && teile.Sum(t => t.Cent!.Value) == betrag)
            {
                return teile.Select(t => Umsatz(n, t.Detail, tag, t.Cent!.Value)).ToList();
            }

            return [Umsatz(n, null, tag, betrag)];
        }

        return [Umsatz(n, details.FirstOrDefault(), tag, betrag)];
    }

    private static Auszugsumsatz Umsatz(XElement n, XElement? d, DateOnly tag, long betrag)
    {
        var rueckgabe = Wert(d, "RtrInf", "Rsn", "Cd");
        // Bei einer zurückgegebenen Lastschrift nennt die Bank die Parteien der ursprünglichen: Wer zahlen sollte, bleibt Schuldner.
        var partei = betrag > 0 || rueckgabe is not null ? "Dbtr" : "Cdtr";
        var parteien = Kind(d, "RltdPties");
        var e2e = Wert(d, "Refs", "EndToEndId");
        var zweck = Zweck(d);
        return new(tag, Tag(Kind(n, "ValDt")), betrag,
            Kurz(Wert(parteien, partei, "Pty", "Nm") ?? Wert(parteien, partei, "Nm"), 140),
            Kurz(Iban.Normalisieren(Wert(parteien, partei + "Acct", "Id", "IBAN")), 34),
            Kurz(zweck.Length > 0 ? zweck : Wert(n, "AddtlNtryInf"), 400) ?? string.Empty,
            e2e is "NOTPROVIDED" ? null : Kurz(e2e, 35),
            Kurz(Wert(d, "Refs", "AcctSvcrRef") ?? Wert(n, "AcctSvcrRef"), 35),
            Kurz(rueckgabe, 10));
    }

    /// <summary>Manche Banken teilen den Text in Stücke zu 35 Zeichen mitten im Wort; dann ohne Leerzeichen zusammensetzen.</summary>
    private static string Zweck(XElement? d)
    {
        var teile = Alle(Kind(d, "RmtInf"), "Ustrd").Select(e => e.Value).ToList();
        if (teile.Count == 0)
        {
            return Wert(d, "RmtInf", "Strd", "CdtrRefInf", "Ref") ?? string.Empty;
        }

        return string.Join(teile.Count > 1 && teile.SkipLast(1).All(t => t.Length == 35) ? "" : " ", teile).Trim();
    }

    private static long? Einzelbetrag(XElement d, bool soll)
    {
        var a = Kind(d, "Amt") ?? Kind(Kind(Kind(d, "AmtDtls"), "TxAmt"), "Amt");
        return a is null ? null : Betrag(a) * ((Wert(d, "CdtDbtInd") is { } i ? i == "DBIT" : soll) ? -1 : 1);
    }

    private static long Cent(XElement e) => Betrag(Kind(e, "Amt") ?? throw Falsch("Ein Betrag fehlt.")) * (Wert(e, "CdtDbtInd") == "DBIT" ? -1 : 1);

    private static long Betrag(XElement a)
    {
        if (a.Attribute("Ccy")?.Value is { } w && w != "EUR")
        {
            throw Falsch("Nur Konten in Euro lassen sich einlesen.");
        }

        var cent = decimal.Parse(a.Value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture) * 100;
        return cent == decimal.Truncate(cent) ? (long)cent : throw new FormatException("Bruchteile von Cent");
    }

    private static DateOnly? Tag(XElement? e) => Tag(Wert(e, "Dt") ?? Wert(e, "DtTm"));

    private static DateOnly? Zeitraumbeginn(XElement? e) => Tag(Wert(e, "FrDtTm"));

    private static DateOnly? Tag(string? d) => d is null ? null : DateOnly.ParseExact(d.Length > 10 ? d[..10] : d, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static IEnumerable<XElement> Alle(XElement? e, string name) => e?.Elements().Where(x => x.Name.LocalName == name) ?? [];

    private static XElement? Kind(XElement? e, string name) => Alle(e, name).FirstOrDefault();

    private static string? Wert(XElement? e, params string[] pfad)
    {
        foreach (var p in pfad)
        {
            e = Kind(e, p);
        }

        // Nur Blätter: „Sts“ enthält je nach Version den Wert selbst oder ein Element „Cd“.
        return e is null || e.HasElements ? null : e.Value.Trim();
    }

    private static string? Kurz(string? s, int laenge) => string.IsNullOrWhiteSpace(s) ? null : s.Length > laenge ? s[..laenge] : s;

    private static KontoauszugException Falsch(string text) => new(text);

    private static string Euro(long cent) => (cent / 100m).ToString("#,##0.00 €", CultureInfo.GetCultureInfo("de-DE"));

    /// <summary>Schreibt einen Auszug camt.053.001.08, für Tests und Vorführungen.</summary>
    public static byte[] Erzeugen(string kennung, string iban, DateOnly tag, IEnumerable<Auszugsumsatz> umsaetze, long anfangssaldoCent = 0)
    {
        ArgumentNullException.ThrowIfNull(umsaetze);
        XNamespace ns = "urn:iso:std:iso:20022:tech:xsd:camt.053.001.08";
        XElement E(string name, params object?[] inhalt) => new(ns + name, inhalt);
        static string D(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        XElement Amt(long cent) => E("Amt", new XAttribute("Ccy", "EUR"), (Math.Abs(cent) / 100m).ToString("0.00", CultureInfo.InvariantCulture));
        XElement Seite(long cent) => E("CdtDbtInd", cent < 0 ? "DBIT" : "CRDT");
        XElement Saldo(string art, long cent) => E("Bal", E("Tp", E("CdOrPrtry", E("Cd", art))), Amt(cent), Seite(cent), E("Dt", E("Dt", D(tag))));
        var liste = umsaetze.ToList();
        var eintraege = liste.Select(u =>
        {
            var partei = u.BetragCent > 0 || u.Rueckgabecode is not null ? "Dbtr" : "Cdtr";
            return E("Ntry", Amt(u.BetragCent), Seite(u.BetragCent), E("Sts", E("Cd", "BOOK")), E("BookgDt", E("Dt", D(u.Buchungstag))), E("ValDt", E("Dt", D(u.Wertstellung ?? u.Buchungstag))),
                E("BkTxCd"),
                E("NtryDtls", E("TxDtls",
                    E("Refs", u.Bankreferenz is null ? null : E("AcctSvcrRef", u.Bankreferenz), E("EndToEndId", u.EndToEndId ?? "NOTPROVIDED")),
                    Amt(u.BetragCent), Seite(u.BetragCent),
                    E("RltdPties", E(partei, E("Pty", u.Gegenname is null ? null : E("Nm", u.Gegenname))), u.GegenIban is null ? null : E(partei + "Acct", E("Id", E("IBAN", u.GegenIban)))),
                    E("RmtInf", E("Ustrd", u.Verwendungszweck)),
                    u.Rueckgabecode is null ? null : E("RtrInf", E("Rsn", E("Cd", u.Rueckgabecode))))));
        });
        var dokument = E("Document", E("BkToCstmrStmt",
            E("GrpHdr", E("MsgId", kennung), E("CreDtTm", $"{D(tag)}T20:00:00")),
            E("Stmt", E("Id", kennung), E("FrToDt", E("FrDtTm", $"{D(tag)}T00:00:00"), E("ToDtTm", $"{D(tag)}T23:59:59")), E("Acct", E("Id", E("IBAN", iban))),
                Saldo("OPBD", anfangssaldoCent), Saldo("CLBD", anfangssaldoCent + liste.Sum(u => u.BetragCent)), eintraege)));
        return Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" + dokument);
    }
}
