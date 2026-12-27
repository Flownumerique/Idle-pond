using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using B = IdlePond.Noyau.Donnees.TextesDeLaBoucle.Ecran;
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
        /// La boucle des reliques (2026-12-27) : les deux issues de chaque relique, et ce que les savoirs y ajoutent.
        public Action<ChoixDansLOeuf> SurChoix { get; set; }
        sealed class Issue { public Relique Relique; public Label Effet; public VisualElement Liens, Glace, Fondre; public Label LibelleDeFondre; }
        readonly List<Issue> issues = new List<Issue>();
        readonly Label introDeLaGarde, quiDort, fouillesLaissees;
        string dansLaGlace, fondue, forge;
        /// Tant que le joueur n'a rien touché, la garde suit la proposition du noyau.
        bool choisiParLeJoueur;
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
            fouillesLaissees = Elements.Texte("doux sm", B.OEUF_FOUILLES, "laisse-fouilles");
            laisses.Add(fouillesLaissees);
            colonnes.Add(laisses);
            racine.Add(colonnes);

            garde = Elements.Conteneur("garde-des-reliques");
            var teteDeLaGarde = Elements.Conteneur("rangee entre");
            teteDeLaGarde.Add(Elements.Texte("gras sm", E.RELIQUES_A_GARDER));
            compteDeLaGarde = Elements.Texte("chiffre doux xs");
            teteDeLaGarde.Add(compteDeLaGarde);
            garde.Add(teteDeLaGarde);
            introDeLaGarde = Elements.Texte("doux sm", B.OEUF_INTRO, "garde-intro");
            garde.Add(introDeLaGarde);
            foreach (var relique in Reliques.Toutes.Concat(Reliques.DeVoyage))
            {
                var ligne = Elements.Conteneur("case-de-relique", "garder-" + relique.Id);
                ligne.Add(Elements.Conteneur("coche"));
                // Revue Renaissance : l'effet réel se lit ici, sans détour par le Carnet.
                var libelle = Elements.Conteneur("case-de-relique-libelle");
                libelle.Add(Elements.Texte("sm", Format.NomDeLaRelique(relique.Id)));
                var effet = Elements.Texte("doux xs", Format.EffetDeRelique(relique), "effet-" + relique.Id);
                libelle.Add(effet);
                ligne.Add(libelle);
                var id = relique.Id;
                ligne.AddManipulator(new Clic(() => Basculer(id)));
                garde.Add(ligne);
                cases.Add((relique, ligne));
                // Sous la case, jamais dedans : un toucher du lien ne coche pas la relique.
                var issue = new Issue { Relique = relique, Effet = effet, Liens = Elements.Conteneur("carte-de-lieu-liens rangee-espece-liens", "issues-" + relique.Id) };
                issue.Glace = Elements.Conteneur("lien", "glace-" + relique.Id);
                issue.Glace.Add(Elements.Texte("sm", B.OEUF_GLACE));
                issue.Glace.AddManipulator(new Clic(() => MettreDansLaGlace(id)));
                issue.Fondre = Elements.Conteneur("lien", "fondre-" + relique.Id);
                issue.LibelleDeFondre = Elements.Texte("sm");
                issue.Fondre.Add(issue.LibelleDeFondre);
                issue.Fondre.AddManipulator(new Clic(() => Fondre(id)));
                issue.Liens.Add(issue.Glace);
                issue.Liens.Add(issue.Fondre);
                garde.Add(issue.Liens);
                issues.Add(issue);
            }
            // Un avertissement, jamais un blocage : on peut rentrer sans tout remplir.
            encoreAChoisir = Elements.Texte("doux xs", "", "reliques-encore-a-choisir");
            garde.Add(encoreAChoisir);
            quiDort = Elements.Texte("doux xs", "", "relique-qui-dort");
            garde.Add(quiDort);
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
            if (BoucleDesReliques.Active(dernier)) SurChoix?.Invoke(Choix());
            else surRenaissance(Reliques.Toutes.Select(r => r.Id).Where(gardees.Contains).ToList());
            gardees.Clear();
            dansLaGlace = fondue = forge = null;
            choisiParLeJoueur = false;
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

        ChoixDansLOeuf Choix() => new ChoixDansLOeuf(
            issues.Select(i => i.Relique.Id).Where(gardees.Contains).ToList(), dansLaGlace, fondue, forge);

        void MettreDansLaGlace(string relique)
        {
            choisiParLeJoueur = true;
            dansLaGlace = dansLaGlace == relique ? null : relique;
            if (dansLaGlace != null) gardees.Remove(relique);
            if (fondue == relique) fondue = forge = null;
            RafraichirLaGarde(dernier);
        }

        /// Un toucher propose la première relique gardée où celle-ci peut fondre, le suivant une autre, puis aucune.
        void Fondre(string relique)
        {
            choisiParLeJoueur = true;
            var forges = Forges(dernier, relique);
            var suivante = fondue == relique ? forges.IndexOf(forge) + 1 : 0;
            (fondue, forge) = suivante < forges.Count ? (relique, forges[suivante]) : (null, null);
            if (fondue != null && dansLaGlace == relique) dansLaGlace = null;
            RafraichirLaGarde(dernier);
        }

        List<string> Forges(EtatJeu etat, string relique) =>
            issues.Select(i => i.Relique.Id).Where(f => gardees.Contains(f) && Oeuf.PeutFondre(etat, relique, f)).ToList();

        void Basculer(string relique)
        {
            if (dernier == null) return;
            choisiParLeJoueur = true;
            if (dansLaGlace == relique) dansLaGlace = null;
            if (fondue == relique || forge == relique) fondue = forge = null;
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
            var boucle = BoucleDesReliques.Active(etat);
            Elements.Montrer(introDeLaGarde, boucle);
            Elements.Montrer(quiDort, false);
            if (permises <= 0) return;
            if (boucle && !choisiParLeJoueur)
            {
                gardees.Clear();
                gardees.UnionWith(Oeuf.GardeProposee(etat));
            }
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
            if (!boucle)
            {
                foreach (var issue in issues) Elements.Montrer(issue.Liens, false);
                return;
            }
            RafraichirLesIssues(etat, permises);
        }

        void RafraichirLesIssues(EtatJeu etat, int permises)
        {
            Elements.Poser(compteDeLaGarde, Format.Remplir(B.OEUF_COMPTE, gardees.Count, permises));
            foreach (var issue in issues)
            {
                var id = issue.Relique.Id;
                var tenue = etat.Cycle.Reliques.Contains(id);
                var libre = tenue && !gardees.Contains(id);
                if (tenue)
                {
                    var (gardee, brisee) = PhrasesDeLaBoucle.Issues(etat, id);
                    Elements.Poser(issue.Effet, PhrasesDeLaBoucle.EffetDeRelique(etat, id) + "\n" + gardee + " " + brisee);
                }
                var glace = libre && Oeuf.PeutMettreDansLaGlace(etat, id);
                var forges = libre ? Forges(etat, id) : new List<string>();
                Elements.Montrer(issue.Liens, glace || forges.Count > 0);
                Elements.Montrer(issue.Glace, glace);
                Elements.Marquer(issue.Glace, "actif", dansLaGlace == id);
                Elements.Montrer(issue.Fondre, forges.Count > 0);
                Elements.Marquer(issue.Fondre, "actif", fondue == id);
                if (forges.Count > 0)
                    Elements.Poser(issue.LibelleDeFondre, Format.Remplir(B.OEUF_FONDRE, PhrasesDeLaBoucle.Nommer(fondue == id ? forge : forges[0])));
            }
            var bilanDuChoix = PhrasesDeLaBoucle.BilanDuChoix(etat, Choix());
            Elements.Montrer(encoreAChoisir, bilanDuChoix.Length > 0);
            Elements.Poser(encoreAChoisir, bilanDuChoix);
            var dort = BoucleDesReliques.Acquis(etat).DansLaGlace;
            Elements.Montrer(quiDort, dort != null);
            if (dort != null) Elements.Poser(quiDort, Format.Remplir(B.OEUF_DORT, Format.NomDeLaRelique(dort)));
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
            // Dans la boucle des reliques, un voyage survit à la renaissance ; les travaux, non.
            Elements.Montrer(expeditionPerdue, etat.Cycle.Expedition != null && !BoucleDesReliques.Active(etat));
            Elements.Montrer(fouillesLaissees, BoucleDesReliques.Active(etat));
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
