using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using B = IdlePond.Noyau.Donnees.TextesDeLaBoucle.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Les gestes d'une cavité ; l'interface les branche sur la partie.
    public sealed class GestesDeFouille
    {
        public Action<string> Travailler;
        public Action<string, string> Commencer;
        public Action<string> Arreter;
        public Action<string> Ensuite;
    }

    /// <summary>
    /// La fiche d'une cavité à fouiller (étape 2, 2026-12-27), dans la carte de son lieu. Elle dit où en
    /// est la fouille, ce qu'elle coûte et ce qu'elle rendra, puis porte ses gestes : payer un rang de
    /// travaux, fouiller ou arrêter, et selon ce que le joueur sait, choisir la suivante ou une seule
    /// tribu. Aucune règle : `PhrasesDeLaBoucle.Lire` et le noyau tranchent.
    /// </summary>
    public sealed class FicheDeFouille
    {
        public readonly VisualElement Racine;
        readonly CaviteAFouiller cavite;
        readonly Label etiquette, indice, garde, cout, temps, travaux, refus, ensuite;
        readonly VisualElement rail, remplissage, fouiller, versLaSuite, tribus;
        readonly Label libelle;
        readonly BoutonDAchat payer;
        readonly List<(Espece Tribu, VisualElement Bouton)> seules = new List<(Espece, VisualElement)>();
        bool enCours, possible;

        public FicheDeFouille(CaviteAFouiller cavite, GestesDeFouille gestes)
        {
            this.cavite = cavite;
            var id = cavite.Id;
            Racine = Elements.Conteneur("tuile fiche-de-cavite", "fiche-de-fouille-" + id);
            var tete = Elements.Conteneur("rangee entre cavite-tete");
            tete.Add(Elements.Texte("titre base cavite-nom", TextesDeLaBoucle.CAVITES[id].Nom));
            etiquette = Elements.Texte("sm carte-de-lieu-etat", "", "fouille-etat-" + id);
            tete.Add(etiquette);
            Racine.Add(tete);
            indice = Ligne("doux sm");
            garde = Ligne("sm");
            cout = Ligne("doux sm");
            rail = Elements.Conteneur("rail-de-seuil", "fouille-rail-" + id);
            remplissage = Elements.Conteneur("rail-de-seuil-remplissage");
            rail.Add(remplissage);
            Racine.Add(rail);
            temps = Ligne("sm");

            var achat = Elements.Conteneur("ligne-d-achat cavite-achat");
            var infos = Elements.Conteneur("ligne-d-achat-infos");
            travaux = Elements.Texte("doux sm");
            infos.Add(travaux);
            payer = new BoutonDAchat("bouton-compact", B.CAVITE_TRAVAILLER, () => gestes?.Travailler?.Invoke(id));
            payer.Racine.name = "travailler-" + id;
            payer.Cout.AddToClassList("cavite-prix");
            infos.Add(payer.Cout);
            payer.PoserLaRaisonDans(infos);
            achat.Add(infos);
            achat.Add(payer.Racine);
            Racine.Add(achat);

            fouiller = Bouton("bouton cavite-fouiller", "fouiller-" + id, "", () =>
            {
                if (enCours) gestes?.Arreter?.Invoke(id);
                else if (possible) gestes?.Commencer?.Invoke(id, null);
            }, out libelle);
            refus = Ligne("doux xs");
            tribus = Elements.Conteneur("carte-de-lieu-liens rangee-espece-liens");
            foreach (var tribu in Especes.DeLAssise(cavite.Lieu))
            {
                var elle = tribu.Id;
                var lien = Elements.Conteneur("lien", "fouiller-" + id + "-" + elle);
                lien.Add(Elements.Texte("sm", Format.Remplir(B.CAVITE_SEULE, Format.NomDeLEspece(elle))));
                lien.AddManipulator(new Clic(() => gestes?.Commencer?.Invoke(id, elle)));
                tribus.Add(lien);
                seules.Add((tribu, lien));
            }
            Racine.Add(tribus);
            versLaSuite = Bouton("lien", "ensuite-" + id, B.CAVITE_ENSUITE, () => gestes?.Ensuite?.Invoke(id), out ensuite);
            Elements.Montrer(Racine, false);
        }

        Label Ligne(string classes)
        {
            var ligne = Elements.Texte(classes);
            Racine.Add(ligne);
            return ligne;
        }

        VisualElement Bouton(string classes, string nom, string texte, Action geste, out Label libelle)
        {
            var bouton = Elements.Conteneur(classes, nom);
            libelle = Elements.Texte("base", texte);
            bouton.Add(libelle);
            bouton.AddManipulator(new Clic(geste));
            Racine.Add(bouton);
            return bouton;
        }

        static void Dire(Label ligne, string texte)
        {
            Elements.Montrer(ligne, texte != null);
            if (texte != null) Elements.Poser(ligne, texte);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var lue = PhrasesDeLaBoucle.Lire(etat, cavite);
            Elements.Montrer(Racine, lue != null);
            if (lue == null) return;
            enCours = lue.EnCours;
            possible = lue.Geste != null && lue.Refus == null;
            Elements.Poser(etiquette, lue.Etat);
            Dire(indice, lue.Indice);
            Dire(garde, lue.Garde);
            Dire(cout, lue.Cout);
            Dire(temps, lue.Temps);
            Dire(travaux, lue.Travaux);
            Elements.Montrer(rail, lue.Geste != null && (lue.Part > 0 || lue.EnCours));
            Elements.RegleLaLargeur(remplissage, lue.Part);

            Elements.Montrer(payer.Racine, lue.TravauxOuverts);
            Elements.Montrer(payer.Cout, lue.TravauxOuverts);
            if (lue.TravauxOuverts)
            {
                var prix = Fouilles.PrixDuRang(etat, cavite);
                Elements.Poser(payer.Cout, Format.Cout(prix));
                payer.Expliquer(Disponibilites.EnMana(etat, prix));
            }
            else Elements.Montrer(payer.Raison, false);

            Elements.Montrer(fouiller, lue.Geste != null);
            if (lue.Geste != null) Elements.Poser(libelle, lue.Geste);
            Elements.Marquer(fouiller, "inactif", !enCours && !possible);
            // « Sans travaux » est déjà dit par la ligne du temps.
            Dire(refus, lue.Refus == lue.Temps ? null : lue.Refus);

            var parUneSeule = lue.Geste != null && !enCours && BoucleDesReliques.Sait(etat, RegleDeSavoir.UneSeuleTribuFouille);
            Elements.Montrer(tribus, parUneSeule);
            if (parUneSeule)
                foreach (var (tribu, bouton) in seules)
                    Elements.Montrer(bouton, Fouilles.Raison(etat, cavite, tribu.Id) == Fouilles.Refus.Aucun);

            var habitude = lue.Geste != null && !enCours && BoucleDesReliques.Habitude(etat, BoucleDesReliques.RENTRER_A_L_HEURE);
            Elements.Montrer(versLaSuite, habitude);
            if (habitude) Elements.Poser(ensuite, BoucleDesReliques.DeLaVie(etat).Suivante == cavite.Id ? B.CAVITE_ENSUITE_CHOISIE : B.CAVITE_ENSUITE);
        }
    }
}
