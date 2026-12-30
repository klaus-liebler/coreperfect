// coreperfect: Tastaturbefehle (Static Web Asset, CSP-konform: keine Inline-Skripte, kein eval, Texte nur über textContent).
//
// Daten liefert die Komponente <CorePerfectKuerzel /> als JSON im Attribut data-coreperfect von #coreperfect-daten (nur erlaubte Befehle).
//   - Alt+Nummer: Alt gedrückt halten, Nummer auf der oberen Ziffernreihe tippen (Digit0–9, nicht der Ziffernblock), Alt loslassen –
//     dann öffnet sich die Ansicht mit dieser festen Nummer. Erst beim Loslassen wird ausgewertet, also ist Alt+1 2 eindeutig Nr. 12.
//     Während Alt gehalten wird, zeigt eine kleine Anzeige „Ansicht 12: Kalender“ bzw. „Keine Ansicht 12“; Esc bricht ab.
//   - Weitere Befehlskürzel (z. B. Strg+Umschalt+N) öffnen ihre Ansicht sofort.
//   - Das Kürzel der Alles-Suche (z. B. Strg+K, /) springt ins Suchfeld.
//   - „?“ zeigt die Übersicht aller Kürzel.
// Solange der Fokus in einem Eingabefeld liegt, greift nur das Suchkürzel, und auch das nur mit Strg oder Alt (ein „/“ wird geschrieben).
// AltGr (deutsche Tastatur: Strg+Alt) löst nie ein Alt-Kürzel aus.
//
// Schnittstelle: window.coreperfect.ausfuehren(aktionOderZiel), window.coreperfect.aktion(name, fn), window.coreperfect.uebersicht(),
// window.coreperfect.sucheFokussieren(), window.coreperfect.texteLaden(adresse), window.coreperfect.t(deutscherText, ...werte).
(() => {
    'use strict';
    if (window.coreperfect) { return; }

    const leer = { suche: null, befehle: [], nummern: [], zeilen: [], texte: {} };
    // Deutsche Texte, falls die Daten keine Übersetzung mitbringen (ältere Server, Oberflächen ohne Daten)
    const deutsch = {
        titel: 'Tastenkürzel', kuerzel: 'Kürzel', wirkung: 'Wirkung', oder: ' oder ', schliessen: 'Schließen', abbrechen: 'Abbrechen',
        fuss: 'Alt-Kürzel greifen nicht, solange ein Eingabefeld den Fokus hat. Esc schließt.',
        ansicht: 'Ansicht {0}: {1}', keineAnsicht: 'Keine Ansicht {0}', Strg: 'Strg', Alt: 'Alt', Umschalt: 'Umschalt',
    };
    const text = (name, ...werte) => {
        const t = (lesen().texte || {})[name] || deutsch[name] || name;
        return t.replace(/\{(\d+)\}/g, (m, i) => (werte[i] === undefined ? m : String(werte[i])));
    };
    let roh = null;
    let daten = leer;
    const aktionen = Object.create(null);

    const lesen = () => {
        const el = document.getElementById('coreperfect-daten');
        const text = el ? el.getAttribute('data-coreperfect') : null;
        if (text !== roh) {
            roh = text;
            try { daten = text ? { ...leer, ...JSON.parse(text) } : leer; } catch { daten = leer; }
        }
        return daten;
    };

    // „Strg+Umschalt+K“ → { strg, alt, umschalt, taste }
    const zerlegen = (kuerzel) => {
        const teile = kuerzel === '+' ? ['+'] : kuerzel.endsWith('++') ? [...kuerzel.slice(0, -2).split('+'), '+'] : kuerzel.split('+');
        const taste = teile.pop();
        const z = teile.map((t) => t.toLowerCase());
        return { strg: z.includes('strg'), alt: z.includes('alt'), umschalt: z.includes('umschalt'), taste };
    };

    const passt = (e, kuerzel) => {
        const k = zerlegen(kuerzel);
        if (e.altKey !== k.alt || (e.ctrlKey || e.metaKey) !== k.strg) { return false; }
        if (k.alt && e.getModifierState && e.getModifierState('AltGraph')) { return false; }
        if (/^[0-9]$/.test(k.taste)) { return e.shiftKey === k.umschalt && e.code === 'Digit' + k.taste; }
        if (/^[A-Z]$/.test(k.taste)) { return e.shiftKey === k.umschalt && (e.code === 'Key' + k.taste || (!k.alt && e.key.toUpperCase() === k.taste)); }
        if (/^F[0-9]{1,2}$/.test(k.taste)) { return e.shiftKey === k.umschalt && e.key === k.taste; }
        return e.key === k.taste;  // Zeichen wie / oder ?: Umschalt gehört zum Zeichen
    };

    const schreibt = () => {
        const el = document.activeElement;
        if (!el) { return false; }
        if (el.isContentEditable) { return true; }
        if (el.tagName === 'TEXTAREA' || el.tagName === 'SELECT') { return true; }
        if (el.tagName !== 'INPUT') { return false; }
        return !['button', 'submit', 'reset', 'checkbox', 'radio', 'range', 'color', 'file', 'image'].includes((el.type || '').toLowerCase());
    };

    const navigieren = (ziel) => {
        const url = new URL(ziel, document.baseURI);
        // Ziele mit Anker (z. B. Hash-Routen einer anderen Oberfläche) lädt der Browser selbst; sonst Blazor-Navigation
        if (!url.hash && window.Blazor && typeof window.Blazor.navigateTo === 'function') { window.Blazor.navigateTo(url.href); } else { window.location.assign(url.href); }
    };

    const sucheFokussieren = () => {
        const s = lesen().suche;
        const feld = s ? document.querySelector(s.selektor) : null;
        if (!feld) { return false; }
        feld.focus();
        if (typeof feld.select === 'function') { feld.select(); }
        return true;
    };

    // Übersicht als <dialog>; aufgebaut mit DOM-Methoden, damit keine fremden Texte als HTML gelten
    let dialog = null;
    const uebersicht = () => {
        if (dialog && dialog.open) { dialog.close(); return; }
        if (!dialog) {
            dialog = document.createElement('dialog');
            dialog.className = 'coreperfect-dialog';
            dialog.setAttribute('aria-labelledby', 'coreperfect-dialog-titel');
            dialog.addEventListener('click', (e) => { if (e.target === dialog) { dialog.close(); } });
            document.body.appendChild(dialog);
        }
        dialog.replaceChildren();
        const titel = document.createElement('h2');
        titel.id = 'coreperfect-dialog-titel';
        titel.textContent = text('titel');
        dialog.appendChild(titel);
        const tabelle = document.createElement('table');
        const kopf = tabelle.createTHead().insertRow();
        for (const t of [text('kuerzel'), text('wirkung')]) { const th = document.createElement('th'); th.scope = 'col'; th.textContent = t; kopf.appendChild(th); }
        const rumpf = tabelle.createTBody();
        let bereich = null;
        for (const z of lesen().zeilen) {
            if (z.bereich !== bereich) {
                bereich = z.bereich;
                const zeile = rumpf.insertRow();
                zeile.className = 'coreperfect-dialog-bereich';
                const zelle = zeile.insertCell();
                zelle.colSpan = 2;
                zelle.textContent = bereich || '';
            }
            const zeile = rumpf.insertRow();
            const k = zeile.insertCell();
            z.kuerzel.split(' oder ').forEach((teil, i) => {
                if (i > 0) { k.appendChild(document.createTextNode(text('oder'))); }
                zerlegenAnzeige(teil).forEach((taste, j) => {
                    if (j > 0) { k.appendChild(document.createTextNode('+')); }
                    const kbd = document.createElement('kbd');
                    kbd.textContent = taste;
                    k.appendChild(kbd);
                });
            });
            zeile.insertCell().textContent = z.beschreibung;
        }
        dialog.appendChild(tabelle);
        const fuss = document.createElement('p');
        fuss.className = 'coreperfect-dialog-fuss';
        fuss.textContent = text('fuss');
        dialog.appendChild(fuss);
        const knopf = document.createElement('button');
        knopf.type = 'button';
        knopf.className = 'coreperfect-dialog-schliessen';
        knopf.textContent = text('schliessen');
        knopf.addEventListener('click', () => dialog.close());
        dialog.appendChild(knopf);
        dialog.showModal();
        knopf.focus();
    };
    const zerlegenAnzeige = (kuerzel) => { const k = zerlegen(kuerzel); return [...(k.strg ? [text('Strg')] : []), ...(k.alt ? [text('Alt')] : []), ...(k.umschalt ? [text('Umschalt')] : []), k.taste]; };

    aktionen['coreperfect:kuerzel'] = uebersicht;
    aktionen['coreperfect:suche'] = sucheFokussieren;

    const ausfuehren = (befehl) => {
        if (typeof befehl === 'string') {
            if (aktionen[befehl]) { aktionen[befehl](); } else { navigieren(befehl); }
            return;
        }
        if (befehl.aktion) { const fn = aktionen[befehl.aktion]; if (fn) { fn(); } } else if (befehl.ziel !== null && befehl.ziel !== undefined) { navigieren(befehl.ziel); }
    };

    // Alt+Nummer: Ziffern sammeln, solange Alt gehalten wird
    let ziffern = '';
    let altVerbraucht = false;   // Alt-Druck hat Ziffern oder Esc gesehen: Loslassen nicht an den Browser weitergeben (Menüleiste)
    let anzeige = null;
    let letzteZiffer = 0;
    let anzeigeZeit = 0;
    const anzeigen = (text) => {
        if (!anzeige) {
            anzeige = document.createElement('div');
            anzeige.className = 'coreperfect-nummer';
            anzeige.setAttribute('role', 'status');
            anzeige.setAttribute('aria-live', 'polite');
            document.body.appendChild(anzeige);
        }
        clearTimeout(anzeigeZeit);
        anzeige.textContent = text;
        anzeige.hidden = false;
    };
    const verbergen = (nachMs) => {
        clearTimeout(anzeigeZeit);
        if (!anzeige) { return; }
        if (nachMs) { anzeigeZeit = setTimeout(() => { anzeige.hidden = true; }, nachMs); } else { anzeige.hidden = true; }
    };
    const nummerBefehl = (n) => lesen().nummern.find((b) => b.nummer === n);
    const nummerText = (getippt) => {
        const n = parseInt(getippt, 10);
        const b = nummerBefehl(n);
        return b ? text('ansicht', n, b.titel) : text('keineAnsicht', n);
    };
    const zuruecksetzen = () => { ziffern = ''; verbergen(); };
    const istAltZiffer = (e) => e.altKey && !e.ctrlKey && !e.metaKey && !e.shiftKey
        && !(e.getModifierState && e.getModifierState('AltGraph')) && /^Digit[0-9]$/.test(e.code);

    document.addEventListener('keyup', (e) => {
        if (e.key !== 'Alt') { return; }
        if (altVerbraucht) { e.preventDefault(); }
        altVerbraucht = false;
        if (!ziffern) { return; }
        const n = parseInt(ziffern, 10);
        ziffern = '';
        const b = nummerBefehl(n);
        if (b) { verbergen(); ausfuehren(b); } else { anzeigen(text('keineAnsicht', n)); verbergen(1500); }
    });
    window.addEventListener('blur', () => { altVerbraucht = false; zuruecksetzen(); });

    document.addEventListener('keydown', (e) => {
        if (ziffern && e.key === 'Escape') { e.preventDefault(); altVerbraucht = true; zuruecksetzen(); return; }
        if (e.defaultPrevented || e.isComposing) { return; }
        // Ohne Daten (z. B. Spiel- oder Gastansicht einer Single-Page-App) greift kein Kürzel, auch „?“ nicht
        if (!document.getElementById('coreperfect-daten')) { return; }
        const d = lesen();
        const tippt = schreibt();

        if (e.key === 'Alt' && !e.repeat) { zuruecksetzen(); return; }   // neuer Alt-Druck: neue Nummer
        if (istAltZiffer(e) && !tippt && !(dialog && dialog.open) && d.nummern.length > 0) {
            e.preventDefault();
            altVerbraucht = true;
            if (e.repeat) { return; }
            // Rest einer früheren Eingabe ohne Loslassen (Fokuswechsel, Fernsteuerung) nicht weiterführen
            if (Date.now() - letzteZiffer > 2000) { ziffern = ''; }
            letzteZiffer = Date.now();
            ziffern = (ziffern + e.code.slice(5)).slice(0, 4);
            anzeigen(nummerText(ziffern));
            return;
        }
        if (e.repeat) { return; }

        // Alles-Suche: mit Strg/Alt auch aus einem Eingabefeld heraus
        if (d.suche) {
            for (const k of d.suche.kuerzel) {
                const z = zerlegen(k);
                if ((tippt && !z.strg && !z.alt) || !passt(e, k)) { continue; }
                if (sucheFokussieren()) { e.preventDefault(); }
                return;
            }
        }

        if (tippt || (dialog && dialog.open && e.key !== '?')) { return; }

        if (passt(e, '?')) { e.preventDefault(); uebersicht(); return; }

        for (const b of d.befehle) {
            if (passt(e, b.kuerzel)) { e.preventDefault(); ausfuehren(b); return; }
        }
    });

    // Sprachwähler und andere Formulare: Auswahl schickt das Formular ab (ohne Inline-Skript)
    document.addEventListener('change', (e) => {
        const el = e.target;
        if (el instanceof HTMLSelectElement && el.hasAttribute('data-coreperfect-absenden') && el.form) { el.form.requestSubmit(); }
    });

    // Auswahlfeld: Bei offener Liste gehören Pfeile und Eingabe der Liste, nicht dem Formular
    document.addEventListener('keydown', (e) => {
        if (['Enter', 'ArrowUp', 'ArrowDown'].includes(e.key) && e.target instanceof HTMLElement && e.target.matches('.coreperfect-auswahl [role=combobox][aria-expanded=true]')) { e.preventDefault(); }
    }, true);

    // ---- Rückfrage vor Folgenreichem: <button data-coreperfect-rueckfrage="Folge"> (auch in Formularen, mit und ohne Blazor) ----
    // Die bestätigende Schaltfläche nennt die Folge („Absagen“, nicht „OK“); Esc bricht ab, ein Klick daneben schließt nicht.
    const bestaetigt = new WeakSet();
    window.addEventListener('click', (e) => {
        const knopf = e.target instanceof Element ? e.target.closest('button[data-coreperfect-rueckfrage]') : null;
        if (!knopf || knopf.disabled || bestaetigt.delete(knopf)) { return; }
        if (knopf.type === 'submit' && knopf.form && !knopf.formNoValidate && !knopf.form.noValidate && !knopf.form.checkValidity()) { return; }   // erst zeigt der Browser, was fehlt
        e.preventDefault();
        e.stopImmediatePropagation();
        const d = document.createElement('dialog');
        d.className = 'coreperfect-dialog coreperfect-rueckfrage';
        d.setAttribute('role', 'alertdialog');
        const titel = document.createElement('h2');
        titel.id = 'coreperfect-rueckfrage-titel';
        titel.textContent = (knopf.getAttribute('aria-label') || knopf.textContent).trim().replace(/[?…]+$/, '') + '?';
        const folge = document.createElement('p');
        folge.id = 'coreperfect-rueckfrage-folge';
        folge.textContent = knopf.dataset.coreperfectRueckfrage;
        d.setAttribute('aria-labelledby', titel.id);
        d.setAttribute('aria-describedby', folge.id);
        const [ja, nein] = [document.createElement('button'), document.createElement('button')];
        ja.type = nein.type = 'button';
        ja.className = 'coreperfect-rueckfrage-ja';
        ja.textContent = knopf.dataset.coreperfectJa || knopf.textContent.trim().replace(/…$/, '').trim();
        nein.className = 'coreperfect-dialog-schliessen';
        nein.textContent = text('abbrechen');
        const zeile = document.createElement('div');
        zeile.append(nein, ja);
        d.append(titel, folge, zeile);
        d.addEventListener('close', () => { d.remove(); if (knopf.isConnected) { knopf.focus(); } });
        nein.addEventListener('click', () => d.close());
        ja.addEventListener('click', () => { d.close(); if (knopf.isConnected && !knopf.disabled) { bestaetigt.add(knopf); knopf.click(); } });
        document.body.append(d);
        d.showModal();
        nein.focus();
    }, true);

    // ---- Dialogfenster (Dialogfenster.razor): Formulare zum Anlegen und Bearbeiten ----
    // Der Dialog kennt die Seite nicht: Sie meldet Fehler wie immer mit role="alert" und Erfolg mit data-coreperfect-erfolg. Beides wird hier beobachtet, solange ein
    // Dialog auf das Ergebnis eines Absendens wartet.
    (() => {
        const FENSTER = 'dialog[data-coreperfect-fenster]';
        const gezeigt = new WeakSet();
        let wartet = null, zuletztAnker = null;
        const offenes = () => [...document.querySelectorAll(FENSTER + '[open]')].pop();
        const ausserhalb = (auswahl) => [...document.querySelectorAll(auswahl)].filter((x) => !x.closest('dialog'));
        const stand = (auswahl) => ausserhalb(auswahl).map((x) => [x, x.dataset.coreperfectErfolg ?? x.textContent]);
        const oeffnen = (d) => {
            if (d.open) { return; }
            d.querySelector('[data-coreperfect-fensterfehler]')?.replaceChildren();
            d.showModal();
            const feld = [...d.querySelectorAll('input, select, textarea')].find((x) => x.type !== 'hidden' && !x.disabled && x.closest(FENSTER) === d && x.getClientRects().length > 0);
            // Auf dem Handy würde ein Textfeld sofort die Tastatur öffnen, ein Auswahlfeld überall seine Vorschläge: Beides verdeckt den halben Dialog
            (feld && feld.getAttribute('role') !== 'combobox' && !window.matchMedia('(pointer: coarse)').matches ? feld : d.querySelector('h2'))?.focus();
        };
        const pruefen = () => {
            // Gleich offen (Parameter Offen) oder über einen Anker gemeint
            for (const d of document.querySelectorAll(FENSTER)) {
                if (d.dataset.coreperfectOffen === undefined) { gezeigt.delete(d); } else if (!gezeigt.has(d)) { gezeigt.add(d); oeffnen(d); }
            }
            if (location.hash.length > 1 && location.href !== zuletztAnker) {
                const d = document.getElementById(decodeURIComponent(location.hash.slice(1)));
                if (d?.matches(FENSTER)) { zuletztAnker = location.href; oeffnen(d); }
            } else if (location.hash.length <= 1) { zuletztAnker = null; }
            if (!wartet) { return; }
            if (!wartet.d.isConnected || !wartet.d.open) { wartet = null; return; }
            const neu = (vorher, auswahl) => stand(auswahl).find(([x, t]) => t && !vorher.some(([y, u]) => x === y && t === u))?.[0];
            const fehler = neu(wartet.fehler, '[role=alert]');
            if (fehler) {
                const platz = wartet.d.querySelector('[data-coreperfect-fensterfehler]');
                platz.replaceChildren(...[...fehler.childNodes].map((k) => k.cloneNode(true)));
                platz.scrollIntoView({ block: 'nearest' });
                wartet = null;
                return;
            }
            const erfolg = neu(wartet.erfolg, '[data-coreperfect-erfolg]');
            if (erfolg) {
                wartet.d.close();
                wartet = null;
                erfolg.tabIndex = -1;
                erfolg.focus({ preventScroll: true });
                erfolg.scrollIntoView({ block: 'nearest' });
            } else {
                wartet.fehler = wartet.fehler.filter(([x]) => x.isConnected);   // verschwunden und wieder da zählt als neu
                wartet.erfolg = wartet.erfolg.filter(([x]) => x.isConnected);
            }
        };
        const warten = (e) => {
            const d = e.target instanceof Element ? e.target.closest(FENSTER) : null;
            if (!d) { return; }
            d.querySelector('[data-coreperfect-fensterfehler]')?.replaceChildren();
            wartet = { d, fehler: stand('[role=alert]'), erfolg: stand('[data-coreperfect-erfolg]') };
        };
        window.addEventListener('submit', warten, true);
        window.addEventListener('change', (e) => { if (e.target instanceof HTMLInputElement && e.target.type === 'file') { warten(e); } }, true);
        window.addEventListener('click', (e) => {
            const x = e.target instanceof Element ? e.target.closest('[data-coreperfect-oeffnet], [data-coreperfect-schliesst], a[href*="#"], button') : null;
            x?.closest('[data-coreperfect-menue]')?.hidePopover();
            if (x?.dataset.coreperfectOeffnet) {
                const d = document.getElementById(x.dataset.coreperfectOeffnet);
                if (d) { oeffnen(d); }
            } else if (x?.hasAttribute('data-coreperfect-schliesst')) {
                x.closest('dialog')?.close();
            } else if (x?.matches('a')) {
                zuletztAnker = null;   // derselbe Verweis noch einmal öffnet wieder
                setTimeout(pruefen);
            } else if (x?.type === 'button') {
                warten(e);
            }
        });
        // Esc schließt zuerst die Vorschläge eines Auswahlfelds, erst dann den Dialog
        window.addEventListener('keydown', (e) => {
            if (e.key === 'Escape' && offenes() && e.target instanceof Element && e.target.matches('.coreperfect-auswahl [role=combobox][aria-expanded=true]')) { e.preventDefault(); }
        }, true);
        window.addEventListener('hashchange', pruefen);
        const beobachten = () => {
            new MutationObserver(pruefen).observe(document.body, { childList: true, subtree: true, characterData: true, attributes: true, attributeFilter: ['data-coreperfect-erfolg', 'data-coreperfect-offen'] });
            pruefen();
        };
        document.body ? beobachten() : document.addEventListener('DOMContentLoaded', beobachten);
    })();

    // ---- Zurück zur Liste an dieselbe Stelle (Rueckweg.cs) ----
    (() => {
        let speicher;
        try { speicher = window.sessionStorage; } catch { return; }
        const PRAEFIX = 'coreperfect:liste:';
        const lies = (k) => { try { return JSON.parse(speicher.getItem(k) || 'null'); } catch { return null; } };
        const blatt = new CSSStyleSheet();
        document.adoptedStyleSheets = [...document.adoptedStyleSheets, blatt];
        let uhr = 0;
        const zurueckkehren = (pfad) => {
            const merk = lies(PRAEFIX + pfad);
            if (!merk) { return; }
            clearInterval(uhr);
            const [ende, gefuellt] = [Date.now() + 6000, new Set()];
            let ab = 0;   // nach dem Eintragen lädt die Liste neu und verwendet Zeilen wieder: so lange nichts anspringen
            uhr = setInterval(() => {
                if (Date.now() > ende) { clearInterval(uhr); return; }
                if (location.pathname !== pfad) { return; }   // die Liste lädt noch
                // Suchtexte erst eintragen, wenn die Seite auf Eingaben hört
                const felder = [...document.querySelectorAll('main [data-coreperfect-merken]')];
                for (const [i, feld] of felder.entries()) {
                    if (merk.felder[i] && !gefuellt.has(i) && feld.dataset.coreperfectMerken === 'bereit') {
                        gefuellt.add(i);
                        if (feld.value !== merk.felder[i]) { feld.value = merk.felder[i]; feld.dispatchEvent(new Event('input', { bubbles: true })); ab = Date.now() + 900; }
                    }
                }
                if (merk.felder.some((f, i) => f && !gefuellt.has(i)) || Date.now() < ab) { return; }
                const ziel = [...document.querySelectorAll('main a[href]')].find((a) => a.getAttribute('href') === merk.ziel);
                if (!ziel) { document.querySelector('main [data-coreperfect-nachladen]:not(:disabled)')?.click(); return; }   // vielleicht steht sie weiter unten
                clearInterval(uhr);
                const wahl = `a[href="${CSS.escape(merk.ziel)}"]`;
                blatt.replaceSync(`main :is(tr, li, article):has(${wahl}):not(:has(:is(tr, li, article) ${wahl})) { outline: 2px solid currentColor; outline-offset: -2px; }`);
                window.scrollTo(0, merk.y);
                ziel.focus({ preventScroll: true });
                ziel.scrollIntoView({ block: 'nearest' });
            }, 120);
        };
        window.addEventListener('click', (e) => {
            if (blatt.cssRules.length) { blatt.replaceSync(''); }
            const a = e.target instanceof Element ? e.target.closest('a[href]') : null;
            if (!a || a.origin !== location.origin || a.target || e.ctrlKey || e.metaKey || e.shiftKey || e.button !== 0) { return; }
            clearInterval(uhr);
            if (a.hasAttribute('data-coreperfect-zurueck')) {
                const pfad = a.pathname;
                const merk = lies(PRAEFIX + pfad);
                if (merk && (!a.search || new URL(merk.adresse).search === a.search)) { a.setAttribute('href', merk.adresse); zurueckkehren(pfad); }   // ein Verweis mit eigenem Filter behält ihn
            } else if (a.closest('main') && a.pathname !== location.pathname) {
                const felder = [...document.querySelectorAll('main [data-coreperfect-merken]')].map((f) => f.value);
                try { speicher.setItem(PRAEFIX + location.pathname, JSON.stringify({ adresse: location.href, ziel: a.getAttribute('href'), y: window.scrollY, felder })); } catch { /* voll oder gesperrt */ }
            }
        }, true);
        window.addEventListener('popstate', () => zurueckkehren(location.pathname));
        // Suchtexte nennen Personen: bei der Anmeldung (Wechsel der Person) alles vergessen
        if (/\/anmelden$/.test(location.pathname)) { Object.keys(speicher).filter((k) => k.startsWith(PRAEFIX)).forEach((k) => speicher.removeItem(k)); }
    })();

    // ---- Mangelmeldung: Fotos verkleinern, Rechenaufgabe lösen, ohne Seitenwechsel absenden ----

    // SHA-256 in reinem JavaScript: crypto.subtle gibt es nur über HTTPS, im Heimnetz läuft es ohne
    const K = new Uint32Array(64);
    const START = new Uint32Array(8);
    {
        const teil = (x) => Math.floor((x - Math.floor(x)) * 4294967296);
        for (let n = 2, i = 0; i < 64; n++) {
            let prim = true;
            for (let t = 2; t * t <= n; t++) { if (n % t === 0) { prim = false; break; } }
            if (!prim) { continue; }
            if (i < 8) { START[i] = teil(Math.sqrt(n)); }
            K[i++] = teil(Math.cbrt(n));
        }
    }
    const W = new Uint32Array(64);
    const block = (h, b, ab) => {
        for (let i = 0; i < 16; i++) { W[i] = (b[ab + i * 4] << 24) | (b[ab + i * 4 + 1] << 16) | (b[ab + i * 4 + 2] << 8) | b[ab + i * 4 + 3]; }
        const r = (x, n) => (x >>> n) | (x << (32 - n));
        for (let i = 16; i < 64; i++) {
            const x = W[i - 15], y = W[i - 2];
            W[i] = W[i - 16] + (r(x, 7) ^ r(x, 18) ^ (x >>> 3)) + W[i - 7] + (r(y, 17) ^ r(y, 19) ^ (y >>> 10));
        }
        let [a, bb, c, d, e, f, g, hh] = h;
        for (let i = 0; i < 64; i++) {
            const t1 = (hh + (r(e, 6) ^ r(e, 11) ^ r(e, 25)) + ((e & f) ^ (~e & g)) + K[i] + W[i]) | 0;
            const t2 = ((r(a, 2) ^ r(a, 13) ^ r(a, 22)) + ((a & bb) ^ (a & c) ^ (bb & c))) | 0;
            hh = g; g = f; f = e; e = (d + t1) | 0; d = c; c = bb; bb = a; a = (t1 + t2) | 0;
        }
        h[0] += a; h[1] += bb; h[2] += c; h[3] += d; h[4] += e; h[5] += f; h[6] += g; h[7] += hh;
    };
    // Zahl n, sodass SHA-256(aufgabe + ":" + n) mit so vielen Null-Bits beginnt (höchstens 32)
    const loesen = async (aufgabe, nullbits) => {
        const enc = new TextEncoder();
        const kopf = enc.encode(aufgabe + ':');
        const ganze = kopf.length - (kopf.length % 64);
        const stand = START.slice();
        for (let i = 0; i < ganze; i += 64) { block(stand, kopf, i); }
        for (let n = 0; ; n++) {
            if (n % 2048 === 2047) { await new Promise((r) => { setTimeout(r); }); }   // die Seite bleibt bedienbar
            const rest = [...kopf.subarray(ganze), ...enc.encode(String(n)), 0x80];
            const laenge = (ganze + rest.length - 1) * 8;
            while (rest.length % 64 !== 56) { rest.push(0); }
            rest.push(0, 0, 0, 0, (laenge >>> 24) & 255, (laenge >>> 16) & 255, (laenge >>> 8) & 255, laenge & 255);
            const h = stand.slice();
            for (let i = 0; i < rest.length; i += 64) { block(h, rest, i); }
            if (h[0] >>> (32 - nullbits) === 0) { return String(n); }
        }
    };

    const fotos = new WeakMap();   // Formular → verkleinerte Bilder
    const verkleinern = async (datei) => {
        const bild = await createImageBitmap(datei, { imageOrientation: 'from-image' });
        const mass = Math.min(1, 1600 / Math.max(bild.width, bild.height));
        const flaeche = document.createElement('canvas');
        [flaeche.width, flaeche.height] = [Math.round(bild.width * mass), Math.round(bild.height * mass)];
        const c = flaeche.getContext('2d');
        c.fillStyle = '#fff';
        c.fillRect(0, 0, flaeche.width, flaeche.height);
        c.drawImage(bild, 0, 0, flaeche.width, flaeche.height);
        return new Promise((ja, nein) => { flaeche.toBlob((b) => (b ? ja(b) : nein(new Error('leer'))), 'image/jpeg', 0.82); });
    };
    const fotosZeigen = (form) => {
        const liste = form.querySelector('.coreperfect-fotos ul');
        if (!liste) { return; }   // Formular ohne Fotos
        liste.replaceChildren(...(fotos.get(form) || []).map((f, i) => {
            const zeile = document.createElement('li');
            zeile.textContent = `${i + 1}: ${f.name} (${Math.ceil(f.blob.size / 1024)} KB) `;
            const weg = document.createElement('button');
            weg.type = 'button';
            weg.className = 'leise';
            weg.textContent = form.dataset.textEntfernen.replace('{0}', i + 1);
            weg.addEventListener('click', () => { fotos.get(form).splice(i, 1); fotosZeigen(form); });
            zeile.append(weg);
            return zeile;
        }));
    };
    document.addEventListener('change', async (e) => {
        const form = e.target instanceof HTMLElement ? e.target.closest('form[data-coreperfect-meldung]') : null;
        if (!form) { return; }
        if (e.target.name === 'dringlichkeit' && e.target.value === 'Gefahr' && form.elements.nichtBenutzen) { form.elements.nichtBenutzen.checked = true; }
        if (!e.target.hasAttribute('data-foto')) { return; }
        const antwort = form.querySelector('[data-antwort]');
        antwort.textContent = '';
        const bisher = fotos.get(form) || [];
        fotos.set(form, bisher);
        const dateien = [...e.target.files];
        e.target.value = '';
        for (const datei of dateien) {
            if (bisher.length >= Number(form.dataset.fotos)) { antwort.textContent = form.dataset.textZuviele; break; }
            try { bisher.push({ name: datei.name, blob: await verkleinern(datei) }); } catch { antwort.textContent = form.dataset.textFoto; }
        }
        fotosZeigen(form);
    });
    document.addEventListener('submit', async (e) => {
        const form = e.target;
        if (!(form instanceof HTMLFormElement) || !form.hasAttribute('data-coreperfect-meldung')) { return; }
        e.preventDefault();
        const antwort = form.querySelector('[data-antwort]');
        const knopf = form.querySelector('button[type=submit]');
        if (knopf.disabled) { return; }
        knopf.disabled = true;
        antwort.textContent = form.dataset.textLaeuft;
        try {
            const daten = new FormData(form);
            (fotos.get(form) || []).forEach((f, i) => daten.append('fotos', f.blob, `foto${i + 1}.jpg`));
            daten.set('aufgabe', form.dataset.aufgabe);
            daten.set('loesung', await loesen(form.dataset.aufgabe, Number(form.dataset.nullbits)));
            const r = await fetch(form.action, { method: 'POST', body: daten, credentials: 'same-origin', headers: { Accept: 'application/json' } });
            const ergebnis = await r.json();
            if (ergebnis.aufgabe) { form.dataset.aufgabe = ergebnis.aufgabe; }
            if (ergebnis.ok) {
                form.reset();
                fotos.delete(form);
                fotosZeigen(form);
                form.querySelector('[data-gemeldet]')?.click();
            }
            antwort.textContent = ergebnis.text;
        } catch {
            antwort.textContent = form.dataset.textFehler;
        } finally {
            knopf.disabled = false;
        }
    });

    // Oberflächen ohne Blazor: Texte der aktuellen Sprache (MapCorePerfectSprachen, GET …/texte) laden und nachschlagen
    let katalog = null;
    const texteLaden = async (adresse = 'coreperfect/sprache/texte') => {
        const antwort = await fetch(adresse, { credentials: 'same-origin' });
        katalog = await antwort.json();
        document.documentElement.lang = katalog.sprache;
        document.documentElement.dir = katalog.richtung;
        return katalog;
    };
    const t = (deutscherText, ...werte) => {
        const formen = katalog && katalog.texte ? katalog.texte[deutscherText] : null;
        const roh = formen && formen[0] ? formen[0] : deutscherText;
        return roh.replace(/\{(\d+)\}/g, (m, i) => (werte[i] === undefined ? m : String(werte[i])));
    };

    // ---- Datentabelle: Filter und Sortierung in der Adresse, Herunterladen, Nachladen kurz vor dem Ende ----
    const adresse = (kennung, teile) => {
        const ziel = new URL(location.href);
        [...ziel.searchParams.keys()].filter((k) => k.startsWith(kennung + '.')).forEach((k) => ziel.searchParams.delete(k));
        teile.forEach(([name, wert]) => ziel.searchParams.append(name, wert));
        history.replaceState(history.state, '', ziel);   // ohne Navigation: Die Seite soll nicht neu laden
    };
    const speichern = async (name, typ, strom) => {
        const ziel = URL.createObjectURL(new Blob([await strom.arrayBuffer()], { type: typ }));
        const a = document.createElement('a');
        [a.href, a.download] = [ziel, name];
        a.click();
        setTimeout(() => URL.revokeObjectURL(ziel), 10000);
    };
    window.addEventListener('scroll', () => {
        for (const knopf of document.querySelectorAll('[data-coreperfect-nachladen]:not(:disabled)')) {
            if (!knopf.dataset.gedrueckt && knopf.getBoundingClientRect().top < window.innerHeight + 300) { knopf.dataset.gedrueckt = '1'; knopf.click(); }
        }
    }, { passive: true });

    window.coreperfect = Object.freeze({
        adresse,
        speichern,
        texteLaden,
        t,
        ausfuehren,
        aktion: (name, fn) => { aktionen[name] = fn; },
        uebersicht,
        sucheFokussieren,
        loesen,
    });
})();
