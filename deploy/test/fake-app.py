#!/usr/bin/env python3
# Stellt die Anwendung im Test dar (Vertrag des Deploy-Kits, siehe server/README.md). Steuerdateien im Programmordner:
#   MIGRATIONEN  bekannte Migrationen, eine je Zeile     VERHALTEN  gut | absturz | haengt | spaet-absturz | neuaufbau
#   MANDANTEN    (optional) Kennungen, deren vorhandene Datenbank nicht zur Version passt: Zustand Neuaufbau, ein Start damit scheitert
# Mit Mandanten__Ordner gibt es je Datei <kennung>.json eine Datenbank <db>_<kennung> bzw. Mandant:Datenbank, sonst nur die aus der Verbindung.
# Datenbank: das lokale PostgreSQL der Simulation (psql über den Socket), Tabellen __EFMigrationsHistory und "Konten".
import glob, json, os, sys, subprocess, http.server, threading, time
ordner = os.path.dirname(os.path.abspath(__file__))
migrationen = [l.strip() for l in open(os.path.join(ordner, "MIGRATIONEN")) if l.strip()]
verhalten = open(os.path.join(ordner, "VERHALTEN")).read().strip()
verbindung = next(v for k, v in os.environ.items() if k.startswith("ConnectionStrings__"))
teile = dict(t.split("=", 1) for t in verbindung.split(";") if "=" in t)
haupt, benutzer = teile["Database"], teile["Username"]
unpassend = []
if os.path.exists(os.path.join(ordner, "MANDANTEN")):
    unpassend = open(os.path.join(ordner, "MANDANTEN")).read().split()
if os.environ.get("Mandanten__Ordner"):
    dbs = {}
    for datei in sorted(glob.glob(os.environ["Mandanten__Ordner"] + "/*.json")):
        kennung = os.path.basename(datei)[:-5]
        dbs[kennung] = json.load(open(datei)).get("Mandant", {}).get("Datenbank") or f"{haupt}_{kennung}"
else:
    dbs = {"anwendung": haupt}


def sql(datenbank, befehl):
    r = subprocess.run(["psql", "-h", "/var/run/postgresql", "-U", benutzer, "-d", datenbank, "-v", "ON_ERROR_STOP=1", "-tAc", befehl],
                       capture_output=True, text=True)
    if r.returncode:
        raise RuntimeError(r.stderr.strip())
    return r.stdout.strip()


def vorhanden(d):
    return sql("postgres", f"SELECT 1 FROM pg_database WHERE datname = '{d}'") == "1"


def eingespielt(d):
    if sql(d, "SELECT to_regclass('public.\"__EFMigrationsHistory\"') IS NOT NULL") != "t":
        return []
    return [z for z in sql(d, 'SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY 1').splitlines() if z]


def migrieren(d):
    if not vorhanden(d):
        sql("postgres", f'CREATE DATABASE "{d}"')
    sql(d, 'CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" ("MigrationId" text PRIMARY KEY, "ProductVersion" text)')
    sql(d, 'CREATE TABLE IF NOT EXISTS "Konten" ("Kennung" text PRIMARY KEY)')
    for m in migrationen:
        sql(d, f"INSERT INTO \"__EFMigrationsHistory\" VALUES ('{m}', '11.0.0') ON CONFLICT DO NOTHING")


def stand(rolle, db):
    if verhalten == "neuaufbau":
        print(f"DATENBANKSTAND|{rolle}|{db}|Neuaufbau|1|0|Schema geändert, keine Migration"); return 3
    if not vorhanden(db):
        print(f"DATENBANKSTAND|{rolle}|{db}|Neu|0|{len(migrationen)}|fehlt"); return 0
    ist = eingespielt(db)
    fremd = [m for m in ist if m not in migrationen]
    offen = [m for m in migrationen if m not in ist]
    if not ist:
        print(f"DATENBANKSTAND|{rolle}|{db}|Neu|0|{len(offen)}|leer"); return 0
    if rolle in unpassend:
        print(f"DATENBANKSTAND|{rolle}|{db}|Neuaufbau|1|0|Schema geändert, keine Migration"); return 3
    if fremd:
        print(f"DATENBANKSTAND|{rolle}|{db}|Fremd|{len(ist)}|{len(offen)}|kennt {','.join(fremd)}"); return 4
    print(f"DATENBANKSTAND|{rolle}|{db}|{'Migrierbar' if offen else 'Aktuell'}|{len(ist)}|{len(offen)}|"); return 0


if sys.argv[1:2] == ["--datenbankstand"]:
    sys.exit(max(stand(r, d) for r, d in dbs.items()))
if sys.argv[1:2] == ["--zugangslink"]:
    print("http://sim/zugang?" + " ".join(sys.argv[2:])); sys.exit(0)

print("[10:00:00 INF] Starte Anwendung (Test)", flush=True)
if verhalten == "absturz":
    print("Unhandled exception. System.InvalidOperationException: Testabsturz", flush=True); sys.exit(134)
for rolle, db in dbs.items():
    if vorhanden(db):
        fremd = [m for m in eingespielt(db) if m not in migrationen]
        if fremd or (rolle in unpassend and eingespielt(db)):
            print(f"[10:00:01 FTL] Unhandled exception: Datenbank {db} passt nicht {fremd}", flush=True); sys.exit(1)
    migrieren(db)
if verhalten == "haengt":
    time.sleep(3600)
port = int(os.environ["ASPNETCORE_URLS"].rsplit(":", 1)[1])
pfad = os.environ.get("PathBase", "")


class H(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        ok = self.path == pfad + "/gesund"
        self.send_response(200 if ok else 404); self.end_headers(); self.wfile.write(b"ok" if ok else b"")

    def log_message(self, *a):
        pass


if verhalten == "spaet-absturz":
    threading.Timer(4, lambda: (print("[10:00:05 FTL] Hosting failed to start", flush=True), os._exit(1))).start()
print("[10:00:02 INF] Application started.", flush=True)
http.server.HTTPServer(("127.0.0.1", port), H).serve_forever()
