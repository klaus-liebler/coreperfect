// Antwort mit einem Klick aus der Mail (WK-1122): Der Abruf der Seite ändert nichts; erst dieses Skript schickt das Formular mit data-coreperfect-sofort ab (POST).
// Lädt der Browser die Seite nur auf Vorrat, wartet es, bis sie wirklich zu sehen ist. Ohne Skript bleibt die Schaltfläche im Formular.
(() => {
    const absenden = () => document.querySelector('form[data-coreperfect-sofort]')?.submit();
    const sichtbar = () => {
        if (document.visibilityState === 'visible') { absenden(); return; }
        document.addEventListener('visibilitychange', sichtbar, { once: true });
    };
    if (document.prerendering) { document.addEventListener('prerenderingchange', sichtbar, { once: true }); } else { sichtbar(); }
})();
