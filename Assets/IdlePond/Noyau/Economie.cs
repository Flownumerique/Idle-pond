using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// Sur quoi un terme agit (ticket #47) : toute la mare, une tribu ou un lieu, ou le seul toucher.
    public enum PorteeDeTerme { ToutLaMare, UneTribuOuUnLieu, LeToucher }

    /// Combien de temps un terme tient (ticket #47) : au-delà de la renaissance, ou seulement cette vie.
    public enum DureeDeTerme { Permanent, CetteVie }

    /// La portée et la durée d'un terme : une lecture, jamais une règle.
    public sealed record NatureDeTerme(PorteeDeTerme Portee, DureeDeTerme Duree);

    /// <summary>
    /// IdlePond — production, coûts, seuils.
    ///
    /// UN SEUL CANAL DE REVENU — noyau v1.0 §10 : les espèces. Et une espèce est un
    /// générateur avec un NIVEAU (§1.3) : on la débloque une fois, on monte son
    /// niveau, l'effet est immédiat. Plus aucune population n'est simulée, donc plus
    /// rien ne varie à l'intérieur d'un pas de tick.
    ///
    /// Les multiplicateurs qui s'ajoutent au canal sont des TermeDeFormule nommés,
    /// jamais des facteurs anonymes : c'est ce qui rend le détail de captation
    /// auditable (§7.5 règle 3, §8.2).
    /// </summary>
    public static class Economie
    {
        /* ─── Seuils de jalon ───────────────────────────────────────────────────────*/

        /// <summary>
        /// Multiplicateur de seuil d'une espèce, d'après son NIVEAU (§2.C).
        ///
        /// La table donne le multiplicateur CUMULÉ lu au seuil : on retient celui du
        /// seuil le plus haut franchi, on ne multiplie pas les colonnes entre elles.
        /// Le niveau cent vaut ×16, jamais ×1024 — et `D = 2.31` a été calibré contre
        /// cette lecture-là.
        ///
        /// Il se lit sur le niveau courant, donc il tombe à l'ACHAT et se reperd à
        /// la renaissance avec le niveau. Le seul acquis qui survit est le drapeau
        /// permanent, plus bas.
        /// </summary>
        public static double MultiplicateurDeSeuil(int niveau)
        {
            var multiplicateur = 1.0;
            foreach (var palier in Constantes.SEUILS_DE_JALON)
                if (niveau >= palier.Seuil) multiplicateur = palier.MultiplicateurCumule;
            return multiplicateur;
        }

        /// <summary>
        /// Bonus global des espèces ayant DÉJÀ atteint le niveau cent (§2.C).
        /// Définitif, conservé à la renaissance, additif entre espèces.
        /// </summary>
        public static double MultiplicateurDesDrapeaux(EtatJeu etat) =>
            1 + Constantes.BONUS_GLOBAL_A_CENT_INDIVIDUS * etat.Permanent.EspecesAyantAtteintCent.Count;

        /* ─── Production ────────────────────────────────────────────────────────────*/

        /// <summary>
        /// Débit de base d'une espèce, mana/s par niveau.
        ///
        /// « Chaque espèce nouvelle a un débit de base égal à la somme de toutes les
        /// précédentes : elle double donc l'assiette additive à niveaux égaux. » Le
        /// reste de `D` est porté par le multiplicateur de profondeur, plus bas — le
        /// bestiaire seul ne le porte pas, puisque deux paliers sur trois n'apportent
        /// aucune espèce.
        /// </summary>
        public static Decimal DebitBaseDeLEspece(Espece espece) => Echelles.DebitBaseDuRang(espece.Rang);

        /* ─── Améliorations — noyau v1.0 §4.2 ───────────────────────────────────────*/

        public static int RangDAmelioration(EtatJeu etat, string id) =>
            etat.Permanent.AmeliorationsDeRenaissance.TryGetValue(id, out var rang) ? rang : 0;

        /// <summary>
        /// Le débit de base d'une espèce, augmenté de l'amélioration GLOBALE : une PART de ce
        /// débit, `1 + k × rang`, pour toutes les espèces, présentes et futures (#165 Q2,
        /// 2026-12-14). Jusque-là elle AJOUTAIT `k × rang` mana/s : +25 % au vairon, presque
        /// rien au-delà du Gour (Finding 19). Une part vaut autant partout ; elle ne touche ni
        /// le toucher ni le débit ambiant.
        ///
        /// Le coût d'un niveau ne le lit PAS : il lit `DebitBaseDeLEspece`. Améliorer ne
        /// renchérit rien.
        /// </summary>
        public static Decimal DebitAmeliore(EtatJeu etat, Espece espece)
        {
            var rang = RangDAmelioration(etat, AmeliorationsDeRenaissance.GLOBALE_ID);
            if (rang == 0) return DebitBaseDeLEspece(espece);
            return DebitBaseDeLEspece(espece).Mul(1 + Constantes.AMELIORATION_GLOBALE_PAR_RANG * rang);
        }

        /// L'amélioration CIBLÉE de l'espèce : `(1 + c) ^ rang`, empilable, 1 à rang 0.
        public static double MultiplicateurDAmelioration(EtatJeu etat, Espece espece) =>
            Math.Pow(1 + Constantes.AMELIORATION_CIBLEE_PAR_RANG, RangDAmelioration(etat, AmeliorationsDeRenaissance.CibleeDe(espece.Id).Id));

        /// <summary>
        /// Multiplicateur global accordé par la profondeur ouverte.
        ///
        /// Il porte la part de `D` que le bestiaire ne porte pas : sans lui, la
        /// production croîtrait de 26 % par palier là où le coût croît de 140 %, et
        /// l'écart se composerait jusqu'à rendre les cycles profonds interminables.
        /// </summary>
        public static Decimal MultiplicateurDeProfondeur(EtatJeu etat) =>
            Echelles.PuissanceDuMultiplicateurDePalier(Math.Max(0, etat.Cycle.PaliersOuverts - 1));

        /// <summary>
        /// Multiplicateur global du niveau du héros — spec 2026-09-17 [D2].
        ///
        /// `(1 + b) ^ (niveau − 1)` : au niveau 1 il vaut exactement 1, et un cycle
        /// dont le héros n'a jamais grandi produit ce qu'il produisait avant ce terme.
        /// Sa part de `D` est retirée au multiplicateur de profondeur, pas ajoutée
        /// par-dessus : voir `MultiplicateurDePalier` dans `Constantes.cs`.
        /// </summary>
        public static double MultiplicateurDuHeros(EtatJeu etat) =>
            Math.Pow(1 + Constantes.BONUS_PAR_NIVEAU_DU_HEROS, Math.Max(0, etat.Cycle.NiveauDuHeros - 1));

        /// <summary>
        /// Tous les multiplicateurs globaux de la production, un seul produit — la
        /// source commune à chaque espèce, au total, ET à la politique du simulateur
        /// (`Simulateur`). Un multiplicateur ajouté ici vaut pour les trois sans
        /// resaisie : une liste recopiée à la main, plutôt que prise ici, est
        /// exactement ce qui avait laissé la densité hors du calcul du gain simulé
        /// (revue de qualité de la tâche 9, finding 2).
        ///
        /// `ECHELLE_DE_PRODUCTION` y entre aussi, malgré son statut de simple cadran :
        /// elle doit multiplier TOUT ce qui produit, pas seulement le total, sous
        /// peine de refaire diverger la somme par espèce du total dès qu'elle
        /// bougera (revue de qualité de la tâche 9, minor A). Les deux détails la
        /// montrent dès qu'elle n'est plus neutre (`LigneDeLEchelle`).
        /// </summary>
        public static Decimal MultiplicateursGlobaux(EtatJeu etat) =>
            MultiplicateurDeProfondeur(etat)
                .Mul(Densite.Multiplicateur(etat))
                .Mul(MultiplicateurDuHeros(etat))
                .Mul(MultiplicateurDesDrapeaux(etat))
                .Mul(Constantes.ECHELLE_DE_PRODUCTION)
                .Fois(BoucleDesReliques.ForceDesReliques(etat))
                .Fois(BoucleDesReliques.ForceDuSavoir(etat))
                .Fois(Representants.ForceDuReveil(etat))
                .Fois(CorailNourri.ForceDesNoyaux(etat))
                .Fois(Royaume.ForceDesSeuils(etat));

        /// Ce qu'une espèce apporte à l'assiette additive, avant les multiplicateurs globaux.
        static Decimal DebitDeLEspece(EtatJeu etat, Espece espece)
        {
            if (!etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) || !vivante.Debloquee || vivante.Niveau == 0)
                return new Decimal(0);
            // Une tribu en voyage ne capte plus : son mana est promis, pas produit.
            if (Expeditions.Manque(etat, espece.Id)) return new Decimal(0);
            // Un lieu fouillé se tait, tout ou partie (boucle des reliques).
            var reste = Fouilles.PartQuiReste(etat, espece);
            if (reste == 0) return new Decimal(0);
            return DebitAmeliore(etat, espece)
                .Mul(vivante.Niveau)
                .Mul(MultiplicateurDeSeuil(vivante.Niveau))
                .Mul(MultiplicateurDAmelioration(etat, espece))
                .Fois(MultiplicateurDeLieu(etat, espece))
                .Fois(MultiplicateurDesReliques(etat, espece))
                .Fois(Royaume.ForceDuNiveau(etat, vivante.Niveau))
                .Fois(BoucleDesReliques.ForceDuStade(etat, espece))
                .Fois(Eaux.ForceDeLaPrise(etat, espece))
                .Fois(reste);
        }

        /// Ce qu'une espèce donne réellement par seconde, tous termes nommés appliqués.
        public static Decimal ProductionDeLEspece(EtatJeu etat, Espece espece)
        {
            if (espece.Palier >= etat.Cycle.PaliersOuverts) return new Decimal(0);
            return DebitDeLEspece(etat, espece).Mul(MultiplicateursGlobaux(etat));
        }

        /// <summary>
        /// Ce que l'ambiant apporte RÉELLEMENT à la production, multiplicateurs globaux
        /// compris — §7.5 règle 3 : même un débit qui n'appartient à aucune espèce doit
        /// cibler un `TermeDeFormule`, jamais flotter hors du registre. Aucun facteur de
        /// niveau : depuis la spec du toucher (2026-10-11), ce que le héros capte, il le
        /// capte quand on touche (`ValeurDuToucher`). Le multiplicateur global du niveau,
        /// lui, s'applique à l'ambiant comme à tout ce qui produit.
        /// </summary>
        public static Decimal ProductionAmbiante(EtatJeu etat) =>
            new Decimal(Constantes.DEBIT_AMBIANT).Mul(MultiplicateursGlobaux(etat));

        /// <summary>
        /// La somme des espèces débloquées, PLUS l'ambiant — noyau v1.0 §10 : un seul
        /// canal pour le bestiaire, et l'ambiant pour empêcher l'état DÉGÉNÉRÉ où plus
        /// rien ne produirait jamais (RESULTATS.md, finding 3, tâche 9). Le premier
        /// achat, lui, est tenu par la charge de départ (`MANA_A_LA_SORTIE_DE_L_OEUF`,
        /// voir son commentaire dans `Constantes.cs`) — les deux mécanismes répondent à
        /// des besoins différents et ne se remplacent pas l'un l'autre.
        ///
        /// Construite à partir de `ProductionDeLEspece` et `ProductionAmbiante`, pas
        /// d'un second calcul de l'assiette : deux formules tenues manuellement en
        /// synchronisation sont exactement ce qui avait fait nourrir le multiplicateur
        /// de densité de deux grandeurs différentes. Un seul calcul, appelé une fois par
        /// espèce plus une fois pour l'ambiant, ne peut plus diverger de lui-même.
        /// </summary>
        public static Decimal ProductionTotaleParSeconde(EtatJeu etat)
        {
            var especes = new Decimal(0);
            foreach (var espece in Especes.Toutes) especes = especes.Add(ProductionDeLEspece(etat, espece));
            return especes.Add(ProductionAmbiante(etat));
        }

        /// <summary>
        /// Ce que l'ambiant vaut BRUT, nommé — `DEBIT_AMBIANT` avant tout multiplicateur.
        /// Vit ICI, à côté du total qu'il explique, plutôt que dans `DetailDeCaptation` :
        /// ce dernier est attributable à UNE espèce, et l'ambiant n'en porte aucune.
        /// </summary>
        public static IReadOnlyList<LigneDeCaptation> DetailDeLAmbiant(EtatJeu etat) => new[]
        {
            new LigneDeCaptation(TermeDeFormule.DebitAmbiant, Constantes.DEBIT_AMBIANT, new SourceDeTerme(QuoiSource.Profondeur, etat.Cycle.PaliersOuverts)),
        };

        /* ─── Compter les siens — 2026-11-14 ────────────────────────────────────────
         * Sans le nœud, l'écran ne dit de chaque espèce que sa part du tout, en pente ; avec,
         * il montre son débit exact et le détail de sa captation.
         */

        /// Vrai quand le héros sait compter les siens (capacité `LectureDebits`).
        public static bool LitLesDebits(EtatJeu etat) => Automatismes.Capacites(etat).Contains(CapaciteId.LectureDebits);

        /// La part d'une espèce dans ce qui est capté, entre 0 et 1. Zéro si rien ne produit.
        public static double PartDeLEspece(EtatJeu etat, Espece espece) => Part(etat, ProductionDeLEspece(etat, espece));

        /// La part de l'ambiant : avec celles des espèces, elle fait le tout.
        public static double PartDeLAmbiant(EtatJeu etat) => Part(etat, ProductionAmbiante(etat));

        static double Part(EtatJeu etat, Decimal production)
        {
            var total = ProductionTotaleParSeconde(etat);
            return total.Lte(0) ? 0 : production.Div(total).ToNumber();
        }

        /// Ce que le niveau du héros fait à toute la production : son multiplicateur global.
        public static IReadOnlyList<LigneDeCaptation> DetailDuHeros(EtatJeu etat) => new[]
        {
            new LigneDeCaptation(
                TermeDeFormule.MultiplicateurHeros, MultiplicateurDuHeros(etat), new SourceDeTerme(QuoiSource.Heros, etat.Cycle.NiveauDuHeros)),
        };

        /// <summary>
        /// La nature d'une ligne du détail (ticket #47) : sur quoi elle agit, et si elle survit à la
        /// renaissance. Pure lecture de l'endroit où le noyau range chaque terme — le niveau, la
        /// profondeur, la densité, les bonus de lieu et les reliques vivent dans le cycle et se
        /// perdent avec lui ; les drapeaux et les améliorations de renaissance sont permanents.
        /// Ne change aucun calcul.
        /// </summary>
        public static NatureDeTerme NatureDeLaLigne(LigneDeCaptation ligne)
        {
            switch (ligne.Terme)
            {
                case TermeDeFormule.BaseDuToucher:
                case TermeDeFormule.MultiplicateurDuToucher:
                    return new NatureDeTerme(PorteeDeTerme.LeToucher, DureeDeTerme.Permanent);
                case TermeDeFormule.AmeliorationGlobale:
                    return new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.Permanent);
                case TermeDeFormule.MultiplicateurAmelioration:
                    return new NatureDeTerme(PorteeDeTerme.UneTribuOuUnLieu, DureeDeTerme.Permanent);
                case TermeDeFormule.Niveau:
                    // Le niveau du héros multiplie son toucher ; celui d'une tribu ne vaut que pour elle.
                    return new NatureDeTerme(
                        ligne.Source.Quoi == QuoiSource.Heros ? PorteeDeTerme.LeToucher : PorteeDeTerme.UneTribuOuUnLieu,
                        DureeDeTerme.CetteVie);
            }
            switch (ligne.Source.Quoi)
            {
                case QuoiSource.DrapeauxPermanents:
                case QuoiSource.Echelle:
                case QuoiSource.Savoir:
                    return new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.Permanent);
                case QuoiSource.Profondeur:
                case QuoiSource.Densite:
                case QuoiSource.Heros:
                case QuoiSource.ReliquesDeLaMare:
                case QuoiSource.Reveil:
                case QuoiSource.Corail:
                case QuoiSource.Seuils:
                    return new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.CetteVie);
                case QuoiSource.Palier:
                    return new NatureDeTerme(PorteeDeTerme.UneTribuOuUnLieu, DureeDeTerme.Permanent);
                default:
                    // Niveau d'une tribu, bonus de lieu, reliques, voyage : propres à une tribu ou un lieu, pour cette vie.
                    return new NatureDeTerme(PorteeDeTerme.UneTribuOuUnLieu, DureeDeTerme.CetteVie);
            }
        }

        /// La nature des trois facteurs de la capacité : la contenance gardée, l'acquis du séjour,
        /// le savoir. La contenance vaut pour toute la mare ; seul l'acquis du séjour se perd.
        public static NatureDeTerme NatureDeLaContenanceGardee { get; } = new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.Permanent);
        public static NatureDeTerme NatureDeLAcquisDeSejour { get; } = new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.CetteVie);
        public static NatureDeTerme NatureDuSavoir { get; } = new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.Permanent);

        /* ─── Toucher la mare — spec du 2026-10-11 ──────────────────────────────────*/

        /// Le rang de l'amélioration du toucher, borné à son dernier rang.
        static int RangDuToucher(EtatJeu etat) =>
            Math.Min(RangDAmelioration(etat, AmeliorationsDeRenaissance.TOUCHER_ID), Constantes.RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER);

        /// Ce que l'amélioration du toucher fait à un toucher : `(1 + part) ^ rang`, 1 à rang 0.
        public static double MultiplicateurDuToucher(EtatJeu etat)
        {
            var rang = RangDuToucher(etat);
            return rang <= 0 ? 1 : Math.Pow(1 + Constantes.PART_PAR_RANG_DU_TOUCHER, rang);
        }

        /// Le séjour d'un toucher, en secondes (spec du 2026-11-14) : `0,25 × (1 + 0,1 × rang)`.
        public static double SejourDuToucher(EtatJeu etat) =>
            Constantes.SECONDES_DE_SEJOUR_PAR_TOUCHER * (1 + Constantes.PART_DE_SEJOUR_PAR_RANG_DU_TOUCHER * RangDuToucher(etat));

        /// <summary>
        /// Ce qu'un toucher rapporte, avant le plafond de la contenance : la même forme que
        /// l'ancien débit du héros — base × niveau × multiplicateurs globaux — plus le
        /// multiplicateur de l'amélioration du toucher.
        /// </summary>
        public static Decimal ValeurDuToucher(EtatJeu etat) =>
            new Decimal(Constantes.BASE_DU_TOUCHER)
                .Mul(etat.Cycle.NiveauDuHeros)
                .Mul(MultiplicateursGlobaux(etat))
                .Fois(MultiplicateurDuToucher(etat));

        /// <summary>
        /// Le détail d'un toucher (§8.2), pour la fiche du héros : le produit de ses lignes
        /// est `ValeurDuToucher`. Les multiplicateurs globaux y sont dépliés terme à terme,
        /// comme dans `DetailDeCaptation`.
        /// </summary>
        public static IReadOnlyList<LigneDeCaptation> DetailDuToucher(EtatJeu etat)
        {
            var niveau = etat.Cycle.NiveauDuHeros;
            var heros = new SourceDeTerme(QuoiSource.Heros, niveau);
            var densite = Densite.DuSejour(etat);
            var lignes = new List<LigneDeCaptation>
            {
                new LigneDeCaptation(TermeDeFormule.BaseDuToucher, Constantes.BASE_DU_TOUCHER, heros),
                new LigneDeCaptation(TermeDeFormule.Niveau, niveau, heros),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurProfondeur, MultiplicateurDeProfondeur(etat).ToNumber(), new SourceDeTerme(QuoiSource.Profondeur, etat.Cycle.PaliersOuverts)),
                new LigneDeCaptation(TermeDeFormule.MultiplicateurDensite, Densite.Multiplicateur(etat), new SourceDeTerme(QuoiSource.Densite, densite)),
                new LigneDeCaptation(TermeDeFormule.MultiplicateurHeros, MultiplicateurDuHeros(etat), heros),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurDrapeau, MultiplicateurDesDrapeaux(etat),
                    new SourceDeTerme(QuoiSource.DrapeauxPermanents, etat.Permanent.EspecesAyantAtteintCent.Count)),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurDuToucher, MultiplicateurDuToucher(etat),
                    new SourceDeTerme(QuoiSource.AmeliorationDeRenaissance, RangDuToucher(etat))),
            };
            AjouterLaBoucle(lignes, etat);
            var echelle = LigneDeLEchelle(Constantes.ECHELLE_DE_PRODUCTION);
            if (echelle != null) lignes.Add(echelle);
            return lignes;
        }

        /// Les reliques et les savoirs de la boucle, qui valent pour toute la mare. Rien hors de la boucle.
        static void AjouterLaBoucle(List<LigneDeCaptation> lignes, EtatJeu etat)
        {
            if (!BoucleDesReliques.Active(etat)) return;
            lignes.RemoveAll(l => l.Terme == TermeDeFormule.MultiplicateurDeReliques);
            lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDeReliques, BoucleDesReliques.ForceDesReliques(etat),
                new SourceDeTerme(QuoiSource.ReliquesDeLaMare, etat.Cycle.Reliques.Count)));
            lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDuSavoir, BoucleDesReliques.ForceDuSavoir(etat),
                new SourceDeTerme(QuoiSource.Savoir, BoucleDesReliques.TribusAuStadeIV(etat))));
            var seuils = Royaume.ForceDesSeuils(etat);
            if (seuils != 1) lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDesSeuils, seuils, new SourceDeTerme(QuoiSource.Seuils, etat.Permanent.Offrandes)));
            var noyaux = CorailNourri.ForceDesNoyaux(etat);
            if (noyaux != 1) lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDuCorail, noyaux, new SourceDeTerme(QuoiSource.Corail, CorailNourri.NiveauxDeNoyaux(etat))));
            var reveil = Representants.ForceDuReveil(etat);
            if (reveil != 1) lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDuReveil, reveil, new SourceDeTerme(QuoiSource.Reveil, 1)));
        }

        /// <summary>
        /// La ligne de l'échelle de production (`MultiplicateursGlobaux`), dans les deux détails :
        /// null tant qu'elle est neutre, comme le voyage n'a de ligne que pendant le voyage. Sans
        /// elle, le produit des lignes cesserait de dire vrai dès que l'échelle quitterait 1.
        /// </summary>
        public static LigneDeCaptation LigneDeLEchelle(double echelle) =>
            echelle == 1 ? null : new LigneDeCaptation(TermeDeFormule.EchelleDeProduction, echelle, new SourceDeTerme(QuoiSource.Echelle, echelle));

        /// <summary>
        /// Détail de la captation (§8.2) : chaque terme actif attribuable à sa source.
        /// C'est la contrepartie obligatoire d'un effet appliqué silencieusement.
        /// </summary>
        public static IReadOnlyList<LigneDeCaptation> DetailDeCaptation(EtatJeu etat, Espece espece)
        {
            var niveau = etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) ? vivante.Niveau : 0;
            var densite = Densite.DuSejour(etat);
            var rangDeLaGlobale = RangDAmelioration(etat, AmeliorationsDeRenaissance.GLOBALE_ID);
            var rangDeLaCiblee = RangDAmelioration(etat, AmeliorationsDeRenaissance.CibleeDe(espece.Id).Id);
            var lignes = new List<LigneDeCaptation>
            {
                new LigneDeCaptation(TermeDeFormule.Niveau, niveau, new SourceDeTerme(QuoiSource.Niveau, niveau)),
                new LigneDeCaptation(
                    TermeDeFormule.TauxBase, DebitBaseDeLEspece(espece).ToNumber(), new SourceDeTerme(QuoiSource.Palier, espece.Palier)),
                new LigneDeCaptation(
                    TermeDeFormule.AmeliorationGlobale,
                    DebitAmeliore(etat, espece).Div(DebitBaseDeLEspece(espece)).ToNumber(),
                    new SourceDeTerme(QuoiSource.AmeliorationDeRenaissance, rangDeLaGlobale)),
                new LigneDeCaptation(TermeDeFormule.MultiplicateurJalon, MultiplicateurDeSeuil(niveau), new SourceDeTerme(QuoiSource.Niveau, niveau)),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurAmelioration, MultiplicateurDAmelioration(etat, espece), new SourceDeTerme(QuoiSource.AmeliorationDeRenaissance, rangDeLaCiblee)),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurDrapeau, MultiplicateurDesDrapeaux(etat),
                    new SourceDeTerme(QuoiSource.DrapeauxPermanents, etat.Permanent.EspecesAyantAtteintCent.Count)),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurProfondeur, MultiplicateurDeProfondeur(etat).ToNumber(), new SourceDeTerme(QuoiSource.Profondeur, etat.Cycle.PaliersOuverts)),
                new LigneDeCaptation(TermeDeFormule.MultiplicateurDensite, Densite.Multiplicateur(etat), new SourceDeTerme(QuoiSource.Densite, densite)),
                new LigneDeCaptation(TermeDeFormule.MultiplicateurHeros, MultiplicateurDuHeros(etat), new SourceDeTerme(QuoiSource.Heros, etat.Cycle.NiveauDuHeros)),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurDeLieu, MultiplicateurDeLieu(etat, espece),
                    new SourceDeTerme(QuoiSource.BonusDeLieu, RegistreDesBonus.DuLieu(espece.Assise).Sum(b => RangDeBonus(etat, b.Id)))),
                new LigneDeCaptation(
                    TermeDeFormule.MultiplicateurDeReliques, MultiplicateurDesReliques(etat, espece),
                    new SourceDeTerme(QuoiSource.Reliques, ReliquesVisant(etat, espece).Count())),
            };
            // Une tribu en voyage ne capte rien (`DebitDeLEspece`) : sans ce facteur nul, le
            // produit des lignes dirait ce qu'elle capterait si elle était là.
            if (Expeditions.Manque(etat, espece.Id))
                lignes.Add(new LigneDeCaptation(TermeDeFormule.EnExpedition, 0, new SourceDeTerme(QuoiSource.Expedition, 1)));
            AjouterLaBoucle(lignes, etat);
            var evoluee = BoucleDesReliques.ForceDuStade(etat, espece);
            if (evoluee != 1) lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDuStade, evoluee, new SourceDeTerme(QuoiSource.Stade, 3)));
            var portee = Eaux.ForceDeLaPrise(etat, espece);
            if (portee != 1) lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDeLaPrise, portee, new SourceDeTerme(QuoiSource.EauPrise, 1)));
            var auRoyaume = Royaume.ForceDuNiveau(etat, niveau);
            if (auRoyaume != 1) lignes.Add(new LigneDeCaptation(TermeDeFormule.MultiplicateurDuRoyaume, auRoyaume, new SourceDeTerme(QuoiSource.Royaume, niveau)));
            var reste = Fouilles.PartQuiReste(etat, espece);
            if (reste != 1) lignes.Add(new LigneDeCaptation(TermeDeFormule.EnFouille, reste, new SourceDeTerme(QuoiSource.Fouille, 1)));
            var echelle = LigneDeLEchelle(Constantes.ECHELLE_DE_PRODUCTION);
            if (echelle != null) lignes.Add(echelle);
            return lignes;
        }

        /* ─── Coûts ─────────────────────────────────────────────────────────────────*/

        /// <summary>
        /// Facteur appliqué à un terme de coût par les succès acquis.
        ///
        /// Il vit ici plutôt que dans `RegleDesSucces` pour que les dépendances restent à
        /// sens unique : `RegleDesSucces` lit la production, l'économie lit les effets. Un
        /// cycle d'imports entre les deux tiendrait à l'exécution et tomberait au
        /// premier changement d'ordre d'initialisation.
        /// </summary>
        public static double FacteurDeSucces(EtatJeu etat, TermeDeFormule terme)
        {
            var facteur = 1.0;
            foreach (var succes in RegistreDesSucces.Tous)
            {
                var effet = succes.Effet;
                if (effet == null || effet.Genre == GenreDEffetDeSucces.Verbe) continue;
                if (effet.Terme != terme) continue;
                // Lu directement, jamais via `RegleDesSucces` : ce module y est importé,
                // et un cycle d'imports tiendrait à l'exécution pour tomber au premier
                // changement d'ordre d'initialisation.
                if (!etat.Permanent.Succes.ContainsKey(succes.Id)) continue;
                // `Part` est la fraction retirée d'un coût, ou ajoutée à un plafond.
                facteur *= effet.Genre == GenreDEffetDeSucces.ReductionCout ? 1 - effet.Part : 1 + effet.Part;
            }
            return facteur;
        }

        /// <summary>
        /// Technique, succès et bonus se composent sur un même terme, chacun nommé et
        /// attribuable. `assise` est le lieu de ce qu'on paie — l'espèce, le palier — et ne
        /// sert qu'aux bonus de lieu ; null, seuls les bonus valables partout comptent.
        /// </summary>
        static double FacteurDeCout(EtatJeu etat, TermeDeFormule terme, string assise = null) =>
            Technique.FacteurDeTechnique(etat, terme) * FacteurDeSucces(etat, terme) * FacteurDeBonus(etat, terme, assise);

        /// Coût d'origine d'un palier, avant tout levier. Le palier 0 est ouvert au départ.
        public static Decimal CoutBaseDuPalier(int cible) =>
            Echelles.PuissanceDeG(Math.Max(0, cible - 1)).Mul(Constantes.COUT_CREUSER_AU_PALIER_1);

        /// <summary>
        /// Ce que coûte de descendre d'un palier — un seul puits, noyau v1.0 §3.1.
        ///
        ///   coût_base(palier) × technique × succès
        ///
        /// `f` valait 1 depuis toujours : le noyau v1.0 §3.1 ferme [P5] et retire le
        /// tarif réduit qu'un palier déjà atteint dans une vie passée payait avant le
        /// 2026-09-09. Retraverser coûte exactement ce qu'un creusement neuf coûterait
        /// — la profondeur maximale atteinte n'entre plus dans ce calcul.
        /// </summary>
        public static Decimal CoutDeDescente(EtatJeu etat, int cible) =>
            CoutBaseDuPalier(cible)
                .Mul(Technique.FacteurDeTechnique(etat, TermeDeFormule.CoutCreuser))
                .Mul(FacteurDeSucces(etat, TermeDeFormule.CoutCreuser))
                .Fois(FacteurDeBonus(etat, TermeDeFormule.CoutCreuser, LieuDuPalier(cible)));

        /// <summary>
        /// Ce que coûte de débloquer une espèce — noyau v1.0 §1.3.
        ///
        ///   coût_base(palier de l'espèce) × COUT_DEBLOCAGE_RATIO
        ///
        /// Une fois par espèce et par vie. Le déblocage suit le coût de son palier
        /// plutôt qu'une échelle à lui : c'est la profondeur où elle vit qui dit ce
        /// qu'il en coûte de l'atteindre.
        ///
        /// La densité n'entre plus ici. Elle payait la reconviction (GDD §7.1) tant
        /// qu'il y avait une population à reconvaincre ; elle n'a plus qu'un seul
        /// débouché, la production, par le multiplicateur de densité, et le coût de
        /// déblocage est redevenu un levier ordinaire.
        /// </summary>
        public static Decimal CoutDeDeblocage(EtatJeu etat, Espece espece) =>
            // « Coquille épaisse », dans la boucle des reliques : la Noue rejoint le héros sans rien demander.
            espece.Assise == "noue" && BoucleDesReliques.Habitude(etat, BoucleDesReliques.COQUILLE_EPAISSE) ? Decimal.Zero
            : CoutBaseDuPalier(espece.Palier)
                .Mul(Constantes.COUT_DEBLOCAGE_RATIO)
                .Mul(FacteurDeCout(etat, TermeDeFormule.CoutDeblocage, espece.Assise))
                .Fois(1 - CorailNourri.Somme(etat, EffetDeCorail.AccueilMoinsCher));

        /// <summary>
        /// Coût du niveau suivant. Achat répétable de la boucle, ×1.15.
        ///
        /// Il suit le débit de base de SON espèce, donc le temps de remboursement d'un
        /// niveau est le même pour la première espèce et pour la vingt et unième.
        /// </summary>
        public static Decimal CoutDeNiveau(EtatJeu etat, Espece espece, int niveau) =>
            DebitBaseDeLEspece(espece)
                .Mul(Constantes.COUT_NIVEAU_PAR_DEBIT)
                .Mul(Echelles.PuissanceDuCoutDeNiveau(Math.Max(0, niveau)))
                .Mul(FacteurDeCout(etat, TermeDeFormule.CoutNiveau, espece.Assise))
                .Fois(1 - CorailNourri.Somme(etat, EffetDeCorail.NiveauxMoinsChers));

        /// <summary>
        /// Ce que coûte de faire grandir le héros de `niveau` à `niveau + 1` — spec
        /// 2026-09-17 [D3] : une fraction du coût du palier de même rang, donc `g^(n−1)`.
        /// Le joueur optimal en paie à peu près un par palier, et c'est ce qui autorise
        /// le rebudget de `D` dans `MultiplicateurDePalier`.
        /// </summary>
        public static Decimal CoutDeCroissance(EtatJeu etat, int niveau) =>
            Echelles.PuissanceDeG(Math.Max(0, niveau - 1))
                .Mul(Constantes.COUT_CREUSER_AU_PALIER_1)
                .Mul(Constantes.RATIO_COUT_DE_CROISSANCE)
                .Mul(FacteurDeCout(etat, TermeDeFormule.CoutCroissance));

        /// <summary>
        /// Ce que coûte le rang suivant d'une amélioration, EN SOUFFLE — spec 2026-09-17
        /// [D6]. Géométrique : `base × ratio ^ rang`. `CoutAmelioration` est un terme
        /// de coût nommé, donc la technique et les succès pourront le viser.
        /// </summary>
        public static Decimal CoutDAmelioration(EtatJeu etat, AmeliorationDeRenaissance amelioration)
        {
            double @base, ratio;
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Globale:
                    @base = Constantes.SOUFFLE_COUT_D_AMELIORATION_GLOBALE;
                    ratio = Constantes.RATIO_COUT_D_AMELIORATION;
                    break;
                case PorteeDAmelioration.Sejour:
                    @base = Constantes.SOUFFLE_COUT_D_AMELIORATION_DE_SEJOUR;
                    ratio = Constantes.RATIO_COUT_D_AMELIORATION_DE_SEJOUR;
                    break;
                case PorteeDAmelioration.Toucher:
                    @base = Constantes.SOUFFLE_COUT_D_AMELIORATION_DU_TOUCHER;
                    ratio = Constantes.RATIO_COUT_D_AMELIORATION_DU_TOUCHER;
                    break;
                case PorteeDAmelioration.Reliques:
                    @base = Constantes.SOUFFLE_COUT_D_AMELIORATION_DES_RELIQUES;
                    ratio = Constantes.RATIO_COUT_D_AMELIORATION_DES_RELIQUES;
                    break;
                default:
                    @base = Constantes.SOUFFLE_COUT_D_AMELIORATION_CIBLEE;
                    ratio = Constantes.RATIO_COUT_D_AMELIORATION;
                    break;
            }
            return new Decimal(@base)
                .Mul(Decimal.Pow(ratio, RangDAmelioration(etat, amelioration.Id)))
                .Mul(FacteurDeCout(etat, TermeDeFormule.CoutAmelioration));
        }

        /* ─── Les achats en lot (2026-11-13) ────────────────────────────────────────
         * Un lot n'est pas une règle de plus : c'est le même achat, répété tant qu'il est
         * payable. Le prix d'un lot est la somme exacte de ce que coûteraient ses achats un
         * à un — rien n'est remisé, rien n'est arrondi.
         */

        /// <summary>
        /// Le cran que vise « monter jusqu'au seuil » : le prochain seuil de jalon (10, 25,
        /// 50, 100), puis la centaine suivante une fois tous les seuils franchis.
        /// </summary>
        public static int ProchainSeuilDeNiveau(int niveau)
        {
            foreach (var seuil in Constantes.SEUILS_DE_JALON)
                if (seuil.Seuil > niveau) return seuil.Seuil;
            return (niveau / 100 + 1) * 100;
        }

        /// <summary>
        /// Ce que « monter jusqu'au seuil » achèterait à l'instant : combien de crans, pour
        /// combien de mana. Il s'arrête au seuil visé ou au dernier cran payable, le premier
        /// des deux. Zéro cran si le premier n'est pas payable ; `Cout` porte alors le prix
        /// de ce premier cran, pour que l'écran montre ce qu'il manque.
        /// </summary>
        public static (int Crans, Decimal Cout) LotDeNiveaux(EtatJeu etat, Espece espece)
        {
            if (!etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) || !vivante.Debloquee)
                return (0, Decimal.Zero);
            var cible = ProchainSeuilDeNiveau(vivante.Niveau);
            var total = Decimal.Zero;
            var crans = 0;
            for (var niveau = vivante.Niveau; niveau < cible; niveau += 1)
            {
                var avecCeCran = total.Add(CoutDeNiveau(etat, espece, niveau));
                if (avecCeCran.Gt(etat.Cycle.ManaCourant)) break;
                total = avecCeCran;
                crans += 1;
            }
            return crans == 0 ? (0, CoutDeNiveau(etat, espece, vivante.Niveau)) : (crans, total);
        }

        /// <summary>
        /// Ticket #57 : ce que « monter de `voulus` niveaux » coûte — la somme des prix de ces
        /// niveaux, tous, payables ou non (c'est ce que l'écran montre avant d'acheter, et la
        /// raison de blocage dit le reste). Même somme que `LotDeNiveaux`, sans s'arrêter au
        /// mana ni au seuil. Aucun cran si l'espèce n'est pas accueillie ou si `voulus` n'est pas positif.
        /// </summary>
        public static (int Crans, Decimal Cout) LotDeNiveauxExact(EtatJeu etat, Espece espece, int voulus)
        {
            if (voulus <= 0 || !etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) || !vivante.Debloquee)
                return (0, Decimal.Zero);
            var total = Decimal.Zero;
            for (var niveau = vivante.Niveau; niveau < vivante.Niveau + voulus; niveau += 1)
                total = total.Add(CoutDeNiveau(etat, espece, niveau));
            return (voulus, total);
        }

        /// <summary>
        /// Ticket #57 : « Max » — autant de niveaux que le mana en paie, sans autre borne que la
        /// garde contre un défaut (chaque niveau renchérit : la boucle termine d'elle-même). Zéro
        /// cran si le premier n'est pas payable ; `Cout` porte alors le prix de ce premier niveau.
        /// </summary>
        public static (int Crans, Decimal Cout) LotMaximalDeNiveaux(EtatJeu etat, Espece espece)
        {
            if (!etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) || !vivante.Debloquee)
                return (0, Decimal.Zero);
            var total = Decimal.Zero;
            var crans = 0;
            for (; crans < GARDE_DU_LOT_MAXIMAL; crans += 1)
            {
                var avecCeCran = total.Add(CoutDeNiveau(etat, espece, vivante.Niveau + crans));
                if (avecCeCran.Gt(etat.Cycle.ManaCourant)) break;
                total = avecCeCran;
            }
            return crans == 0 ? (0, CoutDeNiveau(etat, espece, vivante.Niveau)) : (crans, total);
        }

        /// Une garde contre un défaut, pas une règle : jamais atteinte avec des prix qui croissent.
        public const int GARDE_DU_LOT_MAXIMAL = 100_000;

        /// Le séjour, le toucher et les reliques ont un dernier rang ; les autres s'empilent sans fin.
        public static bool AmeliorationAuMaximum(EtatJeu etat, AmeliorationDeRenaissance amelioration)
        {
            switch (amelioration.Portee)
            {
                case PorteeDAmelioration.Sejour:
                    // Capacité éteinte (2026-12-21) : le séjour n'agrandit plus rien, rien à acheter.
                    return !Constantes.CONTENANCE_ACTIVE
                        || RangDAmelioration(etat, amelioration.Id) >= Constantes.RANG_MAX_DE_L_AMELIORATION_DE_SEJOUR;
                case PorteeDAmelioration.Toucher:
                    return RangDAmelioration(etat, amelioration.Id) >= Constantes.RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER;
                case PorteeDAmelioration.Reliques:
                    // Dans la boucle, le corail fait garder les reliques : rien à acheter ici.
                    return BoucleDesReliques.Active(etat) || RangDAmelioration(etat, amelioration.Id) >= Constantes.RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Ce que l'amélioration de séjour fait au temps caractéristique de l'acquis :
        /// `(1 − part) ^ rang`, 1 à rang 0. Le rang est borné, donc le facteur aussi — il
        /// ne descend pas sous `(1 − part) ^ rang maximal`. Il ne change qu'à l'achat,
        /// jamais pendant un pas : la forme exponentielle de l'acquis reste exacte.
        /// </summary>
        public static double FacteurDuSejour(EtatJeu etat)
        {
            var rang = Math.Min(
                RangDAmelioration(etat, AmeliorationsDeRenaissance.SEJOUR_ID), Constantes.RANG_MAX_DE_L_AMELIORATION_DE_SEJOUR);
            return rang <= 0 ? 1 : Math.Pow(1 - Constantes.AMELIORATION_DE_SEJOUR_PAR_RANG, rang);
        }

        /* ─── Bonus de lieu et techniques — spec du 2026-10-10 ──────────────────────
         *
         * L'onglet « Débloquer ». Des achats au MANA, perdus à la renaissance comme les quatre
         * autres. Un bonus de lieu ne touche que son lieu ; une technique vaut partout. Ils ne
         * changent qu'à l'achat, jamais pendant un pas : le pas reste homogène et le §5.2
         * tient sans rien faire. Un facteur neutre n'est jamais multiplié (`Fois`), pour que
         * les parties qui n'en achètent aucun restent identiques au bit près — c'est ce que
         * la parité vérifie.
         */

        public static int RangDeBonus(EtatJeu etat, string id) =>
            etat.Cycle.Bonus != null && etat.Cycle.Bonus.TryGetValue(id, out var rang) ? rang : 0;

        /// <summary>
        /// La maîtrise d'un lieu : combien de ses paliers sont ouverts dans cette vie, de 0
        /// (pas encore atteint) à son nombre de paliers. Elle se perd à la renaissance avec
        /// les paliers : c'est la profondeur de la vie courante, pas un acquis.
        /// </summary>
        public static int MaitriseDuLieu(EtatJeu etat, Assise assise) =>
            Math.Max(0, Math.Min(assise.NombreDePaliers, etat.Cycle.PaliersOuverts - assise.IndexPremierPalier));

        /// Ce que `MaitriseRequise` compare : la maîtrise du lieu, ou les paliers ouverts en tout pour une technique.
        public static int MaitrisePourLeBonus(EtatJeu etat, Bonus bonus) =>
            bonus.Assise == null ? etat.Cycle.PaliersOuverts : MaitriseDuLieu(etat, Assises.ParId(bonus.Assise));

        /// Le bonus est proposé : son lieu est atteint, et assez creusé ; et sa cavité, s'il en
        /// demande une, ouverte dans cette vie (#190, Q3 du 23 décembre 2026).
        public static bool BonusOuvert(EtatJeu etat, Bonus bonus) =>
            MaitrisePourLeBonus(etat, bonus) >= Math.Max(1, bonus.MaitriseRequise)
            && (bonus.Cavite == null || Cavites.EstOuverte(etat, RegistreDesCavites.ParId(bonus.Cavite)));

        public static bool BonusAuMaximum(EtatJeu etat, Bonus bonus) => RangDeBonus(etat, bonus.Id) >= bonus.RangMax;

        /// <summary>
        /// Le prix du rang suivant : `coût_base(palier de prix) × relatif × ratio ^ rang`. Il
        /// suit la profondeur où le bonus s'ouvre, comme le déblocage suit celle de son espèce.
        /// </summary>
        public static Decimal CoutDeBonus(EtatJeu etat, Bonus bonus) =>
            (bonus.PrixDuPremierRang.HasValue
                    ? new Decimal(bonus.PrixDuPremierRang.Value)
                    : CoutBaseDuPalier(bonus.PalierDePrix).Mul(Constantes.COUT_DE_BONUS_RELATIF))
                .Mul(Decimal.Pow(bonus.RatioDePrix ?? Constantes.RATIO_COUT_DE_BONUS, RangDeBonus(etat, bonus.Id)));

        /// <summary>
        /// Le facteur des bonus achetés sur un terme, pour ce qui se paie ou produit dans
        /// `assise`. Neutre = 1. Une réduction compose `(1 − part) ^ rang` — jamais négative ;
        /// une production `(1 + part) ^ rang`, ou, additive, `1 + Σ part × rang` sur les parts
        /// additives du lieu (#162) ; un plafond `1 + part × rang`.
        /// </summary>
        public static double FacteurDeBonus(EtatJeu etat, TermeDeFormule terme, string assise)
        {
            var facteur = 1.0;
            var additif = 0.0;
            foreach (var bonus in RegistreDesBonus.Tous)
            {
                if (bonus.Terme != terme) continue;
                if (bonus.Assise != null && bonus.Assise != assise) continue;
                var rang = RangDeBonus(etat, bonus.Id);
                if (rang == 0) continue;
                switch (bonus.Genre)
                {
                    case GenreDeBonus.ReductionDeCout: facteur *= Math.Pow(1 - bonus.Part, rang); break;
                    case GenreDeBonus.Production when bonus.Additif: additif += bonus.Part * rang; break;
                    case GenreDeBonus.Production: facteur *= Math.Pow(1 + bonus.Part, rang); break;
                    case GenreDeBonus.Confort: facteur *= 1 + bonus.Part * rang; break;
                }
            }
            return additif > 0 ? facteur * (1 + additif) : facteur;
        }

        /// Les reliques tenues cette vie qui visent l'espèce : sa tribu, son lieu, ou tout.
        static IEnumerable<Relique> ReliquesVisant(EtatJeu etat, Espece espece) =>
            etat.Cycle.Reliques
                .Select(Reliques.ParId)
                .Where(r => r != null && (r.Portee == PorteeDeRelique.Tout
                    || (r.Portee == PorteeDeRelique.Tribu && r.Cible == espece.Id)
                    || (r.Portee == PorteeDeRelique.Lieu && r.Cible == espece.Assise)));

        /// Le produit des multiplicateurs des reliques qui visent l'espèce ; 1 sans relique.
        public static double MultiplicateurDesReliques(EtatJeu etat, Espece espece) =>
            // Dans la boucle, une relique vaut pour toute la mare (`MultiplicateursGlobaux`).
            BoucleDesReliques.Active(etat) ? 1 : ReliquesVisant(etat, espece).Aggregate(1.0, (produit, r) => produit * r.Multiplicateur);

        /// Le multiplicateur que les bonus de son lieu donnent à une espèce. 1 sans bonus.
        public static double MultiplicateurDeLieu(EtatJeu etat, Espece espece) =>
            FacteurDeBonus(etat, TermeDeFormule.MultiplicateurDeLieu, espece.Assise);

        /// Les verbes ouverts par les techniques achetées dans cette vie.
        public static IReadOnlyCollection<CapaciteId> CapacitesDesBonus(EtatJeu etat)
        {
            var ouvertes = new HashSet<CapaciteId>();
            foreach (var bonus in RegistreDesBonus.Tous)
                if (bonus.Genre == GenreDeBonus.Verbe && bonus.Capacite.HasValue && RangDeBonus(etat, bonus.Id) > 0)
                    ouvertes.Add(bonus.Capacite.Value);
            return ouvertes;
        }

        static string LieuDuPalier(int index) =>
            index >= 0 && index < Constantes.NOMBRE_DE_PALIERS ? Assises.DuPalier(index).Id : null;

        /// Multiplie par un facteur, sauf s'il est neutre : une partie sans bonus reste exacte au bit près.
        internal static Decimal Fois(this Decimal valeur, double facteur) => facteur == 1 ? valeur : valeur.Mul(facteur);

        /* ─── Contenance et blocage doux (§6.4) ─────────────────────────────────────*/

        /// La contenance limite le stock, pas la production.
        public static Decimal Contenance(EtatJeu etat) =>
            // Éteinte (2026-12-21) : sans limite. Le pas, l'absence, les expéditions et `EstBloque`
            // n'ont alors plus de plafond, sans autre code.
            !Constantes.CONTENANCE_ACTIVE ? SANS_LIMITE
            : ContenanceAFixer(etat).Fois(Technique.FacteurDeTechnique(etat, TermeDeFormule.ContenanceDeDepart));

        static readonly Decimal SANS_LIMITE = new Decimal(double.PositiveInfinity);

        /// <summary>
        /// Ce que la renaissance fixe : la contenance gardée, relevée par l'acquis de séjour,
        /// SANS la coquille épaisse de l'arbre. Le nœud multiplie ce qu'on peut porter à tout
        /// instant ; s'il entrait dans la valeur fixée, il se composerait à chaque renaissance.
        /// </summary>
        public static Decimal ContenanceAFixer(EtatJeu etat) => etat.Permanent.ContenanceMana.Mul(1 + etat.Cycle.AcquisDeSejour);

        /// <summary>
        /// Le cran auquel une espèce démarre quand on la convainc : 1, ou 5 avec « Élan »
        /// (arbre, branche Amélioration). Le facteur du terme EST le niveau de départ.
        /// </summary>
        public static int NiveauDeDepart(EtatJeu etat) =>
            Math.Max(Math.Max(1, (int)CorailNourri.Somme(etat, EffetDeCorail.NiveauALArrivee)),
                (int)Math.Round(Technique.FacteurDeTechnique(etat, TermeDeFormule.NiveauDeDepart)));

        /* ─── La jauge et sa saturation — GDD §2.4 ──────────────────────────────────
         *
         * « Un joueur qui ignore sa jauge n'est jamais bloqué et ne perd jamais sa
         * partie. C'est la seule pénalité du jeu, et elle est douce. »
         */

        /// Part du plafond effectivement portée, de 0 à 1.
        public static double PartDeContenance(EtatJeu etat)
        {
            var plafond = Contenance(etat);
            if (plafond.Lte(0)) return 0;
            return Math.Min(1, etat.Cycle.ManaCourant.Div(plafond).ToNumber());
        }

        /// <summary>
        /// L'alerte : « l'eau se trouble, la faune s'écarte. Un effet, pas un texte. »
        ///
        /// Le noyau rend l'état, jamais l'effet : c'est à l'écran de le montrer sans
        /// l'écrire.
        /// </summary>
        public static bool EauTroublee(EtatJeu etat) => PartDeContenance(etat) >= Constantes.SEUIL_D_ALERTE_DE_CONTENANCE;

        /// Saturation : « la captation s'arrête. Il dépense encore, il ne gagne plus. »
        public static bool EstSature(EtatJeu etat) => etat.Cycle.ManaCourant.Gte(Contenance(etat));

        /// Plus rien à creuser : soit la roche est finie, soit le contenu l'est.
        public static bool ToutEstCreuse(EtatJeu etat) =>
            etat.Cycle.PaliersOuverts >= Math.Min(etat.LimiteDeContenu, Constantes.NOMBRE_DE_PALIERS);

        /// <summary>
        /// Le blocage doux : le palier suivant coûte plus que ce que la contenance peut
        /// porter. Le joueur peut continuer à monter des niveaux et à faire grossir son
        /// Souffle ; il ne peut simplement plus descendre. C'est la raison diégétique de
        /// la renaissance, et sa seule vraie décision : partir maintenant pour la
        /// profondeur, ou rester pour le Souffle.
        /// </summary>
        /* ─── La percée (décidée par l'auteur le 2026-11-25) ─────────────────────── */

        /// Le premier creux d'un lieu, la percée vers lui (jamais le tout premier creux de la
        /// mare).
        public static bool EstUnePercee(int cible) =>
            cible > 0 && cible < Constantes.NOMBRE_DE_PALIERS && Assises.DuPalier(cible).IndexPremierPalier == cible;

        /// <summary>
        /// Ce qu'il manque pour percer vers le lieu suivant : les tribus du lieu actuel qu'on
        /// n'a pas encore ralliées dans cette vie. Vide quand le prochain creux n'est pas une
        /// percée, ou quand tout le peuple du lieu suit le héros.
        ///
        /// La règle ne demande aucun prix de plus : une condition lisible et narrative — le
        /// peuple du lieu te suit plus bas. Elle ne touche ni la contenance ni le blocage
        /// (`EstBloque`) : une percée fermée se rouvre en ralliant, pas en attendant.
        /// </summary>
        public static IReadOnlyList<Espece> TribusARallierPourPercer(EtatJeu etat)
        {
            var cible = etat.Cycle.PaliersOuverts;
            if (!EstUnePercee(cible)) return Array.Empty<Espece>();
            var lieu = Assises.DuPalier(cible - 1);
            return Especes.DeLAssise(lieu.Id)
                .Where(e => e.Palier < cible && !(etat.Cycle.Especes.TryGetValue(e.Id, out var v) && v.Debloquee && v.Niveau > 0))
                .ToList();
        }

        public static bool PerceeOuverte(EtatJeu etat) => TribusARallierPourPercer(etat).Count == 0 && BoucleDesReliques.RocheOuverte(etat);

        /// Rester n'élargit presque plus la mare : l'acquis de séjour a passé
        /// `PART_DE_SEJOUR_PRESQUE_PLEIN` de `A∞` (#115). Ce que l'œuf dit, rien de plus.
        public static bool SejourPresquePlein(EtatJeu etat) =>
            etat.Cycle.AcquisDeSejour >= Constantes.PART_DE_SEJOUR_PRESQUE_PLEIN * Constantes.ACQUIS_MAX;

        public static bool EstBloque(EtatJeu etat)
        {
            if (ToutEstCreuse(etat)) return true;
            return CoutDeDescente(etat, etat.Cycle.PaliersOuverts).Gt(Contenance(etat));
        }
    }
}
