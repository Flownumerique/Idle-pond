using System.Collections.Generic;

namespace IdlePond.Noyau
{
    /* ─── Termes de formule (§7.5 règle 3) ─────────────────────────────────
     * Un seul enum ; la partition production / coût / confort vit dans Termes.cs
     * et un test la vérifie, là où TypeScript la portait par trois types. */
    public enum TermeDeFormule
    {
        // production
        TauxBase, Niveau, MultiplicateurJalon, MultiplicateurDrapeau, MultiplicateurProfondeur,
        MultiplicateurDensite, DebitAmbiant, MultiplicateurHeros, MultiplicateurAmelioration, AmeliorationGlobale,
        // coût
        CoutCreuser, CoutNiveau, CoutDeblocage, CoutCroissance, CoutAmelioration, CoutTemple, CoutPortail, CoutReouverture,
        // confort
        CapHorsLigne, DensiteConservee, ContenanceDeDepart, NiveauDeDepart, ChargeAllieeParReponse,
        // production, ajouté le 2026-10-10 : les bonus de lieu. En queue d'énumération pour ne
        // décaler aucune valeur existante ; la partition vit dans Termes.cs, pas dans l'ordre.
        MultiplicateurDeLieu,
        // confort, ajouté le 2026-11-13 : l'amélioration de séjour. En queue, même raison.
        TempsDuSejour,
        // confort, ajouté le 2026-11-13 : le nœud « Pondre à l'heure » de l'arbre. Le facteur
        // multiplie `α`, l'exposant du gain de densité.
        GainDeDensite,
        // production, ajouté le 2026-11-14 : toucher la mare (spec du 2026-10-11). `DebitAmbiant`,
        // plus haut, est l'ancien `DebitHeros` renommé à sa place : sa valeur ne bouge pas.
        BaseDuToucher, MultiplicateurDuToucher,
        // production, ajouté le 2026-11-27 : les reliques tenues (spec des expéditions). En queue.
        MultiplicateurDeReliques,
        // production, ajouté le 2026-11-28 : une tribu en voyage ne capte rien. Ce facteur nul
        // n'apparaît au détail que pendant le voyage, pour que le produit des lignes dise vrai.
        EnExpedition,
        // production, ajouté le 2026-12-18 : l'échelle globale de production (cadran de calibrage,
        // neutre à 1). Comme `EnExpedition`, elle n'apparaît au détail que lorsqu'elle n'est pas neutre.
        EchelleDeProduction,
        // production, ajoutés le 2026-12-27 : la boucle des reliques. Les savoirs acquis multiplient toute
        // la mare ; un lieu fouillé se tait. Visibles au détail seulement quand la boucle est active.
        MultiplicateurDuSavoir, EnFouille,
        // production, ajoutés le 2026-12-28 : les niveaux qui comptent plus autour de la pierre, et l'heure du
        // réveil. Visibles au détail seulement quand ils ne sont pas neutres.
        MultiplicateurDuRoyaume, MultiplicateurDuReveil,
        // 2026-12-29 : la tribu a évolué au stade III.
        MultiplicateurDuStade,
        // 2026-12-29 : les seuils franchis au royaume.
        MultiplicateurDesSeuils,
        // 2026-12-29 : la tribu que porte l'eau prise dans cette vie.
        MultiplicateurDeLaPrise,
        // 2026-12-30 : les noyaux du corail.
        MultiplicateurDuCorail,
    }

    public enum CapaciteId
    {
        FileDeDescente, CreusementAuto, AchatAuto, AchatAutoMax, DeblocageAuto, LectureDebits,
        AutomatismesHorsLigne, RapportDeRetour, NavigationDirecte, LectureEau, RetourRapide,
    }

    public enum SourceDeCapacite { Technique, Succes }

    public enum BrancheTechnique { Creusement, Amelioration, Recrutement, Entretien, Construction, Renaissance }

    public enum RegimeCompteur { NonBorne, Borne }

    public enum NatureDEffet { Chiffre, Verbe }

    /// Un nœud chiffre cible un terme de coût ou de confort ; un nœud verbe ouvre une capacité.
    public sealed record EffetDeNoeud(NatureDEffet Nature, TermeDeFormule? Terme, double Facteur, CapaciteId? Capacite)
    {
        public static EffetDeNoeud Chiffre(TermeDeFormule terme, double facteur) => new(NatureDEffet.Chiffre, terme, facteur, null);
        public static EffetDeNoeud Verbe(CapaciteId capacite) => new(NatureDEffet.Verbe, null, 0, capacite);
    }

    public sealed record NoeudTechnique(string Id, BrancheTechnique Branche, int Rang, int Cout, EffetDeNoeud Effet);

    public enum PalierDeVoix { Pente, Signes, Directives, Dialogue }

    /* ─── Succès (§8) ─────────────────────────────────────────────────────── */

    public enum FamilleDeSucces { Franchissement, Seuil, Acte }
    public enum VisibiliteDeSucces { Ouvert, Ferme, Secret }

    public enum QuoiDeclencheur
    {
        Renaissances, PaliersOuverts, ProfondeurMax, EspecesDebloquees, NiveauDEspece,
        NiveauxCumules, ProductionParSeconde, Souffle, DensiteDePalier, PalierAuComplet,
        // Les offrandes faites à la pierre (2026-12-02) : un compte qui ne redescend pas.
        Offrandes,
        // Le refuge (2026-12-09, spec du premier refuge permanent, D2 et D8). En queue, pour ne
        // décaler aucune valeur. `Chapitre` : le chapitre nommé par `Espece` est ouvert — un
        // seuil qui ne redescend pas. `AmenagementsRealises` : combien d'aménagements sont
        // réalisés, toutes vies confondues. Aucun succès ne les utilise.
        Chapitre, AmenagementsRealises,
        // Les cinq eaux (2026-12-29). `EauRencontree`, `EauAccueillie` : celle que nomme `Espece`.
        // `EauxALaPierre` : les cinq accueillies, la pierre atteinte, et `Seuil` offrandes faites.
        EauRencontree, EauAccueillie, EauxALaPierre,
    }

    /// Toujours un SEUIL relu sur l'état de fin de tick, jamais un événement
    /// consommé au vol (voir types.ts). `Espece` et `Palier` ne valent que pour
    /// les déclencheurs qui les nomment.
    public sealed record DeclencheurDeSucces(QuoiDeclencheur Quoi, double Seuil = 0, string Espece = null, int Palier = -1);

    public enum GenreDEffetDeSucces { ReductionCout, Plafond, Verbe }

    /// Amendement v1.1 §2.D : JAMAIS de production. Aucun genre ne la porte.
    public sealed record EffetDeSucces(GenreDEffetDeSucces Genre, TermeDeFormule? Terme, double Part, CapaciteId? Capacite)
    {
        public static EffetDeSucces ReductionCout(TermeDeFormule terme, double part) => new(GenreDEffetDeSucces.ReductionCout, terme, part, null);
        public static EffetDeSucces Plafond(TermeDeFormule terme, double part) => new(GenreDEffetDeSucces.Plafond, terme, part, null);
        public static EffetDeSucces Verbe(CapaciteId capacite) => new(GenreDEffetDeSucces.Verbe, null, 0, capacite);
    }

    /// §14.5 : `Registre` FIGE la langue de l'entrée, jamais réécrite.
    public sealed record EntreeDeSucces(int ObtenuAuCycle, PalierDeVoix Registre);

    public sealed record Succes(string Id, FamilleDeSucces Famille, VisibiliteDeSucces Visibilite, string Assise,
        DeclencheurDeSucces Declencheur, EffetDeSucces Effet);

    /// <summary>
    /// Un chapitre du récit (2026-12-01, BACKEND lot 3) : un acte de l'arc (Codex §4) et un
    /// seuil relu en fin de pas, comme un succès — mais sans effet, jamais. Le récit ne paie
    /// rien : il se lit. Le déclencheur est un seuil qui ne redescend pas (renaissances,
    /// profondeur la plus basse jamais atteinte…) : un chapitre ne se lit qu'une fois.
    /// </summary>
    public sealed record Chapitre(string Id, int Acte, DeclencheurDeSucces Declencheur);

    /* ─── Les aménagements (2026-12-09, spec du premier refuge permanent) ──── */

    /// La monnaie d'un aménagement. Le mana seul dans cette tranche (D3) ; le Souffle, plus tard,
    /// pour stabiliser un territoire (D10), fera l'objet d'un arbitrage séparé.
    public enum MonnaieDAmenagement { Mana }

    /// <summary>
    /// Le prix d'un aménagement : `Facteur × Economie.CoutBaseDuPalier(CreuxDAncrage)`, fixe — il
    /// ne suit pas la profondeur de la vie — et sans aucun levier (technique, succès, bonus).
    /// </summary>
    public sealed record PrixDAmenagement(MonnaieDAmenagement Monnaie, int CreuxDAncrage, double Facteur);

    /// <summary>
    /// Un aménagement (Codex §5, « Les aménagements ») : un lieu que le récit a écrit, proposé par
    /// un peuple, réalisé une fois par le héros quand il le choisit. `Creux` : l'index du creux où
    /// il se trouve ; `Lieu` : l'id du lieu de ce creux ; `Decouverte` : le seuil qui rend la
    /// proposition connue (un seuil qui ne redescend pas) ; `CreuxTenus` : combien de creux, depuis
    /// la surface, restent ouverts à la renaissance une fois l'aménagement réalisé (`Creux + 1`
    /// pour un refuge). Aucun effet de production, aucune baisse de coût.
    /// </summary>
    public sealed record Amenagement(string Id, int Acte, string Lieu, int Creux, DeclencheurDeSucces Decouverte,
        int CreuxTenus, PrixDAmenagement Prix);

    /// <summary>
    /// Un aménagement connu de la partie : la vie (`NombreDeRenaissances`) où la proposition est
    /// devenue connue, et celle où il a été réalisé — null tant que la proposition reste ouverte.
    /// </summary>
    public sealed record EntreeDAmenagement(int DecouvertAuCycle, int? RealiseAuCycle);

    /* ─── Les cavités du monde continu (2026-12-16, #190, fiche N-4) ───────── */

    /// Le côté du puits où s'ouvre une cavité latérale. La scène seule en fait une géométrie.
    public enum CoteDeCavite { Gauche, Droite }

    /// <summary>
    /// Où en est une cavité, du point de vue de l'état : inconnue (rien ne se dit), découverte
    /// (l'obstacle se lit, l'ouverture s'achète), ouverte (la poche est nageable, dans cette vie).
    /// L'état « développée » de la conception est hors tranche.
    /// </summary>
    public enum EtatDeCavite { Inconnue, Decouverte, Ouverte }

    /// <summary>
    /// Une cavité latérale (conception du monde continu, §2 et §3 ; fiche N-4 du 16 décembre) :
    /// une extension de l'espace de nage, ouverte une fois par vie. `Creux` : l'index du creux où
    /// elle s'ancre ; `Cote` : la paroi ; `Tribu` : la tribu qui la fait connaître — la cavité est
    /// découverte quand cette tribu a été accueillie au moins une fois ET que le creux est ouvert
    /// dans la vie, sans aucun champ de plus. `Prix` : le même ancrage que les aménagements
    /// (`Facteur × CoutBaseDuPalier(CreuxDAncrage)`), sans aucun levier. Aucun effet de
    /// production, aucune baisse de coût.
    /// </summary>
    public sealed record Cavite(string Id, string Lieu, int Creux, CoteDeCavite Cote, string Tribu, PrixDAmenagement Prix);

    /* ─── Contenu structurel ──────────────────────────────────────────────── */

    public sealed record Assise(string Id, int Rang, string TypeMana, int IndexPremierPalier, int NombreDePaliers);
    public sealed record Espece(string Id, string Assise, int Rang, int Palier);
    public sealed record Palier(int Index, string Assise, string Espece);

    public enum PorteeDAmelioration { Ciblee, Globale, Sejour, Toucher, Reliques }

    /// Noyau v1.0 §4.2 : la ciblée MULTIPLIE une espèce, la globale ADDITIONNE
    /// au débit de base de toutes. `Espece` est null pour la globale.
    ///
    /// Le séjour (2026-11-13, RESULTATS.md Findings 6 et 7) RACCOURCIT le temps que met
    /// l'acquis de séjour à monter : c'est la seule amélioration qui touche le rythme, et
    /// elle est bornée en rangs. `Espece` est null pour elle aussi.
    public sealed record AmeliorationDeRenaissance(string Id, PorteeDAmelioration Portee, string Espece);

    /* ─── Reliques (spec du 2026-11-27) ───────────────────────────────────── */

    /// `Voyage` (2026-12-27) : les six reliques que rapportent les voyages de la boucle des reliques.
    public enum SourceDeRelique { Expedition, Exploit, Voyage }
    public enum PorteeDeRelique { Tribu, Lieu, Tout }

    /// <summary>
    /// Une relique : un objet rapporté d'une expédition ou offert par un exploit, qui
    /// multiplie la production. `Tribus` liste celles qui peuvent la rapporter (vide pour un
    /// exploit) ; `Cible` est l'id d'une espèce (Tribu), d'une assise (Lieu), ou null (Tout).
    /// </summary>
    public sealed record Relique(string Id, string Assise, SourceDeRelique Source, IReadOnlyList<string> Tribus,
        PorteeDeRelique Portee, string Cible, double Multiplicateur);

    /* ─── La boucle des reliques (étape 2, 2026-12-27) ────────────────────── */

    /// Ce que change une relique qui ne multiplie rien.
    public enum RegleDeRelique
    {
        Aucune, ToucherFaitFouiller, TravauxDuGourPourLaNoue, ElanDeLaFouilleSuivante, RepriseAMoitieGardee, TribuEnVoyagePresente, VoyagesPlusCourts,
    }

    /// Une cavité à fouiller, trois par lieu : `Relique` est ce qu'elle rend, `Force` ce qu'elle fait à
    /// toute la mare (1 pour une relique de règle), `Travail` ce que demande la première fouille.
    public sealed record CaviteAFouiller(string Id, string Lieu, int Rang, string Relique, double Force, RegleDeRelique Regle, double Travail, int Fragments);

    /// Ce que change une amélioration payée en savoir.
    public enum RegleDeSavoir { Aucune, UneSeuleTribuFouille, TraverserDeuxLieux, Recreuser, MettreDansLaGlace, Fondre, DeuxVoyages }

    /// Un achat payé en savoir, acquis pour toujours : une zone (`OuvreVers`, le lieu dont la percée le demande),
    /// une expédition (`MeneVers`), l'évolution d'une tribu (`Tribu` et `Stade`) ou une règle. Un seul à la fois.
    public sealed record Savoir(string Id, string Lieu, int Prix, RegleDeSavoir Regle = RegleDeSavoir.Aucune,
        string OuvreVers = null, string MeneVers = null, string Tribu = null, int Stade = 0);

    public enum BrancheDeCorail { Pied, Reliques, Fouille, Mare, Voyages, Oeuf, Royaume }

    /// Ce que porte un nœud du corail ; `NoeudDeCorail.Valeur` dit combien.
    public enum EffetDeCorail
    {
        UneGardeDePlus, Paires, Trios, EveilDePlus, FonteDePlus, EveilPlusFort, ManaParRelique,
        FouilleDePlus, ReprisesSeules, ManaPendantLaFouille, TravauxMoinsChers, RangOffert, ReprisesPlusCourtes, VitesseDeFouille,
        NiveauALArrivee, AccueilMoinsCher, NiveauxMoinsChers, StadeTroisPlusFort, ManaDeLaMare,
        VoyagesPlusCourts, SavoirDePlus, FragmentsDeVoyage, VitesseDeVoyage,
        FragmentsDePlus, PremiereBrisure, SouffleDePlus,
        OuvragesMoinsChers, ForceDesVeilleurs, ForceDesBatisseurs, ForceDesCapteurs, ForceDesPurificateurs, ForceDesPeuples,
    }

    /// Un nœud du corail, payé en fragments, pour toujours. `Apres` : celui qu'il faut avoir nourri avant.
    /// `SansFin` : un noyau, qu'on nourrit autant de fois qu'on veut.
    public sealed record NoeudDeCorail(string Id, BrancheDeCorail Branche, int Prix, EffetDeCorail Effet, double Valeur, string Apres, bool SansFin = false);

    /// Une fouille en cours. `Tribu` null : tout le lieu fouille et se tait ; sinon cette tribu seule.
    public sealed record EtatFouille(string Cavite, string Tribu = null);

    /// `Mana` : un voyage d'avant la boucle. Les deux autres se choisissent au départ.
    public enum ButDeVoyage { Mana, Apprendre, Relique }

    /// <summary>
    /// Ce qu'une vie porte de la boucle. `Travaux` : les rangs payés par cavité ; `Reprises` : l'avancée
    /// des cavités déjà connues ; `Recreusees` : celles creusées plus profond ; `Retenues` : celles que le
    /// joueur a arrêtées, et qu'aucun automatisme ne relance ; `Elan` : la prochaine fouille part avancée.
    /// </summary>
    public sealed record BoucleDeVie(
        IReadOnlyList<EtatFouille> Fouilles,
        IReadOnlyDictionary<string, int> Travaux,
        IReadOnlyDictionary<string, double> Reprises,
        IReadOnlyList<string> Recreusees,
        IReadOnlyList<string> Retenues,
        string Suivante = null,
        bool Elan = false,
        EtatExpedition SecondVoyage = null,
        // La tribu que porte l'eau prise dans cette vie (2026-12-29).
        string Portee = null)
    {
        public static readonly BoucleDeVie VIDE = new BoucleDeVie(
            new EtatFouille[0], new Dictionary<string, int>(), new Dictionary<string, double>(), new string[0], new string[0]);
    }

    /// <summary>
    /// Ce que la boucle garde pour toujours. `CreuxDeDecouverte` : la cavité est découverte, et le creux
    /// où en était la vie fixe le prix de ses travaux. « Cavité connue » se lit sur `ReliquesTrouvees`.
    /// </summary>
    public sealed record BouclePermanente(
        IReadOnlyDictionary<string, int> CreuxDeDecouverte,
        IReadOnlyDictionary<string, double> Avancees,
        int Fragments,
        IReadOnlyList<string> Brisees,
        IReadOnlyDictionary<string, int> Eveils,
        IReadOnlyDictionary<string, int> Fondues,
        IReadOnlyList<string> Corail,
        int Savoir,
        IReadOnlyList<string> Savoirs,
        IReadOnlyList<string> LieuxVisites,
        IReadOnlyList<string> ExploitsPayes,
        string DansLaGlace = null,
        EtatRoyaume Royaume = null,
        EtatRepresentant EauBasse = null,
        EtatDesEaux Eaux = null,
        // Le niveau de chaque noyau du corail (2026-12-30) ; absent = 0.
        IReadOnlyDictionary<string, int> Noyaux = null)
    {
        public static readonly BouclePermanente VIDE = new BouclePermanente(
            new Dictionary<string, int>(), new Dictionary<string, double>(), 0, new string[0], new Dictionary<string, int>(),
            new Dictionary<string, int>(), new string[0], 0, new string[0], new string[0], new string[0]);
    }

    /// Le représentant de l'eau basse, rencontré. `Donne` : ce qu'il a reçu, en secondes de toute la mare ;
    /// `Cession` : la part du mana qu'on lui cède en ce moment.
    public sealed record EtatRepresentant(double Donne, double Cession);

    /// Les quatre autres eaux (2026-12-29). `Avancees` : le geste demandé, compté ; une eau absente n'est pas rencontrée.
    /// `Promise` : la relique que le joueur a promis de garder.
    public sealed record EtatDesEaux(IReadOnlyDictionary<string, int> Avancees, string Promise = null)
    {
        public static readonly EtatDesEaux VIDE = new EtatDesEaux(new Dictionary<string, int>());
    }

    /* ─── Le royaume (phase 4, 2026-12-28) ────────────────────────────────── */

    /// Ce qu'un peuple fait autour de la pierre. L'ordre est celui de l'écran ; le nom entre dans les saves.
    public enum Tache { Capter, Batir, Veiller, Purifier }

    /// Ce qu'un ouvrage renforce : une tâche, ou les dons des peuples.
    public enum EffetDOuvrage { Capter, Batir, Veiller, Purifier, Dons }

    public sealed record Ouvrage(string Id, EffetDOuvrage Effet, double Facteur);

    /// Ce que le royaume garde pour toujours. `Taches` par lieu, absent = capter ; `Avancee` : celle du
    /// chantier en cours. Les paliers franchis sont `EtatPermanent.Offrandes`, que lit le récit.
    public sealed record EtatRoyaume(Decimal Reserve, Decimal Avancee, IReadOnlyDictionary<string, Tache> Taches, IReadOnlyList<string> Ouvrages,
        // Ce que la mare produisait par seconde la première fois à la pierre : l'échelle de ses prix. Null avant.
        Decimal? Mesure = null)
    {
        public static readonly EtatRoyaume VIDE = new EtatRoyaume(Decimal.Zero, Decimal.Zero, new Dictionary<string, Tache>(), new string[0]);
    }

    /// Ce que le joueur décide dans l'œuf. `Fondue` disparaît dans `Forge`, qui doit être gardée.
    public sealed record ChoixDansLOeuf(IReadOnlyList<string> Gardees, string DansLaGlace = null, string Fondue = null, string Forge = null);

    /* ─── Bonus de lieu et techniques (spec du 2026-10-10) ────────────────── */

    /// <summary>
    /// Ce qu'un bonus fait, par rang acheté.
    ///   ReductionDeCout — le coût du terme est multiplié par `(1 − part) ^ rang` ;
    ///   Production      — le débit des espèces du lieu est multiplié par `(1 + part) ^ rang` ;
    ///   Confort         — le plafond du terme est multiplié par `1 + part × rang` ;
    ///   Verbe           — une capacité s'ouvre au premier rang.
    /// </summary>
    public enum GenreDeBonus { ReductionDeCout, Production, Confort, Verbe }

    /// <summary>
    /// Un achat de l'onglet « Débloquer », payé en MANA et perdu à la renaissance comme les
    /// quatre autres achats au mana.
    ///
    /// `Assise` nomme le lieu dont il ne touche que les espèces et les paliers ; null, c'est
    /// une TECHNIQUE, qui vaut partout. La ligne du canon (CanonTests) : seul un bonus de lieu
    /// monte une production ; une technique baisse un coût, relève un plafond ou ouvre un verbe.
    ///
    /// `MaitriseRequise` : pour un bonus de lieu, les paliers ouverts DANS le lieu ; pour une
    /// technique, les paliers ouverts en tout. `PalierDePrix` ancre le prix sur le coût de ce
    /// palier, pour qu'un bonus profond coûte ce que coûte sa profondeur.
    ///
    /// Depuis le 2026-12-14 (#162, pilote de la Noue) : `PrixDuPremierRang` remplace l'ancrage
    /// quand il est donné, `RatioDePrix` le ratio commun, et `Additif` fait d'une production
    /// une part qui S'AJOUTE aux autres parts additives du lieu (`1 + Σ part × rang`) au lieu
    /// de se composer. Absents, rien ne change.
    /// </summary>
    public sealed record Bonus(
        string Id, string Assise, GenreDeBonus Genre, TermeDeFormule? Terme, double Part,
        int RangMax, int MaitriseRequise, int PalierDePrix, CapaciteId? Capacite = null,
        double? PrixDuPremierRang = null, double? RatioDePrix = null, bool Additif = false,
        // #190 (2026-12-23, Q3 de l'auteur) : la cavité qu'il faut avoir ouverte dans cette vie ; null = aucune.
        string Cavite = null);

    /* ─── État ────────────────────────────────────────────────────────────── */

    public sealed record EtatPrng(uint Graine);

    public sealed record EtatEspece(bool Debloquee, int Niveau);

    public sealed record EtatCycle(
        Decimal ManaCourant,
        int PaliersOuverts,
        IReadOnlyDictionary<string, EtatEspece> Especes,
        Decimal ProductionPicParSeconde,
        double DureeSecondes,
        double AcquisDeSejour,
        int NiveauDuHeros,
        IReadOnlyDictionary<string, int> Bonus,
        // « La file » (2026-11-14) : les creux demandés d'avance, payés seuls dès que le mana
        // arrive. Du cycle : la renaissance les oublie avec la roche qu'ils devaient ouvrir.
        int CreuxDemandes,
        // « Les expéditions » (2026-11-27) : au plus une en cours (null = aucune), et les
        // reliques tenues dans cette vie. Du cycle : la renaissance les oublie.
        EtatExpedition Expedition,
        IReadOnlyList<string> Reliques,
        // Le monde continu (2026-12-16, #190, fiche N-4) : les cavités ouvertes dans cette vie,
        // dans l'ordre du registre. Optionnel, en dernier : null se lit vide, une save d'avant ne
        // le porte pas. Du cycle : la renaissance le vide (la vase revient).
        IReadOnlyList<string> CavitesOuvertes = null,
        // Le Souffle de la vie (2026-12-21, option A de l'auteur) : le débit total au premier
        // instant de la vie, posé par la renaissance. Le Souffle ne paie que ce qui est construit
        // au-delà. Optionnel, en dernier : une save d'avant le relit à 0 (sa vie paie comme avant).
        Decimal ProductionDeDepartParSeconde = default,
        // Sans capacité (2026-12-22) : la durée de vie au dernier creux, posée par `Creuser`. Le
        // joueur simulé juge s'il piétine. Optionnel, en dernier : une save d'avant le relit à 0.
        double DureeAuDernierCreux = 0,
        // La boucle des reliques (2026-12-27) : ce que la vie en porte. Null hors de la boucle.
        BoucleDeVie Boucle = null)
    {
        public IReadOnlyList<string> CavitesOuvertes { get; init; } = CavitesOuvertes ?? AUCUNE_CAVITE;

        static readonly IReadOnlyList<string> AUCUNE_CAVITE = new string[0];
    }

    /// Une expédition en route : l'espèce partie, l'assise visée, le temps qu'il lui
    /// reste, et le mana promis au retour (fixé au départ).
    /// Depuis le 2026-12-09 (#65) : `RendementPourcent` (95 à 125, tiré au départ, caché jusqu'au
    /// retour) et `Base` (B, la production de la tribu au départ sur la durée), avec
    /// `ManaPromis = B × R / 100`. Absents (null) pour un voyage parti avant : sa promesse figée
    /// (1,20 B) est honorée telle quelle, sans rendement inventé.
    public sealed record EtatExpedition(string Espece, string Assise, double SecondesRestantes, Decimal ManaPromis,
        int? RendementPourcent = null, Decimal? Base = null,
        // La boucle des reliques (2026-12-27) : le but choisi au départ, la vie du départ (le voyage
        // passe la renaissance, son mana non), et s'il traverse aussi le lieu juste au-dessus.
        ButDeVoyage But = ButDeVoyage.Mana, int Vie = 0, bool Traverse = false);

    public sealed record EtatPermanent(
        IReadOnlyList<double> Densites,
        Decimal Souffle,
        Decimal ContenanceMana,
        IReadOnlyList<string> Couches,
        int ProfondeurMaxAtteinte,
        IReadOnlyDictionary<BrancheTechnique, double> CompteursTechnique,
        IReadOnlyList<string> NoeudsTechnique,
        IReadOnlyDictionary<string, EntreeDeSucces> Succes,
        int NombreDeRenaissances,
        IReadOnlyList<string> EspecesAyantAtteintCent,
        Decimal ManaAmbiant,
        double HeuresHorsLigneCreditees,
        IReadOnlyDictionary<string, int> AmeliorationsDeRenaissance,
        // Les reliques trouvées au moins une fois, toutes vies confondues.
        IReadOnlyList<string> ReliquesTrouvees,
        // Les chapitres du récit ouverts (2026-12-01, BACKEND lot 3), dans l'ordre du registre,
        // chacun avec la vie où il s'est ouvert et la voix figée à ce moment, comme un succès.
        IReadOnlyDictionary<string, EntreeDeSucces> Chapitres,
        // Les offrandes faites à la pierre (2026-12-02, BACKEND lot 5), toutes vies confondues.
        // Elles font avancer les actes VII à IX ; aucun effet sur la production.
        int Offrandes = 0,
        // Le refuge (2026-12-09, D12) : les aménagements connus, dans l'ordre du registre, et les
        // mises en scène uniques déjà jouées (D7). Optionnels, en dernier : null se lit vide, et
        // une save d'avant ne les porte pas.
        IReadOnlyDictionary<string, EntreeDAmenagement> Amenagements = null,
        IReadOnlyList<string> ScenesJouees = null,
        // Décisions A à D de l'auteur (#164, 2026-12-14). Optionnels, en dernier, comme le refuge :
        // - les tribus accueillies au moins une fois, toutes vies confondues (B : « connue ») ;
        // - les bonus achetés au moins une fois (C : ce que « Le chemin connu » peut racheter) ;
        // - les nœuds HÉRITÉS d'une ancienne save (A : la file, sue avant l'échange des rangs 3 et
        //   5) : leur verbe sans leurs points, jusqu'à ce que l'usage les apprenne vraiment ;
        // - la pause générale des automatismes (D), décidée par le joueur.
        IReadOnlyList<string> TribusAccueillies = null,
        IReadOnlyList<string> BonusAchetes = null,
        IReadOnlyList<string> NoeudsHerites = null,
        bool AutomatismesEnPause = false,
        // #88 (pilote du 2026-12-14) : la faune observée au moins une fois, toutes vies confondues.
        IReadOnlyList<string> FauneObservee = null,
        // La boucle des reliques (2026-12-27). Null tant que la partie n'y est pas entrée.
        BouclePermanente Boucle = null)
    {
        public IReadOnlyDictionary<string, EntreeDAmenagement> Amenagements { get; init; } = Amenagements ?? AUCUN_AMENAGEMENT;
        public IReadOnlyList<string> ScenesJouees { get; init; } = ScenesJouees ?? AUCUNE_SCENE;
        public IReadOnlyList<string> TribusAccueillies { get; init; } = TribusAccueillies ?? AUCUNE_SCENE;
        public IReadOnlyList<string> BonusAchetes { get; init; } = BonusAchetes ?? AUCUNE_SCENE;
        public IReadOnlyList<string> NoeudsHerites { get; init; } = NoeudsHerites ?? AUCUNE_SCENE;
        public IReadOnlyList<string> FauneObservee { get; init; } = FauneObservee ?? AUCUNE_SCENE;

        static readonly IReadOnlyDictionary<string, EntreeDAmenagement> AUCUN_AMENAGEMENT = new Dictionary<string, EntreeDAmenagement>();
        static readonly IReadOnlyList<string> AUCUNE_SCENE = new string[0];
    }

    public sealed record MesureDeCycle(int Index, double DureeEcouleeSecondes, int PaliersOuverts,
        Decimal ProductionPicParSeconde, Decimal SouffleGagne);

    public sealed record EtatTelemetrie(IReadOnlyList<MesureDeCycle> Cycles, double SecondesDepuisDernierSucces,
        IReadOnlyList<double> IntervallesEntreSucces);

    /// Les boutons de la courbe. Jamais persistés (R41) : une propriété de la
    /// VERSION du jeu, pas de la partie.
    /// `BoucleDesReliques` (2026-12-27) : la partie suit les règles de l'étape 2 (fouiller, voyager pour
    /// apprendre, garder ou briser). Une propriété de la version, elle aussi : jamais persistée.
    public sealed record Reglage(double CroissanceDuSejourParPalier, bool BoucleDesReliques = false);

    public sealed record EtatJeu(
        int VersionSave,
        EtatPrng Prng,
        double TempsJeuSecondes,
        int LimiteDeContenu,
        Reglage Reglage,
        EtatCycle Cycle,
        EtatPermanent Permanent,
        EtatTelemetrie Telemetrie);

    /* ─── Détail de captation (§8.2) ──────────────────────────────────────── */

    public enum QuoiSource { Niveau, Palier, DrapeauxPermanents, Profondeur, Densite, Heros, AmeliorationDeRenaissance, BonusDeLieu, Reliques, Expedition, Echelle,
        // 2026-12-27, la boucle des reliques : elles valent alors pour toute la mare.
        ReliquesDeLaMare, Savoir, Fouille,
        // 2026-12-28 : le niveau d'une tribu au royaume, l'heure du réveil.
        Royaume, Reveil,
        // 2026-12-29 : le stade où la tribu a évolué.
        Stade,
        // 2026-12-29 : combien de seuils franchis au royaume.
        Seuils,
        // 2026-12-29 : portée par l'eau prise.
        EauPrise,
        // 2026-12-30 : combien de niveaux de noyaux.
        Corail }

    /// Une structure, jamais une phrase : le noyau ne fabrique aucun texte d'écran.
    /// `Valeur` est le niveau, le palier, le nombre d'espèces, les paliers ouverts,
    /// la densité ou le rang (la somme des rangs pour les bonus de lieu), selon `Quoi`.
    public sealed record SourceDeTerme(QuoiSource Quoi, double Valeur);

    public sealed record LigneDeCaptation(TermeDeFormule Terme, double Valeur, SourceDeTerme Source);

    public sealed record SeuilDeJalon(int Seuil, double MultiplicateurCumule);
}
