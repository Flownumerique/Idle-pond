"""IdlePond — servir le prototype WebGL au téléphone, et recevoir ses relevés (2026-12-02).

    python outils/servir.py                       # Build/webgl/ sur le port 8080
    python outils/servir.py --port 8081 --dossier Build/webgl

Remplace `python -m http.server` : sert les fichiers de la même façon (mêmes types, mêmes
en-têtes — la décompression de secours du build fait marcher les .unityweb), et accepte
`POST /releve`, le relevé que le bouton « Envoyer le relevé » envoie. Chaque relevé est rangé
dans Logs/releves/releve-AAAAMMJJ-HHMMSS.json ; `outils/lire_releve.py` le résume.

Python standard seulement. Le PC doit rester allumé et sur le même Wi-Fi que le téléphone.
"""
import argparse
import functools
import json
import os
import socket
import sys
from datetime import datetime
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer

RACINE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOSSIER_DES_RELEVES = os.path.join(RACINE, "Logs", "releves")
TAILLE_MAXIMALE = 50 * 1024 * 1024


def chemin_libre(dossier, maintenant=None):
    """releve-AAAAMMJJ-HHMMSS.json, suffixé -2, -3… si le nom est déjà pris."""
    base = "releve-" + (maintenant or datetime.now()).strftime("%Y%m%d-%H%M%S")
    chemin = os.path.join(dossier, base + ".json")
    n = 2
    while os.path.exists(chemin):
        chemin = os.path.join(dossier, f"{base}-{n}.json")
        n += 1
    return chemin


def en_tetes(chemin):
    """Les en-têtes d'un fichier compressé du build (gzip, nommé .unityweb).

    Dits au navigateur, il décompresse lui-même, vite ; sans eux, le jeu se décompresse en
    JavaScript (la décompression de secours), ce qui est lent sur un téléphone.
    """
    if not chemin.endswith(".unityweb"):
        return {}
    if chemin.endswith(".wasm.unityweb"):
        type_ = "application/wasm"
    elif chemin.endswith(".js.unityweb"):
        type_ = "application/javascript"
    else:
        type_ = "application/octet-stream"
    return {"Content-Encoding": "gzip", "Content-Type": type_}


class Gestionnaire(SimpleHTTPRequestHandler):
    def guess_type(self, path):
        return en_tetes(str(path)).get("Content-Type") or super().guess_type(path)

    def end_headers(self):
        if "Content-Encoding" in en_tetes(self.path.split("?")[0]):
            self.send_header("Content-Encoding", "gzip")
        super().end_headers()

    def do_POST(self):
        if self.path.split("?")[0].rstrip("/") != "/releve":
            self.send_error(404, "Seul /releve reçoit.")
            return
        try:
            longueur = int(self.headers.get("Content-Length") or 0)
        except ValueError:
            longueur = -1
        if longueur < 0 or longueur > TAILLE_MAXIMALE:
            self.send_error(413, "Relevé trop gros (50 Mo au plus).")
            return
        corps = self.rfile.read(longueur)
        try:
            json.loads(corps.decode("utf-8"))
        except (UnicodeDecodeError, json.JSONDecodeError):
            self.send_error(400, "Ce n'est pas un relevé JSON.")
            return
        os.makedirs(DOSSIER_DES_RELEVES, exist_ok=True)
        chemin = chemin_libre(DOSSIER_DES_RELEVES)
        with open(chemin, "wb") as f:
            f.write(corps)
        # Répondre d'abord : un affichage raté ne doit pas faire croire au téléphone que
        # l'envoi a échoué (il téléchargerait le relevé pour rien).
        reponse = json.dumps({"fichier": os.path.basename(chemin)}).encode("utf-8")
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(reponse)))
        self.end_headers()
        self.wfile.write(reponse)
        print(f"Relevé reçu : {chemin}  →  python outils/lire_releve.py", flush=True)


def adresses_du_pc():
    """Les IPv4 du PC sur le réseau local, à ouvrir sur le téléphone."""
    adresses = set()
    try:
        for info in socket.getaddrinfo(socket.gethostname(), None, socket.AF_INET):
            adresses.add(info[4][0])
    except socket.gaierror:
        pass
    try:
        with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as s:
            s.connect(("192.0.2.1", 9))  # aucun paquet ne part : on demande seulement la route
            adresses.add(s.getsockname()[0])
    except OSError:
        pass
    return sorted(a for a in adresses if not a.startswith("127."))


def main():
    arguments = argparse.ArgumentParser(description="Servir IdlePond en WebGL et recevoir les relevés.")
    arguments.add_argument("--port", type=int, default=8080)
    arguments.add_argument("--dossier", default=os.path.join(RACINE, "Build", "webgl"))
    args = arguments.parse_args()
    # La console de Windows n'est pas toujours en UTF-8 : un caractère qu'elle ne sait pas
    # écrire ne doit pas arrêter le serveur.
    for flux in (sys.stdout, sys.stderr):
        try:
            flux.reconfigure(encoding="utf-8", errors="replace")
        except (AttributeError, ValueError):
            pass
    if not os.path.isfile(os.path.join(args.dossier, "index.html")):
        raise SystemExit(f"Pas de build dans {args.dossier} : lance d'abord outils/unity.sh build webgl.")
    serveur = ThreadingHTTPServer(("0.0.0.0", args.port), functools.partial(Gestionnaire, directory=args.dossier))
    print(f"IdlePond servi depuis {args.dossier}. Sur le téléphone, même Wi-Fi :", flush=True)
    for adresse in adresses_du_pc():
        print(f"  http://{adresse}:{args.port}", flush=True)
    print(f"Relevés reçus dans {DOSSIER_DES_RELEVES}. Ctrl+C pour arrêter.", flush=True)
    try:
        serveur.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
