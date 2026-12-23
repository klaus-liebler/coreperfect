#!/usr/bin/env bash
# Alte Stände und Sicherungen auf dem Server aufräumen (Deploy-Kit, KIT-DATEI), für alle Anwendungen mit einem Timer <dienst>-sicherung.
# Ohne --loeschen wird nur angezeigt. Aufruf bequemer über ../aufraeumen.ps1; ausrollen.sh ruft es nach jedem Lauf mit --automatisch.
#
#   aufraeumen.sh [--loeschen] [--ja] [--dienst <name>] [--naechte 7] [--updates 2] [--db-tage 7] [--automatisch]
#
# Weg kommen je Anwendung:
#   /opt/<dienst>.defekt                 gescheiterte Version nach einem Rückweg
#   Datenbanken …_alt_<Zeit>, …_verworfen_<Zeit>   älter als --db-tage
#   /var/backups/<dienst>                nächtliche Sicherungen bis auf die neuesten --naechte, die vor Updates bis auf die neuesten --updates
#   /root/<dienst>-sicherung             Stände und Mitschriften früherer Läufe, älter als 30 Tage
# Immer bleiben: die laufende und die vorige Version, alles, was „deploy.ps1 -Zurueck“ für den letzten Lauf braucht, und jede Datei mit
# einem Namen, den das Skript nicht kennt. Ist die neueste nächtliche Sicherung älter als 3 Tage, bleiben alle nächtlichen.
# --automatisch: nur …defekt und beiseitegelegte Datenbanken älter als 30 Tage, ohne Rückfrage.
set -euo pipefail
export LC_ALL=C.UTF-8
loeschen=0; ja=0; automatisch=0; nur=""; naechte=7; updates=2; db_tage=7
while (( $# )); do
    case "$1" in
        --loeschen) loeschen=1 ;;
        --ja) ja=1 ;;
        --automatisch) automatisch=1; loeschen=1; ja=1; db_tage=30 ;;
        --dienst) nur="${2:-}"; shift ;;
        --naechte) naechte="${2:-}"; shift ;;
        --updates) updates="${2:-}"; shift ;;
        --db-tage) db_tage="${2:-}"; shift ;;
        *) echo "Unbekannte Option: $1" >&2; exit 2 ;;
    esac
    shift
done
for z in "$naechte" "$updates" "$db_tage"; do [[ "$z" =~ ^[0-9]{1,4}$ ]] || { echo "Zahl erwartet, nicht „$z“" >&2; exit 2; }; done
(( naechte >= 1 && updates >= 1 )) || { echo "Mindestens eine Sicherung je Art bleibt (--naechte, --updates ab 1)." >&2; exit 2; }
[[ $EUID -eq 0 ]] || { echo "Bitte mit sudo starten." >&2; exit 2; }

mb() { awk -v b="$1" 'BEGIN { printf "%.1f MB", b / 1048576 }'; }
groesse() { du -sb --apparent-size -- "$1" 2>/dev/null | cut -f1; }
zeit_aus() { date -d "${1:0:8} ${1:9:2}:${1:11:2}:${1:13:2}" +%s 2>/dev/null || true; }   # 20261220-083127 oder 20261220_083127
jetzt=$(date +%s)
weg=()          # „pfad|<pfad>“ oder „db|<container>|<benutzer>|<datenbank>“
summe=0
vormerken() { weg+=("$1"); summe=$(( summe + $2 )); teil=$(( teil + $2 )); anzahl=$(( anzahl + 1 )); }
zeile() { (( automatisch )) || printf '   %-7s %s\n' "$1" "$2"; }

# sicherungen_planen <ordner> <behalten> <muster für die Art> <text>
sicherungen_planen() {
    local ordner="$1" behalten="$2" art="$3" text="$4" f name stempel alt=() bleibt
    local -A gueltig=()
    teil=0; anzahl=0
    for f in "$ordner"/*; do
        [[ -f "$f" ]] || continue
        name=${f##*/}
        [[ "$name" =~ ^($art)-([0-9]{8}-[0-9]{6})(.*)$ ]] || continue
        stempel=${BASH_REMATCH[2]}
        alt+=("$stempel|$f")
        # Eine Sicherung zählt nur mit Inhalt; übrig gebliebene -shm/-wal, Prüfsummen und Beschreibungen nicht
        [[ -s "$f" && "$name" =~ \.(db|dump|tar\.gz)(\.age)?$ ]] && gueltig[$stempel]=1
    done
    (( ${#gueltig[@]} )) || return 0
    bleibt=$(printf '%s\n' "${!gueltig[@]}" | sort -r | head -n "$behalten")
    if [[ "$art" != "vor-update" ]] && (( jetzt - $(zeit_aus "$(head -1 <<<"$bleibt")") > 3 * 86400 )); then
        zeile "bleibt" "$ordner: neueste Sicherung ist älter als 3 Tage, daher nichts gelöscht. Bitte den Timer prüfen."
        return 0
    fi
    for f in "${alt[@]}"; do
        stempel=${f%%|*}; f=${f#*|}
        grep -qx -- "$stempel" <<<"$bleibt" && continue
        [[ "$stempel" > "$(tail -1 <<<"$bleibt")" ]] && continue      # jünger als die jüngsten vollständigen: läuft vielleicht gerade
        [[ "$gebraucht" == *"$f"* ]] && continue
        vormerken "pfad|$f" "$(stat -c %s -- "$f")"
    done
    (( anzahl )) && zeile "weg" "$text: $anzahl Dateien, $(mb $teil) (es bleiben $(wc -l <<<"$bleibt"), älteste $(tail -1 <<<"$bleibt"))"
    return 0
}

if [[ -n "$nur" ]]; then dienste=("$nur"); else
    dienste=()
    for t in /etc/systemd/system/*-sicherung.timer; do [[ -e "$t" ]] || continue; t=${t##*/}; dienste+=("${t%-sicherung.timer}"); done
fi
(( ${#dienste[@]} )) || { echo "Keine Anwendung mit einem Timer <dienst>-sicherung gefunden."; exit 0; }

for d in "${dienste[@]}"; do
    [[ "$d" =~ ^[a-z][a-z0-9_-]*$ ]] || { echo "Ungültiger Dienstname: $d" >&2; exit 2; }
    vorher=${#weg[@]}
    (( automatisch )) || printf '\n\033[1m%s\033[0m\n' "$d"
    lauf="/root/$d-sicherung/letzter-lauf.env"
    # Was der Rückweg des letzten Laufs braucht, bleibt (Namen und Pfade stehen in diesen beiden Dateien)
    gebraucht=$(cat "$lauf" "/root/$d-sicherung/letzter-lauf.konfig" 2>/dev/null || true)

    teil=0; anzahl=0
    if [[ -d "/opt/$d.defekt" && ! -L "/opt/$d.defekt" ]]; then
        g=$(groesse "/opt/$d.defekt"); vormerken "pfad|/opt/$d.defekt" "$g"; zeile "weg" "/opt/$d.defekt (gescheiterte Version), $(mb "$g")"
    fi
    [[ -d "/opt/$d.vorher" ]] && zeile "bleibt" "/opt/$d.vorher (vorige Version), $(mb "$(groesse "/opt/$d.vorher")")"

    if command -v docker >/dev/null && [[ "$(docker inspect -f '{{.State.Running}}' "$d-db" 2>/dev/null || true)" == true ]]; then
        while IFS='|' read -r db g; do
            [[ "$db" =~ _(alt|verworfen)_([0-9]{8}_[0-9]{6})$ ]] || continue
            alter=$(zeit_aus "${BASH_REMATCH[2]}"); [[ -n "$alter" ]] || continue
            if [[ "$gebraucht" == *"$db"* ]]; then zeile "bleibt" "Datenbank $db, $(mb "$g") (Rückweg des letzten Laufs)"
            elif (( jetzt - alter <= db_tage * 86400 )); then zeile "bleibt" "Datenbank $db, $(mb "$g") (jünger als $db_tage Tage)"
            else vormerken "db|$d-db|$d|$db" "$g"; zeile "weg" "Datenbank $db, $(mb "$g")"; fi
        done < <(docker exec "$d-db" psql -U "$d" -d postgres -v ON_ERROR_STOP=1 -tAc "SELECT datname || '|' || pg_database_size(datname) FROM pg_database WHERE datname ~ '_(alt|verworfen)_[0-9_]+\$' ORDER BY datname" || true)
    fi

    if (( ! automatisch )); then
        b="/var/backups/$d"
        sicherungen_planen "$b" "$naechte" "nacht|$d" "$b, nächtliche Sicherungen"
        sicherungen_planen "$b" "$updates" "vor-update" "$b, Sicherungen vor Updates"
        # eigene Sicherungen der Anwendung (z. B. VhsPerfekt)
        [[ -d "$b/anwendung" ]] && sicherungen_planen "$b/anwendung" "$naechte" "[a-z_]+" "$b/anwendung, Sicherungen durch die Anwendung selbst"
        teil=0; anzahl=0
        for f in "/root/$d-sicherung"/*; do
            [[ "${f##*/}" =~ ^((lauf-)([0-9]{8}-[0-9]{6})\.log|([0-9]{8}-[0-9]{6})-(ausrollen|gesamt))$ ]] || continue
            alter=$(zeit_aus "${BASH_REMATCH[3]}${BASH_REMATCH[4]}")
            [[ -n "$alter" ]] && (( jetzt - alter > 30 * 86400 )) && [[ "$gebraucht" != *"$f"* ]] && vormerken "pfad|$f" "$(groesse "$f")"
        done
        (( anzahl )) && zeile "weg" "/root/$d-sicherung: $anzahl Einträge früherer Läufe, $(mb $teil)"
    fi
    (( ${#weg[@]} > vorher )) || zeile "–" "nichts aufzuräumen"
done

(( ${#weg[@]} )) || { (( automatisch )) || printf '\nNichts zu löschen.\n'; exit 0; }
if (( ! loeschen )); then
    printf '\n\033[1mFrei würden: %s\033[0m (%s Einträge). Nichts gelöscht.\n' "$(mb $summe)" "${#weg[@]}"
    exit 0
fi
if pgrep -f '/schritte/(gesamt|ausrollen|einrichten|postgresql)\.sh' | grep -vxF -e "$$" -e "$PPID" | grep -q . && (( ! automatisch )); then
    echo "Gerade läuft ein Ausrollen. Bitte danach noch einmal." >&2; exit 1
fi
if (( ! ja )); then
    printf '\n\033[1;31mGelöscht werden %s Einträge, %s. Das lässt sich nicht rückgängig machen.\033[0m\n' "${#weg[@]}" "$(mb $summe)"
    read -r -p "Zum Löschen „ja“ eintippen: " antwort || antwort=""
    [[ "$antwort" == ja ]] || { echo "Abgebrochen, nichts gelöscht."; exit 0; }
fi
fehler=0
for w in "${weg[@]}"; do
    IFS='|' read -r art a b c <<<"$w"
    case "$art" in
        db)   docker exec "$a" psql -U "$b" -d postgres -v ON_ERROR_STOP=1 -qc "DROP DATABASE \"$c\"" >/dev/null || { echo "✗ Datenbank $c nicht gelöscht" >&2; fehler=1; } ;;
        pfad) case "$a" in
                  /opt/*.defekt|/var/backups/*/*|/root/*-sicherung/*) rm -rf --one-file-system -- "$a" || fehler=1 ;;
                  *) echo "✗ unerwarteter Pfad, übersprungen: $a" >&2; fehler=1 ;;
              esac ;;
    esac
done
printf '✓ aufgeräumt: %s Einträge, %s\n' "${#weg[@]}" "$(mb $summe)"
exit $fehler
