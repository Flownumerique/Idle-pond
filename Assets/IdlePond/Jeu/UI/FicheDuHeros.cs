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
        readonly VisualElement tete;
        readonly PortraitDuHeros dessin;
        readonly MarquesDuHeros marques;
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
        // E (#164) : l'organisme qui pousse, au-dessus de la liste.
        readonly ConnaissancesQuiPoussent organisme;
        readonly Dictionary<string, Label> effetsDesSavoirs = new Dictionary<string, Label>();
        // D (#164) : la pause générale, montrée dès qu'un verbe agit seul.
        readonly VisualElement pause;
        readonly Label libelleDeLaPause;
        readonly Label enPause;
        bool estEnPause;
        readonly ExplicationsDuHeros explications;
        readonly HistoriqueDesVies historique;

        /// `catalogue` : le catalogue d'art de la scène, d'où vient son portrait (ticket #20) :
        /// le corps du stade qu'il a dans la mare, ses marques et leur teinte. Sans dessin (un
        /// test d'interface seul), la vignette garde l'icône.
        public FicheDuHeros(VisualElement racine, Func<Scene.CatalogueDArt> catalogue = null, Func<bool> mouvementReduit = null,
            Action<bool> mettreEnPause = null)
        {
            this.racine = racine;
            this.catalogue = catalogue;

            tete = Elements.Conteneur("fiche-tete");
            var vignette = Elements.Conteneur("vignette vignette-heros", "vignette-heros");
            icone = new Icone(Icones.TOI);
            vignette.Add(icone);
            portrait = Elements.Conteneur("portrait-du-heros", "portrait-du-heros");
            Elements.Montrer(portrait, false);
            vignette.Add(portrait);
            dessin = new PortraitDuHeros(portrait, catalogue, mouvementReduit, id => marques.Choisir(id));
            tete.Add(vignette);
            var noms = Elements.Conteneur("fiche-noms");
            noms.Add(Elements.Texte("titre lg", E.HEROS));
            libelle = Elements.Texte("doux sm", "", "heros-libelle");
            noms.Add(libelle);
            tete.Add(noms);
            racine.Add(tete);
            // Ticket #20 : les marques des lieux, nommées, sous le portrait et ses points.
            marques = new MarquesDuHeros(racine, id => dessin.Choisir(id));

            var carte = Elements.Conteneur("carte fiche-sejour");
            var ligne = Elements.Conteneur("rangee entre");
            ligne.Add(Elements.Texte("doux sm", E.GAIN_DU_SEJOUR));
            sejour = Elements.Texte("chiffre mana base");
            ligne.Add(sejour);
            carte.Add(ligne);
            racine.Add(carte);
            // Capacité éteinte (2026-12-21) : ni gain du séjour, ni capacité, ni séjour par toucher.
            Elements.Montrer(carte, Constantes.CONTENANCE_ACTIVE);

            var grille = Elements.Conteneur("grille");
            captation = Tuile(grille, E.FICHE_CAPTATION, "mana");
            contenance = Tuile(grille, E.FICHE_CONTENANCE);
            parToucher = Tuile(grille, E.FICHE_PAR_TOUCHER, "mana");
            sejourParToucher = Elements.Texte("doux xs");
            parToucher.parent.Add(sejourParToucher);
            Elements.Montrer(contenance.parent, Constantes.CONTENANCE_ACTIVE);
            Elements.Montrer(sejourParToucher, Constantes.CONTENANCE_ACTIVE);
            retours = Tuile(grille, E.FICHE_RETOURS, "souffle");
            racine.Add(grille);

            // Ce que la tuile « Ce que tu peux porter » veut dire (ticket #23) : sans cela, 8 k à
            // côté d'un solde de 35 se lisait comme un second compteur.
            var detail = Elements.Texte("doux sm fiche-contenance-detail", E.FICHE_CONTENANCE_DETAIL, "fiche-contenance-detail");
            Elements.Montrer(detail, Constantes.CONTENANCE_ACTIVE);
            racine.Add(detail);
            bloque = Elements.Texte("doux base contenance-bloque", E.PLUS_DE_QUOI_PORTER);
            racine.Add(bloque);
            // Ticket #47 : le détail du toucher et de la capacité, replié, pour qui sait compter.
            explications = new ExplicationsDuHeros(racine);
            // Ticket #45 : les vies précédentes, et celle-ci à côté.
            historique = new HistoriqueDesVies(racine);

            var savoir = Elements.Conteneur("carte", "savoir");
            savoir.Add(Elements.Texte("titre doux base", E.SAVOIR_TITRE));
            organisme = new ConnaissancesQuiPoussent(savoir, mouvementReduit);
            foreach (var noeud in NoeudsTechnique.Tous)
            {
                var texte = Textes.DuNoeud(noeud.Id);
                var ligneDeSavoir = Elements.Conteneur("savoir-ligne", "savoir-" + noeud.Id);
                ligneDeSavoir.Add(Elements.Texte("base", texte.Nom));
                var effet = Elements.Texte("tu xs", texte.Effet);
                effetsDesSavoirs[noeud.Id] = effet;
                ligneDeSavoir.Add(effet);
                Elements.Montrer(ligneDeSavoir, false);
                savoir.Add(ligneDeSavoir);
                savoirs.Add((noeud, ligneDeSavoir));
            }
            savoirProchain = Elements.Texte("doux xs savoir-prochain", "", "savoir-prochain");
            savoir.Add(savoirProchain);
            enPause = Elements.Texte("doux xs", E.AUTOMATISMES_EN_PAUSE, "automatismes-en-pause");
            savoir.Add(enPause);
            pause = Elements.Conteneur("bouton", "automatismes-pause");
            libelleDeLaPause = Elements.Texte("base", E.AUTOMATISMES_PAUSE);
            pause.Add(libelleDeLaPause);
            pause.AddManipulator(new Clic(() => mettreEnPause?.Invoke(!estEnPause)));
            savoir.Add(pause);
            racine.Add(savoir);
        }

        static Label Tuile(VisualElement grille, string nom, string couleur = "")
        {
            var tuile = Elements.Conteneur("tuile");
            tuile.Add(Elements.Texte("doux xs", nom));
            var valeur = Elements.Texte(("chiffre lg " + couleur).Trim());
            tuile.Add(valeur);
            grille.Add(tuile);
            return valeur;
        }

        /// Le portrait : la même apparence que dans la mare (`PortraitDuHeros`) ; sans dessin,
        /// l'icône reste.
        void PoserLePortrait(EtatJeu etat)
        {
            var dessine = dessin.Poser(etat);
            Elements.Montrer(portrait, dessine);
            Elements.Montrer(icone, !dessine);
            // Revue #20 : dessiné, le portrait devient le centre de la fiche — grand, en tête,
            // le nom dessous ; l'icône seule garde la petite vignette.
            Elements.Marquer(tete, "fiche-tete-grande", dessine);
        }

        public void Rafraichir(EtatJeu etat)
        {
            PoserLePortrait(etat);
            marques.Rafraichir(etat);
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
            Elements.Montrer(bloque, Constantes.CONTENANCE_ACTIVE && Economie.EstBloque(etat));
            explications.Rafraichir(etat);
            historique.Rafraichir(etat);

            organisme.Rafraichir(etat);
            var appris = 0;
            foreach (var (noeud, ligneDeSavoir) in savoirs)
            {
                var su = etat.Permanent.NoeudsTechnique.Contains(noeud.Id);
                Elements.Montrer(ligneDeSavoir, su);
                // La boucle des reliques change l'effet de trois d'entre eux.
                Elements.Poser(effetsDesSavoirs[noeud.Id], (BoucleDesReliques.Active(etat) ? TextesDeLaBoucle.EffetDeLHabitude(noeud.Id) : null) ?? Textes.DuNoeud(noeud.Id).Effet);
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

            estEnPause = etat.Permanent.AutomatismesEnPause;
            Elements.Montrer(pause, Automatismes.Capacites(etat).Count > 0 || estEnPause);
            Elements.Poser(libelleDeLaPause, estEnPause ? E.AUTOMATISMES_REPRISE : E.AUTOMATISMES_PAUSE);
            Elements.Montrer(enPause, estEnPause);
        }
    }
}
