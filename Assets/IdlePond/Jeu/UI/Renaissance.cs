using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;
using NoyauRenaissance = IdlePond.Noyau.Renaissance;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La renaissance, en tête du tiroir de l'œuf (maquette du 2026-10-07, révision 2). Le
    /// héros ENTRE dans l'œuf (`Eclosion.tsx`).
    ///
    /// Une contrainte non évidente commande cet écran : le gain prévu ne s'affiche PAS en
    /// permanence. « Lire l'eau » est un nœud verbe de la branche Renaissance (§7.3), donc
    /// du contenu v0.4 ; l'afficher tout le temps dès maintenant viderait ce nœud de sa
    /// substance. Sans ce nœud, il se lit donc ici, au moment de décider — tiroir ouvert — et
    /// nulle part ailleurs ; avec, la `Barre` le montre en permanence (`GainLisible`).
    ///
    /// Ce que le tiroir montre, en plus du Souffle : ce que la contenance gardera (l'acquis
    /// de séjour, que `Renaitre` fixe dans `ContenanceMana`), et ce qu'on emporte et laisse.
    /// Rentrer est le seul geste volontaire et sans retour du jeu (§10.1) : il passe par une
    /// confirmation, « Rentrer » ou « Rester ».
    ///
    /// Les reliques (spec du 2026-11-27) : avec l'amélioration des reliques et des reliques
    /// tenues, une case par relique ; au plus `ReliquesGardables` cochées, transmises à la
    /// renaissance. Pleine, la garde éteint les cases restantes plutôt que d'en décocher une
    /// à la place du joueur.
    /// </summary>
    public sealed class Renaissance
    {
        readonly Func<bool> estVisible;
        readonly Action<IReadOnlyList<string>> surRenaissance;
        readonly VisualElement ouvrir;
        readonly VisualElement choix;
        readonly Label gain;
        readonly Label contenance;
        readonly Label apres;
        readonly Label gainNul;
        readonly Label capaciteAvantApres;
        readonly Label sejourPresquePlein;
        readonly Label densiteGagnee;
        readonly VisualElement garde;
        readonly Label compteDeLaGarde;
        readonly Label encoreAChoisir;
        readonly Label expeditionPerdue;
        readonly List<(Relique Relique, VisualElement Case)> cases = new List<(Relique, VisualElement)>();
        /// Ce que le joueur a coché, le temps de la séance : un choix d'écran, pas un état de jeu.
        readonly HashSet<string> gardees = new HashSet<string>();
        EtatJeu dernier;
        /// L'état d'avant le geste « Rentrer », le temps que le noyau réponde : le bilan se lit
        /// sur ce qui a vraiment changé, jamais sur une prévision. Éphémère (rien n'est sauvegardé) :
        /// un rechargement ne rejoue donc ni bilan ni gain.
        EtatJeu avantLeRetour;
        readonly VisualElement bilan;
        readonly Label bilanSouffle;
        readonly Label bilanCapacite;
        readonly Label bilanDensite;
        readonly Label bilanReliques;

        /// `confirmer` : le réglage « Confirmer avant de rentrer dans l'œuf ». Faux, le premier
        /// toucher fait renaître, sans le choix « Rentrer » ou « Rester ».
        public Renaissance(VisualElement racine, Action<IReadOnlyList<string>> surRenaissance, Func<bool> estVisible,
            Func<bool> confirmer = null)
        {
            this.estVisible = estVisible;
            this.surRenaissance = surRenaissance;
            racine.AddToClassList("panneau");

            // Bilan immédiat du retour, refermable : le vrai résultat, une seule fois.
            bilan = Elements.Conteneur("carte renaissance-bilan", "bilan-de-renaissance");
            bilan.Add(Elements.Texte("gras sm", E.BILAN_TITRE));
            bilanSouffle = Elements.Texte("sm", "", "bilan-souffle");
            bilanCapacite = Elements.Texte("doux sm", "", "bilan-capacite");
            bilanDensite = Elements.Texte("doux sm", E.PLUS_DENSE, "bilan-densite");
            bilanReliques = Elements.Texte("doux sm", "", "bilan-reliques");
            bilan.Add(bilanSouffle);
            bilan.Add(bilanCapacite);
            bilan.Add(bilanDensite);
            bilan.Add(bilanReliques);
            var fermerLeBilan = Elements.Conteneur("bouton bouton-renaissance", "fermer-le-bilan");
            fermerLeBilan.Add(Elements.Texte("base", E.BILAN_FERMER));
            fermerLeBilan.AddManipulator(new Clic(() => Elements.Montrer(bilan, false)));
            bilan.Add(fermerLeBilan);
            racine.Add(bilan);
            Elements.Montrer(bilan, false);

            var tete = Elements.Conteneur("fiche-tete");
            var vignette = Elements.Conteneur("vignette vignette-oeuf");
            vignette.Add(new Icone(Icones.OEUF));
            tete.Add(vignette);
            var noms = Elements.Conteneur("fiche-noms");
            noms.Add(Elements.Texte("titre lg", E.RENTRER_DANS_L_OEUF));
            noms.Add(Elements.Texte("doux sm", E.TOUT_RESTERA_ICI));
            tete.Add(noms);
            racine.Add(tete);

            var grille = Elements.Conteneur("grille");
            var tuileDuSouffle = Elements.Conteneur("tuile tuile-souffle");
            tuileDuSouffle.Add(Elements.Texte("souffle-doux xs", E.SOUFFLE_LAISSE));
            gain = Elements.Texte("chiffre souffle xl", "", "gain-prevu");
            tuileDuSouffle.Add(gain);
            // Revue Renaissance : la réserve d'aujourd'hui et celle d'après, distinctes du gain.
            apres = Elements.Texte("souffle-doux xs", "", "souffle-apres-le-retour");
            tuileDuSouffle.Add(apres);
            grille.Add(tuileDuSouffle);
            var tuileDeContenance = Elements.Conteneur("tuile");
            tuileDeContenance.Add(Elements.Texte("doux xs", E.CONTENANCE_GARDEE));
            contenance = Elements.Texte("chiffre mana xl");
            tuileDeContenance.Add(contenance);
            // Revue Renaissance : l'acquis de séjour (en %) et la capacité qu'il fixe, lue sur
            // la vraie renaissance appliquée à une copie — jamais recalculée ici.
            capaciteAvantApres = Elements.Texte("doux xs", "", "capacite-avant-apres");
            tuileDeContenance.Add(capaciteAvantApres);
            // #115 : passé ~90 % de l'acquis, rester n'élargit presque plus la mare.
            sejourPresquePlein = Elements.Texte("doux xs", E.SEJOUR_PRESQUE_PLEIN, "sejour-presque-plein");
            tuileDeContenance.Add(sejourPresquePlein);
            grille.Add(tuileDeContenance);
            // Capacité éteinte (2026-12-21) : la renaissance ne fixe plus de capacité.
            Elements.Montrer(tuileDeContenance, Constantes.CONTENANCE_ACTIVE);
            racine.Add(grille);
            // Un gain nul s'explique ; il ne bloque rien.
            gainNul = Elements.Texte("doux sm renaissance-gain-nul", E.GAIN_NUL, "gain-nul");
            racine.Add(gainNul);

            var charge = Elements.Conteneur("rangee entre renaissance-lignes");
            charge.Add(Elements.Texte("doux sm", E.CHARGE_GARDEE));
            // N'est dit que si la renaissance rend réellement la mare plus dense.
            densiteGagnee = Elements.Texte("chiffre densite sm", E.PLUS_DENSE, "densite-gagnee");
            charge.Add(densiteGagnee);
            racine.Add(charge);

            var colonnes = Elements.Conteneur("deux-colonnes");
            colonnes.Add(Colonne(E.TU_EMPORTES, E.EMPORTE_SOUFFLE, E.EMPORTE_JOURNAL, E.EMPORTE_MARQUES));
            var laisses = Colonne(E.TU_LAISSES, E.LAISSE_MANA, E.LAISSE_ESPECES, E.LAISSE_PROFONDEUR, E.LAISSE_TAILLE);
            // Revue Renaissance : seulement quand une expédition est en route.
            expeditionPerdue = Elements.Texte("doux sm", E.LAISSE_EXPEDITION, "laisse-expedition");
            laisses.Add(expeditionPerdue);
            colonnes.Add(laisses);
            racine.Add(colonnes);

            garde = Elements.Conteneur("garde-des-reliques");
            var teteDeLaGarde = Elements.Conteneur("rangee entre");
            teteDeLaGarde.Add(Elements.Texte("gras sm", E.RELIQUES_A_GARDER));
            compteDeLaGarde = Elements.Texte("chiffre doux xs");
            teteDeLaGarde.Add(compteDeLaGarde);
            garde.Add(teteDeLaGarde);
            foreach (var relique in Reliques.Toutes)
            {
                var ligne = Elements.Conteneur("case-de-relique", "garder-" + relique.Id);
                ligne.Add(Elements.Conteneur("coche"));
                // Revue Renaissance : l'effet réel se lit ici, sans détour par le Carnet.
                var libelle = Elements.Conteneur("case-de-relique-libelle");
                libelle.Add(Elements.Texte("sm", Format.NomDeLaRelique(relique.Id)));
                libelle.Add(Elements.Texte("doux xs", Format.EffetDeRelique(relique), "effet-" + relique.Id));
                ligne.Add(libelle);
                var id = relique.Id;
                ligne.AddManipulator(new Clic(() => Basculer(id)));
                garde.Add(ligne);
                cases.Add((relique, ligne));
            }
            // Un avertissement, jamais un blocage : on peut rentrer sans tout remplir.
            encoreAChoisir = Elements.Texte("doux xs", "", "reliques-encore-a-choisir");
            garde.Add(encoreAChoisir);
            racine.Add(garde);
            Elements.Montrer(garde, false);

            ouvrir = Elements.Conteneur("bouton bouton-souffle bouton-renaissance pressant", "ouvrir-l-oeuf");
            ouvrir.Add(Elements.Texte("base gras", E.RENTRER_DANS_L_OEUF));
            ouvrir.AddManipulator(new Clic(() =>
            {
                if (confirmer == null || confirmer()) Confirmer(true);
                else Rentrer();
            }));
            racine.Add(ouvrir);

            choix = Elements.Conteneur("rangee");
            var rentrer = Elements.Conteneur("bouton bouton-souffle bouton-large", "rentrer-dans-l-oeuf");
            rentrer.Add(Elements.Texte("base gras", E.RENTRER));
            rentrer.AddManipulator(new Clic(Rentrer));
            var rester = Elements.Conteneur("bouton bouton-renaissance");
            rester.Add(Elements.Texte("base", E.RESTER));
            rester.AddManipulator(new Clic(() => Confirmer(false)));
            choix.Add(rentrer);
            choix.Add(rester);
            racine.Add(choix);
            racine.Add(Elements.Texte("tu sm renaissance-conseil", E.RESTER_OU_PARTIR));

            Confirmer(false);
        }

        /// Le geste « Rentrer » : le noyau renaît une fois, avec les reliques cochées.
        public void Rentrer()
        {
            // Dans l'ordre du registre : le choix ne dépend pas de l'ordre des touchers.
            avantLeRetour = dernier;
            surRenaissance(Reliques.Toutes.Select(r => r.Id).Where(gardees.Contains).ToList());
            gardees.Clear();
            Confirmer(false);
        }

        static VisualElement Colonne(string titre, params string[] lignes)
        {
            var colonne = Elements.Conteneur("colonne");
            colonne.Add(Elements.Texte("gras sm", titre));
            foreach (var ligne in lignes) colonne.Add(Elements.Texte("doux sm", ligne));
            return colonne;
        }

        void Confirmer(bool demande)
        {
            ConfirmationDemandee = demande;
            Elements.Montrer(choix, demande);
            Elements.Montrer(ouvrir, !demande);
        }

        /// « Rentrer » ou « Rester » est à l'écran.
        public bool ConfirmationDemandee { get; private set; }

        /// NAVIGATION §5 : Échap ou Retour annule d'abord la confirmation (« Rester ») ; rend
        /// vrai s'il y avait quelque chose à annuler. Rien n'est jamais confirmé par un recul.
        public bool Remonter()
        {
            if (!ConfirmationDemandee) return false;
            Confirmer(false);
            return true;
        }

        void Basculer(string relique)
        {
            if (dernier == null) return;
            if (!gardees.Remove(relique) && gardees.Count < NoyauRenaissance.ReliquesGardables(dernier)
                && dernier.Cycle.Reliques.Contains(relique))
                gardees.Add(relique);
            RafraichirLaGarde(dernier);
        }

        void RafraichirLaGarde(EtatJeu etat)
        {
            var permises = NoyauRenaissance.ReliquesGardables(etat);
            // Une relique qui n'est plus tenue (une autre vie) ne reste pas cochée.
            gardees.RemoveWhere(id => !etat.Cycle.Reliques.Contains(id));
            Elements.Montrer(garde, permises > 0 && etat.Cycle.Reliques.Count > 0);
            if (permises <= 0) return;
            Elements.Poser(compteDeLaGarde, permises == int.MaxValue
                ? Format.Remplir(E.RELIQUES_GARDEES_TOUTES, gardees.Count)
                : Format.Remplir(E.RELIQUES_GARDEES_SUR, gardees.Count, permises));
            var pleine = gardees.Count >= permises;
            var restantes = Math.Min(permises, etat.Cycle.Reliques.Count) - gardees.Count;
            Elements.Montrer(encoreAChoisir, restantes > 0);
            if (restantes > 0) Elements.Poser(encoreAChoisir, Format.Remplir(E.RELIQUES_ENCORE_A_CHOISIR, restantes));
            foreach (var (relique, ligne) in cases)
            {
                var cochee = gardees.Contains(relique.Id);
                Elements.Montrer(ligne, etat.Cycle.Reliques.Contains(relique.Id));
                Elements.Marquer(ligne, "cochee", cochee);
                Elements.Marquer(ligne, "eteinte", pleine && !cochee);
            }
        }

        /// Le bilan se pose dès que le noyau a compté la renaissance, une fois par renaissance :
        /// l'état d'avant est consommé, donc ni rafraîchissement ni rechargement ne le rejouent.
        void PoserLeBilan(EtatJeu etat)
        {
            var avant = avantLeRetour;
            if (avant == null || etat.Permanent.NombreDeRenaissances <= avant.Permanent.NombreDeRenaissances) return;
            avantLeRetour = null;
            Elements.Poser(bilanSouffle, Format.Remplir(E.BILAN_SOUFFLE,
                Format.Montant(etat.Permanent.Souffle.Sub(avant.Permanent.Souffle)), Format.Montant(etat.Permanent.Souffle)));
            Elements.Poser(bilanCapacite, Format.Remplir(E.CAPACITE_AVANT_APRES,
                Format.Montant(avant.Permanent.ContenanceMana), Format.Montant(etat.Permanent.ContenanceMana)));
            Elements.Montrer(bilanCapacite, Constantes.CONTENANCE_ACTIVE);
            var plusDense = false;
            for (var i = 0; i < etat.Permanent.Densites.Count && i < avant.Permanent.Densites.Count; i++)
                if (etat.Permanent.Densites[i] > avant.Permanent.Densites[i]) plusDense = true;
            Elements.Montrer(bilanDensite, plusDense);
            var tenues = etat.Cycle.Reliques.Count;
            Elements.Montrer(bilanReliques, tenues > 0);
            if (tenues > 0) Elements.Poser(bilanReliques, Format.Remplir(E.BILAN_RELIQUES, tenues));
            Elements.Montrer(bilan, true);
        }

        public void Rafraichir(EtatJeu etat)
        {
            PoserLeBilan(etat);
            if (!estVisible()) return;
            dernier = etat;
            RafraichirLaGarde(etat);
            Elements.Montrer(expeditionPerdue, etat.Cycle.Expedition != null);
            var prevu = NoyauRenaissance.GainDeSoufflePrevu(etat);
            Elements.Poser(gain, Format.Montant(prevu));
            Elements.Poser(apres, Format.Remplir(E.SOUFFLE_APRES_LE_RETOUR,
                Format.Montant(etat.Permanent.Souffle), Format.Montant(etat.Permanent.Souffle.Add(prevu))));
            Elements.Montrer(gainNul, prevu.Lte(0));
            var acquis = (int)Math.Round(etat.Cycle.AcquisDeSejour * 100, MidpointRounding.AwayFromZero);
            Elements.Poser(contenance, Format.Remplir(E.POURCENT, acquis));
            // Le réducteur sur une copie : ce que la renaissance fixerait vraiment.
            var apresRenaissance = NoyauRenaissance.Renaitre(etat).Permanent;
            Elements.Poser(capaciteAvantApres, Format.Remplir(E.CAPACITE_AVANT_APRES,
                Format.Montant(etat.Permanent.ContenanceMana), Format.Montant(apresRenaissance.ContenanceMana)));
            Elements.Montrer(sejourPresquePlein, Economie.SejourPresquePlein(etat));
            var plusDense = false;
            for (var i = 0; i < apresRenaissance.Densites.Count; i++)
                if (apresRenaissance.Densites[i] > etat.Permanent.Densites[i]) plusDense = true;
            Elements.Montrer(densiteGagnee, plusDense);
        }
    }
}
