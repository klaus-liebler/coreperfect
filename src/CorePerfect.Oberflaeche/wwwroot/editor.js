// Texteditor (TOAST UI Editor 3.2.2, MIT, unter lib/toastui-editor): gestaltet wird sichtbar, gespeichert wird Markdown. Geladen erst, wenn ein Editor sichtbar
// wird. Bilder (Zwischenablage, Hineinziehen, Bild-Knopf) verkleinert der Browser, dabei fallen Aufnahmeort und Gerätedaten weg; sie gehen über die
// bestehende Verbindung an den Baustein und stehen bis zum Speichern unter ihrer blob:-Adresse im Text.
const MAX_KANTE = 1600;
const SPRACHEN = { de: 'de-DE', es: 'es-ES', uk: 'uk-UA', ar: 'ar' };
const editoren = new WeakMap();
let geladen;

function laden() {
    const ordner = new URL('lib/toastui-editor/', import.meta.url);
    return geladen ??= new Promise((fertig, fehler) => {
        const css = Object.assign(document.createElement('link'), { rel: 'stylesheet', href: new URL('toastui-editor.css', ordner).href });
        const js = Object.assign(document.createElement('script'), { src: new URL('toastui-editor-all.min.js', ordner).href, onload: fertig, onerror: fehler });
        document.head.append(css, js);
    });
}

function warten(fn, ms) { let t; return () => { clearTimeout(t); t = setTimeout(fn, ms); }; }

async function verkleinern(blob) {
    const bild = await createImageBitmap(blob);
    const f = Math.min(1, MAX_KANTE / Math.max(bild.width, bild.height));
    const flaeche = document.createElement('canvas');
    flaeche.width = Math.round(bild.width * f);
    flaeche.height = Math.round(bild.height * f);
    flaeche.getContext('2d').drawImage(bild, 0, 0, flaeche.width, flaeche.height);
    bild.close();
    return new Promise((ok) => flaeche.toBlob(ok, blob.type === 'image/png' ? 'image/png' : 'image/jpeg', 0.85));
}

function bauen(element, dotnet, text, o) {
    const melden = () => dotnet.invokeMethodAsync('TextGeaendert', editor.getMarkdown());
    const quelltext = Object.assign(document.createElement('button'), { type: 'button', className: 'coreperfect-quelltext', textContent: 'MD' });
    quelltext.setAttribute('aria-label', o.quelltext);
    quelltext.setAttribute('aria-pressed', 'false');
    quelltext.addEventListener('click', (e) => {
        e.stopPropagation();   // sonst sucht der Editor zu diesem Knopf ein Aufklappfenster und wirft einen Fehler
        const an = !editor.isMarkdownMode();
        editor.changeMode(an ? 'markdown' : 'wysiwyg', true);
        quelltext.setAttribute('aria-pressed', String(an));
    });
    const editor = new window.toastui.Editor({
        el: element, height: 'auto', minHeight: o.hoehe, initialEditType: 'wysiwyg', previewStyle: 'tab', usageStatistics: false, hideModeSwitch: true, autofocus: false,
        language: SPRACHEN[document.documentElement.lang.slice(0, 2)] ?? 'en-US', initialValue: text, placeholder: o.platzhalter,
        toolbarItems: [['heading', 'bold', 'italic', 'strike'], ['ul', 'ol', 'quote', 'hr'], o.bilder ? ['link', 'image'] : ['link'], [{ name: 'quelltext', tooltip: o.quelltext, el: quelltext }]],
        hooks: {
            addImageBlobHook: async (blob, fertig) => {
                if (!o.bilder) { return; }
                try {
                    const klein = await verkleinern(blob);
                    const adresse = URL.createObjectURL(klein);
                    await dotnet.invokeMethodAsync('BildDazu', adresse, DotNet.createJSStreamReference(klein));
                    fertig(adresse, (blob.name ?? '').replace(/\.\w+$/, '').replace(/^image$/, ''));
                } catch {
                    dotnet.invokeMethodAsync('BildFehlt');
                }
            },
        },
        events: { change: warten(melden, 300), blur: melden },
    });
    element.querySelectorAll('[contenteditable]').forEach((e) => { e.setAttribute('aria-label', o.bezeichnung); e.setAttribute('role', 'textbox'); e.setAttribute('aria-multiline', 'true'); });
    editoren.set(element, editor);
}

export function starten(element, dotnet, text, optionen) {
    const beobachter = new IntersectionObserver(async (e) => {
        if (!e.some((x) => x.isIntersecting)) { return; }
        beobachter.disconnect();
        try {
            await laden();
            bauen(element, dotnet, text, optionen);
            element.dataset.bereit = '';
        } catch {
            dotnet.invokeMethodAsync('NichtGeladen');
        }
    });
    beobachter.observe(element);
    editoren.set(element, { setMarkdown: (t) => { text = t; }, destroy: () => beobachter.disconnect() });
}

export function setzen(element, text) { editoren.get(element)?.setMarkdown(text, false); }

export function beenden(element) { editoren.get(element)?.destroy(); editoren.delete(element); }
