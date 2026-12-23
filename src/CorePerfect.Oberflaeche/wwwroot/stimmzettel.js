// Geheimer Stimmzettel (Geheimzettel.razor, WK-1121). Das Handy würfelt eine Nummer, lässt sie verdeckt unterschreiben (RFC 9474) und schickt Nummer, Unterschrift und
// Kreuze später ohne Anmeldung an die Anwendung. Was angekreuzt ist, geht nie über die angemeldete Verbindung; auch dass abgestimmt wurde, meldet das Handy ihr nicht.
// Bis zur Bestätigung liegt die Nummer im Speicher des Browsers, danach nur noch der Prüfcode.
const VORSATZ = 'coreperfect-stimme:', TAGE = 400, ZEICHEN = '0123456789ABCDEFGHJKMNPQRSTVWXYZ';
const inText = (b) => btoa(String.fromCharCode(...b));
const ausText = (t) => Uint8Array.from(atob(t), (z) => z.charCodeAt(0));
let geladen;

const lesen = (kennung) => JSON.parse(localStorage.getItem(VORSATZ + kennung) ?? 'null');
const schreiben = (kennung, wert) => localStorage.setItem(VORSATZ + kennung, JSON.stringify({ ...wert, bis: Date.now() + TAGE * 864e5 }));
const eigene = () => Object.keys(localStorage).filter((k) => k.startsWith(VORSATZ));

function aufraeumen() {
    for (const k of eigene()) { if (!(JSON.parse(localStorage.getItem(k))?.bis > Date.now())) { localStorage.removeItem(k); } }
}

/** Wie Pruefcode.Aus in CorePerfect.Stimmgeheimnis. */
export async function pruefcode(nummer) {
    const h = new Uint8Array(await crypto.subtle.digest('SHA-256', nummer));
    let wert = h.slice(0, 5).reduce((w, b) => w * 256n + BigInt(b), 0n), code = '';
    for (let i = 0; i < 8; i++, wert >>= 5n) { code = ZEICHEN[Number(wert & 31n)] + code; }
    return code.slice(0, 4) + '-' + code.slice(4);
}

/** Nummer würfeln und verdecken; `unterschreiben` bekommt nur den verdeckten Wert. Liefert null, wenn die Berechtigung schon vergeben ist. */
export async function berechtigung(schluessel, unterschreiben, merken, bisher) {
    geladen ??= import('./lib/blindrsa/blindrsa.js');
    const v = (await geladen).verfahren();
    const k = await crypto.subtle.importKey('spki', ausText(schluessel), { name: 'RSA-PSS', hash: 'SHA-384' }, true, ['verify']);
    let s = bisher;
    if (!s) {
        const nummer = crypto.getRandomValues(new Uint8Array(32));
        const { blindedMsg, inv } = await v.blind(k, nummer);
        s = { nummer: inText(nummer), verdeckt: inText(blindedMsg), kehrwert: inText(inv) };
        merken(s);   // vor dem Absenden: Geht die Antwort verloren, gibt es für denselben Wert dieselbe Unterschrift noch einmal
    }
    if (!s.unterschrift) {
        const antwort = await unterschreiben(s.verdeckt);
        if (!antwort) { return null; }
        // finalize prüft die Unterschrift; eine falsche fällt hier auf, nicht erst beim Abstimmen
        s = { nummer: s.nummer, unterschrift: inText(await v.finalize(k, ausText(s.nummer), ausText(antwort), ausText(s.kehrwert))) };
        merken(s);
    }
    return s;
}

function zeigen(element, teil, meldung = '') {
    element.querySelectorAll('[data-teil]').forEach((t) => { t.hidden = t.dataset.teil !== teil; });
    element.querySelector('[data-meldung]').textContent = meldung;
    element.dataset.stand = teil;
}

function fertig(element, code) {
    element.querySelectorAll('[data-pruefcode]').forEach((c) => { c.textContent = code; });
    zeigen(element, 'fertig');
}

/** Holt die Berechtigung oder die schon geholte; wirft { text } bei einer fachlichen Ablehnung. Zwei Fenster desselben Browsers kommen nacheinander dran. */
function holen(dotnet, o) {
    const arbeit = async () => {
        const da = lesen(o.kennung);
        if (da?.pruefcode || da?.unterschrift) { return da; }
        let ablehnung;
        const s = await berechtigung(o.schluessel, async (verdeckt) => {
            const a = await dotnet.invokeMethodAsync('Unterschreiben', verdeckt);
            ablehnung = a.ablehnung;
            return a.unterschrift;
        }, (wert) => schreiben(o.kennung, wert), da);
        if (!s) {
            localStorage.removeItem(VORSATZ + o.kennung);
            throw { text: ablehnung };
        }
        return s;
    };
    return navigator.locks ? navigator.locks.request(VORSATZ + o.kennung, arbeit) : arbeit();
}

async function senden(o, s, optionen) {
    for (let versuch = 0; ; versuch++) {
        try {
            const r = await fetch(new URL(o.adresse, document.baseURI), {
                method: 'POST', credentials: 'omit', referrerPolicy: 'no-referrer', cache: 'no-store',
                headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ nummer: s.nummer, unterschrift: s.unterschrift, optionen }),
            });
            if (r.ok) { return; }
            if (r.status === 422) { throw { text: (await r.json()).text, abgelehnt: true }; }
        } catch (e) {
            if (e.text) { throw e; }
        }
        if (versuch === 2) { throw { text: o.netz }; }
        await new Promise((ok) => setTimeout(ok, 700 * (versuch + 1)));
    }
}

export async function starten(element, dotnet, o) {
    if (!crypto.subtle) { zeigen(element, 'unsicher'); return; }
    aufraeumen();
    const da = lesen(o.kennung);
    if (da?.pruefcode) { fertig(element, da.pruefcode); return; }
    if (!da && o.ausgegeben) { zeigen(element, 'anderswo'); return; }

    const formular = element.querySelector('form');
    const kreuze = [...formular.querySelectorAll('input[data-option]')];
    formular.addEventListener('change', (e) => {   // „Enthaltung“ schließt Namen aus
        if (e.target.type !== 'checkbox' || !e.target.checked) { return; }
        kreuze.filter((k) => k !== e.target && (e.target.hasAttribute('data-allein') || k.hasAttribute('data-allein'))).forEach((k) => { k.checked = false; });
    });
    let sendet = false;
    formular.addEventListener('submit', async (e) => {
        e.preventDefault();
        const optionen = kreuze.filter((k) => k.checked).map((k) => k.dataset.option);
        if (sendet) { return; }
        if (optionen.length < o.mindestens || optionen.length > o.hoechstens) { zeigen(element, 'zettel', o.wahl); return; }
        sendet = true;
        zeigen(element, 'zettel');
        try {
            const s = await holen(dotnet, o);
            if (!s.pruefcode) {
                kreuze.forEach((k) => { k.disabled = true; });   // Ging nur die Antwort verloren, zählt schon die erste Abgabe: beim nächsten Versuch dieselben Kreuze
                await senden(o, s, optionen);
                const code = await pruefcode(ausText(s.nummer));
                schreiben(o.kennung, { pruefcode: code });
                formular.reset();
                kreuze.forEach((k) => { k.disabled = false; });
                fertig(element, code);
            } else { fertig(element, s.pruefcode); }
        } catch (f) {
            if (f.abgelehnt) { kreuze.forEach((k) => { k.disabled = false; }); }
            zeigen(element, 'zettel', f.text ?? o.netz);
        } finally {
            sendet = false;
        }
    });

    // Früh holen, damit zwischen Berechtigung und Stimme Zeit liegt; aber nur, wo jemand hinsieht, sonst landet der Stimmzettel auf dem vergessenen Rechner zu Hause
    if (!o.frueh || da?.unterschrift) { zeigen(element, 'zettel'); return; }
    const vorbereiten = async () => {
        if (document.visibilityState !== 'visible') { return; }
        document.removeEventListener('visibilitychange', vorbereiten);
        try {
            await holen(dotnet, o);
            zeigen(element, 'zettel');
        } catch (f) {
            zeigen(element, f.text ? 'abgelehnt' : 'zettel', f.text ?? '');   // Netzfehler: beim Abstimmen noch einmal
        }
    };
    document.addEventListener('visibilitychange', vorbereiten);
    vorbereiten();
}

/** Sucht in der Liste der Prüfcodes die eigenen dieses Geräts und hebt sie hervor; die Anwendung erfährt davon nichts. */
export function markieren(element, vorsatz) {
    const codes = eigene().filter((k) => k.startsWith(VORSATZ + vorsatz)).map((k) => lesen(k.slice(VORSATZ.length)).pruefcode).filter(Boolean);
    const zeilen = [...element.querySelectorAll('[data-code]')];
    for (const z of zeilen) { if (codes.includes(z.dataset.code)) { z.classList.add('coreperfect-eigener'); } }
    const gefunden = codes.filter((c) => zeilen.some((z) => z.dataset.code === c)), fehlt = codes.filter((c) => !gefunden.includes(c));
    for (const [teil, liste] of [['gefunden', gefunden], ['fehlt', fehlt]]) {
        const p = element.querySelector(`[data-teil=${teil}]`);
        p.hidden = liste.length === 0;
        p.querySelector('[data-codes]').textContent = liste.join(', ');
    }
}
