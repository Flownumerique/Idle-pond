using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
    /// Revue Renaissance (#58), décision auteur du 2026-12-09 : quatre cartes principales —
    /// Améliorer l'eau, Prendre plus fort, Apprendre à porter, Garder ce qu'on rapporte —
    /// puis un sous-écran des tribus, une amélioration chacune, rangées par lieu. Chaque
    /// carte dit son rang, son prix, sa portée et son effet réel avant » après.
    ///
    /// Le noyau garde toutes ses possibilités d'achat ; l'écran ne nomme que ce que le
    /// Carnet nomme (`VueDesTribus`) : une tribu inconnue n'a pas de carte, et rien ne compte
    /// celles qui restent. Les cartes sont créées une fois ; seule leur visibilité suit l'état.
    /// </summary>
    public sealed class AmeliorationsDeRenaissance
    {
        sealed class Carte
        {
            public AmeliorationDeRenaissance Amelioration;
            public Espece Espece;
            public VisualElement Racine;
            public Label Nom;
            public Label Rang;
            public Label Etat;
            public Label Effet;
            /// 2026-12-23 : ce qu'elle fait, en chiffres — par rang, et en tout au rang atteint.
            public Label Chiffre;
            public BoutonDAchat Achat;
        }

        readonly Label souffle;
        readonly VisualElement toutAmeliorer;
        readonly VisualElement apercuDeTout;
        readonly VisualElement lignesDeLApercu;
        readonly Label bilanDeLApercu;
        readonly Label effetDeLApercu;
        readonly Label avisDeLApercu;
        readonly VisualElement principales;
        readonly VisualElement sousEcranDesTribus;
        readonly List<(string Assise, VisualElement Groupe, List<Carte> Cartes)> lieux = new List<(string, VisualElement, List<Carte>)>();
        readonly Action surTout;
        ApercuDeToutAmeliorer.Lecture apercu;

        public bool ApercuOuvert => apercu != null;
        /// Le sous-écran des tribus est-il ouvert ? Un choix d'écran, le temps de la séance.
        public bool TribusOuvertes { get; private set; }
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
            // Revue Renaissance : le geste se lit d'abord (rangs, coût, effets, Souffle restant),
            // puis se confirme ; rien n'est dépensé tant qu'on regarde.
            toutAmeliorer.AddManipulator(new Clic(() => OuvrirLApercu(dernier)));
            racine.Add(toutAmeliorer);
            this.surTout = surTout;
            apercuDeTout = Elements.Conteneur("carte apercu-de-tout", "apercu-de-tout");
            apercuDeTout.Add(Elements.Texte("titre base", E.APERCU_TOUT_TITRE));
            lignesDeLApercu = Elements.Conteneur("apercu-de-tout-lignes", "apercu-de-tout-lignes");
            apercuDeTout.Add(lignesDeLApercu);
            effetDeLApercu = Elements.Texte("tu xs apercu-de-tout-effet", "", "apercu-de-tout-effet");
            apercuDeTout.Add(effetDeLApercu);
            bilanDeLApercu = Elements.Texte("souffle sm apercu-de-tout-bilan", "", "apercu-de-tout-bilan");
            apercuDeTout.Add(bilanDeLApercu);
            avisDeLApercu = Elements.Texte("doux xs apercu-de-tout-avis", "", "apercu-de-tout-avis");
            apercuDeTout.Add(avisDeLApercu);
            var boutons = Elements.Conteneur("rangee apercu-de-tout-boutons");
            var confirmer = Elements.Conteneur("bouton bouton-souffle", "apercu-de-tout-confirmer");
            confirmer.Add(Elements.Texte("base", E.APERCU_TOUT_CONFIRMER));
            confirmer.AddManipulator(new Clic(Confirmer));
            var annuler = Elements.Conteneur("bouton bouton-sobre", "apercu-de-tout-annuler");
            annuler.Add(Elements.Texte("base", E.APERCU_TOUT_ANNULER));
            annuler.AddManipulator(new Clic(FermerLApercu));
            boutons.Add(confirmer);
            boutons.Add(annuler);
            apercuDeTout.Add(boutons);
            racine.Add(apercuDeTout);
            Elements.Montrer(apercuDeTout, false);

            // Les quatre cartes principales, puis l'entrée du sous-écran des tribus.
            principales = Elements.Conteneur("liste ameliorations-principales", "ameliorations-principales");
            foreach (var amelioration in Principales())
                principales.Add(NouvelleCarte(amelioration, null, surAmelioration).Racine);
            var entree = Elements.Conteneur("carte carte-vers-les-tribus", "ouvrir-les-tribus");
            var teteDEntree = Elements.Conteneur("rangee entre");
            teteDEntree.Add(Elements.Texte("titre base", E.AMELIORATIONS_DES_TRIBUS));
            teteDEntree.Add(Elements.Texte("doux sm", E.VERS_LA_SUITE));
            entree.Add(teteDEntree);
            entree.Add(Elements.Texte("tu xs", E.AMELIORATIONS_DES_TRIBUS_DETAIL));
            entree.AddManipulator(new Clic(() => OuvrirLesTribus(true)));
            principales.Add(entree);
            racine.Add(principales);

            // Le sous-écran : un retour, puis un groupe par lieu, dans l'ordre des lieux.
            sousEcranDesTribus = Elements.Conteneur("liste ameliorations-des-tribus", "ameliorations-des-tribus");
            var retour = Elements.Conteneur("bouton bouton-sobre retour-aux-quatre", "retour-aux-quatre");
            retour.Add(Elements.Texte("base", E.RETOUR_AUX_QUATRE));
            retour.AddManipulator(new Clic(() => OuvrirLesTribus(false)));
            sousEcranDesTribus.Add(retour);
            sousEcranDesTribus.Add(Elements.Texte("tu xs", AMELIORATION_CIBLEE_EFFET));
            foreach (var (assise, membres) in TribusParLieu())
            {
                var groupe = Elements.Conteneur("groupe-de-lieu", "lieu-" + assise);
                groupe.Add(Elements.Texte("doux sm groupe-d-ameliorations", Format.NomDeLAssiseCapitale(assise)));
                var cartesDuLieu = new List<Carte>();
                foreach (var (amelioration, espece) in membres)
                {
                    var carte = NouvelleCarte(amelioration, espece, surAmelioration);
                    groupe.Add(carte.Racine);
                    cartesDuLieu.Add(carte);
                }
                sousEcranDesTribus.Add(groupe);
                lieux.Add((assise, groupe, cartesDuLieu));
            }
            racine.Add(sousEcranDesTribus);
            OuvrirLesTribus(false);
        }

        static readonly string AMELIORATION_CIBLEE_EFFET = Format.Capitale(Textes.AMELIORATION_CIBLEE.Effet) + ".";

        Carte NouvelleCarte(AmeliorationDeRenaissance amelioration, Espece espece, Action<string> surAmelioration)
        {
            var carte = new Carte { Amelioration = amelioration, Espece = espece };
            carte.Racine = Elements.Conteneur("carte carte-d-amelioration ligne-d-achat", "amelioration-" + amelioration.Id);
            // Refonte UI, phase 4 : une ligne d'achat, comme « Grandir » — ce que l'amélioration
            // fait à gauche, le bouton compact à droite, la raison d'attendre sous les infos.
            var infos = Elements.Conteneur("ligne-d-achat-infos");
            carte.Racine.Add(infos);
            var entete = Elements.Conteneur("rangee entre");
            carte.Nom = Elements.Texte("titre base", espece == null ? NomDe(amelioration) : "", "nom-" + amelioration.Id);
            entete.Add(carte.Nom);
            carte.Rang = Elements.Texte("chiffre tu xs", "", "rang-" + amelioration.Id);
            entete.Add(carte.Rang);
            infos.Add(entete);
            infos.Add(Elements.Texte("doux xs portee-d-amelioration", Format.Remplir(E.PORTEE, PorteeDe(amelioration)),
                "portee-" + amelioration.Id));
            // 2026-12-23 : en chiffres, plus « un peu plus » ; la phrase reste pour ce qui ne se compte pas.
            carte.Chiffre = Elements.Texte("tu xs effet-en-chiffres", espece == null ? EffetDe(amelioration) : "", "chiffre-" + amelioration.Id);
            infos.Add(carte.Chiffre);
            // Une tribu : ralliée, connue mais pas ralliée, ou aperçue — dit clairement.
            carte.Etat = Elements.Texte("doux xs etat-de-tribu", "", "etat-" + amelioration.Id);
            infos.Add(carte.Etat);
            Elements.Montrer(carte.Etat, espece != null);
            // Ticket #58 : ce qu'un rang de plus change vraiment, avant » après.
            carte.Effet = Elements.Texte("souffle xs apercu-d-amelioration", "", "effet-" + amelioration.Id);
            infos.Add(carte.Effet);

            var id = amelioration.Id;
            carte.Achat = new BoutonDAchat("bouton-compact bouton-souffle", E.AMELIORER, () => surAmelioration(id));
            carte.Racine.Add(carte.Achat.Racine);
            carte.Achat.PoserLaRaisonDans(infos);
            cartes.Add(carte);
            return carte;
        }

        /// Y a-t-il un cran à remonter : l'aperçu ouvert, ou le sous-écran des tribus ?
        public bool PeutRemonter => ApercuOuvert || TribusOuvertes;

        /// NAVIGATION §5 : l'aperçu s'annule d'abord (rien n'est dépensé), puis le sous-écran
        /// rend les quatre cartes. Rend vrai s'il y avait un cran.
        public bool Remonter()
        {
            if (ApercuOuvert)
            {
                FermerLApercu();
                return true;
            }
            if (!TribusOuvertes) return false;
            OuvrirLesTribus(false);
            return true;
        }

        public void OuvrirLesTribus(bool ouvrir)
        {
            TribusOuvertes = ouvrir;
            Elements.Montrer(principales, !ouvrir);
            Elements.Montrer(sousEcranDesTribus, ouvrir);
        }

        /// Les quatre cartes principales, dans l'ordre de la décision du 2026-12-09.
        /// Capacité éteinte (2026-12-21) : celle du séjour (« Apprendre à porter ») n'agrandit plus rien, elle sort.
        public static IReadOnlyList<AmeliorationDeRenaissance> Principales() => new[]
        {
            Registre.ParId(Registre.GLOBALE_ID),
            Registre.ParId(Registre.TOUCHER_ID),
            Registre.ParId(Registre.SEJOUR_ID),
            Registre.ParId(Registre.RELIQUES_ID),
        }.Where(a => Constantes.CONTENANCE_ACTIVE || a.Portee != PorteeDAmelioration.Sejour).ToArray();

        /// Les améliorations ciblées, rangées par lieu dans l'ordre des lieux, puis du registre.
        public static IReadOnlyList<(string Assise, IReadOnlyList<(AmeliorationDeRenaissance Amelioration, Espece Espece)> Membres)> TribusParLieu()
        {
            var groupes = new List<(string, IReadOnlyList<(AmeliorationDeRenaissance, Espece)>)>();
            foreach (var assise in Assises.Toutes)
            {
                var membres = new List<(AmeliorationDeRenaissance, Espece)>();
                foreach (var a in Registre.Toutes)
                {
                    if (a.Portee != PorteeDAmelioration.Ciblee) continue;
                    var espece = Especes.ParId(a.Espece);
                    if (espece != null && espece.Assise == assise.Id) membres.Add((a, espece));
                }
                if (membres.Count > 0) groupes.Add((assise.Id, membres));
            }
            return groupes;
        }

        /// La portée, en mots : ce que l'amélioration touche au noyau.
        public static string PorteeDe(AmeliorationDeRenaissance amelioration)
        {
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Globale: return E.GROUPE_TOUTE_LA_MARE;
                case PorteeDAmelioration.Toucher: return E.GROUPE_TON_TOUCHER;
                case PorteeDAmelioration.Sejour: return E.GROUPE_TON_SEJOUR;
                case PorteeDAmelioration.Reliques: return E.GROUPE_TES_RELIQUES;
                default: return E.PORTEE_UNE_TRIBU;
            }
        }

        /// Le dernier rang, s'il y en a un (null : sans plafond).
        public static int? RangMaximum(AmeliorationDeRenaissance amelioration)
        {
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Toucher: return Constantes.RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER;
                case PorteeDAmelioration.Sejour: return Constantes.RANG_MAX_DE_L_AMELIORATION_DE_SEJOUR;
                case PorteeDAmelioration.Reliques: return Constantes.RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES;
                default: return null;
            }
        }

        public static string TexteDuRang(AmeliorationDeRenaissance amelioration, int rang)
        {
            var max = RangMaximum(amelioration);
            return max.HasValue
                ? Format.Remplir(E.RANG_SUR, rang.ToString(CultureInfo.InvariantCulture), max.Value.ToString(CultureInfo.InvariantCulture))
                : Format.Remplir(E.RANG_SEUL, rang.ToString(CultureInfo.InvariantCulture));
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

        /// <summary>
        /// Ce que fait une amélioration, en chiffres (2026-12-23, l'auteur ne comprenait pas « capte
        /// un peu plus ») : par rang, puis en tout au rang atteint. Les formules sont celles
        /// d'`Economie` : l'eau ajoute (`1 + 5 % × rang`), une tribu et le toucher multiplient
        /// (`1,5 ^ rang`). Les reliques gardent leur phrase, qui compte déjà.
        /// </summary>
        public static string EffetEnChiffres(AmeliorationDeRenaissance amelioration, int rang)
        {
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Globale:
                    return Format.Remplir(rang == 0 ? E.CHIFFRES_DE_L_EAU_RANG_ZERO : E.CHIFFRES_DE_L_EAU, Format.Pourcent(Constantes.AMELIORATION_GLOBALE_PAR_RANG),
                        Format.Pourcent(Constantes.AMELIORATION_GLOBALE_PAR_RANG * rang));
                case PorteeDAmelioration.Ciblee:
                    return Format.Remplir(rang == 0 ? E.CHIFFRES_D_UNE_TRIBU_RANG_ZERO : E.CHIFFRES_D_UNE_TRIBU, Multiplicateur(1 + Constantes.AMELIORATION_CIBLEE_PAR_RANG),
                        Multiplicateur(Math.Pow(1 + Constantes.AMELIORATION_CIBLEE_PAR_RANG, rang)));
                case PorteeDAmelioration.Toucher:
                    return Format.Remplir(rang == 0 ? E.CHIFFRES_DU_TOUCHER_RANG_ZERO : E.CHIFFRES_DU_TOUCHER, Multiplicateur(1 + Constantes.PART_PAR_RANG_DU_TOUCHER),
                        Multiplicateur(Math.Pow(1 + Constantes.PART_PAR_RANG_DU_TOUCHER, rang)));
                default:
                    return Format.Capitale(EffetDe(amelioration));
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
        /// noyau, rien d'autre (ticket #58). Aucune famille inventée. L'ordre est celui du
        /// registre à l'intérieur d'un groupe ; aucune n'est oubliée ni comptée deux fois.
        /// </summary>
        public static IReadOnlyList<(string Titre, IReadOnlyList<AmeliorationDeRenaissance> Membres)> Groupes()
        {
            var ordre = new (PorteeDAmelioration Portee, string Titre)[]
            {
                (PorteeDAmelioration.Globale, E.GROUPE_TOUTE_LA_MARE),
                (PorteeDAmelioration.Toucher, E.GROUPE_TON_TOUCHER),
                (PorteeDAmelioration.Sejour, E.GROUPE_TON_SEJOUR),
                (PorteeDAmelioration.Reliques, E.GROUPE_TES_RELIQUES),
                (PorteeDAmelioration.Ciblee, E.GROUPE_UNE_ESPECE),
            };
            var groupes = new List<(string, IReadOnlyList<AmeliorationDeRenaissance>)>();
            foreach (var (portee, titre) in ordre)
            {
                // Capacité éteinte (2026-12-21) : le séjour n'agrandit plus rien.
                if (portee == PorteeDAmelioration.Sejour && !Constantes.CONTENANCE_ACTIVE) continue;
                var membres = new List<AmeliorationDeRenaissance>();
                foreach (var a in Registre.Toutes) if (a.Portee == portee) membres.Add(a);
                if (membres.Count > 0) groupes.Add((titre, membres));
            }
            return groupes;
        }

        /// <summary>
        /// L'effet réel d'un rang de plus, lu sur une copie de la partie où le Souffle suffit
        /// juste : le réducteur achète, l'économie mesure. Null au maximum, ou quand le rang ne
        /// change rien qui se mesure maintenant (l'eau quand rien ne capte encore).
        /// </summary>
        public static string Effet(EtatJeu etat, AmeliorationDeRenaissance amelioration)
        {
            if (Economie.AmeliorationAuMaximum(etat, amelioration)) return null;
            var prix = Economie.CoutDAmelioration(etat, amelioration);
            var copie = etat with { Permanent = etat.Permanent with { Souffle = prix } };
            var apres = Reducteur.AcheterUneAmelioration(copie, amelioration.Id);
            if (ReferenceEquals(apres, copie)) return null;
            return EffetEntre(copie, apres, amelioration);
        }

        /// <summary>
        /// L'effet d'une amélioration entre deux états (un rang ou plusieurs), par les
        /// calculs du noyau. Une tribu n'est jamais nommée ici : la carte ou la ligne qui
        /// porte ce texte la nomme, ou non, selon `VueDesTribus`.
        /// </summary>
        public static string EffetEntre(EtatJeu avant, EtatJeu apres, AmeliorationDeRenaissance amelioration)
        {
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Globale:
                {
                    var debitAvant = Economie.ProductionTotaleParSeconde(avant);
                    var debitApres = Economie.ProductionTotaleParSeconde(apres);
                    return debitApres.Gt(debitAvant) ? Format.Remplir(E.APERCU_DEBIT, Format.Production(debitAvant), Format.Production(debitApres)) : null;
                }
                case PorteeDAmelioration.Ciblee:
                {
                    var espece = Especes.ParId(amelioration.Espece);
                    if (espece == null) return null;
                    var debitAvant = Economie.ProductionDeLEspece(avant, espece);
                    var debitApres = Economie.ProductionDeLEspece(apres, espece);
                    if (debitApres.Gt(debitAvant))
                        return Format.Remplir(E.APERCU_PRODUCTION, Format.Production(debitAvant), Format.Production(debitApres));
                    // Pas encore ralliée : l'effet de fond, exact, sans débit immédiat.
                    return Format.Remplir(E.APERCU_MULTIPLICATEUR, Multiplicateur(Economie.MultiplicateurDAmelioration(avant, espece)),
                        Multiplicateur(Economie.MultiplicateurDAmelioration(apres, espece)));
                }
                case PorteeDAmelioration.Toucher:
                    return Format.Remplir(E.APERCU_TOUCHER, Format.Production(Economie.ValeurDuToucher(avant)),
                        Format.Production(Economie.ValeurDuToucher(apres)));
                case PorteeDAmelioration.Sejour:
                    return Format.Remplir(E.APERCU_SEJOUR, Format.Pourcent(Economie.FacteurDuSejour(avant)),
                        Format.Pourcent(Economie.FacteurDuSejour(apres)));
                case PorteeDAmelioration.Reliques:
                    return Format.Remplir(E.APERCU_RELIQUES, Gardables(avant), Gardables(apres));
                default:
                    return null;
            }
        }

        static string Multiplicateur(double facteur) => facteur.ToString("0.##", Format.Chiffres);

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
                var ligne = Elements.Conteneur("apercu-de-tout-ligne");
                var tete = Elements.Conteneur("rangee entre");
                tete.Add(Elements.Texte("tu xs", entree.Nom));
                // Les tribus pas encore rencontrées : ni rangs ni effet, seulement ce qu'elles coûtent.
                var detail = entree.Anonyme
                    ? Format.Remplir(E.SOUFFLE_EN_RESERVE, Format.Cout(entree.Cout))
                    : Format.Remplir(E.APERCU_TOUT_RANGS_ET_COUT, entree.Avant, entree.Apres, Format.Cout(entree.Cout));
                tete.Add(Elements.Texte("chiffre souffle xs", detail));
                ligne.Add(tete);
                if (entree.Effet != null) ligne.Add(Elements.Texte("doux xs", entree.Effet));
                lignesDeLApercu.Add(ligne);
            }
            Elements.Montrer(effetDeLApercu, lecture.EffetSurLaMare != null);
            if (lecture.EffetSurLaMare != null) Elements.Poser(effetDeLApercu, lecture.EffetSurLaMare);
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

            // Toutes les possibilités du noyau comptent, montrées ou non : le geste reste le même.
            var unRangPayable = false;
            foreach (var carte in cartes)
            {
                unRangPayable |= !Economie.AmeliorationAuMaximum(etat, carte.Amelioration)
                    && reserve.Gte(Economie.CoutDAmelioration(etat, carte.Amelioration));
            }
            toutAmeliorer.SetEnabled(unRangPayable);
            toutAmeliorer.EnableInClassList("inactif", !unRangPayable);

            foreach (var carte in cartes) RafraichirLaCarte(carte, etat);
            // Un lieu dont aucune tribu ne se montre n'a pas de titre : rien n'annonce le plus bas.
            foreach (var (_, groupe, cartesDuLieu) in lieux)
            {
                var une = false;
                foreach (var carte in cartesDuLieu) une |= carte.Racine.style.display.value != DisplayStyle.None;
                Elements.Montrer(groupe, une);
            }
        }

        void RafraichirLaCarte(Carte carte, EtatJeu etat)
        {
            var amelioration = carte.Amelioration;
            if (amelioration.Portee == PorteeDAmelioration.Reliques)
            {
                // Dans la boucle des reliques, le corail décide combien on en garde.
                var boucle = BoucleDesReliques.Active(etat);
                Elements.Montrer(carte.Racine, !boucle);
                if (boucle) return;
            }
            if (carte.Espece != null)
            {
                var vue = VueDesTribus.De(etat, carte.Espece);
                Elements.Montrer(carte.Racine, vue != VueDeTribu.Inconnue);
                if (vue == VueDeTribu.Inconnue) return;
                Elements.Poser(carte.Nom, VueDesTribus.Nommable(vue) ? NomDe(amelioration) : VueDesTribus.Nom(etat, carte.Espece));
                Elements.Poser(carte.Etat, vue == VueDeTribu.Ralliee ? E.TRIBU_RALLIEE
                    : vue == VueDeTribu.Connue ? E.TRIBU_CONNUE_PAS_RALLIEE : E.TRIBU_APERCUE_PAS_RALLIEE);
            }
            var rang = Economie.RangDAmelioration(etat, amelioration.Id);
            var prix = Economie.CoutDAmelioration(etat, amelioration);
            Elements.Poser(carte.Rang, TexteDuRang(amelioration, rang));
            Elements.Poser(carte.Chiffre, EffetEnChiffres(amelioration, rang));
            // Le séjour, le toucher et les reliques ont un dernier rang : le prix cède alors la place à « max ».
            if (Economie.AmeliorationAuMaximum(etat, amelioration))
            {
                Elements.Poser(carte.Achat.Cout, E.AU_MAXIMUM);
                carte.Achat.Progresser(prix, prix);
                carte.Achat.Regler(false);
                Elements.Montrer(carte.Achat.Raison, false);
                Elements.Montrer(carte.Effet, false);
                return;
            }
            Elements.Poser(carte.Achat.Cout, Format.Remplir(E.SOUFFLE_EN_RESERVE, Format.Cout(prix)));
            // Sans effet mesurable maintenant (l'eau quand rien ne capte), l'effet de fond se dit.
            var effet = Effet(etat, amelioration) ?? (amelioration.Portee == PorteeDAmelioration.Globale ? E.EFFET_DE_FOND_DE_L_EAU : null);
            Elements.Montrer(carte.Effet, effet != null);
            if (effet != null) Elements.Poser(carte.Effet, effet);
            // Ticket #56 : le Souffle ne s'attend pas, il se gagne en rentrant dans l'œuf.
            carte.Achat.Expliquer(Disponibilites.EnSouffle(etat, prix));
        }
    }
}
