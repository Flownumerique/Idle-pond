# Recette J1 sur iPhone : mode d'emploi

Une page. But : dérouler la grille ([RECETTE-WEBGL](../RECETTE-WEBGL.md), lignes 1 à 81), iPhone Safari d'abord, et finir avec un rapport qui dit quels tickets fermer.

## 1. Servir le build (sur le PC)

1. Le PC et l'iPhone sont sur le même Wi-Fi. Le build de `main` est dans `Build/webgl/` (sinon : `bash outils/publier-webgl.sh --sans-envoi`). Noter le SHA : `git log -1 --format=%H`.
2. Terminal 1, le jeu : `python outils/servir.py` (port 8080). Il affiche les adresses `http://<IP>:8080`.
3. Terminal 2, la grille et les parties : `python outils/servir.py --port 8081 --dossier outils/recette`.
4. Le PC reste allumé pendant toute la recette.

## 2. Ouvrir sur l'iPhone

- Jeu : Safari, `http://<IP>:8080`. Réglages ▸ À propos doit afficher le SHA noté (ligne 1).
- Grille : un autre onglet, `http://<IP>:8081/grille.html`. Choisir l'appareil « iPhone Safari », cocher « Matériel réel (R) seulement » pour commencer par ce que seul l'iPhone peut dire.
- Utiliser un **profil dédié** : Réglages iOS ▸ Safari ▸ navigation privée n'est pas fiable pour la sauvegarde (ligne 8), donc le plus simple est d'effacer les données du site entre deux parties (Safari ▸ Réglages du site, ou Réglages ▸ Safari ▸ Avancé ▸ Données de sites web). Jamais sur la partie personnelle.

## 3. Charger une partie de recette

Les parties sont dans `outils/recette/parties/` (liste et lignes servies : `parties-de-recette.md`). Chaque ligne de la grille dit quelle partie charger (bouton « Partie : … » qui copie le code).

1. Dans la grille, toucher le bouton de la partie : le code est copié. Si Safari refuse la copie (page non sécurisée), le code est sélectionné dans la zone de texte : toucher, Copier.
2. Dans le jeu : Réglages ▸ Jeu ▸ **Reprendre une partie**, coller le code, « Lire ce code » (il dit ce qu'il contient), puis « Remplacer ma partie ». La partie en cours est remplacée ; une copie est gardée à côté de la sauvegarde.
3. Autre voie, ligne 51 : le même état en fichier `<partie>.json`, ouvert par Réglages ▸ Jeu ▸ **Ouvrir un fichier** (iPhone : via Fichiers, après l'avoir enregistré depuis `http://<IP>:8081/parties/<partie>.json`).

Partie neuve : `neuve`, ou simplement effacer les données du site. Ligne 20 : coller `code-altere.txt` (refus attendu, partie inchangée). Lignes 18 et 71 : pas de partie fournie (voir `parties-de-recette.md`, un ancien code d'un vieux build ne se fabrique pas honnêtement).

Pour revoir le fond et le générique (J2) : `fond`, `dons-6-faits`, `dons-7-faits` (le prochain don ouvre le générique), `dons-8-generique`.

## 4. Remplir le rapport

1. Générer le rapport daté (une fois) : `python outils/recette/rapport.py modele -o docs/recette/rapport-AAAA-MM-JJ.md` (SHA du dépôt par défaut, ou `--sha`).
2. Au fil de l'eau, soit dans la grille (OK / KO / Non testé, un bouton « Copier le rapport » en fin), soit directement dans le fichier : colonne **Résultat** = `PASS`, `FAIL` ou `non testé`, colonne Remarque pour le détail. Vide = non joué. Renseigner l'appareil et l'OS de chaque section.
3. Ordre : section iPhone Safari, puis PC Chromium, puis iPad Safari. Une ligne R ne se passe pas à l'émulation.

## 5. Trier les tickets

`python outils/recette/rapport.py tickets docs/recette/rapport-AAAA-MM-JJ.md` donne trois listes : **à fermer** (toutes les lignes du ticket passées, au matériel réel quand c'est requis), **à corriger** (une ligne en FAIL, avec sa remarque) et **en attente**. Objectif J1 : au moins 15 tickets fermés. Ne fermer qu'après lecture de la liste, jamais un ticket dont une ligne reste non testée.

Dépannage : si l'iPhone n'atteint pas le PC, vérifier le pare-feu Windows (Python autorisé en réseau privé) et que les deux sont sur le même sous-réseau.
