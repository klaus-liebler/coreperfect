# Design coreperfect

Eigenes, schlichtes Erscheinungsbild für die gemeinsamen Unterlagen (Präsentationen, Dokumentation). Die Systeme behalten ihr
eigenes Design; coreperfect-Unterlagen sind bewusst neutral.

## Zeichen und Wortmarke

![coreperfect](bilder/coreperfect-logo.png)

Zwei Schalen um einen gefüllten Kern, auf die Spitze gestellt: Schichten um einen gemeinsamen Kern. Die Wortmarke setzt „core“ in
der Grundfarbe und „perfect“ in der Akzentfarbe, Calibri fett. Erzeugt von `werkzeuge/logo.py` (SVG und PNG in `bilder/`).

| Datei | Verwendung |
|---|---|
| `coreperfect-zeichen.svg` / `.png` | Zeichen auf hellem Grund |
| `coreperfect-zeichen-hell.svg` / `.png` | Zeichen auf dunklem Grund |
| `coreperfect-logo.png` / `coreperfect-logo-hell.png` | Zeichen mit Wortmarke |
| `coreperfect-zeichen-ornament.png` | großes, zurückhaltendes Zeichen auf Titelfolien |

## Farben

| Rolle | Wert | Verwendung |
|---|---|---|
| Kern | `#1D3C6E` | Grundfarbe: Titel, Symbole, Flächen |
| Kern tief | `#0F1B33` | dunkler Grund (Titel- und Schlussfolien) |
| Licht | `#2EC4B6` | Akzent auf dunklem Grund |
| Akzent hell | `#12807A` | Akzent auf hellem Grund (Dachzeilen, „perfect“) |
| Hauch | `#E4ECF7` | helle Flächen, Symbolkreise |
| Nebel | `#F5F7FB` | heller Grund |
| Tinte | `#0E1626` | starker Text |
| Grau | `#3D4A60` | Fließtext |

## Folien

16:9, Calibri, Rand 128 px (bei 1920 × 1080). Dachzeile in Versalien und Akzentfarbe, darunter der Titel in der Grundfarbe;
links neben der Dachzeile eine schmale Akzentleiste. Symbole im Strichstil (24 × 24, Linie 1,75, runde Enden, ohne Füllung).
Bausteine und Maße: `werkzeuge/praesentation.py`.
