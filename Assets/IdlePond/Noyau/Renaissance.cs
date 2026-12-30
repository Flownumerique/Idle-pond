using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — renaissance.
    ///
    /// Le héros ENTRE dans l'œuf. Jamais « ponte », jamais « prestige », jamais
    /// « rebirth » — ni ici, ni dans un identifiant, ni à l'écran (§3).
    ///
    /// §6.5, et rien de plus :
    ///   f = 1 — reset complet du peuplement et de la géométrie, aucune fraction
    ///           conservée.
    ///   Conservé : densité, arbre de technique, succès, couches, contenance, et le
    ///              drapeau des cent — l'unique exception.
    ///   Perdu    : espèces débloquées et leurs niveaux, paliers ouverts, mana
    ///              courant, bonus de lieu et techniques (payés en mana).
    ///   Le mana expire vers l'ambiant — il n'est pas détruit (Tier 0 §5).
    ///
    /// L'exception volontaire du refuge (2026-12-09, noyau §3.1 amendé) : une fois réalisé, les
    /// creux qu'il tient restent ouverts (`Refuges.PointDeReveil`). C'est la seule différence.
    /// </summary>
    public static class Renaissance
    {
        /// <summary>
        /// Gain de Souffle prévu, indexé sur la production de pic du cycle.
        ///
        /// C'est ce que le nœud « Lire l'eau » affichera en permanence, et c'est le
        /// versant « rester pour le Souffle » de la seule vraie décision du joueur : le
        /// Souffle ne se gagne pas en attendant, il se gagne en faisant monter le pic.
        ///
        /// [P] graine — le barème n'est fixé par aucun document. À réfuter en v0.3.
        /// </summary>
        public static Decimal GainDeSoufflePrevu(EtatJeu etat)
        {
            // Le Souffle de la vie (2026-12-21, option A de l'auteur) : ce que la vie a construit,
            // au-delà du débit qu'elle avait en naissant. Une vie vide ne rapporte rien.
            var gain = SouffleDuDebit(etat.Cycle.ProductionPicParSeconde).Sub(SouffleDuDebit(etat.Cycle.ProductionDeDepartParSeconde));
            // Les peuples accueillis exhalent vers lui (2026-12-29), et le corail en retient (2026-12-30).
            var force = Eaux.ForceDuSouffle(etat) * (1 + CorailNourri.Somme(etat, EffetDeCorail.SouffleDePlus));
            return !gain.Gt(0) ? new Decimal(0) : force == 1 ? gain : gain.Mul(force).Floor();
        }

        /// <summary>
        /// Prêt à renaître, sans capacité (spec §3.2, §3.5) : du Souffle à gagner, et l'on piétine
        /// au mur (`Constantes.PIETINEMENT_AVANT_DE_RENAITRE_SECONDES` et suivantes). Pas au fond :
        /// tout creusé, c'est la pierre. Capacité active : bloqué, comme avant.
        /// </summary>
        public static bool PreteARenaitre(EtatJeu etat) =>
            Constantes.CONTENANCE_ACTIVE
                ? Economie.EstBloque(etat) && !Economie.ToutEstCreuse(etat)
                : Pietine(etat, Constantes.VIE_MINIMALE_AVANT_DE_RENAITRE_SECONDES,
                    Constantes.PIETINEMENT_AVANT_DE_RENAITRE_SECONDES, Constantes.PART_DE_LA_VIE_AVANT_DE_RENAITRE, exigerLePrix: true);

        /// <summary>
        /// La règle, ses seuils en paramètres : le simulateur les balaie (`Politique`).
        /// `exigerLePrix` : le signal du jeu ne parle que d'un vrai mur en mana (règle de l'auteur,
        /// revue finale I1) — le prochain creux demande encore plus de `pietinement` au débit
        /// courant ; payable ou proche, on creuse. Le joueur simulé, qui dépense tout son mana en
        /// niveaux et voit donc toujours le creux « proche », juge sur le temps seul : c'est la
        /// règle avec laquelle le rythme A a été mesuré (Finding 28).
        /// </summary>
        public static bool Pietine(EtatJeu etat, double vieMinimale, double pietinement, double partDeLaVie, bool exigerLePrix = false)
        {
            if (Economie.ToutEstCreuse(etat)) return false;
            if (etat.Cycle.DureeSecondes < vieMinimale) return false;
            var auDernierCreux = etat.Cycle.DureeAuDernierCreux;
            var depuis = etat.Cycle.DureeSecondes - auDernierCreux;
            if (!(depuis > pietinement && depuis > partDeLaVie * auDernierCreux)) return false;
            // L'attente vient d'un prix (règle de l'auteur, revue finale I1) : le prochain creux
            // demande encore plus de `pietinement` au débit courant. Payable ou proche : on creuse.
            if (exigerLePrix)
            {
                var manque = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts).Sub(etat.Cycle.ManaCourant);
                if (!manque.Gt(0)) return false;
                var debit = Economie.ProductionTotaleParSeconde(etat);
                if (debit.Gt(0) && !(manque.Div(debit).ToNumber() > pietinement)) return false;
            }
            return GainDeSoufflePrevu(etat).Gt(0);
        }

        /// Le barème d'un débit : rien sous la référence, puis `SOUFFLE_BASE · rapport^exposant`.
        static Decimal SouffleDuDebit(Decimal debit)
        {
            var rapport = debit.Div(Constantes.PRODUCTION_DE_REFERENCE);
            if (rapport.Lte(1)) return new Decimal(0);
            return new Decimal(Constantes.SOUFFLE_BASE).Mul(Decimal.Pow(rapport, Constantes.SOUFFLE_EXPOSANT)).Floor();
        }

        /// <summary>
        /// Ce que l'écran peut montrer en permanence du gain prévu : rien sans « Lire l'eau »
        /// (le gain ne se lit alors qu'au moment de décider, tiroir de l'œuf ouvert), le gain
        /// prévu avec — zéro compris : savoir que rentrer ne vaudrait rien encore, c'est lire.
        /// </summary>
        public static Decimal? GainLisible(EtatJeu etat) =>
            Automatismes.Capacites(etat).Contains(CapaciteId.LectureEau) ? GainDeSoufflePrevu(etat) : (Decimal?)null;

        /// <summary>
        /// L'état de cycle d'un départ d'œuf. Aucun acquis permanent n'y figure.
        ///
        /// Le mana courant part chargé — `MANA_A_LA_SORTIE_DE_L_OEUF` — et pas de
        /// zéro : la tâche 9 a mesuré que `DEBIT_HEROS` seul ne peut pas tenir cette
        /// place (voir son commentaire dans `Constantes.cs`). Les deux mécanismes
        /// coexistent délibérément.
        /// </summary>
        public static EtatCycle CycleInitial() => new EtatCycle(
            ManaCourant: new Decimal(Constantes.MANA_A_LA_SORTIE_DE_L_OEUF),
            PaliersOuverts: Constantes.PALIERS_OUVERTS_AU_DEPART,
            Especes: new Dictionary<string, EtatEspece>(),
            ProductionPicParSeconde: new Decimal(0),
            DureeSecondes: 0,
            AcquisDeSejour: 0,
            NiveauDuHeros: Constantes.NIVEAU_DU_HEROS_AU_DEPART,
            // Les bonus de lieu et les techniques se paient en mana : ils se perdent avec lui.
            Bonus: new Dictionary<string, int>(),
            CreuxDemandes: 0,
            Expedition: null,
            Reliques: Array.Empty<string>());

        /// <summary>
        /// Les couches du corps — GDD §15.1, « une marque par assise fixée ».
        ///
        /// Toute assise dont le premier palier a été ouvert dans cette vie laisse sa
        /// marque. Dans l'ordre des assises, jamais dans l'ordre de l'obtention : la
        /// divergence « se lit comme une somme d'histoire », et une somme n'a pas
        /// d'ordre — mais la save, elle, compare des chaînes.
        /// </summary>
        public static IReadOnlyList<string> CouchesApres(EtatJeu etat, int paliersOuverts)
        {
            var acquises = new HashSet<string>(etat.Permanent.Couches);
            foreach (var assise in Assises.Toutes)
                if (assise.IndexPremierPalier < paliersOuverts) acquises.Add(assise.Id);
            return Assises.Toutes.Where(a => acquises.Contains(a.Id)).Select(a => a.Id).ToArray();
        }

        /// <summary>
        /// La renaissance.
        ///
        /// Le seul geste volontaire du jeu (§10.1) : toute renaissance est choisie, et
        /// tout l'acquis du cycle est fixé. Le noyau v1.0 §2.2 le pose sans détour :
        /// « le blocage est doux, il peut continuer à jouer indéfiniment ». Rester
        /// jauge pleine ne fait plus renaître à sa place.
        /// </summary>
        ///
        /// `gardees` : les reliques que le joueur choisit de garder, dans l'ordre de son choix.
        /// Seules passent celles tenues dans la vie, sans doublon, et pas plus que
        /// `ReliquesGardables` : l'amélioration des reliques fixe le nombre, le joueur le choix.
        /// Une expédition en cours s'efface avec le reste du cycle, et ne verse rien.
        public static EtatJeu Renaitre(EtatJeu etat, IReadOnlyList<string> gardees = null) =>
            Renaitre(etat, gardees == null ? null : new ChoixDansLOeuf(gardees));

        /// La boucle des reliques (2026-12-27) : garder, mettre dans la glace, fondre ; le reste se brise.
        /// `choix` null : la garde proposée. Hors de la boucle, seules les gardées comptent.
        public static EtatJeu Renaitre(EtatJeu etat, ChoixDansLOeuf choix)
        {
            // Rentrer apprend à rentrer : le compteur de renaissances vient de monter.
            var nee = Technique.Apprendre(RenaitreSansApprendre(etat, choix), BrancheTechnique.Renaissance);
            // Les tribus qui rejoignent seules et les cavités revues : la vie commence avec elles.
            if (BoucleDesReliques.Active(nee)) nee = Fouilles.Preparer(nee);
            // Le débit du premier instant, tout appris : la vie ne paiera que ce qu'elle bâtit au-delà.
            return nee with { Cycle = nee.Cycle with { ProductionDeDepartParSeconde = Economie.ProductionTotaleParSeconde(nee) } };
        }

        /// Combien de reliques la renaissance laisse garder : le rang, et tout au dernier rang.
        public static int ReliquesGardables(EtatJeu etat)
        {
            if (BoucleDesReliques.Active(etat)) return Oeuf.ReliquesGardables(etat);
            var rang = Economie.RangDAmelioration(etat, AmeliorationsDeRenaissance.RELIQUES_ID);
            return rang >= Constantes.RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES ? int.MaxValue : rang;
        }

        static EtatJeu RenaitreSansApprendre(EtatJeu etat, ChoixDansLOeuf choix)
        {
            var boucle = BoucleDesReliques.Active(etat);
            var (acquis, vie, tenues) = boucle ? Oeuf.Traverser(etat, choix) : (etat.Permanent.Boucle, etat.Cycle.Boucle, null);
            var gardes = boucle ? tenues : (choix?.Gardees ?? Array.Empty<string>())
                .Where(id => etat.Cycle.Reliques.Contains(id))
                .Distinct()
                .Take(ReliquesGardables(etat))
                .ToArray();
            var pic = etat.Cycle.ProductionPicParSeconde;
            var souffleGagne = GainDeSoufflePrevu(etat);
            var densites = Densite.AppliquerGain(etat, etat.Cycle.PaliersOuverts, pic);

            // Le plafond ne monte QUE par séjour prolongé en mana dense (Tier 0 §8) :
            // l'acquis accumulé pendant le cycle se dépense ici, et nulle part ailleurs.
            // « Dense » n'agit plus sur l'acquis, dont le temps vaut `τ₀` constant : il
            // agit sur la production, par le multiplicateur de densité.
            // Aucun facteur n'est écrit en dur — le ×47,1 visé est un RÉSULTAT de
            // `A∞` et `τ₀`, pas une ligne de code (§2.B).
            // La coquille épaisse (arbre) n'est pas fixée avec : elle s'applique à la lecture,
            // sans quoi elle se composerait à chaque renaissance.
            var contenanceMana = Economie.ContenanceAFixer(etat);

            var cycles = new List<MesureDeCycle>(etat.Telemetrie.Cycles)
            {
                new MesureDeCycle(
                    Index: etat.Permanent.NombreDeRenaissances,
                    DureeEcouleeSecondes: etat.Cycle.DureeSecondes,
                    PaliersOuverts: etat.Cycle.PaliersOuverts,
                    ProductionPicParSeconde: pic,
                    SouffleGagne: souffleGagne),
            };

            return etat with
            {
                // Le refuge (2026-12-09, D4, D5) : une fois réalisé, le héros se réveille sous les
                // racines, la Noue ouverte au-dessus de lui. Sans refuge, le point de réveil est
                // `PALIERS_OUVERTS_AU_DEPART`, comme avant. Rien d'autre ne change.
                Cycle = CycleInitial() with { Reliques = gardes, PaliersOuverts = Refuges.PointDeReveil(etat),
                    // Un voyage de la boucle passe la renaissance ; sa promesse de mana, non (`Voyages.Arriver`).
                    Boucle = vie, Expedition = boucle ? etat.Cycle.Expedition : null },
                Permanent = etat.Permanent with
                {
                    Boucle = acquis,
                    Densites = densites,
                    Couches = CouchesApres(etat, etat.Cycle.PaliersOuverts),
                    Souffle = etat.Permanent.Souffle.Add(souffleGagne),
                    ContenanceMana = contenanceMana,
                    ProfondeurMaxAtteinte = Math.Max(etat.Permanent.ProfondeurMaxAtteinte, etat.Cycle.PaliersOuverts),
                    NombreDeRenaissances = etat.Permanent.NombreDeRenaissances + 1,
                    CompteursTechnique = Technique.CreditCompteur(etat.Permanent.CompteursTechnique, BrancheTechnique.Renaissance, 1),
                    // Le mana courant expire vers l'ambiant. Aucun système d'IdlePond ne se
                    // comporte comme un puits : il n'y a pas de machine non vivante ici.
                    ManaAmbiant = etat.Permanent.ManaAmbiant.Add(etat.Cycle.ManaCourant),
                },
                Telemetrie = etat.Telemetrie with { Cycles = cycles },
            };
        }
    }
}
