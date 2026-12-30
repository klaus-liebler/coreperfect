// Unterschrift auf dem Bildschirm (Unterschriftfeld.razor, WK-1126). Gezeichnet wird nur im Browser; erst „Unterschreiben“ holt das Bild ab.
const gezeichnet = new WeakSet();

function stift(flaeche) {
    const c = flaeche.getContext('2d');
    [c.lineWidth, c.lineCap, c.lineJoin, c.strokeStyle, c.fillStyle] = [4, 'round', 'round', '#10214a', '#10214a'];
    return c;
}

export function starten(flaeche) {
    const ort = (e) => { const r = flaeche.getBoundingClientRect(); return [(e.clientX - r.left) * flaeche.width / r.width, (e.clientY - r.top) * flaeche.height / r.height]; };
    let laeuft = null;
    flaeche.addEventListener('pointerdown', (e) => {
        if (laeuft !== null || e.button > 0) { return; }
        laeuft = e.pointerId;
        flaeche.setPointerCapture(e.pointerId);
        const c = stift(flaeche);
        c.beginPath();
        c.moveTo(...ort(e));
    });
    flaeche.addEventListener('pointermove', (e) => {
        if (e.pointerId !== laeuft) { return; }
        const c = flaeche.getContext('2d');
        for (const p of e.getCoalescedEvents?.() ?? [e]) { c.lineTo(...ort(p)); }
        c.stroke();
        gezeichnet.add(flaeche);
    });
    for (const ende of ['pointerup', 'pointercancel']) { flaeche.addEventListener(ende, (e) => { if (e.pointerId === laeuft) { laeuft = null; } }); }
}

export function leeren(flaeche) {
    flaeche.getContext('2d').clearRect(0, 0, flaeche.width, flaeche.height);
    gezeichnet.delete(flaeche);
}

/** Für alle, die nicht zeichnen können oder wollen: der Name als Schriftzug. */
export function name(flaeche, text) {
    leeren(flaeche);
    const c = stift(flaeche);
    let groesse = 96;
    do { c.font = `italic ${groesse}px cursive`; groesse -= 6; } while (c.measureText(text).width > flaeche.width * 0.9 && groesse > 18);
    [c.textAlign, c.textBaseline] = ['center', 'middle'];
    c.fillText(text, flaeche.width / 2, flaeche.height / 2);
    gezeichnet.add(flaeche);
}

export function vorhanden(flaeche) {
    return gezeichnet.has(flaeche);
}

/** PNG als Blob; die Anwendung liest ihn als Strom. */
export function bild(flaeche) {
    return new Promise((fertig) => { flaeche.toBlob(fertig, 'image/png'); });
}
