using System;
using System.Collections.Generic;
using System.Globalization;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;
using Registre = IdlePond.Noyau.Donnees.AmeliorationsDeRenaissance;
using NoyauRenaissance = IdlePond.Noyau.Renaissance;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Les améliorations de renaissance — noyau v1.0 §4.1 : « l'écran d'améliorations du jeu, comme le
    /// veut la convention du genre ». Permanent, payé en Souffle. `Benedictions.tsx`.
    ///
    /// Spec 2026-09-17 [D7] : ouvert tout le temps. Le Souffle n'est crédité qu'à la
    /// renaissance, donc ce que cet écran permet ne change qu'en rentrant dans l'œuf ; mais
    /// un joueur qui revient d'une absence ne doit pas trouver une porte fermée.
    ///
    /// Le registre entier est toujours affiché, sans filtre — comme le simulateur, qui
    /// considère lui aussi toutes les améliorations sans distinction. La donnée est petite
    /// (une entrée par espèce, plus une globale) : ce n'est pas un enjeu d'affichage ou de
    /// performance, et les cartes sont créées une fois.
    /// </summary>
    public sealed class AmeliorationsDeRenaissance
    {
        sealed class Carte
        {
            public AmeliorationDeRenaissance AmeliorationDeRenaissance;
            public Label Rang;
            public Label Effet;
            public BoutonDAchat Achat;
        }

        readonly Label souffle;
        readonly VisualElement toutAmeliorer;
        readonly VisualElement apercuDeTout;
        readonly VisualElement lignesDeLApercu;
        readonly Label bilanDeLApercu;
        readonly Label avisDeLApercu;
        readonly Action surTout;
        ApercuDeToutAmeliorer.Lecture apercu;

        public bool ApercuOuvert => apercu != null;
        readonly List<Carte> cartes = new List<Carte>();

        // Le clic lit l'état d'au moment du clic, comme `Mare` : le prix a pu bouger.
        EtatJeu dernier;

        public AmeliorationsDeRenaissance(VisualElement racine, Action<string> surAmelioration, Action surTout = null)
        {
            racine.AddToClassList("panneau");

            var haut = Elements.Conteneur("rangee entre");
            haut.Add(Elements.Texte("titre doux lg", E.AMELIORATIONS_TITRE));
            souffle = Elements.Texte("chiffre souffle sm", "", "ameliorations-souffle");
            haut.Add(souffle);
            racine.Add(haut);

            // D'un geste : le rang le moins cher d'abord, tant que le Souffle en paie un.
            // Éteint quand rien n'est payable, jamais caché.
            toutAmeliorer = Elements.Conteneur("bouton bouton-souffle", "tout-ameliorer");
            toutAmeliorer.Add(Elements.Texte("base", E.TOUT_AMELIORER));
            // Revue Renaissance : le geste se lit d'abord (rangs, Souffle dépensé et restant),
            // puis se confirme ; rien n'est dépensé tant qu'on regarde.
            toutAmeliorer.AddManipulator(new Clickable(() => OuvrirLApercu(dernier)));
            racine.Add(toutAmeliorer);
            this.surTout = surTout;
            apercuDeTout = Elements.Conteneur("carte apercu-de-tout", "apercu-de-tout");
            apercuDeTout.Add(Elements.Texte("titre base", E.APERCU_TOUT_TITRE));
            lignesDeLApercu = Elements.Conteneur("apercu-de-tout-lignes", "apercu-de-tout-lignes");
            apercuDeTout.Add(lignesDeLApercu);
            bilanDeLApercu = Elements.Texte("souffle sm apercu-de-tout-bilan", "", "apercu-de-tout-bilan");
            apercuDeTout.Add(bilanDeLApercu);
            avisDeLApercu = Elements.Texte("doux xs apercu-de-tout-avis", "", "apercu-de-tout-avis");
            apercuDeTout.Add(avisDeLApercu);
            var boutons = Elements.Conteneur("rangee apercu-de-tout-boutons");
            var confirmer = Elements.Conteneur("bouton bouton-souffle", "apercu-de-tout-confirmer");
            confirmer.Add(Elements.Texte("base", E.APERCU_TOUT_CONFIRMER));
            confirmer.AddManipulator(new Clickable(Confirmer));
            var annuler = Elements.Conteneur("bouton bouton-sobre", "apercu-de-tout-annuler");
            annuler.Add(Elements.Texte("base", E.APERCU_TOUT_ANNULER));
            annuler.AddManipulator(new Clickable(FermerLApercu));
            boutons.Add(confirmer);
            boutons.Add(annuler);
            apercuDeTout.Add(boutons);
            racine.Add(apercuDeTout);
            Elements.Montrer(apercuDeTout, false);

            var liste = Elements.Conteneur("liste");
            foreach (var (titre, membres) in Groupes())
            {
                liste.Add(Elements.Texte("doux sm groupe-d-ameliorations", titre));
                foreach (var amelioration in membres)
                {
                    var carte = new Carte { AmeliorationDeRenaissance = amelioration };
                    var racineDeCarte = Elements.Conteneur("carte");
                    var entete = Elements.Conteneur("rangee entre");
                    var nom = NomDe(amelioration);
                    var effet = EffetDe(amelioration);
                    entete.Add(Elements.Texte("titre base", nom));
                    carte.Rang = Elements.Texte("chiffre tu xs");
                    entete.Add(carte.Rang);
                    racineDeCarte.Add(entete);
                    racineDeCarte.Add(Elements.Texte("tu xs", effet));
                    // Ticket #58 : ce qu'un rang de plus change vraiment, avant » après.
                    carte.Effet = Elements.Texte("souffle xs apercu-d-amelioration", "", "effet-" + amelioration.Id);
                    racineDeCarte.Add(carte.Effet);

                    var id = amelioration.Id;
                    carte.Achat = new BoutonDAchat("bouton-souffle", E.AMELIORER, () => surAmelioration(id));
                    racineDeCarte.Add(carte.Achat.Racine);
                    liste.Add(racineDeCarte);
                    cartes.Add(carte);
                }
            }
            racine.Add(liste);
        }

        /// Le nom d'une amélioration, tel que sa carte l'écrit.
        public static string NomDe(AmeliorationDeRenaissance amelioration)
        {
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Globale: return Textes.AMELIORATION_GLOBALE.Nom;
                case PorteeDAmelioration.Sejour: return Textes.AMELIORATION_DE_SEJOUR.Nom;
                case PorteeDAmelioration.Toucher: return Textes.AMELIORATION_DU_TOUCHER.Nom;
                case PorteeDAmelioration.Reliques: return Textes.AMELIORATION_DES_RELIQUES.Nom;
                default: return Format.Remplir(E.AMELIORER_UNE_ESPECE, Format.NomDeLEspece(amelioration.Espece));
            }
        }

        static string EffetDe(AmeliorationDeRenaissance amelioration)
        {
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Globale: return Textes.AMELIORATION_GLOBALE.Effet;
                case PorteeDAmelioration.Sejour: return Textes.AMELIORATION_DE_SEJOUR.Effet;
                case PorteeDAmelioration.Toucher: return Textes.AMELIORATION_DU_TOUCHER.Effet;
                case PorteeDAmelioration.Reliques: return Textes.AMELIORATION_DES_RELIQUES.Effet;
                default: return Textes.AMELIORATION_CIBLEE.Effet;
            }
        }

        /// <summary>
        /// Le registre rangé selon ce que chaque amélioration touche vraiment — sa portée au
        /// noyau, rien d'autre (ticket #58). Aucune famille inventée : les familles du guide
        /// (captation, croissance…) attendent la validation du noyau. L'ordre est celui du
        /// registre à l'intérieur d'un groupe ; aucune n'est oubliée ni comptée deux fois.
        /// </summary>
        public static IReadOnlyList<(string Titre, IReadOnlyList<AmeliorationDeRenaissance> Membres)> Groupes()
        {
            var ordre = new (PorteeDAmelioration Portee, string Titre)[]
            {
                (PorteeDAmelioration.Globale, E.GROUPE_TOUTE_LA_MARE),
                (PorteeDAmelioration.Ciblee, E.GROUPE_UNE_ESPECE),
                (PorteeDAmelioration.Toucher, E.GROUPE_TON_TOUCHER),
                (PorteeDAmelioration.Sejour, E.GROUPE_TON_SEJOUR),
                (PorteeDAmelioration.Reliques, E.GROUPE_TES_RELIQUES),
            };
            var groupes = new List<(string, IReadOnlyList<AmeliorationDeRenaissance>)>();
            foreach (var (portee, titre) in ordre)
            {
                var membres = new List<AmeliorationDeRenaissance>();
                foreach (var a in Registre.Toutes) if (a.Portee == portee) membres.Add(a);
                if (membres.Count > 0) groupes.Add((titre, membres));
            }
            return groupes;
        }

        /// <summary>
        /// L'effet réel d'un rang de plus, lu sur une copie de la partie où le Souffle suffit
        /// juste : le réducteur achète, l'économie mesure. Null au maximum, ou quand le rang ne
        /// change rien qui se voie maintenant (une espèce pas encore accueillie, un débit nul).
        /// </summary>
        public static string Effet(EtatJeu etat, AmeliorationDeRenaissance amelioration)
        {
            if (Economie.AmeliorationAuMaximum(etat, amelioration)) return null;
            var prix = Economie.CoutDAmelioration(etat, amelioration);
            var copie = etat with { Permanent = etat.Permanent with { Souffle = prix } };
            var apres = Reducteur.AcheterUneAmelioration(copie, amelioration.Id);
            if (ReferenceEquals(apres, copie)) return null;
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Globale:
                {
                    var avant = Economie.ProductionTotaleParSeconde(copie);
                    var ensuite = Economie.ProductionTotaleParSeconde(apres);
                    return ensuite.Gt(avant) ? Format.Remplir(E.APERCU_DEBIT, Format.Production(avant), Format.Production(ensuite)) : null;
                }
                case PorteeDAmelioration.Ciblee:
                {
                    var espece = Especes.ParId(amelioration.Espece);
                    if (espece == null) return null;
                    var avant = Economie.ProductionDeLEspece(copie, espece);
                    var ensuite = Economie.ProductionDeLEspece(apres, espece);
                    return ensuite.Gt(avant) ? Format.Remplir(E.APERCU_PRODUCTION, Format.Production(avant), Format.Production(ensuite)) : null;
                }
                case PorteeDAmelioration.Toucher:
                    return Format.Remplir(E.APERCU_TOUCHER, Format.Production(Economie.ValeurDuToucher(copie)),
                        Format.Production(Economie.ValeurDuToucher(apres)));
                case PorteeDAmelioration.Sejour:
                    return Format.Remplir(E.APERCU_SEJOUR, Format.Pourcent(Economie.FacteurDuSejour(copie)),
                        Format.Pourcent(Economie.FacteurDuSejour(apres)));
                case PorteeDAmelioration.Reliques:
                    return Format.Remplir(E.APERCU_RELIQUES, Gardables(copie), Gardables(apres));
                default:
                    return null;
            }
        }

        static string Gardables(EtatJeu etat)
        {
            var n = NoyauRenaissance.ReliquesGardables(etat);
            return n == int.MaxValue ? E.TOUTES : n.ToString(Format.Chiffres);
        }

        /// Lit l'aperçu de « Tout améliorer » sur l'état donné, sans rien dépenser.
        public void OuvrirLApercu(EtatJeu etat)
        {
            if (etat == null) return;
            MontrerLApercu(ApercuDeToutAmeliorer.Lire(etat), null);
        }

        void MontrerLApercu(ApercuDeToutAmeliorer.Lecture lecture, string avis)
        {
            apercu = lecture;
            lignesDeLApercu.Clear();
            foreach (var entree in lecture.Entrees)
            {
                var ligne = Elements.Conteneur("rangee entre apercu-de-tout-ligne");
                ligne.Add(Elements.Texte("tu xs", entree.Nom));
                ligne.Add(Elements.Texte("chiffre souffle xs", Format.Remplir(E.APERCU_TOUT_RANGS, entree.Avant, entree.Apres)));
                lignesDeLApercu.Add(ligne);
            }
            Elements.Poser(bilanDeLApercu, lecture.Vide ? E.APERCU_TOUT_RIEN
                : Format.Remplir(E.APERCU_TOUT_BILAN, Format.Cout(lecture.Depense), Format.Montant(lecture.Restant)));
            Elements.Montrer(avisDeLApercu, avis != null);
            if (avis != null) Elements.Poser(avisDeLApercu, avis);
            Elements.Montrer(apercuDeTout, true);
        }

        /// Confirmer revalide sur l'état du moment : si la réserve ou les prix ont bougé,
        /// l'aperçu se met à jour et attend un nouveau oui.
        public void Confirmer()
        {
            if (apercu == null || dernier == null) return;
            var maintenant = ApercuDeToutAmeliorer.Lire(dernier);
            if (maintenant.Signature != apercu.Signature)
            {
                MontrerLApercu(maintenant, E.APERCU_TOUT_A_CHANGE);
                return;
            }
            FermerLApercu();
            if (!maintenant.Vide) surTout?.Invoke();
        }

        public void FermerLApercu()
        {
            apercu = null;
            Elements.Montrer(apercuDeTout, false);
        }

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;
            var reserve = etat.Permanent.Souffle;
            Elements.Poser(souffle, Format.Remplir(E.SOUFFLE_EN_RESERVE, Format.Montant(reserve)));

            var unRangPayable = false;
            foreach (var carte in cartes)
            {
                unRangPayable |= !Economie.AmeliorationAuMaximum(etat, carte.AmeliorationDeRenaissance)
                    && reserve.Gte(Economie.CoutDAmelioration(etat, carte.AmeliorationDeRenaissance));
            }
            toutAmeliorer.SetEnabled(unRangPayable);
            toutAmeliorer.EnableInClassList("inactif", !unRangPayable);

            foreach (var carte in cartes)
            {
                var rang = Economie.RangDAmelioration(etat, carte.AmeliorationDeRenaissance.Id);
                var prix = Economie.CoutDAmelioration(etat, carte.AmeliorationDeRenaissance);
                Elements.Poser(carte.Rang, rang == 0 ? E.JAMAIS : Format.Remplir(E.FOIS, rang.ToString(CultureInfo.InvariantCulture)));
                // Le séjour et le toucher ont un dernier rang : le prix cède alors la place à « max ».
                if (Economie.AmeliorationAuMaximum(etat, carte.AmeliorationDeRenaissance))
                {
                    Elements.Poser(carte.Achat.Cout, E.AU_MAXIMUM);
                    carte.Achat.Progresser(prix, prix);
                    carte.Achat.Regler(false);
                    // « max » est déjà dans le prix : pas de seconde ligne.
                    Elements.Montrer(carte.Achat.Raison, false);
                    Elements.Montrer(carte.Effet, false);
                    continue;
                }
                Elements.Poser(carte.Achat.Cout, Format.Remplir(E.SOUFFLE_EN_RESERVE, Format.Cout(prix)));
                var effet = Effet(etat, carte.AmeliorationDeRenaissance);
                Elements.Montrer(carte.Effet, effet != null);
                if (effet != null) Elements.Poser(carte.Effet, effet);
                // Ticket #56 : le Souffle ne s'attend pas, il se gagne en rentrant dans l'œuf.
                carte.Achat.Expliquer(Disponibilites.EnSouffle(etat, prix));
            }
        }
    }
}
