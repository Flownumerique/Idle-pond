using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La fiche du héros, en tête du tiroir « Toi » (maquette du 2026-10-07, révision 2) : sa
    /// vignette, ce que rester lui a déjà gagné, et quatre chiffres en grille.
    ///
    /// Elle remplace l'ancien panneau de contenance : le mana et sa jauge vivent dans la
    /// `Barre`. La tuile « Par toucher » dit ce que le héros prend quand on touche la mare
    /// (spec du 2026-10-11) : depuis, il ne capte plus rien de lui-même.
    ///
    /// « Rester t'a gagné » est l'acquis de séjour : la part que la contenance prendra à la
    /// renaissance (`Contenance = ContenanceMana × (1 + AcquisDeSejour)`). Une valeur, pas
    /// une jauge : l'acquis n'a pas de plafond à montrer.
    /// </summary>
    public sealed class FicheDuHeros
    {
        readonly VisualElement racine;
        readonly Func<Scene.CatalogueDArt> catalogue;
        readonly Icone icone;
        readonly VisualElement portrait;
        string portraitPose;
        readonly Label libelle;
        readonly Label sejour;
        readonly Label captation;
        readonly Label contenance;
        readonly Label parToucher;
        readonly Label sejourParToucher;
        readonly Label retours;
        readonly Label bloque;

        // « Ce que tu sais » : une ligne par nœud de l'arbre de technique, créée une fois et
        // montrée quand le nœud est appris ; puis ce qu'il reste à faire pour le suivant.
        readonly List<(NoeudTechnique Noeud, VisualElement Ligne)> savoirs = new List<(NoeudTechnique, VisualElement)>();
        readonly Label savoirProchain;
        readonly ExplicationsDuHeros explications;
        readonly HistoriqueDesVies historique;

        /// `catalogue` : le catalogue d'art de la scène, d'où vient son portrait (ticket #20) :
        /// le corps du stade qu'il a dans la mare, ses marques et leur teinte. Sans dessin (un
        /// test d'interface seul), la vignette garde l'icône.
        public FicheDuHeros(VisualElement racine, Func<Scene.CatalogueDArt> catalogue = null)
        {
            this.racine = racine;
            this.catalogue = catalogue;

            var tete = Elements.Conteneur("fiche-tete");
            var vignette = Elements.Conteneur("vignette vignette-heros");
            icone = new Icone(Icones.TOI);
            vignette.Add(icone);
            portrait = Elements.Conteneur("portrait-du-heros", "portrait-du-heros");
            Elements.Montrer(portrait, false);
            vignette.Add(portrait);
            tete.Add(vignette);
            var noms = Elements.Conteneur("fiche-noms");
            noms.Add(Elements.Texte("titre lg", E.HEROS));
            libelle = Elements.Texte("doux sm", "", "heros-libelle");
            noms.Add(libelle);
            tete.Add(noms);
            racine.Add(tete);

            var carte = Elements.Conteneur("carte");
            var ligne = Elements.Conteneur("rangee entre");
            ligne.Add(Elements.Texte("doux sm", E.GAIN_DU_SEJOUR));
            sejour = Elements.Texte("chiffre mana base");
            ligne.Add(sejour);
            carte.Add(ligne);
            racine.Add(carte);

            var grille = Elements.Conteneur("grille");
            captation = Tuile(grille, E.FICHE_CAPTATION);
            contenance = Tuile(grille, E.FICHE_CONTENANCE);
            parToucher = Tuile(grille, E.FICHE_PAR_TOUCHER);
            sejourParToucher = Elements.Texte("doux xs");
            parToucher.parent.Add(sejourParToucher);
            retours = Tuile(grille, E.FICHE_RETOURS);
            racine.Add(grille);

            // Ce que la tuile « Ce que tu peux porter » veut dire (ticket #23) : sans cela, 8 k à
            // côté d'un solde de 35 se lisait comme un second compteur.
            racine.Add(Elements.Texte("doux sm fiche-contenance-detail", E.FICHE_CONTENANCE_DETAIL, "fiche-contenance-detail"));
            bloque = Elements.Texte("doux base contenance-bloque", E.PLUS_DE_QUOI_PORTER);
            racine.Add(bloque);
            // Ticket #47 : le détail du toucher et de la capacité, replié, pour qui sait compter.
            explications = new ExplicationsDuHeros(racine);
            // Ticket #45 : les vies précédentes, et celle-ci à côté.
            historique = new HistoriqueDesVies(racine);

            var savoir = Elements.Conteneur("carte", "savoir");
            savoir.Add(Elements.Texte("titre doux base", E.SAVOIR_TITRE));
            foreach (var noeud in NoeudsTechnique.Tous)
            {
                var texte = Textes.DuNoeud(noeud.Id);
                var ligneDeSavoir = Elements.Conteneur("savoir-ligne", "savoir-" + noeud.Id);
                ligneDeSavoir.Add(Elements.Texte("base", texte.Nom));
                ligneDeSavoir.Add(Elements.Texte("tu xs", texte.Effet));
                Elements.Montrer(ligneDeSavoir, false);
                savoir.Add(ligneDeSavoir);
                savoirs.Add((noeud, ligneDeSavoir));
            }
            savoirProchain = Elements.Texte("doux xs savoir-prochain", "", "savoir-prochain");
            savoir.Add(savoirProchain);
            racine.Add(savoir);
        }

        static Label Tuile(VisualElement grille, string nom)
        {
            var tuile = Elements.Conteneur("tuile");
            tuile.Add(Elements.Texte("doux xs", nom));
            var valeur = Elements.Texte("chiffre lg");
            tuile.Add(valeur);
            grille.Add(tuile);
            return valeur;
        }

        /// Le corps du stade actuel, au repos (sa première image de nage), et par-dessus une
        /// marque par assise traversée, comme dans la mare. Reposé seulement quand le stade,
        /// les assises ou le catalogue changent.
        void PoserLePortrait(EtatJeu etat)
        {
            var art = catalogue?.Invoke();
            var stade = Scene.Gabarits.StadeDuNiveau(etat.Cycle.NiveauDuHeros);
            var couches = etat.Permanent.Couches ?? Array.Empty<string>();
            var corps = art != null ? art.CorpsDe(stade, 0) : null;
            var clef = corps == null ? "" : stade + "|" + string.Join(",", couches);
            if (clef == portraitPose) return;
            portraitPose = clef;

            portrait.Clear();
            Elements.Montrer(portrait, corps != null);
            Elements.Montrer(icone, corps == null);
            if (corps == null) return;

            Calque(portrait, corps, Scene.HerosEnPixels.TeinteDuCorps(couches));
            foreach (var assise in couches)
            {
                var marque = art.MarqueDe(assise, stade);
                if (marque == null) continue;
                var calque = Elements.Conteneur("portrait-du-heros-marque");
                Calque(calque, marque, UnityEngine.Color.white);
                portrait.Add(calque);
            }
        }

        static void Calque(VisualElement element, UnityEngine.Sprite sprite, UnityEngine.Color teinte)
        {
            element.style.backgroundImage = new StyleBackground(sprite);
            element.style.unityBackgroundImageTintColor = teinte;
        }

        public void Rafraichir(EtatJeu etat)
        {
            PoserLePortrait(etat);
            var plein = Economie.EstSature(etat);
            Elements.Poser(libelle, Format.LibelleDuHeros(etat.Cycle.NiveauDuHeros));
            var acquis = (int)Math.Round(etat.Cycle.AcquisDeSejour * 100, MidpointRounding.AwayFromZero);
            Elements.Poser(sejour, Format.Remplir(E.POURCENT_DE_CONTENANCE, acquis));
            // Saturé, on ne capte plus rien : le débit dit zéro, comme la barre du haut.
            Elements.Poser(captation, Format.Remplir(E.DEBIT, plein ? "0" : Format.Montant(Economie.ProductionTotaleParSeconde(etat))));
            Elements.Poser(contenance, Format.Montant(Economie.Contenance(etat)));
            Elements.Poser(parToucher, Format.Remplir(E.GAIN_DU_TOUCHER, Format.Montant(Economie.ValeurDuToucher(etat))));
            Elements.Poser(sejourParToucher, Format.Remplir(E.SEJOUR_PAR_TOUCHER, Format.Secondes(Economie.SejourDuToucher(etat))));
            Elements.Poser(retours, etat.Permanent.NombreDeRenaissances.ToString(CultureInfo.InvariantCulture));
            Elements.Marquer(racine, "eau-trouble", Economie.EauTroublee(etat));
            Elements.Montrer(bloque, Economie.EstBloque(etat));
            explications.Rafraichir(etat);
            historique.Rafraichir(etat);

            var appris = 0;
            foreach (var (noeud, ligneDeSavoir) in savoirs)
            {
                var su = etat.Permanent.NoeudsTechnique.Contains(noeud.Id);
                Elements.Montrer(ligneDeSavoir, su);
                if (su) appris += 1;
            }
            var reste = Technique.ResteAvantLeProchainNoeud(etat, BrancheTechnique.Recrutement);
            Elements.Montrer(savoirProchain, reste.HasValue || appris == 0);
            if (reste.HasValue && reste.Value > 0)
            {
                var combien = (int)Math.Ceiling(reste.Value);
                Elements.Poser(savoirProchain, combien == 1 ? E.SAVOIR_PROCHAIN_UN : Format.Remplir(E.SAVOIR_PROCHAIN, combien));
            }
            else if (appris == 0) Elements.Poser(savoirProchain, E.SAVOIR_RIEN_ENCORE);
            else Elements.Montrer(savoirProchain, false);
        }
    }
}
