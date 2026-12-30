using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu
{
    /// L'absence qui vient d'être créditée, telle que l'écran de retour la montre.
    public sealed record AbsenceCreditee(double SecondesCreditees);

    /// Ce qu'un retour a mesuré, même trop bref pour la carte de retour (télémétrie, 2026-12-02) :
    /// le temps réellement absent, ce qui en a été crédité, le plafond appliqué, les succès tombés.
    public sealed record AbsenceMesuree(double SecondesAbsentes, double SecondesCreditees, double PlafondSecondes, int Succes);

    /// Ce que l'ouverture a crédité avant que quiconque écoute (télémétrie, 2026-12-02) : l'absence,
    /// les lieux atteints par la percée et les succès tombés pendant elle.
    public sealed record OuvertureMesuree(AbsenceMesuree Absence, IReadOnlyList<string> Lieux, IReadOnlyList<string> Succes);

    /// <summary>
    /// Ce qu'un toucher a fait (2026-11-14) : le mana gagné, ce qu'il a ajouté à ce qu'on peut
    /// porter — l'acquis de séjour avance à chaque toucher —, et si la mare était pleine quand on
    /// l'a touchée. Ignoré ou sans effet : zéro, zéro, non.
    /// </summary>
    public readonly struct GainDuToucher
    {
        public Decimal Mana { get; }
        public Decimal APorter { get; }
        public bool Plein { get; }
        public GainDuToucher(Decimal mana, Decimal aPorter, bool plein) { Mana = mana; APorter = aPorter; Plein = plein; }
        public static readonly GainDuToucher Rien = new GainDuToucher(Decimal.Zero, Decimal.Zero, false);
    }

    /// <summary>
    /// Ce que l'absence a rapporté, pour l'écran de retour (2026-11-13). Rien n'est calculé
    /// ici qui ne se lise sur les deux états, celui du départ et celui du retour.
    ///
    ///   SecondesAbsentes   — le temps réellement écoulé ; `SecondesCreditees` en est la part
    ///                        comptée, bornée par le plafond hors ligne.
    ///   ManaGagne          — ce que le stock a pris. Zéro s'il était déjà plein.
    ///   ContenanceGagnee   — ce que la contenance a pris par le séjour : c'est elle qui
    ///                        rouvre la descente.
    ///   StockPlein         — le mana touche la contenance : une partie de l'absence s'est
    ///                        perdue vers l'ambiant, il est temps de dépenser.
    ///   DescenteRouverte   — le creux suivant était hors de portée au départ, il ne l'est plus.
    ///   PeutCreuser        — le creux suivant est payable tout de suite.
    ///   Succes             — les succès tombés pendant l'absence.
    ///   SecondesDeSejour   — le séjour que l'absence a rapporté : dégressif (2026-11-27,
    ///                        `Reducteur.SejourDUneAbsence`), ½ puis ¼ puis 1/10.
    ///   PlafondSecondes    — le plafond hors ligne au départ : la jauge des tranches s'y arrête.
    ///   Mouvements         — ce que le peuple a fait seul, avec « Ce qui s'est passé pendant »
    ///                        (2026-12-01) ; null sans ce nœud.
    /// </summary>
    public sealed record RapportDeRetour(
        double SecondesAbsentes,
        double SecondesCreditees,
        Decimal ManaGagne,
        Decimal ContenanceGagnee,
        bool StockPlein,
        bool DescenteRouverte,
        bool PeutCreuser,
        IReadOnlyList<string> Succes,
        double SecondesDeSejour = 0,
        double PlafondSecondes = 0,
        IReadOnlyList<RetourDExpedition> Expeditions = null,
        IReadOnlyList<string> Exploits = null,
        MouvementsDeLAbsence Mouvements = null,
        IReadOnlyList<string> Fouillees = null)
    {
        /// Les cavités dont la fouille s'est terminée pendant l'absence (boucle des reliques). Jamais null.
        public IReadOnlyList<string> Fouillees { get; init; } = Fouillees ?? new string[0];

        /// Les tribus rentrées d'expédition pendant l'absence. Jamais null.
        public IReadOnlyList<RetourDExpedition> Expeditions { get; init; } = Expeditions ?? new RetourDExpedition[0];

        /// Les reliques d'exploit tombées pendant l'absence. Jamais null.
        public IReadOnlyList<string> Exploits { get; init; } = Exploits ?? new string[0];

        /// L'absence a dépassé le plafond hors ligne : le reste n'a pas compté.
        public bool Plafonnee => SecondesAbsentes > SecondesCreditees + 1;

        /// Les tranches de l'absence jusqu'au plafond, et ce que celle-ci en a rempli.
        public IReadOnlyList<TrancheDAbsence> Tranches => TrancheDAbsence.Jusqua(PlafondSecondes, SecondesCreditees);

        /// Une cavité dont on tenait déjà la relique a été recreusée : elle se dit autrement.
        public static IReadOnlyList<string> Recreusees(EtatJeu avant, IReadOnlyList<string> fouillees) =>
            fouillees?.Select(id => avant.Cycle.Reliques.Contains(RegistreDesFouilles.ParId(id).Relique) ? id + "|recreusee" : id).ToList();

        public static RapportDeRetour Entre(EtatJeu avant, EtatJeu apres, double secondesAbsentes, double secondesCreditees,
            IReadOnlyList<string> succes, IReadOnlyList<RetourDExpedition> expeditions = null, IReadOnlyList<string> exploits = null,
            IReadOnlyList<string> fouillees = null)
        {
            var gagne = apres.Cycle.ManaCourant.Sub(avant.Cycle.ManaCourant);
            var contenance = Economie.Contenance(apres).Sub(Economie.Contenance(avant));
            var toutEstCreuse = Economie.ToutEstCreuse(apres);
            return new RapportDeRetour(
                secondesAbsentes,
                secondesCreditees,
                gagne.Gt(0) ? gagne : Decimal.Zero,
                contenance.Gt(0) ? contenance : Decimal.Zero,
                StockPlein: Economie.EstSature(apres),
                DescenteRouverte: Economie.EstBloque(avant) && !Economie.EstBloque(apres),
                PeutCreuser: !toutEstCreuse && !Economie.EstBloque(apres)
                    && apres.Cycle.ManaCourant.Gte(Economie.CoutDeDescente(apres, apres.Cycle.PaliersOuverts)),
                Succes: succes ?? new string[0],
                SecondesDeSejour: Reducteur.SejourDUneAbsence(secondesCreditees),
                PlafondSecondes: HorsLigne.CapHorsLigneCourantHeures(avant) * 3600,
                Expeditions: expeditions,
                Exploits: exploits,
                Fouillees: Recreusees(avant, fouillees),
                // Le nœud appris pendant cette absence compte déjà : on sait ce qu'on a appris.
                Mouvements: Automatismes.Capacites(apres).Contains(CapaciteId.RapportDeRetour)
                    ? MouvementsDeLAbsence.Entre(avant, apres)
                    : null);
        }
    }

    /// <summary>
    /// Une tranche de l'absence (2026-11-27) : de `Debut` à `Fin` secondes, le séjour avance à
    /// `Part` de sa vitesse présente (`Constantes.PARTS_DU_SEJOUR_EN_ABSENCE`). `Remplie` : la
    /// part de la tranche qu'une absence a couverte, de 0 à 1.
    /// </summary>
    public sealed record TrancheDAbsence(double Debut, double Fin, double Part, double Remplie)
    {
        /// Les tranches coupées au plafond ; une tranche qui commence au plafond n'existe pas.
        public static IReadOnlyList<TrancheDAbsence> Jusqua(double plafondSecondes, double absenceSecondes)
        {
            var bornes = Constantes.BORNES_DU_SEJOUR_EN_ABSENCE_HEURES;
            var parts = Constantes.PARTS_DU_SEJOUR_EN_ABSENCE;
            var tranches = new List<TrancheDAbsence>();
            for (var i = 0; i < parts.Count; i++)
            {
                var debut = bornes[i] * 3600;
                if (debut >= plafondSecondes) break;
                var fin = i + 1 < bornes.Count ? Math.Min(plafondSecondes, bornes[i + 1] * 3600) : plafondSecondes;
                var remplie = Math.Max(0, Math.Min(1, (absenceSecondes - debut) / (fin - debut)));
                tranches.Add(new TrancheDAbsence(debut, fin, parts[i], remplie));
            }
            return tranches;
        }
    }

    /// <summary>
    /// IdlePond — la partie. L'équivalent du magasin Zustand, et son contrat est le même :
    /// un MIROIR de `EtatJeu`, aucune logique métier (§5.3). Chaque acte du joueur est un
    /// appel au réducteur pur du noyau ; si une règle du jeu se retrouvait ici, elle serait
    /// invisible au simulateur et intestable — c'est exactement ce que le découpage cherche
    /// à empêcher.
    ///
    /// Un objet C# ordinaire, sans MonoBehaviour : elle se teste sans Unity, avec une
    /// `HorlogeFigee`. `Etat` est une référence vers un état immuable ; les actes
    /// remplacent la référence. Un acte que le noyau refuse (pas assez de mana) rend le
    /// MÊME état, sans exception, et n'émet rien : c'est au-dessus du noyau de ne pas le
    /// proposer.
    /// </summary>
    /// Ce que l'ouverture a trouvé : aucune sauvegarde, une sauvegarde lue, une illisible mise
    /// de côté (la partie repart de zéro), ou une illisible remplacée par une copie de secours.
    public enum LectureDeLaSauvegarde { Lue, Absente, Illisible, RepriseDuSecours }

    public sealed class Partie
    {
        readonly IHorloge horloge;
        readonly List<string> aAnnoncer = new List<string>();

        public Partie(IHorloge horloge, EtatJeu etat = null, long? dernierInstantMs = null)
        {
            this.horloge = horloge;
            Etat = etat ?? NouvelEtat(horloge);
            DernierInstantMs = dernierInstantMs ?? horloge.MaintenantMs();
        }

        /// <summary>
        /// Ce que l'ouverture a trouvé (revue Accueil et réglages, #66) : l'accueil ne présente
        /// pas une sauvegarde illisible comme une partie neuve. Lue hors de `Ouvrir`.
        /// </summary>
        public LectureDeLaSauvegarde Lecture { get; private set; } = LectureDeLaSauvegarde.Lue;

        public EtatJeu Etat { get; private set; }

        /// Dernier instant enregistré, pour le crédit hors ligne.
        public long DernierInstantMs { get; private set; }

        /// Le retour affiché, jusqu'à ce que le joueur l'écarte. Null si l'absence était
        /// trop brève pour valoir d'être annoncée.
        public AbsenceCreditee Retour { get; private set; }

        /// Le détail du même retour : ce que l'absence a rapporté. Null quand `Retour` l'est.
        public RapportDeRetour Rapport { get; private set; }

        /// Succès à annoncer : une ligne qui apparaît et s'efface, jamais une fenêtre.
        public IReadOnlyList<string> AAnnoncer => aAnnoncer;

        public event Action<EtatJeu> EtatChange;
        public event Action<IReadOnlyList<string>> SuccesDeclenches;
        public event Action<AbsenceCreditee> RetourAffiche;

        /// Ce qui vient de se passer (`Evenements`) : un achat, un creux, un seuil, un verbe
        /// qui a agi. Pour l'habillage et le son ; aucune règle n'en dépend.
        public event Action<IReadOnlyList<EvenementDeJeu>> EvenementsDeJeu;

        /// Un toucher qui a changé l'état (le son du toucher, spec du 2026-11-29). Un toucher
        /// ignoré — au-delà de la cadence, ou sans effet — ne l'émet pas.
        public event Action<GainDuToucher> Touchee;

        /// Chaque retour, même trop bref pour la carte de retour (télémétrie, 2026-12-02).
        public event Action<AbsenceMesuree> AbsenceRelevee;

        /// Un lieu atteint par la percée : l'identifiant de son assise (télémétrie, 2026-12-02).
        public event Action<string> LieuAtteint;

        OuvertureMesuree ouverture;

        /// Ce que `Ouvrir` a crédité avant que quiconque ait pu écouter `AbsenceRelevee`,
        /// `LieuAtteint` et `SuccesDeclenches` : rendu une fois, puis oublié (télémétrie, 2026-12-02).
        public OuvertureMesuree PrendreLOuverture()
        {
            var rendue = ouverture;
            ouverture = null;
            return rendue;
        }

        /// Une annonce d'arrivée dans un lieu (2026-11-25) se reconnaît à ce préfixe ; le reste
        /// est l'identifiant du lieu. Les annonces de succès, elles, portent leur identifiant.
        public const string ANNONCE_DE_LIEU = "lieu:";

        /// Une expédition rentrée : `espece|lieu|relique|credite|expire|premiere`, relique vide si
        /// rien n'est rapporté. Les trois derniers champs manquent dans une annonce ancienne.
        public const string ANNONCE_D_EXPEDITION = "expedition:";

        /// Une relique rendue par l'exploit d'un lieu : son identifiant.
        public const string ANNONCE_D_EXPLOIT = "exploit:";
        /// #99 (validé le 2026-12-11) : « Ton chemin se refait seul : N creux, N tribus. »
        /// `chemin:creux|tribus`, une fois par vie, quand « Le chemin connu » a fini de refaire.
        public const string ANNONCE_DU_CHEMIN = "chemin:";

        /// Les expéditions s'ouvrent (une seule fois : le déblocage est permanent). Sans charge utile.
        public const string ANNONCE_DES_EXPEDITIONS = "expeditions-ouvertes";

        /// La sauvegarde ne se lisait pas, la partie a été reprise d'une copie (lot 6). Sans charge utile.
        public const string ANNONCE_DE_SECOURS = "partie-reprise-du-secours";

        /// Un chapitre du récit vient de s'ouvrir (2026-12-01) : son identifiant.
        public const string ANNONCE_DE_CHAPITRE = "chapitre:";

        /// La partie vient d'un code collé dans les réglages (lot 6). Sans charge utile.
        public const string ANNONCE_D_IMPORT = "partie-reprise-du-code";
        /// #137 : la partie reprise d'un fichier choisi.
        public const string ANNONCE_D_IMPORT_DE_FICHIER = "partie-reprise-du-fichier";

        /// La proposition d'un aménagement vient de devenir connue (2026-12-09, D2) : son identifiant.
        public const string ANNONCE_DE_PROPOSITION = "amenagement-propose:";

        /// Un aménagement vient d'être réalisé (2026-12-09, D3) : son identifiant.
        public const string ANNONCE_D_AMENAGEMENT = "amenagement-realise:";
        public const string ANNONCE_D_OBSERVATION = "faune-observee:";

        /// Une cavité vient d'être ouverte (2026-12-16, #190) : son identifiant.
        public const string ANNONCE_DE_CAVITE = "cavite-ouverte:";

        /// Une mise en scène unique vient de commencer (2026-12-09, D7, #77) : son identifiant.
        public const string ANNONCE_DE_SCENE = "scene:";

        /// La boucle des reliques (2026-12-27) : une fouille finie, une cavité découverte, l'exploit d'un lieu.
        public const string ANNONCE_DE_FOUILLE = "fouille:";
        public const string ANNONCE_DE_DECOUVERTE = "cavite-decouverte:";
        public const string ANNONCE_DE_PEUPLE = "peuple-au-complet:";

        /// Une phase qui s'ouvre, un ouvrage debout (2026-12-28) : son nom, son identifiant.
        public const string ANNONCE_DE_PHASE = "phase:";
        public const string ANNONCE_D_OUVRAGE = "ouvrage:";

        /// Le représentant de l'eau basse : rencontré, puis accueilli. Sans charge utile.
        public const string ANNONCE_DE_RENCONTRE = "representant-rencontre:";
        public const string ANNONCE_D_ACCUEIL = "representant-accueilli:";

        static string AnnonceDeRetour(RetourDExpedition retour) =>
            ANNONCE_D_EXPEDITION + retour.Espece + "|" + retour.Assise + "|" + retour.Relique
            + "|" + retour.Credite + "|" + retour.Expire + "|" + (retour.PremiereDecouverte ? "1" : "0")
            + "|" + (retour.RendementPourcent?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "")
            // Un huitième morceau, le savoir rapporté, seulement s'il y en a.
            + (retour.Savoir > 0 ? "|" + retour.Savoir.ToString(System.Globalization.CultureInfo.InvariantCulture) : "");

        /// Les moments d'ouverture : un nouveau lieu atteint par la percée, les expéditions qui
        /// s'ouvrent. Au présent (`Signaler`) comme au retour d'une absence (`Reprendre`), où la
        /// file de creux a pu les franchir.
        void AnnoncerLesOuvertures(EtatJeu avant, EtatJeu apres)
        {
            if (avant == null || apres == null) return;
            // La percée vers un nouveau lieu s'annonce, comme un succès : une ligne qui
            // apparaît et s'efface (2026-11-25). Pas à la renaissance : la vie repart d'en haut.
            if (apres.Permanent.NombreDeRenaissances == avant.Permanent.NombreDeRenaissances)
                for (var palier = avant.Cycle.PaliersOuverts; palier < apres.Cycle.PaliersOuverts; palier++)
                    if (Economie.EstUnePercee(palier))
                    {
                        var lieu = Assises.DuPalier(palier).Id;
                        aAnnoncer.Add(ANNONCE_DE_LIEU + lieu);
                        LieuAtteint?.Invoke(lieu);
                    }
            // Dans la boucle, chaque phase s'annonce ; Voyager dit déjà que les tribus partent.
            var phase = Phases.De(apres);
            if (phase > Phases.De(avant)) aAnnoncer.Add(ANNONCE_DE_PHASE + phase);
            if (!BoucleDesReliques.Active(apres) && !Expeditions.Debloquees(avant) && Expeditions.Debloquees(apres))
                aAnnoncer.Add(ANNONCE_DES_EXPEDITIONS);
            // Les chapitres qui viennent de s'ouvrir, dans l'ordre du récit (2026-12-01).
            if (!ReferenceEquals(avant.Permanent.Chapitres, apres.Permanent.Chapitres))
                foreach (var chapitre in Chapitres.Tous)
                    if (apres.Permanent.Chapitres.ContainsKey(chapitre.Id) && !avant.Permanent.Chapitres.ContainsKey(chapitre.Id))
                        aAnnoncer.Add(ANNONCE_DE_CHAPITRE + chapitre.Id);
            // Les aménagements (2026-12-09) : une annonce à la découverte, une à la réalisation —
            // au présent comme au retour d'une absence, une seule fois chacune.
            if (!ReferenceEquals(avant.Permanent.Amenagements, apres.Permanent.Amenagements))
                foreach (var amenagement in Amenagements.Tous)
                {
                    if (Refuges.EstDecouvert(apres, amenagement.Id) && !Refuges.EstDecouvert(avant, amenagement.Id))
                        aAnnoncer.Add(ANNONCE_DE_PROPOSITION + amenagement.Id);
                    if (Refuges.EstRealise(apres, amenagement.Id) && !Refuges.EstRealise(avant, amenagement.Id))
                        aAnnoncer.Add(ANNONCE_D_AMENAGEMENT + amenagement.Id);
                }
            // Une cavité ouverte (2026-12-16, #190) se dit une fois. Pas sa découverte : elle se
            // relit à chaque vie, et la fiche d'Explorer suffit à la montrer.
            if (!ReferenceEquals(avant.Cycle.CavitesOuvertes, apres.Cycle.CavitesOuvertes))
                foreach (var id in apres.Cycle.CavitesOuvertes)
                    if (!avant.Cycle.CavitesOuvertes.Contains(id)) aAnnoncer.Add(ANNONCE_DE_CAVITE + id);
            var bouclesAvant = BoucleDesReliques.Acquis(avant);
            var bouclesApres = BoucleDesReliques.Acquis(apres);
            if (!ReferenceEquals(bouclesAvant, bouclesApres))
            {
                // Une ancienne partie en découvre d'un coup bien davantage : Explorer les montre, on ne les récite pas.
                var decouvertes = bouclesApres.CreuxDeDecouverte.Keys.Where(id => !bouclesAvant.CreuxDeDecouverte.ContainsKey(id)).ToList();
                if (decouvertes.Count <= 2) foreach (var id in decouvertes) aAnnoncer.Add(ANNONCE_DE_DECOUVERTE + id);
                foreach (var id in Royaume.Lire(apres).Ouvrages.Except(Royaume.Lire(avant).Ouvrages)) aAnnoncer.Add(ANNONCE_D_OUVRAGE + id);
                foreach (var eau in Eaux.Toutes)
                {
                    if (Eaux.Rencontree(apres, eau) && !Eaux.Rencontree(avant, eau)) aAnnoncer.Add(ANNONCE_DE_RENCONTRE + eau);
                    if (Eaux.Accueillie(apres, eau) && !Eaux.Accueillie(avant, eau)) aAnnoncer.Add(ANNONCE_D_ACCUEIL + eau);
                }
                var payes = bouclesApres.ExploitsPayes.Except(bouclesAvant.ExploitsPayes).ToList();
                if (payes.Count <= 2) foreach (var id in payes) aAnnoncer.Add(ANNONCE_DE_PEUPLE + id);
            }
            // #88 : la première observation d'une bête se dit une fois ; sa fiche est au Carnet.
            if (!ReferenceEquals(avant.Permanent.FauneObservee, apres.Permanent.FauneObservee))
                foreach (var id in apres.Permanent.FauneObservee)
                    if (!avant.Permanent.FauneObservee.Contains(id)) aAnnoncer.Add(ANNONCE_D_OBSERVATION + id);
            // Une mise en scène unique (D7) se dit quand elle commence.
            if (!ReferenceEquals(avant.Permanent.ScenesJouees, apres.Permanent.ScenesJouees))
                foreach (var scene in apres.Permanent.ScenesJouees)
                    if (MisesEnScene.EstAnnoncee(scene) && !avant.Permanent.ScenesJouees.Contains(scene)) aAnnoncer.Add(ANNONCE_DE_SCENE + scene);
        }

        /* ─── #99 : ce que « Le chemin connu » refait seul, dit une fois par vie ─── */

        public const string NOEUD_DU_CHEMIN_CONNU = "renaissance-chemin-connu";
        /// Le temps de jeu sans rien refaire seul après quoi le chemin est dit refait.
        public const double SILENCE_DU_CHEMIN_S = 10;
        int cheminVie = -1;
        int cheminCreux;
        int cheminTribus;
        double cheminSilence;
        bool cheminDit;

        /// <summary>
        /// Les creux rouverts et les tribus réaccueillies par les verbes (`Automatismes`), comptés
        /// dans la vie en cours ; quand rien ne se refait plus pendant `SILENCE_DU_CHEMIN_S`, une
        /// annonce le dit, une fois. Seulement après une renaissance, et le nœud appris. Rien
        /// n'est gardé : un rechargement au milieu ne la répète pas (le chemin est alors refait).
        /// </summary>
        void SuivreLeChemin(EtatJeu avantLesVerbes, EtatJeu apres, double dt)
        {
            var vie = apres.Permanent.NombreDeRenaissances;
            if (vie != cheminVie)
            {
                cheminVie = vie;
                cheminCreux = cheminTribus = 0;
                cheminSilence = 0;
                cheminDit = false;
            }
            if (cheminDit || vie == 0 || !apres.Permanent.NoeudsTechnique.Contains(NOEUD_DU_CHEMIN_CONNU)) return;
            var creux = Math.Max(0, apres.Cycle.PaliersOuverts - avantLesVerbes.Cycle.PaliersOuverts);
            var tribus = 0;
            if (!ReferenceEquals(avantLesVerbes.Cycle.Especes, apres.Cycle.Especes))
                foreach (var paire in apres.Cycle.Especes)
                    if (paire.Value.Niveau > 0 && !(avantLesVerbes.Cycle.Especes.TryGetValue(paire.Key, out var v) && v.Niveau > 0))
                        tribus++;
            if (creux + tribus > 0)
            {
                cheminCreux += creux;
                cheminTribus += tribus;
                cheminSilence = 0;
                return;
            }
            if (cheminCreux + cheminTribus == 0) return;
            cheminSilence += dt;
            if (cheminSilence < SILENCE_DU_CHEMIN_S) return;
            cheminDit = true;
            aAnnoncer.Add(ANNONCE_DU_CHEMIN + cheminCreux + "|" + cheminTribus);
        }

        void Signaler(EtatJeu avant, EtatJeu apres, bool automatique = false)
        {
            AnnoncerLesOuvertures(avant, apres);
            if (EvenementsDeJeu == null) return;
            var evenements = Evenements.Entre(avant, apres, automatique);
            if (evenements.Count > 0) EvenementsDeJeu.Invoke(evenements);
        }

        /// <summary>
        /// L'état d'une nouvelle partie : ce que le jeu livre (`PALIERS_LIVRES`, l'assise I
        /// seule), pas les 62 paliers du simulateur. La graine vient de l'horloge — la
        /// seule source d'impureté autorisée.
        /// </summary>
        public static EtatJeu NouvelEtat(IHorloge horloge) =>
            Reducteur.EtatInitial(Horloge.GrainePourNouvellePartie(horloge), Assises.PALIERS_LIVRES);

        /// <summary>
        /// Le chemin du démarrage (§2) : charger, puis créditer l'absence, puis jouer. Le
        /// crédit est `Reprendre`, la même fonction qu'au retour de pause.
        /// </summary>
        public static Partie Ouvrir(IHorloge horloge, string dossier)
        {
            var chargement = Persistance.Charger(dossier, horloge);
            var partie = new Partie(horloge, chargement.Etat, chargement.DernierInstantMs);
            AbsenceMesuree mesuree = null;
            var lieux = new List<string>();
            var succes = new List<string>();
            partie.AbsenceRelevee += m => mesuree = m;
            partie.LieuAtteint += lieux.Add;
            partie.SuccesDeclenches += ids => succes.AddRange(ids);
            partie.Reprendre();
            partie.AbsenceRelevee = null;
            partie.LieuAtteint = null;
            partie.SuccesDeclenches = null;
            if (mesuree != null) partie.ouverture = new OuvertureMesuree(mesuree, lieux, succes);
            if (chargement.RepriseDe != null) partie.aAnnoncer.Add(ANNONCE_DE_SECOURS);
            partie.Lecture = chargement.RepriseDe != null ? LectureDeLaSauvegarde.RepriseDuSecours
                : chargement.NouvellePartie && chargement.FichierMisDeCote != null ? LectureDeLaSauvegarde.Illisible
                : chargement.NouvellePartie ? LectureDeLaSauvegarde.Absente
                : LectureDeLaSauvegarde.Lue;
            return partie;
        }

        /* ─── Les actes du joueur ───────────────────────────────────────────────────*/

        /// Creuser, ou, avec « La file », demander le creux d'avance s'il n'est pas payable.
        public void Creuser() => Appliquer(Reducteur.DemanderUnCreux);

        public void Convaincre(string espece) => Appliquer(etat => Reducteur.Debloquer(etat, espece));

        /// D (#164) : la pause générale des automatismes, et sa reprise.
        public void MettreLesAutomatismesEnPause(bool enPause) => Appliquer(etat => Reducteur.MettreLesAutomatismesEnPause(etat, enPause));

        /// #88 : observer une bête de la faune (toucher la bête dans la mare). Rien n'est récolté.
        public void ObserverLaFaune(string id) => Appliquer(etat => Reducteur.ObserverLaFaune(etat, id));

        public void Monter(string espece) => Appliquer(etat => Reducteur.Ameliorer(etat, espece));

        /// Autant de crans que le mana en paie, jusqu'au prochain seuil de l'espèce.
        public void MonterJusquAuSeuil(string espece) => Appliquer(etat => Reducteur.AmeliorerJusquAuSeuil(etat, espece));

        /// Ticket #57 : exactement `crans` niveaux, ou rien.
        public void MonterDe(string espece, int crans) => Appliquer(etat => Reducteur.AmeliorerDe(etat, espece, crans));

        /// Ticket #57 : autant de niveaux que le mana en paie.
        public void MonterAuMaximum(string espece) => Appliquer(etat => Reducteur.AmeliorerAuMaximum(etat, espece));

        public void Grandir() => Appliquer(Reducteur.Grandir);

        /// Dédier la mare pleine à la pierre (2026-12-02) : `Reducteur.Dedier`.
        public void Dedier() => Appliquer(Reducteur.Dedier);

        public void AcheterUneAmelioration(string id) => Appliquer(etat => Reducteur.AcheterUneAmelioration(etat, id));

        /// Tout le Souffle payable, le rang le moins cher d'abord.
        public void ToutAmeliorer() => Appliquer(Reducteur.AcheterToutesLesAmeliorations);

        public void AcheterUnBonus(string id) => Appliquer(etat => Reducteur.AcheterUnBonus(etat, id));

        public void Renaitre(IReadOnlyList<string> gardees = null) => Appliquer(e => Renaissance.Renaitre(e, gardees));

        /// Aménager (2026-12-09) : payé une fois ; un second appui ne paie rien (le noyau refuse).
        public void Amenager(string id) => Appliquer(e => Reducteur.Amenager(e, id));

        /// Ouvrir une cavité (2026-12-16, #190, fiche N-4) : depuis Explorer seulement ; payée une
        /// fois par vie, un second appui ne paie rien (le noyau refuse).
        public void OuvrirUneCavite(string id) => Appliquer(e => Reducteur.OuvrirUneCavite(e, id));

        /// Consigner une mise en scène unique dès qu'elle commence (D7) : idempotent.
        public void ConsignerUneScene(string id) => Appliquer(e => Reducteur.ConsignerUneScene(e, id));

        /* La boucle des reliques (étape 2, 2026-12-27) : chaque geste est au noyau, qui refuse seul. */
        public void Renaitre(ChoixDansLOeuf choix) => Appliquer(e => Renaissance.Renaitre(e, choix));
        public void Travailler(string cavite) => Appliquer(e => Fouilles.Travailler(e, cavite));
        public void Fouiller(string cavite, string tribu = null) => Appliquer(e => Fouilles.Commencer(e, cavite, tribu));
        public void ArreterLaFouille(string cavite) => Appliquer(e => Fouilles.Arreter(e, cavite));
        public void ChoisirLaFouilleSuivante(string cavite) =>
            Appliquer(e => Fouilles.ChoisirLaSuivante(e, BoucleDesReliques.DeLaVie(e).Suivante == cavite ? null : cavite));
        public void PartirEnVoyage(string espece, string lieu, ButDeVoyage but, bool traverse) => Appliquer(e => Voyages.Partir(e, espece, lieu, but, traverse));
        public void ApprendreUnSavoir(string id) => Appliquer(e => Voyages.Apprendre(e, id));
        public void ConfierUneTache(string lieu, Tache tache) => Appliquer(e => Royaume.Confier(e, lieu, tache));
        /// Le geste qu'un représentant attend, tel que sa carte le propose.
        public void Repondre(Func<EtatJeu, EtatJeu> geste) => Appliquer(geste);
        public void NourrirLeCorail(string id) => Appliquer(e => CorailNourri.Nourrir(e, id));

        public void PartirEnExpedition(string especeId, string assiseId) =>
            Appliquer(e => Reducteur.PartirEnExpedition(e, especeId, assiseId));

        /// Au plus ce nombre de touchers dans une fenêtre glissante d'une seconde.
        public const int TOUCHERS_PAR_SECONDE = Constantes.TOUCHERS_PAR_SECONDE_AU_PLUS;

        readonly Queue<long> derniersTouchers = new Queue<long>(TOUCHERS_PAR_SECONDE);

        /// <summary>
        /// Toucher la mare (specs du 2026-10-11 et du 2026-11-14) : `Reducteur.Toucher`, et ce
        /// qu'il a fait, pour le chiffre qui s'envole. Au-delà de dix touchers dans la même
        /// seconde, lue sur l'horloge de la partie, le toucher est ignoré : rien n'est rendu,
        /// rien n'est émis. La limite vit ici, pas dans le noyau, qui ne voit jamais le temps
        /// de mur. Un toucher compte dès qu'il change l'état, mare pleine comprise.
        /// </summary>
        public GainDuToucher Toucher()
        {
            var maintenant = horloge.MaintenantMs();
            while (derniersTouchers.Count > 0 && maintenant - derniersTouchers.Peek() >= 1000) derniersTouchers.Dequeue();
            if (derniersTouchers.Count >= TOUCHERS_PAR_SECONDE) return GainDuToucher.Rien;
            var avant = Etat;
            var (apres, gain) = Reducteur.Toucher(avant);
            if (ReferenceEquals(apres, avant)) return GainDuToucher.Rien;
            derniersTouchers.Enqueue(maintenant);
            Etat = apres;
            EtatChange?.Invoke(apres);
            // Plein : la mare l'était AVANT le toucher (le Tick plafonne le mana exactement sur la
            // contenance). Après lui, elle ne l'est presque jamais : en début de vie, un toucher
            // fait cent fois plus de place qu'il n'apporte de mana.
            var plein = avant.Cycle.ManaCourant.Gte(Economie.Contenance(avant));
            var rendu = new GainDuToucher(gain, Economie.Contenance(apres).Sub(Economie.Contenance(avant)), plein);
            Touchee?.Invoke(rendu);
            return rendu;
        }

        void Appliquer(Func<EtatJeu, EtatJeu> acte)
        {
            var apres = acte(Etat);
            if (ReferenceEquals(apres, Etat)) return;
            var avant = Etat;
            Etat = apres;
            EtatChange?.Invoke(apres);
            Signaler(avant, apres);
        }

        /* ─── Le temps ──────────────────────────────────────────────────────────────*/

        /// <summary>
        /// Un pas de `dt` secondes : le Tick du noyau, plus l'enregistrement de
        /// l'intervalle entre deux succès. Cette observation se fait ICI, à la cadence où
        /// elle est faite — pas dans le noyau, dont le pas doit rester homogène (§11) ; et
        /// le crédit hors ligne ne la fait pas, parce qu'il ne peut pas prétendre savoir
        /// qu'un succès est tombé il y a six heures.
        ///
        /// Un `dt` qui n'est pas strictement positif — recul d'horloge, NaN — est ignoré,
        /// jamais rattrapé à l'envers.
        ///
        /// Le temps joué est du temps déjà compté : le dernier instant avance avec lui, sans
        /// quoi un retour de pause créditerait une seconde fois tout ce qui a été joué
        /// depuis la dernière sauvegarde.
        /// </summary>
        public void Avancer(double dt)
        {
            if (!(dt > 0)) return;
            DernierInstantMs = Math.Max(DernierInstantMs, horloge.MaintenantMs());
            var avant = Etat;
            var resultat = Reducteur.TickDetaille(Etat, dt);
            // Les verbes des techniques jouent après le pas, jamais dedans (`Automatismes`).
            var apresLePas = RegleDesSucces.EnregistrerIntervalleDeSucces(resultat.Etat, resultat.Declenches);
            Etat = Automatismes.Appliquer(apresLePas);
            SuivreLeChemin(apresLePas, Etat, dt);
            EtatChange?.Invoke(Etat);
            Signaler(avant, apresLePas);
            // Ce que les verbes ont fait est signalé à part, marqué comme tel.
            if (!ReferenceEquals(apresLePas, Etat)) Signaler(apresLePas, Etat, automatique: true);
            // Une tribu qui rentre, une relique rendue : on le dit, succès ou non.
            foreach (var retour in resultat.Retours) aAnnoncer.Add(AnnonceDeRetour(retour));
            foreach (var relique in resultat.Exploits) aAnnoncer.Add(ANNONCE_D_EXPLOIT + relique);
            foreach (var cavite in RapportDeRetour.Recreusees(avant, resultat.Fouillees)) aAnnoncer.Add(ANNONCE_DE_FOUILLE + cavite);
            if (resultat.Declenches.Count == 0) return;
            aAnnoncer.AddRange(resultat.Declenches);
            SuccesDeclenches?.Invoke(resultat.Declenches);
        }

        /// <summary>
        /// Un seul appel à Tick pour toute l'absence. Rien ne s'est dégradé. Au démarrage
        /// comme au retour de pause : la même fonction.
        /// </summary>
        public void Reprendre()
        {
            var maintenant = horloge.MaintenantMs();
            var credit = HorsLigne.Crediter(Etat, DernierInstantMs, maintenant);
            var secondesAbsentes = Math.Max(0, (maintenant - DernierInstantMs) / 1000.0);
            DernierInstantMs = maintenant;
            // Un recul d'horloge ne crédite rien : l'état rendu est alors la même référence.
            var change = !ReferenceEquals(credit.Etat, Etat);
            var avant = Etat;
            Etat = credit.Etat;
            Retour = credit.SecondesCreditees >= Constantes.SECONDES_MINIMALES_POUR_ANNONCER_LE_RETOUR
                ? new AbsenceCreditee(credit.SecondesCreditees)
                : null;
            Rapport = Retour == null
                ? null
                : RapportDeRetour.Entre(avant, Etat, secondesAbsentes, credit.SecondesCreditees, credit.Declenches,
                    credit.Retours, credit.Exploits, credit.Fouillees);
            // Les retours d'expédition et les reliques d'exploit de l'absence se racontent sur la
            // carte de retour. Une absence trop brève pour la carte n'en a pas : ils s'annoncent
            // alors comme au présent, plutôt que de se perdre.
            if (Rapport == null)
            {
                if (credit.Retours != null)
                    foreach (var retour in credit.Retours) aAnnoncer.Add(AnnonceDeRetour(retour));
                if (credit.Exploits != null)
                    foreach (var relique in credit.Exploits) aAnnoncer.Add(ANNONCE_D_EXPLOIT + relique);
                if (credit.Fouillees != null)
                    foreach (var cavite in RapportDeRetour.Recreusees(avant, credit.Fouillees)) aAnnoncer.Add(ANNONCE_DE_FOUILLE + cavite);
            }
            // Un succès tombé pendant l'absence s'annonce au retour, comme les autres.
            if (credit.Declenches != null && credit.Declenches.Count > 0)
            {
                aAnnoncer.AddRange(credit.Declenches);
                SuccesDeclenches?.Invoke(credit.Declenches);
            }
            AnnoncerLesOuvertures(avant, Etat);
            AbsenceRelevee?.Invoke(new AbsenceMesuree(secondesAbsentes, credit.SecondesCreditees,
                HorsLigne.CapHorsLigneCourantHeures(avant) * 3600, credit.Declenches?.Count ?? 0));
            if (change) EtatChange?.Invoke(Etat);
            if (Retour != null) RetourAffiche?.Invoke(Retour);
        }

        /// Remplace l'état d'un bloc (une partie chargée, un état d'essai).
        public void Remplacer(EtatJeu etat)
        {
            Etat = etat;
            DernierInstantMs = horloge.MaintenantMs();
            EtatChange?.Invoke(etat);
        }

        /// <summary>
        /// Recommencer de zéro, depuis les réglages. L'état courant est d'abord écrit puis
        /// copié à part (`Persistance.CopierAvantReinitialisation`) — la sauvegarde du disque
        /// peut avoir dix secondes de retard, et c'est l'état d'à l'instant que le joueur
        /// voudrait retrouver. Puis la partie neuve remplace l'ancienne, et s'écrit aussitôt :
        /// quitter juste après ne doit pas ressusciter l'ancienne. Rend le chemin de la copie.
        /// </summary>
        public string Reinitialiser(string dossier)
        {
            Sauvegarder(dossier);
            var copie = Persistance.CopierAvantReinitialisation(dossier, horloge.MaintenantMs());
            aAnnoncer.Clear();
            Retour = null;
            Rapport = null;
            Remplacer(NouvelEtat(horloge));
            Sauvegarder(dossier);
            return copie;
        }

        /// <summary>
        /// Tout effacer (2026-12-23) : comme `Reinitialiser`, mais sans copie gardée — tout ce que
        /// le jeu a écrit part (`Persistance.ToutEffacer`), puis la partie neuve s'écrit aussitôt.
        /// Les réglages et le regard, tenus par l'interface, sont remis par elle.
        /// </summary>
        public void ToutEffacer(string dossier)
        {
            Persistance.ToutEffacer(dossier);
            aAnnoncer.Clear();
            Retour = null;
            Rapport = null;
            Remplacer(NouvelEtat(horloge));
            Sauvegarder(dossier);
        }

        /// La partie en un code à copier (`Persistance.Exporter`).
        public string Exporter() => Persistance.Exporter(Etat, horloge.MaintenantMs());

        /// <summary>
        /// Reprendre la partie d'un code collé. Un code refusé ne touche à rien. Accepté, il
        /// suit le chemin de `Reinitialiser` : l'état courant est écrit puis copié à part
        /// (`idlepond.avant-import-…`), la partie du code le remplace et s'écrit aussitôt.
        ///
        /// L'absence ne court qu'à partir de maintenant : le temps écoulé depuis la création
        /// du code n'est pas crédité. Sinon, garder un vieux code et le recoller vaudrait une
        /// absence à volonté.
        /// </summary>
        /// Lit un code sans rien écrire ni remplacer (revue #66) : pour montrer ce qu'il contient.
        public Import Examiner(string code) => Persistance.Importer(code, horloge);

        public Import Importer(string code, string dossier) => Reprendre(Persistance.Importer(code, horloge), dossier, ANNONCE_D_IMPORT);

        /// La partie en fichier (#137) : le texte de la sauvegarde, et le nom proposé.
        public (string Texte, string Nom) ExporterEnFichier()
        {
            var maintenant = horloge.MaintenantMs();
            return (Persistance.ExporterEnFichier(Etat, maintenant), Persistance.NomDuFichierExporte(maintenant));
        }

        /// Lit un fichier choisi sans rien écrire (#137), comme `Examiner` pour un code.
        public Import ExaminerUnFichier(string texte) => Persistance.ImporterUnFichier(texte, horloge);

        /// Reprendre la partie d'un fichier (#137) : le même chemin qu'un code, copie comprise.
        public Import ImporterUnFichier(string texte, string dossier) =>
            Reprendre(Persistance.ImporterUnFichier(texte, horloge), dossier, ANNONCE_D_IMPORT_DE_FICHIER);

        Import Reprendre(Import import, string dossier, string annonce)
        {
            if (!import.Reussi) return import;
            Sauvegarder(dossier);
            Persistance.CopierAvantImport(dossier, horloge.MaintenantMs());
            aAnnoncer.Clear();
            Retour = null;
            Rapport = null;
            Remplacer(import.Etat);
            aAnnoncer.Add(annonce);
            Sauvegarder(dossier);
            return import;
        }

        public void OublierAnnonce(string id) => aAnnoncer.RemoveAll(autre => autre == id);

        public void OublierRetour()
        {
            Retour = null;
            Rapport = null;
        }

        /* ─── La sauvegarde ─────────────────────────────────────────────────────────*/

        /// <summary>
        /// Écrit la partie, et prend l'instant de l'écriture pour dernier instant : c'est de
        /// là que le crédit hors ligne repart au retour. Sans cela, une session jouée puis
        /// quittée serait créditée une seconde fois comme absence.
        /// </summary>
        public void Sauvegarder(string dossier)
        {
            DernierInstantMs = horloge.MaintenantMs();
            Persistance.Sauvegarder(dossier, Etat, DernierInstantMs);
        }
    }
}
