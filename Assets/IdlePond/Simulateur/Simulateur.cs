using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Simulateur
{
    /// <summary>
    /// IdlePond — simulateur.
    ///
    /// Réutilise `IdlePond.Noyau` tel quel. C'est tout l'intérêt du contrat du §5.1 : le
    /// simulateur n'a pas de moteur à lui, il appelle le même `Tick` que le jeu avec
    /// un `dt` plus grand. Une divergence entre les deux serait une divergence entre
    /// ce qui est mesuré et ce qui est joué.
    ///
    /// Le simulateur porte les POLITIQUES — ce que le joueur fait et quand il
    /// revient. Le noyau ne décide jamais à sa place : aucune décision de joueur ne
    /// vit dans le reducer.
    ///
    /// §13.4, à garder en tête en lisant toute sortie d'ici : l'économie est
    /// invariante d'échelle. Chaque cycle est le même problème économique à une plus
    /// grande échelle, et le réglage de paramètres ne peut donc pas produire de
    /// croissance de cycle en temps ACTIF. Seul l'intervalle entre deux relevés
    /// produit une croissance apparente en temps calendaire (RESULTATS.md,
    /// finding 2). Toute cible exprimée en heures actives par cycle sera rejetée
    /// ici.
    ///
    /// Champs :
    ///   SecondesEntreReleves — intervalle entre deux relevés du joueur, en secondes.
    ///     0 = achat continu : le joueur optimal du finding 2 (RESULTATS.md), présent
    ///     à chaque pas. 4 h = un relevé toutes les quatre heures : le joueur relâché,
    ///     qui ne joue pas plus mal, mais moins souvent. C'est LE réglage de temps
    ///     calendaire du jeu, et le seul. Entre deux relevés le mana s'accumule,
    ///     plafonne à la contenance, et le surplus expire vers l'ambiant : revenir
    ///     moins souvent coûte donc quelque chose.
    ///   Pas — pas d'intégration entre deux décisions, en secondes. En achat continu,
    ///     c'est l'intervalle entre deux relevés ; sinon, la granularité de l'absence.
    ///     C'est aussi ce que dure un relevé : le temps que le joueur passe devant
    ///     l'écran à chaque retour.
    ///   FractionDeSaturationPourRenaitre — part de `A∞` au-delà de laquelle rester ne
    ///     rapporte plus de profondeur. C'est la forme opérationnelle de la seule
    ///     vraie décision du joueur (§6.4). L'acquis de séjour sature ; passé ce
    ///     point, une heure de plus dans la même vie n'achète que du Souffle, alors
    ///     qu'une renaissance achète de la profondeur. Le joueur optimal part. Un
    ///     minuteur de patience, à sa place, ne mesurerait que l'impatience du
    ///     simulateur.
    ///   DureeMaxParCycleSecondes — garde-fou : un cycle qui dépasse cette durée est
    ///     déclaré non convergent, et la simulation s'arrête là. Le calibrage balaie
    ///     des réglages dont certains ne convergent pas : sans lui, il bouclerait.
    /// </summary>
    /// <summary>
    /// `AcheterLesAmeliorations` : ce que le joueur fait de son Souffle à la renaissance. Null, c'est la
    /// politique historique, `AcheterAuMieux` — celle que la parité fige. Les autres
    /// existent pour la MESURE du chantier 2 de la roadmap, pas pour le jeu.
    /// </summary>
    public sealed record Politique(
        double SecondesEntreReleves,
        double Pas,
        double FractionDeSaturationPourRenaitre,
        double DureeMaxParCycleSecondes,
        Func<EtatJeu, EtatJeu> AcheterLesAmeliorations = null,
        // Les bonus de lieu et les techniques (onglet « Débloquer »). 0, c'est la politique
        // historique : aucun n'est acheté, et c'est ce que la parité fige. Au-dessus, le
        // joueur prend à chaque relevé le bonus ouvert le moins cher, tant qu'il coûte au
        // plus cette part de son mana. Une part, et non un gain marginal : la plupart des
        // bonus baissent un coût, et un coût baissé n'a pas de « production ajoutée » à
        // comparer à celle d'un cran. Pour la MESURE, pas pour le jeu.
        double PartDuManaPourUnBonus = 0,
        // Touchers par seconde devant l'écran (spec du toucher, 2026-10-11). 0, c'est la
        // politique historique : le joueur ne touche jamais, et c'est ce que la parité fige.
        // Au-dessus, chaque seconde ACTIVE porte autant de touchers — le premier pas de
        // chaque relevé, jamais l'absence —, et les achats comptent ce qu'ils ajoutent au
        // toucher. Au plus `TOUCHERS_PAR_SECONDE_AU_PLUS`, la borne du jeu. Pour la MESURE.
        double ToucherParSeconde = 0,
        // Les expéditions (spec 2026-11-27). Faux, c'est la politique historique : aucune tribu ne
        // part, et c'est ce que la parité fige. Vrai, à chaque relevé, après les achats, la tribu
        // que `ExpeditionAuMieux` désigne part. Pour la MESURE, pas pour le jeu.
        bool PartirEnExpedition = false,
        // Le refuge (2026-12-09, spec du premier refuge permanent, 5.3 et D11). 0, c'est la
        // politique historique : le simulateur n'aménage jamais, et c'est ce que la parité fige.
        // Au-dessus, à chaque relevé, AVANT les autres dépenses, l'aménagement découvert est
        // réalisé dès que son prix est payable et ne dépasse pas cette part du mana courant.
        // `EpargnerPourAmenager` : tant qu'il est découvert, son site ouvert et son prix dans la
        // contenance, le relevé ne dépense rien d'autre — un joueur qui met de côté pour le bâtir.
        // `FacteurDePrixDAmenagement` : null, le prix du registre ; sinon ce facteur à sa place,
        // pour balayer le prix SANS toucher aux constantes. Pour la MESURE, pas pour le jeu.
        double PartDuManaPourAmenager = 0,
        bool EpargnerPourAmenager = false,
        double? FacteurDePrixDAmenagement = null,
        // Un acheteur de bonus fourni par la mesure (2026-12-12, #162) : appelé à chaque tour de
        // la boucle de dépense, AVANT `PartDuManaPourUnBonus` ; il rend l'état après UN achat, ou
        // l'état reçu tel quel (même référence) s'il n'achète rien. Il peut payer un autre prix que
        // le registre, pour balayer le ratio SANS toucher aux constantes. Null, c'est la politique
        // historique, et c'est ce que la parité fige. Pour la MESURE, pas pour le jeu.
        Func<EtatJeu, EtatJeu> AcheterUnBonusSelon = null,
        // Sans capacité (2026-12-22, spec §3.5) : le joueur attentif renaît, avec du Souffle à
        // gagner et au moins `VieMinimale…` de vie, quand il piétine sur le palier courant depuis
        // plus d'`AttenteMax…` ET plus de `PartDeLaVie…` du temps mis à l'atteindre.
        double VieMinimaleAvantDeRenaitreSecondes = 2700,
        double AttenteMaxAvantDeRenaitreSecondes = 1200,
        double PartDeLaVieAvantDeRenaitre = 0.3);

    /// Les quatre achats du noyau v1.0, chacun avec son coût et la production qu'il ajoute.
    public enum TypeDAchat { Creuser, Grandir, Debloquer, Niveau }

    /// `Espece` est null pour `Creuser` et `Grandir`, qui ne portent aucune espèce.
    public sealed record Achat(TypeDAchat Type, Espece Espece, Decimal Cout, Decimal Gain);

    /// <summary>
    /// Ce que rend une simulation.
    ///
    /// `Cycles` : les cycles clos, dans l'ordre — la télémétrie du noyau, telle quelle.
    /// `SecondesActives` : somme des relevés — le temps passé devant l'écran. Un
    ///   relevé dure un pas ; en achat continu les relevés se touchent et l'actif
    ///   égale l'écoulé : ce sont les ~38 h du finding 2, la quantité de jeu que le
    ///   contenu porte.
    /// `SecondesEcoulees` : temps de jeu total, plafonnements de contenance inclus —
    ///   ce que vit le joueur au calendrier. Les ~25 jours du finding 2, à deux
    ///   relevés par jour.
    /// </summary>
    public sealed record ResultatDeSimulation(
        EtatJeu Etat,
        Releve Releve,
        IReadOnlyList<MesureDeCycle> Cycles,
        int CyclesDemandes,
        int CyclesAcheves,
        int? CycleNonConvergent,
        double SecondesActives,
        double SecondesEcoulees,
        long Touchers,
        Decimal ManaTouche);

    public static class Simulateur
    {
        public static readonly Politique POLITIQUE_PAR_DEFAUT = new Politique(
            SecondesEntreReleves: 0,
            Pas: 60,
            FractionDeSaturationPourRenaitre: 0.95,
            DureeMaxParCycleSecondes: 4000 * 3600);

        /// <summary>
        /// Où et qui envoyer : parmi les tribus convaincues (débloquées, niveau 1 au moins) hors
        /// voyage qui ont au moins une relique à rapporter dans un lieu compatible, la MOINS
        /// productive — celle dont l'absence coûte le moins —, vers le lieu compatible le plus
        /// profond qui a des candidates. Null s'il n'y en a pas, ou si une expédition est déjà
        /// en cours (une seule à la fois).
        /// </summary>
        public static (string Espece, string Assise)? ExpeditionAuMieux(EtatJeu etat)
        {
            if (etat.Cycle.Expedition != null || !Expeditions.Debloquees(etat)) return null;
            (Espece Espece, Assise Lieu, Decimal Production)? choix = null;
            foreach (var espece in Especes.Toutes)
            {
                if (!etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) || !vivante.Debloquee || vivante.Niveau == 0) continue;
                var lieu = Expeditions.LieuxCompatibles(etat, espece)
                    .Where(l => Expeditions.ReliquesARapporter(etat, espece, l).Count > 0)
                    .OrderByDescending(l => l.Rang)
                    .FirstOrDefault();
                if (lieu == null) continue;
                var production = Economie.ProductionDeLEspece(etat, espece);
                if (choix == null || production.Lt(choix.Value.Production)) choix = (espece, lieu, production);
            }
            return choix == null ? null : (choix.Value.Espece.Id, choix.Value.Lieu.Id);
        }

        /// <summary>
        /// Les achats ouverts, avec leur gain marginal — la production par seconde
        /// qu'ils ajoutent à l'instant où ils sont payés.
        ///
        /// La production est une assiette (espèces et héros) multipliée par des
        /// facteurs globaux, et ces facteurs viennent de `MultiplicateursGlobaux`, la
        /// source que partagent la production, la production par espèce et le terme du
        /// héros. Ils ne sont PAS relistés ici : une liste recopiée à la main dans le
        /// simulateur avait laissé la densité hors du gain marginal et biaisé toute
        /// mesure en silence (revue de qualité de la tâche 9). Un facteur ajouté là-bas
        /// vaut ici sans resaisie.
        ///
        ///   débloquer : l'espèce entre au niveau 1, soit `débit × seuil(1) × globaux` ;
        ///   niveau    : `débit × Δ(n × seuil(n)) × globaux`, et si ce niveau pose le
        ///               drapeau des cent — mêmes conditions qu'`Ameliorer` —, le
        ///               multiplicateur des drapeaux passe de `m` à `m + 0,03` : toute
        ///               la production, ce niveau compris, gagne `0,03 / m` ;
        ///   creuser   : le palier ouvert change les facteurs globaux — la profondeur,
        ///               et la densité du séjour si ce palier en porte plus —, donc la
        ///               production entière est multipliée par leur rapport. Ce rapport
        ///               se lit sur `MultiplicateursGlobaux` d'un état où ce palier est
        ///               ouvert, et non sur `m_p` seul, qui ignorerait la densité.
        ///
        /// `budget`, s'il est donné, retire de la liste les achats qu'il ne paie pas —
        /// `cout > budget`, le test exact que la politique appliquerait ensuite — et
        /// leur gain n'est alors pas calculé. C'est le seul endroit où ce test est
        /// écrit : `MeilleurAchat` lui passe le mana courant et ne le refait pas. Sans
        /// budget, la liste est complète — c'est sous cette forme que le test du gain
        /// marginal la confronte au noyau. Un relevé évalue jusqu'à toutes les espèces
        /// pour n'en payer qu'une, et le gain vaut à lui seul la moitié du prix d'une
        /// évaluation.
        ///
        /// Creuser n'est proposé que s'il ne bloque pas (`EstBloque`, qui lit
        /// `Contenance`) : au-delà, il est hors de portée pour toujours, puisque le stock
        /// ne peut pas monter jusque-là. Ce gain ne compte pas l'accès aux espèces que
        /// le palier ouvre ; c'est la règle du harnais de RESULTATS.md, et creuser y
        /// entre dans la comparaison sans traitement de faveur.
        /// </summary>
        public static IReadOnlyList<Achat> AchatsDisponibles(EtatJeu etat, Decimal? budget = null, double toucherParSeconde = 0)
        {
            var achats = new List<Achat>();
            bool HorsDePortee(Decimal cout) => budget.HasValue && cout.Gt(budget.Value);

            // La production totale et les multiplicateurs globaux coûtent à eux seuls
            // plus que tout le reste de cette fonction — la première parcourt les
            // espèces, et chacune redemande les seconds. Ils ne sont tirés qu'à la
            // première DEMANDE : sous un budget serré, aucun candidat n'y arrive, et un
            // relevé qui ne peut rien payer ne paie plus pour le savoir.
            Decimal? production = null;
            Decimal ProductionTotale() { production ??= Economie.ProductionTotaleParSeconde(etat); return production.Value; }
            Decimal? globaux = null;
            Decimal Multiplicateurs() { globaux ??= Economie.MultiplicateursGlobaux(etat); return globaux.Value; }
            // En touchant, une seconde devant l'écran rapporte la production PLUS ses
            // touchers : `R = P + t·V`. Un toucher porte les multiplicateurs globaux comme la
            // production — ce qui les change (creuser, le drapeau des cent) agit sur `R`
            // entier —, et le niveau du héros en facteur propre, compté à part pour Grandir.
            Decimal? rendement = null;
            Decimal Rendement()
            {
                rendement ??= toucherParSeconde > 0
                    ? ProductionTotale().Add(Economie.ValeurDuToucher(etat).Mul(toucherParSeconde))
                    : ProductionTotale();
                return rendement.Value;
            }

            // Une percée fermée (2026-11-25) n'est pas un achat : il faut d'abord rallier.
            if (!Economie.EstBloque(etat) && Economie.PerceeOuverte(etat))
            {
                var cible = etat.Cycle.PaliersOuverts;
                var cout = Economie.CoutDeDescente(etat, cible);
                if (!HorsDePortee(cout))
                {
                    var ouvert = etat with { Cycle = etat.Cycle with { PaliersOuverts = cible + 1 } };
                    achats.Add(new Achat(
                        TypeDAchat.Creuser, null, cout,
                        Rendement().Mul(Economie.MultiplicateursGlobaux(ouvert).Div(Multiplicateurs()).Sub(1))));
                }
            }

            // Grandir — spec 2026-09-17 [D2]. Après l'achat, TOUTE la production est
            // multipliée par (1 + b) — l'ambiant compris, qui ne porte plus de facteur de
            // niveau depuis la spec du toucher (2026-10-11) :
            //   P' = (S + A) · M · (1 + b)  avec  P = (S + A) · M,  donc  P' − P = P·b.
            // En touchant, s'y ajoute ce que le niveau suivant donne à chaque toucher — le
            // multiplicateur ET le facteur de niveau —, lu sur le noyau, pas recalculé.
            {
                var cout = Economie.CoutDeCroissance(etat, etat.Cycle.NiveauDuHeros);
                if (!HorsDePortee(cout))
                {
                    var gain = ProductionTotale().Mul(Constantes.BONUS_PAR_NIVEAU_DU_HEROS);
                    if (toucherParSeconde > 0)
                    {
                        var grandi = etat with { Cycle = etat.Cycle with { NiveauDuHeros = etat.Cycle.NiveauDuHeros + 1 } };
                        gain = gain.Add(Economie.ValeurDuToucher(grandi).Sub(Economie.ValeurDuToucher(etat)).Mul(toucherParSeconde));
                    }
                    achats.Add(new Achat(TypeDAchat.Grandir, null, cout, gain));
                }
            }

            foreach (var espece in Especes.Toutes)
            {
                if (espece.Palier >= etat.Cycle.PaliersOuverts) continue;
                var vivante = etat.Cycle.Especes.TryGetValue(espece.Id, out var v) ? v : null;
                if (vivante == null || !vivante.Debloquee)
                {
                    var cout = Economie.CoutDeDeblocage(etat, espece);
                    if (HorsDePortee(cout)) continue;
                    achats.Add(new Achat(
                        TypeDAchat.Debloquer, espece, cout,
                        Economie.DebitAmeliore(etat, espece).Mul(Multiplicateurs()).Mul(Economie.MultiplicateurDeSeuil(1)).Mul(Economie.MultiplicateurDAmelioration(etat, espece))));
                    continue;
                }
                var n = vivante.Niveau;
                var coutNiveau = Economie.CoutDeNiveau(etat, espece, n);
                if (HorsDePortee(coutNiveau)) continue;
                var propreNiveau = Economie.DebitAmeliore(etat, espece)
                    .Mul(Multiplicateurs())
                    .Mul((n + 1) * Economie.MultiplicateurDeSeuil(n + 1) - n * Economie.MultiplicateurDeSeuil(n))
                    .Mul(Economie.MultiplicateurDAmelioration(etat, espece));
                var poseLeDrapeau =
                    n + 1 >= Constantes.SEUIL_DU_DRAPEAU_PERMANENT && !etat.Permanent.EspecesAyantAtteintCent.Contains(espece.Id);
                var gainNiveau = poseLeDrapeau
                    ? propreNiveau.Add(Rendement().Add(propreNiveau).Mul(Constantes.BONUS_GLOBAL_A_CENT_INDIVIDUS / Economie.MultiplicateurDesDrapeaux(etat)))
                    : propreNiveau;
                achats.Add(new Achat(TypeDAchat.Niveau, espece, coutNiveau, gainNiveau));
            }

            return achats;
        }

        /// <summary>
        /// Parmi les achats payables, celui qui se rembourse le plus vite — `coût / gain`
        /// le plus bas. C'est la règle du harnais qui a produit RESULTATS.md : le joueur
        /// optimal ne met rien de côté, il achète le meilleur rapport dès qu'il le peut.
        /// </summary>
        static Achat MeilleurAchat(EtatJeu etat, double toucherParSeconde)
        {
            Achat meilleur = null;
            Decimal? meilleurRetour = null;
            // Le mana EST le budget : `AchatsDisponibles` ne rend déjà que ce qu'il paie.
            // Le test de portée n'est écrit qu'une fois, et il est écrit là-bas.
            foreach (var achat in AchatsDisponibles(etat, etat.Cycle.ManaCourant, toucherParSeconde))
            {
                if (achat.Gain.Lte(0)) continue;
                var retour = achat.Cout.Div(achat.Gain);
                if (meilleurRetour == null || retour.Lt(meilleurRetour.Value))
                {
                    meilleur = achat;
                    meilleurRetour = retour;
                }
            }
            return meilleur;
        }

        static EtatJeu Appliquer(EtatJeu etat, Achat achat)
        {
            switch (achat.Type)
            {
                case TypeDAchat.Creuser: return Reducteur.Creuser(etat);
                case TypeDAchat.Grandir: return Reducteur.Grandir(etat);
                case TypeDAchat.Debloquer: return Reducteur.Debloquer(etat, achat.Espece.Id);
                default: return Reducteur.Ameliorer(etat, achat.Espece.Id);
            }
        }

        /// <summary>
        /// Un relevé : le joueur dépense tant qu'un achat est payable.
        ///
        /// La boucle termine d'elle-même — chaque achat coûte, et le coût d'un niveau
        /// croît de ×1,15. La borne n'est là que contre un défaut du noyau, et elle
        /// CRIE : un relevé tronqué en silence fausserait toute mesure sans le dire.
        /// </summary>
        /// <summary>
        /// Un relevé : le refuge d'abord, si la politique l'aménage (2026-12-09) ; puis les achats,
        /// sauf si elle épargne pour lui. La politique par défaut n'aménage jamais : c'est
        /// `Depenser`, exactement comme avant.
        /// </summary>
        static EtatJeu DepenserSelonLaPolitique(EtatJeu etat, Politique politique)
        {
            var courant = AmenagerSelonLaPolitique(etat, politique);
            if (EpargnePourAmenager(courant, politique)) return courant;
            return Depenser(courant, politique.PartDuManaPourUnBonus, politique.ToucherParSeconde, politique.AcheterUnBonusSelon);
        }

        /// L'entrée du registre, au facteur de prix que la politique impose (null : celui du registre).
        public static Amenagement AmenagementSelon(Amenagement amenagement, Politique politique) =>
            politique.FacteurDePrixDAmenagement is double facteur
                ? amenagement with { Prix = amenagement.Prix with { Facteur = facteur } }
                : amenagement;

        static EtatJeu AmenagerSelonLaPolitique(EtatJeu etat, Politique politique)
        {
            if (!(politique.PartDuManaPourAmenager > 0)) return etat;
            var courant = etat;
            foreach (var registre in Amenagements.Tous)
            {
                var amenagement = AmenagementSelon(registre, politique);
                if (Refuges.Prix(amenagement).Gt(courant.Cycle.ManaCourant.Mul(politique.PartDuManaPourAmenager))) continue;
                courant = Refuges.Realiser(courant, amenagement);
            }
            return courant;
        }

        static bool EpargnePourAmenager(EtatJeu etat, Politique politique)
        {
            if (!politique.EpargnerPourAmenager || !(politique.PartDuManaPourAmenager > 0)) return false;
            foreach (var registre in Amenagements.Tous)
            {
                if (!Refuges.EstDecouvert(etat, registre.Id) || Refuges.EstRealise(etat, registre.Id)) continue;
                var amenagement = AmenagementSelon(registre, politique);
                if (!Refuges.SiteOuvert(etat, amenagement)) continue;
                if (Refuges.Prix(amenagement).Lte(Economie.Contenance(etat))) return true;
            }
            return false;
        }

        static EtatJeu Depenser(EtatJeu etat, double partDuManaPourUnBonus = 0, double toucherParSeconde = 0,
            Func<EtatJeu, EtatJeu> acheterUnBonus = null)
        {
            var courant = etat;
            for (var achats = 0; ; achats += 1)
            {
                if (achats > 100_000)
                    throw new InvalidOperationException("Un relevé ne finit pas de dépenser : le noyau refuse-t-il un achat payable ?");
                if (acheterUnBonus != null)
                {
                    var apres = acheterUnBonus(courant);
                    if (!ReferenceEquals(apres, courant))
                    {
                        courant = apres;
                        continue;
                    }
                }
                if (partDuManaPourUnBonus > 0)
                {
                    var bonus = BonusLeMoinsCher(courant, partDuManaPourUnBonus);
                    if (bonus != null)
                    {
                        var avecBonus = Reducteur.AcheterUnBonus(courant, bonus.Id);
                        if (ReferenceEquals(avecBonus, courant))
                            throw new InvalidOperationException($"Le noyau refuse un bonus que la politique croyait payable : {bonus.Id}");
                        courant = avecBonus;
                        continue;
                    }
                }
                var achat = MeilleurAchat(courant, toucherParSeconde);
                if (achat == null) return courant;
                var suivant = Appliquer(courant, achat);
                // Même symptôme que la borne ci-dessus, donc même traitement : la politique
                // a cru payable un achat que le noyau refuse. Inatteignable aujourd'hui —
                // les conditions d'`AchatsDisponibles` couvrent les trois refus du noyau —,
                // et c'est justement pourquoi le fermer ne coûte rien : c'était le dernier
                // chemin par lequel une divergence politique/noyau passerait sans un mot.
                if (ReferenceEquals(suivant, courant))
                    throw new InvalidOperationException($"Le noyau refuse un achat que la politique croyait payable : {achat.Type}");
                courant = suivant;
            }
        }

        /// <summary>
        /// Le bonus ouvert le moins cher qui coûte au plus `part` du mana courant, ou null.
        ///
        /// Les verbes (la main sûre, la sonde) sont laissés de côté : le simulateur achète
        /// déjà en continu, et `Automatismes` ne tourne que dans la partie jouée. Les payer
        /// ici dépenserait du mana pour rien et fausserait la mesure des autres.
        /// </summary>
        static Bonus BonusLeMoinsCher(EtatJeu etat, double part)
        {
            var plafond = etat.Cycle.ManaCourant.Mul(part);
            Bonus choisi = null;
            var meilleur = Decimal.Zero;
            foreach (var bonus in RegistreDesBonus.Tous)
            {
                if (bonus.Genre == GenreDeBonus.Verbe) continue;
                if (!Economie.BonusOuvert(etat, bonus) || Economie.BonusAuMaximum(etat, bonus)) continue;
                var cout = Economie.CoutDeBonus(etat, bonus);
                if (cout.Gt(plafond)) continue;
                if (choisi == null || cout.Lt(meilleur))
                {
                    choisi = bonus;
                    meilleur = cout;
                }
            }
            return choisi;
        }

        /// <summary>
        /// Le joueur rentre-t-il dans l'œuf ?
        ///
        /// Deux conditions, et aucun minuteur : il n'y a plus de profondeur à prendre
        /// dans cette vie, ET l'acquis de séjour a fait son travail. Rester au-delà
        /// n'achète plus que du Souffle — c'est exactement l'arbitrage du §6.4, et c'est
        /// le §2.B qui le rend réel en faisant saturer l'acquis.
        ///
        /// Une troisième condition a été RETIRÉE le 2026-09-09 : « plus aucune dépense
        /// ouverte ⇒ renaître ». Elle était un terminateur sûr tant qu'une population
        /// mettait des heures à rejoindre sa place ; depuis que le niveau agit à
        /// l'instant où il est payé, elle tombe au bout de quelques minutes, et faisait
        /// partir le joueur avant que la contenance ait rien gagné. Ne plus avoir quoi
        /// acheter n'est pas une raison de partir — c'est exactement le moment où
        /// rester ne rapporte plus que du Souffle et de la contenance, donc le moment
        /// que le §2.B veut voir arriver.
        ///
        /// Exportée (tâche 11) : c'est la seule vraie décision du jeu, et elle ne doit
        /// vivre qu'ICI. Une partie headless qui écrirait sa propre règle de renaissance —
        /// même équivalente en apparence — dériverait en silence le jour où l'une des
        /// deux bouge sans l'autre (c'est la leçon de la tâche 9 sur les listes
        /// recopiées à la main). Une réécriture ultérieure du simulateur doit
        /// préserver cet export.
        /// </summary>
        public static bool DoitRenaitre(EtatJeu etat, Politique politique)
        {
            if (Constantes.CONTENANCE_ACTIVE)
            {
                if (!Economie.EstBloque(etat)) return false;
                return etat.Cycle.AcquisDeSejour >= politique.FractionDeSaturationPourRenaitre * Constantes.ACQUIS_MAX;
            }
            // Sans capacité (spec §3.5) : le joueur attentif renaît quand il piétine sur le palier
            // courant depuis plus d'`AttenteMax…` et plus de `PartDeLaVie…` du temps mis à l'atteindre.
            if (!PeutRenaitreSansCapacite(etat, politique, out var fini)) return fini;
            var auDernierCreux = etat.Cycle.DureeAuDernierCreux;
            var pietine = etat.Cycle.DureeSecondes - auDernierCreux;
            return pietine > politique.AttenteMaxAvantDeRenaitreSecondes
                && pietine > politique.PartDeLaVieAvantDeRenaitre * auDernierCreux;
        }

        /// Sans capacité : tout creusé, on renaît (`fini`) ; sans
        /// Souffle à gagner ou trop tôt dans la vie, on reste.
        static bool PeutRenaitreSansCapacite(EtatJeu etat, Politique politique, out bool fini)
        {
            fini = Economie.ToutEstCreuse(etat);
            if (fini) return false;
            return Renaissance.GainDeSoufflePrevu(etat).Gt(0)
                && etat.Cycle.DureeSecondes >= politique.VieMinimaleAvantDeRenaitreSecondes;
        }

        /// <summary>
        /// Ce que le joueur fait de son Souffle : il améliore, la moins chère d'abord, tant
        /// qu'il peut payer. Une politique, pas une règle du noyau — la globale et les
        /// ciblées ont chacune leur échelle de prix, et le simulateur n'a pas à savoir
        /// laquelle rapporte le plus dans une vie qui n'a pas encore commencé.
        ///
        /// Appelée juste après `Renaitre` : c'est là que le Souffle est crédité. Elle
        /// termine d'elle-même — chaque rang multiplie le prix par le ratio.
        /// </summary>
        public static EtatJeu AcheterAuMieux(EtatJeu etat) => AcheterLaMoinsChere(etat, avecLeToucher: false);

        /// <summary>
        /// `AcheterAuMieux`, l'amélioration du toucher comprise : la politique de qui touche
        /// (`Politique.ToucherParSeconde`). Le séjour reste à part, comme dans l'historique.
        /// </summary>
        public static EtatJeu AcheterAuMieuxEnTouchant(EtatJeu etat) => AcheterLaMoinsChere(etat, avecLeToucher: true);

        static EtatJeu AcheterLaMoinsChere(EtatJeu etat, bool avecLeToucher)
        {
            var courant = etat;
            for (var garde = 0; garde < 10_000; garde += 1)
            {
                (string Id, Decimal Cout)? choix = null;
                foreach (var amelioration in AmeliorationsDeRenaissance.Toutes)
                {
                    // La politique historique, celle que la parité fige, date d'avant
                    // l'amélioration de séjour : elle ne l'achète pas. Voir `AcheterLeSejourDAbord`.
                    // Le séjour a sa propre politique ; le toucher ne sert à rien à qui ne touche pas.
                    if (amelioration.Portee == PorteeDAmelioration.Sejour) continue;
                    if (amelioration.Portee == PorteeDAmelioration.Toucher && !avecLeToucher) continue;
                    // La garde des reliques est une affaire d'expéditions : le simulateur n'en lance pas.
                    if (amelioration.Portee == PorteeDAmelioration.Reliques) continue;
                    // Le toucher a un dernier rang (2026-11-14) : le noyau refuserait le suivant.
                    if (Economie.AmeliorationAuMaximum(courant, amelioration)) continue;
                    var cout = Economie.CoutDAmelioration(courant, amelioration);
                    if (cout.Gt(courant.Permanent.Souffle)) continue;
                    if (choix == null || cout.Lt(choix.Value.Cout)) choix = (amelioration.Id, cout);
                }
                if (choix == null) return courant;
                var suivant = Reducteur.AcheterUneAmelioration(courant, choix.Value.Id);
                if (ReferenceEquals(suivant, courant))
                    throw new InvalidOperationException($"Le noyau refuse une amélioration que la politique croyait payable : {choix.Value.Id}");
                courant = suivant;
            }
            throw new InvalidOperationException("La politique d'amélioration ne termine pas");
        }

        /* ─── Les politiques d'amélioration mesurées (roadmap, chantier 2) ─────────── */

        /// <summary>
        /// La moins chère d'abord, mais en gardant la moitié du Souffle disponible à la
        /// renaissance : un joueur prudent, qui ne vide pas sa réserve.
        /// </summary>
        public static EtatJeu AcheterALaMoitie(EtatJeu etat)
        {
            var plancher = etat.Permanent.Souffle.Mul(0.5);
            return AcheterTantQue(etat, (courant, _, cout) => courant.Permanent.Souffle.Sub(cout).Gte(plancher));
        }

        /// La globale seule : le joueur qui ne choisit pas d'espèce.
        public static EtatJeu AcheterLaGlobaleSeule(EtatJeu etat) =>
            AcheterTantQue(etat, (_, amelioration, __) => amelioration.Id == AmeliorationsDeRenaissance.GLOBALE_ID);

        /// <summary>
        /// La globale et la ciblée de l'espèce la plus profonde que la vie précédente a
        /// convaincue : le joueur qui mise sur ce qu'il vient de découvrir.
        /// </summary>
        public static EtatJeu AcheterLaPlusProfonde(EtatJeu etat)
        {
            var profondeur = etat.Permanent.ProfondeurMaxAtteinte;
            var visee = Especes.Toutes.Where(e => e.Palier < Math.Max(1, profondeur)).OrderByDescending(e => e.Palier).FirstOrDefault();
            return AcheterTantQue(etat, (_, amelioration, __) =>
                amelioration.Id == AmeliorationsDeRenaissance.GLOBALE_ID || (visee != null && amelioration.Espece == visee.Id));
        }

        /// <summary>
        /// Le séjour d'abord : chaque rang payable de l'amélioration de séjour, jusqu'au
        /// dernier, puis le reste comme `AcheterAuMieux`. C'est le joueur qui veut des vies
        /// plus courtes avant des chiffres plus gros — la politique qui mesure ce que le
        /// Souffle fait gagner en TEMPS (RESULTATS.md, Finding 8).
        /// </summary>
        public static EtatJeu AcheterLeSejourDAbord(EtatJeu etat)
        {
            var sejour = AmeliorationsDeRenaissance.ParId(AmeliorationsDeRenaissance.SEJOUR_ID);
            var courant = etat;
            while (!Economie.AmeliorationAuMaximum(courant, sejour)
                   && Economie.CoutDAmelioration(courant, sejour).Lte(courant.Permanent.Souffle))
            {
                var suivant = Reducteur.AcheterUneAmelioration(courant, sejour.Id);
                if (ReferenceEquals(suivant, courant))
                    throw new InvalidOperationException("Le noyau refuse un rang de séjour que la politique croyait payable");
                courant = suivant;
            }
            return AcheterAuMieux(courant);
        }

        /// La moins chère d'abord parmi celles que `permise` accepte, tant qu'elle accepte.
        static EtatJeu AcheterTantQue(EtatJeu etat, Func<EtatJeu, AmeliorationDeRenaissance, Decimal, bool> permise)
        {
            var courant = etat;
            for (var garde = 0; garde < 10_000; garde += 1)
            {
                (AmeliorationDeRenaissance AmeliorationDeRenaissance, Decimal Cout)? choix = null;
                foreach (var amelioration in AmeliorationsDeRenaissance.Toutes)
                {
                    // Le séjour a sa propre politique ; le toucher ne sert à rien à qui ne touche pas.
                    if (amelioration.Portee == PorteeDAmelioration.Sejour || amelioration.Portee == PorteeDAmelioration.Toucher) continue;
                    if (amelioration.Portee == PorteeDAmelioration.Reliques) continue;
                    var cout = Economie.CoutDAmelioration(courant, amelioration);
                    if (cout.Gt(courant.Permanent.Souffle) || !permise(courant, amelioration, cout)) continue;
                    if (choix == null || cout.Lt(choix.Value.Cout)) choix = (amelioration, cout);
                }
                if (choix == null) return courant;
                // La même garde que `AcheterAuMieux` : un refus du noyau est une
                // divergence entre la politique et la règle, pas une boucle à épuiser.
                var suivant = Reducteur.AcheterUneAmelioration(courant, choix.Value.AmeliorationDeRenaissance.Id);
                if (ReferenceEquals(suivant, courant))
                    throw new InvalidOperationException($"Le noyau refuse une amélioration que la politique croyait payable : {choix.Value.AmeliorationDeRenaissance.Id}");
                courant = suivant;
            }
            throw new InvalidOperationException("La politique d'amélioration ne termine pas");
        }

        /// <summary>
        /// Une présence : le joueur est devant l'écran pendant `secondes`, et joue comme dans
        /// `Simuler` — il dépense à chaque pas, touche s'il touche, et rentre dans l'œuf dès que
        /// `DoitRenaitre` le dit. Rend l'état à la fin de la présence.
        ///
        /// Le simulateur ne s'absente pas : il ne connaît que le noyau, et le crédit d'absence
        /// vit dans le jeu (`HorsLigne.Crediter`). Qui veut mesurer un joueur qui part et
        /// revient alterne donc ceci et le vrai crédit du jeu — `MesureDeLEntretienTests`.
        /// </summary>
        public static EtatJeu JouerUnePresence(EtatJeu etat, Politique politique, double secondes)
        {
            EtatJeu Relever(EtatJeu e)
            {
                var releve = DepenserSelonLaPolitique(e, politique);
                if (politique.PartirEnExpedition && ExpeditionAuMieux(releve) is var (especeId, lieuId))
                    releve = Reducteur.PartirEnExpedition(releve, especeId, lieuId);
                if (!DoitRenaitre(releve, politique)) return releve;
                var rene = (politique.AcheterLesAmeliorations ?? AcheterAuMieux)(Renaissance.Renaitre(releve));
                return DepenserSelonLaPolitique(rene, politique);
            }

            var courant = Relever(etat);
            for (var reste = secondes; reste > 1e-9;)
            {
                var dt = Math.Min(politique.Pas, reste);
                if (politique.ToucherParSeconde > 0)
                    courant = Reducteur.Toucher(courant, (int)Math.Round(politique.ToucherParSeconde * dt)).Etat;
                courant = Relever(Reducteur.Tick(courant, dt));
                reste -= dt;
            }
            return courant;
        }

        // `reglage` : le réglage de la courbe, pour le calibreur — il balaie des
        // valeurs, et le §5.1 lui interdit de muter un module pour le faire. Par
        // défaut : le canon. La tâche 13 y ajoutera `θ` et l'échelle.
        public static ResultatDeSimulation Simuler(
            int cycles,
            Politique politique = null,
            long graine = 1,
            Action<EtatJeu> observer = null,
            int? limiteDeContenu = null,
            Reglage reglage = null)
        {
            politique ??= POLITIQUE_PAR_DEFAUT;
            if (!(politique.Pas > 0))
                throw new InvalidOperationException($"Le pas de la politique doit être positif (reçu {politique.Pas.ToString("R", CultureInfo.InvariantCulture)})");
            if (!(politique.SecondesEntreReleves >= 0))
                throw new InvalidOperationException($"L'intervalle entre relevés ne peut pas être négatif (reçu {politique.SecondesEntreReleves.ToString("R", CultureInfo.InvariantCulture)})");
            if (!(politique.ToucherParSeconde >= 0 && politique.ToucherParSeconde <= Constantes.TOUCHERS_PAR_SECONDE_AU_PLUS))
                throw new InvalidOperationException($"La cadence de toucher doit être entre 0 et {Constantes.TOUCHERS_PAR_SECONDE_AU_PLUS} par seconde (reçu {politique.ToucherParSeconde.ToString("R", CultureInfo.InvariantCulture)})");
            var intervalle = politique.SecondesEntreReleves > 0 ? politique.SecondesEntreReleves : politique.Pas;

            var etat = Reducteur.EtatInitial(graine, limiteDeContenu ?? Constantes.NOMBRE_DE_PALIERS, reglage);
            double secondesActives = 0;
            int? cycleNonConvergent = null;
            var acheves = 0;
            long touchers = 0;
            var manaTouche = Decimal.Zero;

            for (var cycle = 0; cycle < cycles; cycle += 1)
            {
                while (true)
                {
                    // ── Un relevé : le joueur est là ────────────────────────────────────
                    etat = DepenserSelonLaPolitique(etat, politique);
                    if (politique.PartirEnExpedition && ExpeditionAuMieux(etat) is var (especeId, lieuId))
                        etat = Reducteur.PartirEnExpedition(etat, especeId, lieuId);
                    observer?.Invoke(etat);
                    if (DoitRenaitre(etat, politique)) break;
                    if (etat.Cycle.DureeSecondes >= politique.DureeMaxParCycleSecondes)
                    {
                        cycleNonConvergent = cycle;
                        break;
                    }

                    // ── Jusqu'au relevé suivant ──────────────────────────────────────────
                    // Le premier pas se passe devant l'écran ; le reste de l'intervalle, la
                    // mare tourne sans lui — le mana plafonne à la contenance et le surplus
                    // expire vers l'ambiant. En achat continu, l'intervalle EST ce premier pas.
                    // Un relevé qui fait renaître se prolonge dans le premier relevé du cycle
                    // suivant, au même instant : c'est une seule présence, comptée une fois.
                    // `reste > 1e-9`, et non `> 0` : un intervalle qui n'est pas un multiple
                    // du pas laisse un résidu flottant, et un tick de 1e-14 s n'est pas un
                    // pas de simulation. La tâche 13 balaiera des politiques.
                    var present = true;
                    double absentDepuis = 0;
                    for (var reste = intervalle; reste > 1e-9; present = false)
                    {
                        var dt = Math.Min(politique.Pas, reste);
                        // Les touchers de ce pas, d'un coup, avant qu'il s'écoule : leur mana se
                        // dépense au relevé suivant, comme la production du pas.
                        if (present && politique.ToucherParSeconde > 0)
                        {
                            var fois = (int)Math.Round(politique.ToucherParSeconde * dt);
                            var (touche, gain) = Reducteur.Toucher(etat, fois);
                            etat = touche;
                            touchers += fois;
                            manaTouche = manaTouche.Add(gain);
                        }
                        // Hors de l'écran, le simulateur s'absente comme le jeu : séjour dégressif,
                        // compté depuis le départ, pas depuis le pas.
                        etat = present ? Reducteur.Tick(etat, dt) : Reducteur.TickAbsent(etat, dt, absentDepuis);
                        if (present) secondesActives += dt;
                        else absentDepuis += dt;
                        reste -= dt;
                        observer?.Invoke(etat);
                    }
                }

                if (cycleNonConvergent != null) break;
                etat = (politique.AcheterLesAmeliorations ?? AcheterAuMieux)(Renaissance.Renaitre(etat));
                acheves += 1;
                observer?.Invoke(etat);
            }

            return new ResultatDeSimulation(
                Etat: etat,
                Releve: Telemetrie.Relever(etat),
                Cycles: etat.Telemetrie.Cycles,
                CyclesDemandes: cycles,
                CyclesAcheves: acheves,
                CycleNonConvergent: cycleNonConvergent,
                SecondesActives: secondesActives,
                SecondesEcoulees: etat.TempsJeuSecondes,
                Touchers: touchers,
                ManaTouche: manaTouche);
        }
    }
}
