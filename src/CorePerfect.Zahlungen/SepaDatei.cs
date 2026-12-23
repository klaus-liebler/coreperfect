using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace CorePerfect.Zahlungen;

/// <summary>Eigenes Konto. Die Gläubiger-ID braucht nur die Lastschrift.</summary>
public sealed record Auftraggeber(string Kontoinhaber, string Iban, string? Bic = null, string? GlaeubigerId = null);

/// <param name="EndToEndId">Eigene Referenz; sie kommt im Kontoauszug zurück.</param>
/// <param name="ErsteNutzung">Erster Einzug mit diesem Mandat (FRST), sonst Folgeeinzug (RCUR).</param>
public sealed record Lastschriftposten(string EndToEndId, long BetragCent, string MandatReferenz, DateOnly MandatDatum, bool ErsteNutzung, string Kontoinhaber, string Iban,
    string? Bic, string Verwendungszweck);

/// <param name="EndToEndId">Eigene Referenz; sie kommt im Kontoauszug zurück.</param>
public sealed record Ueberweisungsposten(string EndToEndId, long BetragCent, string Empfaenger, string Iban, string? Bic, string Verwendungszweck);

/// <summary>
/// SEPA-Dateien nach der DK-Spezifikation (Anlage 3): Basislastschrift pain.008.001.08 und Überweisung pain.001.001.09. Zeichen außerhalb des SEPA-Zeichensatzes
/// werden umschrieben (ä → ae).
/// </summary>
public static class SepaDatei
{
    public const string SchemaLastschrift = "urn:iso:std:iso:20022:tech:xsd:pain.008.001.08";

    public const string SchemaUeberweisung = "urn:iso:std:iso:20022:tech:xsd:pain.001.001.09";

    public static byte[] Lastschrift(string nachrichtId, DateTimeOffset erstellt, DateOnly ausfuehrung, Auftraggeber konto, IReadOnlyCollection<Lastschriftposten> posten)
    {
        ArgumentNullException.ThrowIfNull(konto);
        ArgumentException.ThrowIfNullOrWhiteSpace(konto.GlaeubigerId, nameof(konto));
        Pruefen(posten?.Select(p => p.BetragCent), nameof(posten));
        var gruppen = posten!.GroupBy(p => p.ErsteNutzung).OrderByDescending(g => g.Key)
            .Select((g, i) => E("PmtInf",
                E("PmtInfId", $"{Text(nachrichtId, 32)}-{i + 1}"), E("PmtMtd", "DD"), E("BtchBookg", "true"), E("NbOfTxs", g.Count()), E("CtrlSum", Betrag(g.Sum(p => p.BetragCent))),
                E("PmtTpInf", E("SvcLvl", E("Cd", "SEPA")), E("LclInstrm", E("Cd", "CORE")), E("SeqTp", g.Key ? "FRST" : "RCUR")),
                E("ReqdColltnDt", Tag(ausfuehrung)),
                E("Cdtr", E("Nm", Text(konto.Kontoinhaber, 70))), E("CdtrAcct", E("Id", E("IBAN", konto.Iban))), Bank("CdtrAgt", konto.Bic), E("ChrgBr", "SLEV"),
                E("CdtrSchmeId", E("Id", E("PrvtId", E("Othr", E("Id", konto.GlaeubigerId), E("SchmeNm", E("Prtry", "SEPA")))))),
                g.Select(p => E("DrctDbtTxInf",
                    E("PmtId", E("EndToEndId", Text(p.EndToEndId, 35))),
                    E("InstdAmt", new XAttribute("Ccy", "EUR"), Betrag(p.BetragCent)),
                    E("DrctDbtTx", E("MndtRltdInf", E("MndtId", Text(p.MandatReferenz, 35)), E("DtOfSgntr", Tag(p.MandatDatum)))),
                    Bank("DbtrAgt", p.Bic), E("Dbtr", E("Nm", Text(p.Kontoinhaber, 70))), E("DbtrAcct", E("Id", E("IBAN", p.Iban))),
                    E("RmtInf", E("Ustrd", Text(p.Verwendungszweck, 140)))))));
        return Bytes(E("Document", E("CstmrDrctDbtInitn", Kopf(nachrichtId, erstellt, konto, posten!.Count, posten.Sum(p => p.BetragCent)), gruppen)), SchemaLastschrift);
    }

    public static byte[] Ueberweisung(string nachrichtId, DateTimeOffset erstellt, DateOnly ausfuehrung, Auftraggeber konto, IReadOnlyCollection<Ueberweisungsposten> posten)
    {
        ArgumentNullException.ThrowIfNull(konto);
        Pruefen(posten?.Select(p => p.BetragCent), nameof(posten));
        var summe = posten!.Sum(p => p.BetragCent);
        return Bytes(E("Document", E("CstmrCdtTrfInitn", Kopf(nachrichtId, erstellt, konto, posten!.Count, summe),
            E("PmtInf",
                E("PmtInfId", $"{Text(nachrichtId, 32)}-1"), E("PmtMtd", "TRF"), E("BtchBookg", "true"), E("NbOfTxs", posten.Count), E("CtrlSum", Betrag(summe)),
                E("PmtTpInf", E("SvcLvl", E("Cd", "SEPA"))), E("ReqdExctnDt", E("Dt", Tag(ausfuehrung))),
                E("Dbtr", E("Nm", Text(konto.Kontoinhaber, 70))), E("DbtrAcct", E("Id", E("IBAN", konto.Iban))), Bank("DbtrAgt", konto.Bic), E("ChrgBr", "SLEV"),
                posten.Select(p => E("CdtTrfTxInf",
                    E("PmtId", E("EndToEndId", Text(p.EndToEndId, 35))), E("Amt", E("InstdAmt", new XAttribute("Ccy", "EUR"), Betrag(p.BetragCent))),
                    string.IsNullOrEmpty(p.Bic) ? null : Bank("CdtrAgt", p.Bic), E("Cdtr", E("Nm", Text(p.Empfaenger, 70))), E("CdtrAcct", E("Id", E("IBAN", p.Iban))),
                    E("RmtInf", E("Ustrd", Text(p.Verwendungszweck, 140)))))))), SchemaUeberweisung);
    }

    /// <summary>SEPA-Zeichensatz: a–z A–Z 0–9 / - ? : ( ) . , ' + und Leerzeichen.</summary>
    public static string Text(string? text, int hoechstens)
    {
        var sb = new StringBuilder();
        foreach (var c in text ?? string.Empty)
        {
            sb.Append(c switch
            {
                'ä' => "ae", 'ö' => "oe", 'ü' => "ue", 'Ä' => "Ae", 'Ö' => "Oe", 'Ü' => "Ue", 'ß' => "ss", '–' or '—' => "-", '&' => "+",
                _ when char.IsAsciiLetterOrDigit(c) || "/-?:().,'+ ".Contains(c) => c.ToString(),
                _ when char.IsLetter(c) => OhneAkzent(c),
                _ => " ",
            });
        }

        var s = string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return s.Length > hoechstens ? s[..hoechstens].TrimEnd() : s;
    }

    private static void Pruefen(IEnumerable<long>? betraege, string name)
    {
        ArgumentNullException.ThrowIfNull(betraege, name);
        var liste = betraege.ToList();
        if (liste.Count == 0 || liste.Any(b => b <= 0))
        {
            throw new ArgumentException("Eine SEPA-Datei braucht mindestens einen Posten, jeder Betrag muss größer als null sein.", name);
        }
    }

    private static XElement Kopf(string nachrichtId, DateTimeOffset erstellt, Auftraggeber konto, int anzahl, long summe) =>
        E("GrpHdr", E("MsgId", Text(nachrichtId, 35)), E("CreDtTm", erstellt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)),
            E("NbOfTxs", anzahl), E("CtrlSum", Betrag(summe)), E("InitgPty", E("Nm", Text(konto.Kontoinhaber, 70))));

    private static byte[] Bytes(XElement dokument, XNamespace ns)
    {
        foreach (var e in dokument.DescendantsAndSelf())
        {
            e.Name = ns + e.Name.LocalName;
        }

        return Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" + dokument);
    }

    private static XElement E(string name, params object?[] inhalt) => new(name, inhalt);

    private static XElement Bank(string name, string? bic) => E(name, E("FinInstnId", string.IsNullOrEmpty(bic) ? E("Othr", E("Id", "NOTPROVIDED")) : E("BICFI", bic)));

    private static string Betrag(long cent) => (cent / 100m).ToString("0.00", CultureInfo.InvariantCulture);

    private static string Tag(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string OhneAkzent(char c)
    {
        var basis = c.ToString().Normalize(NormalizationForm.FormD)[0];
        return char.IsAsciiLetter(basis) ? basis.ToString()
            : c switch { 'ı' => "i", 'ł' => "l", 'Ł' => "L", 'ø' => "o", 'Ø' => "O", 'đ' => "d", 'Đ' => "D", 'æ' => "ae", 'Æ' => "Ae", _ => " " };
    }
}
