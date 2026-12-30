# Datenbank beim Ausrollen (wird per „source“ eingebunden; erwartet gemeinsam.sh und pruefen.sh). KIT-DATEI.
#
# Vertrag mit der Anwendung (in allen Anwendungen mit diesem Kit gleich, siehe ../README.md):
#   <APP> --datenbankstand   liest nur; je Datenbank eine Zeile
#                            DATENBANKSTAND|rolle|datenbank|zustand|eingespielt|offen|hinweis
#                            zustand: Neu | Aktuell | Migrierbar | Neuaufbau | Fremd | Geschuetzt | NichtLesbar
#                            Exitcode: 0 = startbereit (auch neu oder mit Migration), 3 = nur mit neu aufgebauter Datenbank (-DbNeu),
#                            4 = nicht startbar, -DbNeu hilft nicht bzw. ist verboten, 5 = keine Verbindung
# Er läuft mit der NEUEN Version, als Dienstbenutzer und mit der Umgebung des Dienstes, während die alte Version weiterläuft.

DB_LAGE=""            # neu | gleich | migration | neuaufbau
DB_ZEILEN=""          # Ausgabe von --datenbankstand (nur DATENBANKSTAND-Zeilen)

# db_mit_zustand <zustand>: Namen aus DB_ZEILEN, je Zeile einer
db_mit_zustand() { awk -F'|' -v z="$1" '$4 == z { print $3 }' <<<"$DB_ZEILEN"; }

# Welche Datenbanken legt -DbNeu beiseite? Mit einem Mandanten immer die Hauptdatenbank, mit mehreren nur die, die neu aufgebaut werden müssen.
dbneu_ziele() { if mandanten_aktiv; then db_mit_zustand Neuaufbau; else printf '%s\n' "$DB_NAME"; fi; }

# Große rote Warnung bei -DbNeu; mit mehreren Mandanten nennt sie jeden betroffenen beim Namen
dbneu_warnen() {   # [<zeilen davor> …]
    local -a text=("$@") namen=()
    if ! mandanten_aktiv; then
        text+=("-DbNeu: Die Datenbank $DB_NAME wird beiseitegelegt (umbenannt, nicht gelöscht),"
               "aber NICHT in die neue Version übernommen."
               "Nach dem Start sind in der Anwendung ALLE DATEN WEG – die Anwendung baut sie neu auf.")
    else
        mapfile -t namen < <(awk -F'|' '$4 == "Neuaufbau" { print "   • " $2 " (Datenbank " $3 ")" }' <<<"$DB_ZEILEN")
        text+=("-DbNeu: ${#namen[@]} Datenbank(en) werden beiseitegelegt (umbenannt, nicht gelöscht),"
               "aber NICHT in die neue Version übernommen. Betroffen sind diese Mandanten:"
               "${namen[@]}"
               "Nach dem Start sind dort ALLE DATEN WEG – die Anwendung baut sie neu auf. Alle anderen Mandanten behalten ihre Daten.")
    fi
    achtung "${text[@]}" "Zurück kommen die Daten nur mit dem Rückweg (deploy.ps1 -Zurueck)," "der vorige Version UND vorige Datenbank wieder einsetzt."
}

# app_werkzeug <quelle> <argumente …>: die NEUE Version einmal als Werkzeug starten – als Dienstbenutzer, mit der Umgebung des Dienstes.
#   <quelle> = entpackter Programmordner (nativ) bzw. Abbild (docker). Ändert selbst nichts; was die Argumente tun, entscheidet die App.
app_werkzeug() {
    local quelle="$1" kv; shift
    local -a args=()
    if [[ "$MODUS" == "docker" ]]; then
        # shellcheck disable=SC1090
        source "$PG_UMGEBUNG"
        args=(--rm --network "$DB_NETZ" --user "$(id -u "$DIENST"):$(id -g "$DIENST")" --read-only --tmpfs /tmp
              -v "$DATEN:$DATEN" -v "$LOGS:$LOGS" -v "$SICHERUNGEN:$SICHERUNGEN" --env-file "$UMGEBUNG")
        if mandanten_aktiv; then args+=(-v "$MANDANTEN_ORDNER:$MANDANTEN_ORDNER:ro"); fi
        while IFS= read -r kv; do args+=(-e "$kv"); done < <(umgebung_zeilen docker)
        args+=(-e "ConnectionStrings__$VERBINDUNG=Host=$DB_CONTAINER;Port=5432;Database=$DB_NAME;Username=$DIENST;Password=$POSTGRES_PASSWORD")
        timeout 900 docker run "${args[@]}" "$quelle" "$@"
    else
        args=(--quiet --wait --pipe --collect -p "User=$DIENST" -p "Group=$DIENST" -p "WorkingDirectory=$quelle" -p RuntimeMaxSec=900
              -p "EnvironmentFile=$UMGEBUNG" -E DOTNET_NOLOGO=1 -E "ASPNETCORE_URLS=http://127.0.0.1:0")
        while IFS= read -r kv; do args+=(-E "$kv"); done < <(umgebung_zeilen nativ)
        systemd-run "${args[@]}" "$quelle/$APP" "$@"
    fi
}

# db_planen <quelle> <db_neu 0|1>: was würde ein Start tun? Fehler über pruef_fehler.
db_planen() {
    local quelle="$1" db_neu="$2" ausgabe code rolle name zustand ein offen hinweis
    info "Prüflauf der neuen Version: Was würde ein Start mit den Datenbanken tun?"
    set +e; ausgabe=$(app_werkzeug "$quelle" --datenbankstand 2>&1); code=$?; set -e
    DB_ZEILEN=$(grep '^DATENBANKSTAND|' <<<"$ausgabe" || true)
    local migrierbar=0 neu=0
    while IFS='|' read -r _ rolle name zustand ein offen hinweis; do
        [[ -z "$rolle" ]] && continue
        printf '   %-12s %-28s %-12s %s\n' "$rolle" "$name" "$zustand" "$hinweis"
        case "$zustand" in
            Migrierbar) migrierbar=1 ;;
            Neu) neu=1 ;;
        esac
    done <<<"$DB_ZEILEN"

    case "$code" in
        0)  if (( migrierbar )); then DB_LAGE="migration"; ok "Datenbank: neue Migrationen – die Anwendung spielt sie beim Start ein (Sicherung vorher, Rückweg setzt sie zurück)"
            elif (( neu )); then DB_LAGE="neu"; ok "Datenbank: wird beim Start neu angelegt"
            else DB_LAGE="gleich"; ok "Datenbank passt zur neuen Version – keine Migration nötig"; fi
            (( db_neu )) && warn "-DbNeu ist hier NICHT nötig: Die Datenbank könnte übernommen werden." ;;
        3)  DB_LAGE="neuaufbau"
            if (( ! db_neu )); then
                dbneu_warnen "Die neue Version passt nicht zur Datenbank (Schema geändert, keine Migration)." \
                             "Ausrollen geht nur mit -DbNeu – und dann gilt:" ""
                pruef_fehler "Datenbank nur mit neu aufgebauter Datenbank ausrollbar –  .\\deploy\\server\\deploy.ps1 -DbNeu  (siehe Warnung oben)"
            fi ;;
        4)  pruef_fehler "Datenbank passt nicht und darf nicht neu aufgebaut werden (Zeilen oben: Fremd = jüngerer Stand als dieses Paket → Rückweg: deploy.ps1 -Zurueck; Geschuetzt = echte Daten, Anpassung per Skript)." ;;
        5)  pruef_fehler "Die neue Version erreicht PostgreSQL nicht (Hinweis oben; Verbindung in $UMGEBUNG, Container $DB_CONTAINER)." ;;
        *)  [[ -z "$DB_ZEILEN" ]] && tail -n 15 <<<"$ausgabe" | cut -c1-220 | sed 's/^/   /'
            deuten <<<"$ausgabe"
            pruef_fehler "Prüflauf der neuen Version scheitert (Exitcode $code) – so würde sie auch nicht starten." ;;
    esac
    if (( db_neu )); then
        if [[ -n "$(dbneu_ziele)" ]]; then dbneu_warnen; else warn "-DbNeu: Kein Mandant braucht eine neue Datenbank – alle behalten ihre Daten."; fi
    fi
}

# Bekannte Meldungen im Startlog bzw. in der Ausgabe → Ursache und nächster Schritt (Text auf stdin)
deuten() {
    local log; log=$(cat)
    local -a hinweise=()
    [[ "$log" =~ (address\ already\ in\ use|Failed\ to\ bind) ]] && hinweise+=("Port $PORT belegt → sudo ss -ltnp 'sport = :$PORT' (läuft noch ein alter Prozess?)")
    [[ "$log" =~ (Failed\ to\ connect|Connection\ refused|No\ such\ host|Name\ or\ service\ not\ known) ]] && hinweise+=("PostgreSQL nicht erreichbar → sudo docker ps -a | grep $DB_CONTAINER; sudo docker start $DB_CONTAINER")
    [[ "$log" == *"password authentication failed"* ]] && hinweise+=("Anmeldung an PostgreSQL abgelehnt → ConnectionStrings__$VERBINDUNG in $UMGEBUNG prüfen (postgresql.sh setzt sie)")
    [[ "$log" == *"ConnectionStrings:$VERBINDUNG"* || "$log" == *"ConnectionStrings__$VERBINDUNG"* ]] && hinweise+=("Verbindung fehlt oder ist unvollständig → $UMGEBUNG (postgresql.sh)")
    [[ "$log" =~ (Access\ to\ the\ path|Permission\ denied|UnauthorizedAccess) ]] && hinweise+=("Rechte → Besitzer von $DATEN, $LOGS, $SICHERUNGEN muss $DIENST sein (einrichten.sh)")
    [[ "$log" =~ (OutOfMemory|oom-kill|Killed) ]] && hinweise+=("Speicher knapp → free -m; andere Dienste prüfen")
    [[ "$log" == *"status=203/EXEC"* ]] && hinweise+=("Programm nicht ausführbar → Archiv beschädigt oder falsche Plattform (linux-x64)")
    [[ "$log" =~ (You\ must\ install\ or\ update\ .NET|framework\ was\ not\ found) ]] && hinweise+=("ASP.NET-Core-Runtime fehlt → Modus self-contained oder docker, oder Runtime installieren (dotnet-runtime.sh)")
    [[ "$log" == *"Unhandled exception"* ]] && hinweise+=("Absturz beim Start → erste Ausnahme im Log lesen")
    if (( ${#hinweise[@]} )); then
        for h in "${hinweise[@]}"; do warn "Ursache: $h"; done
    else
        grep -E '(FTL|ERR)\]|Exception|exited' <<<"$log" | tail -n 8 | cut -c1-220 | sed 's/^/   /' || true
    fi
}

# ---------- Sichern und Rückweg ----------
DB_SICHERUNGEN=""     # „db=pfad db=pfad …“ aus der Sicherung vor dem Update
DB_VORHER=""          # Datenbanken vor dem Lauf
db_sichern() {        # vor dem Umschalten: alle Datenbanken (pg_dump) und die Schlüsselordner
    local zeilen
    DB_VORHER=$(db_liste | tr '\n' ' ')
    zeilen=$("/usr/local/sbin/$DIENST-sicherung.sh" vor-update) || fehler "Sicherung fehlgeschlagen – nichts geändert."
    DB_SICHERUNGEN=$(grep '^DUMP|' <<<"$zeilen" | awk -F'|' '{ printf "%s=%s ", $2, $3 }')
    grep -E '^(DUMP|DATEI)\|' <<<"$zeilen" | awk -F'|' '{ print "   " $3 }'
    ok "gesichert (vor dem Update): ${DB_VORHER:-keine Datenbanken}"
}

# neu entstandene Datenbanken verwerfen (umbenennen): <vorher-liste> <anhang>
_db_neue_verwerfen() {
    local d ziel
    for d in $(db_liste); do
        if [[ " $1 " != *" $d "* ]]; then
            ziel=$(db_beiseitename "$d" "$2"); db_umbenennen "$d" "$ziel"; ok "neu angelegte Datenbank $d beiseitegelegt ($ziel)"
        fi
    done
}
# Datenbanken aus der Sicherung von vor dem Lauf: <sicherungen> <anhang> [<nur-diese>]
_db_aus_sicherung() {
    local paar d
    for paar in $1; do
        d="${paar%%=*}"
        if [[ -n "${3+x}" && " $3 " != *" $d "* ]]; then continue; fi
        if db_vorhanden "$d"; then db_umbenennen "$d" "$(db_beiseitename "$d" "$2")"; fi
        db_aus_dump "$d" "${paar#*=}" && ok "Datenbank $d aus der Sicherung ${paar#*=} zurückgesetzt"
    done
}

# db_zurueck <aenderung> <beiseite> <vorher-liste> <sicherungen> <migriert>: Datenbanken auf den Stand vor dem Lauf
#   <beiseite> = „db=name db=name …“ (frühere Kit-Fassungen: nur der Name der beiseitegelegten Hauptdatenbank)
#   <migriert> = Datenbanken, die derselbe Lauf mit -DbNeu nicht beiseitegelegt, sondern migriert hat
db_zurueck() {
    local aenderung="$1" beiseite="$2" vorher="$3" sicherungen="$4" migriert="${5:-}" d paar alt ziel kennung
    [[ -n "$beiseite" && "$beiseite" != *=* ]] && beiseite="$DB_NAME=$beiseite"
    kennung="verworfen_$(date +%Y%m%d_%H%M%S)"
    db_container_bereit || fehler "PostgreSQL-Container $DB_CONTAINER antwortet nicht – Datenbanken bitte von Hand aus $SICHERUNGEN zurücksichern."
    case "$aenderung" in
        keine) ok "Datenbanken unverändert – bleiben" ;;
        neu)   # -DbNeu: je Paar die neu angelegte Datenbank beiseite, die vorige zurück
            for paar in $beiseite; do
                d="${paar%%=*}"; alt="${paar#*=}"
                # Abbruch vor dem Umschalten: Die Datenbank wurde noch gar nicht umbenannt und darf nicht verschwinden
                if ! db_vorhanden "$alt"; then ok "Datenbank $d war noch nicht beiseitegelegt – bleibt"; continue; fi
                ziel=$(db_beiseitename "$d" "$kennung")
                if db_vorhanden "$d"; then db_umbenennen "$d" "$ziel"; fi
                db_umbenennen "$alt" "$d"
                ok "Datenbank $d: voriger Stand zurück (die neue liegt als $ziel bereit)"
            done
            _db_neue_verwerfen "$vorher" "$kennung"
            _db_aus_sicherung "$sicherungen" "$kennung" "$migriert" ;;
        migration)
            # neu entstandene Datenbanken verwerfen, vorhandene aus der Sicherung von vor dem Lauf
            _db_neue_verwerfen "$vorher" "$kennung"
            _db_aus_sicherung "$sicherungen" "$kennung" ;;
    esac
}
