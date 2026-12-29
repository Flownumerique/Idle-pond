using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// `Retours` : les expéditions arrivées pendant le pas, dans l'ordre. Jamais null : les
    /// appelants d'avant les expéditions construisent sans et lisent une liste vide.
    public sealed record ResultatDeTick(EtatJeu Etat, IReadOnlyList<string> Declenches, IReadOnlyList<RetourDExpedition> Retours = null, IReadOnlyList<string> Exploits = null,
        IReadOnlyList<string> Fouillees = null)
    {
        /// Les cavités dont la fouille s'est terminée pendant le pas (boucle des reliques). Jamais null.
        public IReadOnlyList<string> Fouillees { get; init; } = Fouillees ?? Array.Empty<string>();

        public IReadOnlyList<RetourDExpedition> Retours { get; init; } = Retours ?? Array.Empty<RetourDExpedition>();
        /// Les reliques d'exploit tombées pendant le pas. Jamais null, comme `Retours`.
        public IReadOnlyList<string> Exploits { get; init; } = Exploits ?? Array.Empty<string>();
    }

    /// Ce qu'une tribu rapporte en rentrant : le mana promis au départ, et la relique trouvée
    /// (null si rien).
    /// <summary>
    /// Une expédition rentrée. `Mana` : le montant promis au départ (brut). Revue Expéditions :
    /// ce qui est réellement crédité à l'instant de l'arrivée, ce qui a débordé la contenance
    /// (rendu à l'ambiant), et si la relique est une première découverte — mesurés au point
    /// d'arrivée, jamais recalculés plus tard sur un solde qui a déjà bougé.
    /// </summary>
    /// `RendementPourcent` (#65) : le rendement tiré au départ, dit au retour ; null pour un
    /// voyage parti avant le rendement variable.
    public sealed record RetourDExpedition(string Espece, string Assise, Decimal Mana, string Relique,
        Decimal Credite = default, Decimal Expire = default, bool PremiereDecouverte = false,
        int? RendementPourcent = null,
        // La boucle des reliques : le savoir rapporté.
        int Savoir = 0);

    /// <summary>
    /// IdlePond — le noyau. Tick(state, dt) -> state.
    ///
    /// Contrat du §5.1, sans exception :
    ///   - fonction pure : aucune horloge, aucun hasard non semé, aucun accès à
    ///     l'écran, aucune référence au moteur ;
    ///   - le PRNG est à graine et vit dans l'état ;
    ///   - aucun état hors du reducer : pas de variable statique mutable, pas de cache ;
    ///   - le jeu appelle Tick à 100 ms, le simulateur avec dt = 60 s ou 8 h, et
    ///     c'est un seul code.
    ///
    /// Le PRNG n'est jamais tiré sur le chemin continu. C'est une contrainte du
    /// §5.2 et non une commodité : un tirage par tick ferait diverger 480 pas de
    /// 60 s d'un pas de 8 h, et emporterait avec lui le hors ligne et le
    /// simulateur. Le hasard n'a droit de cité que sur des événements discrets
    /// (`Prng.Tirer`).
    ///
    /// Les ré-exports du module TypeScript ne sont pas portés : les appelants vont
    /// chercher `Economie`, `Renaissance` et `Voix` directement.
    /// </summary>
    public static class Reducteur
    {
        /* ─── État initial ──────────────────────────────────────────────────────────*/

        /// <summary>
        /// `limiteDeContenu` : combien de paliers le monde offre réellement.
        ///
        /// Le jeu passe ce qui est livré — l'assise I au jalon v0.2 — et le simulateur
        /// passe les 62 paliers, parce que c'est l'économie complète qu'il doit mesurer.
        /// Un seul reducer, deux mondes : le §12 veut qu'aucune assise ne soit produite
        /// avant que la précédente ait été mesurée, et c'est ce paramètre qui le tient.
        ///
        /// `reglage` null vaut `REGLAGE_CANONIQUE` (une valeur par défaut C# doit être
        /// une constante de compilation).
        /// </summary>
        public static EtatJeu EtatInitial(long graine, int limiteDeContenu = Constantes.NOMBRE_DE_PALIERS, Reglage reglage = null) =>
            new EtatJeu(
                VersionSave: Constantes.VERSION_SAVE,
                // `graine >>> 0` : les 32 bits bas, non signés.
                Prng: new EtatPrng((uint)(graine & 0xFFFFFFFF)),
                TempsJeuSecondes: 0,
                LimiteDeContenu: limiteDeContenu,
                Reglage: reglage ?? Constantes.REGLAGE_CANONIQUE,
                Cycle: Renaissance.CycleInitial() with { Boucle = reglage != null && reglage.BoucleDesReliques || reglage == null && Constantes.REGLAGE_CANONIQUE.BoucleDesReliques ? BoucleDeVie.VIDE : null },
                Permanent: new EtatPermanent(
                    Boucle: (reglage ?? Constantes.REGLAGE_CANONIQUE).BoucleDesReliques ? BouclePermanente.VIDE : null,
                    Densites: new double[Constantes.NOMBRE_DE_PALIERS],
                    Souffle: new Decimal(0),
                    ContenanceMana: new Decimal(Constantes.CONTENANCE_INITIALE),
                    Couches: Array.Empty<string>(),
                    ProfondeurMaxAtteinte: 0,
                    CompteursTechnique: new Dictionary<BrancheTechnique, double>
                    {
                        [BrancheTechnique.Creusement] = 0,
                        [BrancheTechnique.Amelioration] = 0,
                        [BrancheTechnique.Recrutement] = 0,
                        [BrancheTechnique.Entretien] = 0,
                        [BrancheTechnique.Construction] = 0,
                        [BrancheTechnique.Renaissance] = 0,
                    },
                    NoeudsTechnique: Array.Empty<string>(),
                    Succes: new Dictionary<string, EntreeDeSucces>(),
                    NombreDeRenaissances: 0,
                    EspecesAyantAtteintCent: Array.Empty<string>(),
                    ManaAmbiant: new Decimal(0),
                    HeuresHorsLigneCreditees: 0,
                    AmeliorationsDeRenaissance: new Dictionary<string, int>(),
                    ReliquesTrouvees: Array.Empty<string>(),
                    Chapitres: new Dictionary<string, EntreeDeSucces>()),
                Telemetrie: new EtatTelemetrie(
                    Cycles: Array.Empty<MesureDeCycle>(),
                    SecondesDepuisDernierSucces: 0,
                    IntervallesEntreSucces: Array.Empty<double>()));

        /* ─── Le tick ───────────────────────────────────────────────────────────────*/

        /// <summary>
        /// `τ` — le temps caractéristique du séjour, en secondes : `τ₀ × c^profondeur`
        /// (amendement v1.2, §2.B, amendé le 2026-09-16).
        ///
        /// La profondeur est celle ATTEINTE, `ProfondeurMaxAtteinte`, et non celle qui
        /// est ouverte dans la vie courante. Deux raisons, et la seconde est un
        /// invariant :
        ///
        ///   - c'est un acquis de l'être, pas de la plongée : on ne redevient pas jeune
        ///     en remontant, et la contenance ne doit pas se regagner plus vite parce
        ///     qu'on vient de renaître ;
        ///   - `ProfondeurMaxAtteinte` est monotone (Tier 0), donc `τ` l'est aussi. Un
        ///     `τ` qui pourrait redescendre ferait d'une renaissance un moyen
        ///     d'accélérer l'acquis, ce qui rendrait la décision du §6.4 dégénérée.
        ///
        /// Elle ne bouge que sur un ACTE du joueur, jamais pendant un tick : la forme
        /// exponentielle de l'acquis reste donc exacte pour n'importe quel `dt`, et le
        /// §5.2 tient. Un test d'équivalence de pas le garde.
        ///
        /// `τ` change le TEMPS, jamais la valeur : l'acquis sature toujours vers `A∞`.
        /// Descendre ne réduit pas ce qu'on peut porter, cela rallonge le temps qu'il
        /// faut pour le porter.
        /// </summary>
        public static double TauDuSejourSecondes(EtatJeu etat)
        {
            var croissance = etat.Reglage.CroissanceDuSejourParPalier;
            var tau = Constantes.TAU_SEJOUR_HEURES * 3600 * Math.Pow(croissance, etat.Permanent.ProfondeurMaxAtteinte);
            // L'amélioration de séjour le raccourcit. Un facteur neutre n'est pas multiplié :
            // une partie qui ne l'achète pas reste identique au bit près.
            var facteur = Economie.FacteurDuSejour(etat);
            return facteur == 1 ? tau : tau * facteur;
        }

        /// <summary>
        /// Avance l'état de `dt` secondes. Un seul pas, pour n'importe quel `dt`.
        ///
        /// Le pas est HOMOGÈNE, et c'est ce que le passage au modèle à niveau a acheté :
        /// la production ne dépend que de niveaux, qui ne changent qu'à l'achat, donc
        /// elle est constante sur tout l'intervalle. Plus rien ne peut tomber au milieu
        /// d'un pas — ni un effectif qui franchit un seuil, ni le drapeau des cent, qui
        /// tombe désormais quand on paie le centième niveau.
        ///
        /// La saturation de la jauge ne coupe pas davantage : à débit constant, le
        /// surplus qui expire vers l'ambiant est le même qu'on le calcule en un pas ou
        /// en quatre cent quatre-vingts. C'est ce qui rend l'équivalence de pas triviale
        /// au lieu de délicate, et pourquoi il n'y a plus de `prochaineCoupure`.
        ///
        /// `absent` : le joueur n'est pas là. Le mana monte comme toujours, mais on se fait à
        /// l'eau moins vite de loin, et de moins en moins à mesure que l'absence dure
        /// (`SejourDAbsence`, décision de l'auteur du 2026-11-27, RESULTATS.md Finding 12).
        /// `dejaAbsentSecondes` : depuis combien de temps le joueur est parti au début du pas,
        /// pour qu'une absence découpée en pas ne reparte pas chaque fois au premier palier. Avant, il ne bougeait pas du tout (2026-11-15, Finding 11) : l'absence
        /// ne valait que quelques minutes de production, et quinze vies demandaient 92 h de
        /// présence. Avant encore, il avançait à pleine vitesse, et une vie entière se
        /// finissait pendant une absence.
        ///
        /// L'expédition (2026-11-27) est la seule coupure du pas : son arrivée change la
        /// production (la tribu rentre) et verse un mana borné par la contenance du moment. Le
        /// pas se coupe donc à l'arrivée — le morceau d'avant tribu absente, l'arrivée, puis le
        /// reste tribu rentrée. Le séjour d'absence est additif, la coupure le laisse exact.
        /// Le décompte suit le `dt` réel, jamais le séjour : la tribu voyage au temps du monde.
        /// </summary>
        public static ResultatDeTick TickDetaille(EtatJeu etat, double dt, bool absent = false, double dejaAbsentSecondes = 0)
        {
            // Écrit tel quel, et non `dt <= 0` : c'est ce qui rejette aussi NaN.
            if (!(dt > 0)) return new ResultatDeTick(etat, Array.Empty<string>());

            if (BoucleDesReliques.Active(etat)) return TickDeLaBoucle(etat, dt, absent, dejaAbsentSecondes);

            var expedition = etat.Cycle.Expedition;
            if (expedition == null) return TickContinu(etat, dt, absent, dejaAbsentSecondes);

            if (expedition.SecondesRestantes > dt)
            {
                var enRoute = etat with { Cycle = etat.Cycle with { Expedition = expedition with { SecondesRestantes = expedition.SecondesRestantes - dt } } };
                return TickContinu(enRoute, dt, absent, dejaAbsentSecondes);
            }

            // L'arrivée tombe dans le pas (ou pile à sa fin). Le premier morceau garde la
            // tribu dehors, décomptée à zéro, et ne redéclenche rien : il n'a pas d'arrivée.
            var r = Math.Max(0, expedition.SecondesRestantes);
            var aZero = etat with { Cycle = etat.Cycle with { Expedition = expedition with { SecondesRestantes = 0 } } };
            var avant = TickContinu(aZero, r, absent, dejaAbsentSecondes);
            var (rentree, retour) = Expeditions.Arriver(avant.Etat);
            var reste = dt - r;
            var apres = reste > 0
                ? TickDetaille(rentree, reste, absent, dejaAbsentSecondes + r)
                : Verifier(rentree);
            return new ResultatDeTick(
                apres.Etat,
                avant.Declenches.Concat(apres.Declenches).ToList(),
                new[] { retour }.Concat(apres.Retours).ToList(),
                avant.Exploits.Concat(apres.Exploits).ToList());
        }

        /// <summary>
        /// Le pas de la boucle des reliques : un voyage qui rentre, une fouille qui finit, un ouvrage debout ou
        /// un palier franchi changent la production ou son partage. Le pas se coupe à l'instant exact de chacun, dans l'ordre du temps ; au même
        /// instant, les voyages d'abord.
        /// </summary>
        static ResultatDeTick TickDeLaBoucle(EtatJeu etat, double dt, bool absent, double dejaAbsentSecondes)
        {
            var declenches = new List<string>(); var retours = new List<RetourDExpedition>(); var fouillees = new List<string>();
            var ecoule = 0.0;
            etat = Royaume.Mesurer(BoucleDesReliques.Entrer(etat));
            while (true)
            {
                etat = Fouilles.Preparer(etat);
                var reste = dt - ecoule;
                var premier = etat.Cycle.Expedition?.SecondesRestantes ?? double.PositiveInfinity;
                var second = BoucleDesReliques.DeLaVie(etat).SecondVoyage?.SecondesRestantes ?? double.PositiveInfinity;
                var enCours = BoucleDesReliques.DeLaVie(etat).Fouilles.Select(f => (f.Cavite, Fin: Fouilles.SecondesRestantes(etat, f))).ToList();
                var chantier = Royaume.SecondesDuChantier(etat);
                var palier = Royaume.SecondesDuPalier(etat);
                var morceau = Math.Min(Math.Min(reste, Math.Min(premier, second)), enCours.Count == 0 ? reste : enCours.Min(f => f.Fin));
                var don = Representants.SecondesDuDon(etat);
                morceau = Math.Min(Math.Min(morceau, Representants.SecondesDuReveil(etat)), Math.Min(don, Math.Min(chantier, palier)));
                if (morceau > 0)
                {
                    // La production du morceau se lit avant tout événement : on avance d'abord la mare.
                    var avantLeMorceau = etat;
                    var pas = TickContinu(etat, morceau, absent, dejaAbsentSecondes + ecoule);
                    declenches.AddRange(pas.Declenches);
                    etat = Royaume.Avancer(etat, Voyages.Avancer(Fouilles.Avancer(pas.Etat, morceau), morceau), morceau, chantier <= morceau, palier <= morceau);
                    etat = Representants.Avancer(avantLeMorceau, etat, morceau, don <= morceau);
                    ecoule += morceau;
                }
                else etat = Royaume.Avancer(etat, etat, 0, chantier <= 0, palier <= 0);
                var evenement = chantier <= morceau || palier <= morceau || don <= morceau;
                foreach (var (fin, estSecond) in new[] { (premier, false), (second, true) })
                {
                    if (fin > morceau) continue;
                    var (rentree, retour) = Voyages.Arriver(etat, estSecond);
                    etat = rentree; retours.Add(retour); evenement = true;
                }
                foreach (var (cavite, fin) in enCours)
                {
                    if (fin > morceau) continue;
                    etat = Fouilles.Terminer(etat, cavite); fouillees.Add(cavite); evenement = true;
                }
                if (morceau < reste) continue;
                if (evenement)
                {
                    var apres = Verifier(Fouilles.Preparer(etat));
                    declenches.AddRange(apres.Declenches);
                    etat = apres.Etat;
                }
                return new ResultatDeTick(etat, declenches, retours, null, fouillees);
            }
        }

        /// Les vérifications de fin de pas : succès, puis exploits. L'arrivée pile à la fin du
        /// pas ne laisse aucun morceau à avancer, mais l'état d'après (tribu rentrée, relique
        /// rapportée) doit les passer comme n'importe quel pas.
        static ResultatDeTick Verifier(EtatJeu etat)
        {
            var succes = RegleDesSucces.VerifierSucces(etat);
            var (suivant, exploits) = Exploits.Verifier(succes.Etat);
            // Le récit en dernier : il lit l'état tel que le pas le laisse, et n'y change rien
            // d'autre que sa propre table. Les aménagements après lui (2026-12-09, D2) : la
            // proposition du refuge devient connue dans le pas même où « Un endroit » s'ouvre.
            return new ResultatDeTick(Refuges.Verifier(Recit.Verifier(suivant)), succes.Declenches, null, exploits);
        }

        /// <summary>
        /// Le pas homogène, sans coupure : la production est constante sur tout l'intervalle.
        ///
        /// Les exploits se vérifient aussi AVANT la production : un niveau acheté entre deux pas
        /// peut achever un lieu, et sa relique doit valoir pour tout le pas qui suit. Vérifiée
        /// seulement à la fin, elle tombait après un pas de 60 s mais après huit heures d'un
        /// pas de 8 h — le résultat dépendait du pas.
        /// </summary>
        static ResultatDeTick TickContinu(EtatJeu etat, double dt, bool absent, double dejaAbsentSecondes)
        {
            if (!(dt > 0)) return new ResultatDeTick(etat, Array.Empty<string>());

            var (exploitee, exploitsDuDebut) = Exploits.Verifier(etat);
            etat = exploitee;

            var production = Economie.ProductionTotaleParSeconde(etat);

            // Acquis de séjour (§2.B) : accumulation saturante vers `A∞`, de temps
            // caractéristique `τ₀` CONSTANT. Forme exponentielle, donc exacte pour
            // n'importe quel `dt` — c'est ce qui permet à la contenance de monter
            // correctement au retour d'une absence de 8 h.
            //
            // La densité n'entre PAS ici. Elle vaut `pointe^α` et croît sans borne : un
            // `τ` divisé par elle tombait à 0,12 h de t₉₀ au deuxième cycle, à 0,05 s au
            // troisième, et les cycles suivants à quelques secondes. L'acquis saturait toujours avant
            // la renaissance, et la contenance dégénérait en forfait. La saturation borne la
            // VALEUR de l'acquis, pas le TEMPS pour l'atteindre. `τ₀` jauge une durée de
            // cycle constante par construction : il doit l'être aussi.
            var sejour = absent ? SejourDAbsence(dejaAbsentSecondes, dt) : dt;
            var acquisDeSejour = Constantes.ACQUIS_MAX + (etat.Cycle.AcquisDeSejour - Constantes.ACQUIS_MAX) * Math.Exp(-sejour / TauDuSejourSecondes(etat));

            // La contenance limite le stock, pas la production, et elle monte PENDANT le
            // cycle avec l'acquis : le plafond se lit donc à la FIN du pas.
            // Autour de la pierre, une part du travail va ailleurs qu'au mana (`Royaume`), et l'eau basse en reçoit une (`Representants`) ; le débit, lui, reste entier.
            var capte = Royaume.ManaParSeconde(etat, production);
            var brut = etat.Cycle.ManaCourant.Add(capte.Mul(dt));
            var plafond = Economie.Contenance(etat with { Cycle = etat.Cycle with { AcquisDeSejour = acquisDeSejour } });
            var manaCourant = Decimal.Min(brut, plafond);
            // Le surplus n'est pas détruit : il expire vers l'ambiant (Tier 0 §5).
            var expire = brut.Sub(manaCourant);

            var avance = etat with
            {
                TempsJeuSecondes = etat.TempsJeuSecondes + dt,
                Cycle = etat.Cycle with
                {
                    ManaCourant = manaCourant,
                    ProductionPicParSeconde = Decimal.Max(etat.Cycle.ProductionPicParSeconde, production),
                    DureeSecondes = etat.Cycle.DureeSecondes + dt,
                    AcquisDeSejour = acquisDeSejour,
                },
                Permanent = etat.Permanent with
                {
                    ManaAmbiant = expire.Gt(0) ? etat.Permanent.ManaAmbiant.Add(expire) : etat.Permanent.ManaAmbiant,
                },
                Telemetrie = etat.Telemetrie with
                {
                    SecondesDepuisDernierSucces = etat.Telemetrie.SecondesDepuisDernierSucces + dt,
                },
            };

            var fin = Verifier(avance);
            return exploitsDuDebut.Count == 0 ? fin : fin with { Exploits = exploitsDuDebut.Concat(fin.Exploits).ToList() };
        }

        /// Le contrat du §5.1. `TickDetaille` en rend en plus les succès déclenchés.
        public static EtatJeu Tick(EtatJeu etat, double dt) => TickDetaille(etat, dt).Etat;

        /// Le pas d'une absence : le mana monte, le séjour avance moins (voir `TickDetaille`).
        public static EtatJeu TickAbsent(EtatJeu etat, double dt, double dejaAbsentSecondes = 0) =>
            TickDetaille(etat, dt, absent: true, dejaAbsentSecondes).Etat;

        /// <summary>
        /// Les secondes de séjour qu'apporte l'absence entre `dejaAbsentSecondes` et
        /// `dejaAbsentSecondes + dt` : l'intégrale des parts par palier
        /// (`Constantes.PARTS_DU_SEJOUR_EN_ABSENCE`). Additive : deux pas valent un pas.
        /// </summary>
        public static double SejourDAbsence(double dejaAbsentSecondes, double dt) =>
            SejourDUneAbsence(dejaAbsentSecondes + dt) - SejourDUneAbsence(dejaAbsentSecondes);

        /// Les secondes de séjour d'une absence de `secondes`, depuis le départ.
        public static double SejourDUneAbsence(double secondes)
        {
            var bornes = Constantes.BORNES_DU_SEJOUR_EN_ABSENCE_HEURES;
            var parts = Constantes.PARTS_DU_SEJOUR_EN_ABSENCE;
            double sejour = 0;
            for (var i = 0; i < parts.Count; i++)
            {
                var debut = bornes[i] * 3600;
                if (secondes <= debut) break;
                var fin = i + 1 < bornes.Count ? Math.Min(secondes, bornes[i + 1] * 3600) : secondes;
                sejour += (fin - debut) * parts[i];
            }
            return sejour;
        }

        /* ─── L'usage apprend (arbre de technique, 2026-11-13) ───────────────────────
         * Creuser, monter et grandir font monter un compteur d'usage ; si les points de la
         * branche paient son prochain nœud, il est appris dans le même geste. Les trois
         * réducteurs ci-dessous enveloppent l'acte nu, qui garde son nom suivi de
         * `SansApprendre`. Un acte refusé rend l'état inchangé, la même référence.
         */

        public static EtatJeu Creuser(EtatJeu etat)
        {
            var apres = CreuserSansApprendre(etat);
            return ReferenceEquals(apres, etat) ? etat : Technique.Apprendre(apres, BrancheTechnique.Creusement);
        }

        public static EtatJeu Ameliorer(EtatJeu etat, string especeId)
        {
            var apres = AmeliorerSansApprendre(etat, especeId);
            return ReferenceEquals(apres, etat) ? etat : Technique.Apprendre(apres, BrancheTechnique.Amelioration);
        }

        /// <summary>
        /// Dédier à la pierre (2026-12-02, BACKEND lot 5, D6) : au fond de tout, l'offrande prend
        /// son prix (`Pierre.Prix`, 2026-12-22) et se compte, pour toujours. Rien ne revient : ni
        /// production, ni Souffle, ni contenance. Rend le MÊME état si la pierre n'est pas là ou si
        /// le mana ne suffit pas.
        /// </summary>
        public static EtatJeu Dedier(EtatJeu etat)
        {
            // Dans la boucle des reliques, le mana dédié s'accumule dans la réserve du royaume (phase 4).
            if (BoucleDesReliques.Active(etat)) return Royaume.Dedier(etat);
            if (!Pierre.PeutDedier(etat)) return etat;
            return etat with
            {
                Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(Pierre.Prix(etat)) },
                Permanent = etat.Permanent with { Offrandes = etat.Permanent.Offrandes + 1 },
            };
        }

        /// <summary>
        /// Aménager (2026-12-09, spec du premier refuge permanent, D3) : payer une fois, en mana,
        /// l'aménagement `id`. Refusé, la MÊME référence : inconnu, non découvert, déjà réalisé,
        /// site fermé dans cette vie, prix non payable. Voir `Refuges.Realiser`. Ce n'est pas un
        /// achat de la vie : aucun compteur de technique n'est crédité.
        /// </summary>
        public static EtatJeu Amenager(EtatJeu etat, string id) => Refuges.Realiser(etat, Amenagements.ParId(id));

        /// Consigner une mise en scène unique (D7). Idempotent ; voir `Refuges.ConsignerUneScene`.
        public static EtatJeu ConsignerUneScene(EtatJeu etat, string id) => Refuges.ConsignerUneScene(etat, id);

        /// Ouvrir une cavité du monde continu (2026-12-16, #190, fiche N-4) : payée une fois par
        /// vie, sans effet ; un second appel rend la même référence.
        public static EtatJeu OuvrirUneCavite(EtatJeu etat, string id) => Cavites.Ouvrir(etat, RegistreDesCavites.ParId(id));

        public static EtatJeu Grandir(EtatJeu etat)
        {
            var apres = GrandirSansApprendre(etat);
            return ReferenceEquals(apres, etat) ? etat : Technique.Apprendre(apres, BrancheTechnique.Amelioration);
        }

        /// <summary>
        /// Toucher la mare — specs du 2026-10-11 et du 2026-11-14. Deux effets, dans cet ordre :
        ///   1. l'acquis de séjour avance de `SejourDuToucher` secondes, par la courbe même du
        ///      temps (`A∞ + (A − A∞)·exp(−s/τ)`) : il sature avec lui, et toucher ne passe
        ///      jamais le plafond d'une vie. Ni le temps de jeu, ni la durée du cycle, ni le pic
        ///      ne bougent : on s'est fait à l'eau plus vite, le temps n'a pas passé ;
        ///   2. le mana gagne `ValeurDuToucher`, plafonnée par la contenance APRÈS l'avance —
        ///      mare pleine, le toucher remplit la place qu'il vient de faire.
        /// Rend le mana réellement gagné. Si rien n'a bougé (acquis au plafond, mare pleine),
        /// l'état revient inchangé, la même référence, gain nul.
        ///
        /// Ce n'est pas une dépense : aucun compteur de technique n'est crédité, rien ne se
        /// déclenche, et le crédit hors ligne ne touche jamais. La cadence (dix par seconde
        /// au plus) vit dans le jeu, `Partie.Toucher` : le noyau ne voit pas le temps de mur.
        ///
        /// `fois` : autant de touchers d'un coup, pour le simulateur, qui touche par pas
        /// d'une minute. Un toucher ne change pas la valeur du suivant, et l'acquis se compose
        /// exactement (la courbe est exponentielle) : n touchers d'un coup valent n touchers un
        /// à un. Seule nuance, le plafond est lu une fois, à la fin : si un toucher vaut moins
        /// de mana que la contenance qu'il ajoute, le lot remplit un peu plus que la série.
        /// </summary>
        public static (EtatJeu Etat, Decimal Gain) Toucher(EtatJeu etat, int fois = 1)
        {
            if (fois <= 0) return (etat, Decimal.Zero);
            // La plume de héron : toucher fait avancer les fouilles en cours, qui finiront au pas suivant.
            if (BoucleDesReliques.Joue(etat, RegleDeRelique.ToucherFaitFouiller))
                etat = Fouilles.Avancer(etat, fois * Constantes.FOUILLE_PAR_TOUCHER_SECONDES);
            var acquis = Constantes.ACQUIS_MAX
                + (etat.Cycle.AcquisDeSejour - Constantes.ACQUIS_MAX) * Math.Exp(-fois * Economie.SejourDuToucher(etat) / TauDuSejourSecondes(etat));
            var avance = acquis == etat.Cycle.AcquisDeSejour ? etat : etat with { Cycle = etat.Cycle with { AcquisDeSejour = acquis } };
            var reste = Economie.Contenance(avance).Sub(avance.Cycle.ManaCourant);
            if (reste.Lte(0)) return (avance, Decimal.Zero);
            var valeur = Economie.ValeurDuToucher(avance).Mul(fois);
            var gain = valeur.Lt(reste) ? valeur : reste;
            return (avance with { Cycle = avance.Cycle with { ManaCourant = avance.Cycle.ManaCourant.Add(gain) } }, gain);
        }

        /// <summary>
        /// Le geste « Creuser » du joueur — « La file », 2026-11-14. Payable : c'est `Creuser`.
        /// Sinon, si le héros sait la file, le creux se met en attente, sans rien payer :
        /// `CREUX_EN_ATTENTE_AU_PLUS` au plus, jamais plus qu'il ne reste de roche, et jamais si
        /// la contenance ne porte pas le prochain (il attendrait jusqu'à la renaissance). Les
        /// automatismes le creusent dès que le mana le paie (`Automatismes`).
        /// </summary>
        public static EtatJeu DemanderUnCreux(EtatJeu etat)
        {
            var creuse = Creuser(etat);
            if (!ReferenceEquals(creuse, etat)) return creuse;
            if (!Automatismes.Capacites(etat).Contains(CapaciteId.FileDeDescente)) return etat;
            // Une percée fermée ne se demande pas d'avance : elle attend des tribus, pas du mana.
            if (!Economie.PerceeOuverte(etat)) return etat;
            var demandes = etat.Cycle.CreuxDemandes;
            if (demandes >= Constantes.CREUX_EN_ATTENTE_AU_PLUS) return etat;
            var reste = Math.Min(etat.LimiteDeContenu, Constantes.NOMBRE_DE_PALIERS) - etat.Cycle.PaliersOuverts;
            if (demandes >= reste) return etat;
            if (Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts).Gt(Economie.Contenance(etat))) return etat;
            return etat with { Cycle = etat.Cycle with { CreuxDemandes = demandes + 1 } };
        }

        /* ─── Actes du joueur ───────────────────────────────────────────────────────
         * Des réducteurs purs, comme le tick. Un acte qui n'est pas payable rend l'état
         * inchangé : c'est au-dessus du noyau de ne pas le proposer.
         */

        /// <summary>
        /// Envoyer une tribu convaincue en expédition. Refusé (même référence) si les
        /// expéditions ne sont pas débloquées, si la tribu n'est pas convaincue, si le lieu
        /// ne lui convient pas ou est fermé, ou si une expédition est déjà en cours. Le mana
        /// promis et la durée sont figés ici : améliorer la tribu en voyage ne les change pas.
        /// </summary>
        public static EtatJeu PartirEnExpedition(EtatJeu etat, string especeId, string assiseId)
        {
            if (BoucleDesReliques.Active(etat)) return Voyages.Partir(etat, especeId, assiseId);
            if (!Expeditions.Debloquees(etat)) return etat;
            if (etat.Cycle.Expedition != null) return etat;
            var espece = Especes.ParId(especeId);
            var lieu = Assises.ParId(assiseId);
            if (espece == null || lieu == null) return etat;
            if (!etat.Cycle.Especes.TryGetValue(especeId, out var vivante) || !vivante.Debloquee || vivante.Niveau == 0) return etat;
            if (!Expeditions.LieuxCompatibles(etat, espece).Contains(lieu)) return etat;
            // #65 : B et R figés au départ, R caché jusqu'au retour ; le flux du PRNG n'avance pas.
            var b = Expeditions.Base(etat, espece, lieu);
            var r = Expeditions.RendementAuDepart(etat);
            var promis = b.Mul(r / 100.0);
            return etat with
            {
                Cycle = etat.Cycle with
                {
                    Expedition = new EtatExpedition(especeId, assiseId, Expeditions.DureeSecondes(lieu), promis, r, b),
                },
            };
        }

        /// Creuser le palier suivant. Bloqué doux si son coût dépasse la contenance.
        static EtatJeu CreuserSansApprendre(EtatJeu etat)
        {
            if (Economie.ToutEstCreuse(etat)) return etat;
            // La percée (2026-11-25) : on ne perce vers le lieu suivant qu'avec tout son peuple.
            if (!Economie.PerceeOuverte(etat)) return etat;
            var cible = etat.Cycle.PaliersOuverts;
            var cout = Economie.CoutDeDescente(etat, cible);
            if (cout.Gt(Economie.Contenance(etat))) return etat;
            if (etat.Cycle.ManaCourant.Lt(cout)) return etat;
            return etat with
            {
                Cycle = etat.Cycle with
                {
                    ManaCourant = etat.Cycle.ManaCourant.Sub(cout),
                    PaliersOuverts = cible + 1,
                    DureeAuDernierCreux = etat.Cycle.DureeSecondes,
                },
                Permanent = etat.Permanent with
                {
                    ProfondeurMaxAtteinte = Math.Max(etat.Permanent.ProfondeurMaxAtteinte, cible + 1),
                    CompteursTechnique = Technique.CreditCompteur(etat.Permanent.CompteursTechnique, BrancheTechnique.Creusement, cout.ToNumber()),
                },
            };
        }

        /// <summary>
        /// La table des espèces vivantes avec `especeId` remplacée. Reconstruite dans
        /// l'ordre du registre : l'ordre d'énumération d'un dictionnaire C# n'a pas à
        /// dépendre de l'ordre des achats.
        /// </summary>
        static IReadOnlyDictionary<string, EtatEspece> AvecEspece(
            IReadOnlyDictionary<string, EtatEspece> especes, string especeId, EtatEspece valeur)
        {
            var table = new Dictionary<string, EtatEspece>();
            foreach (var espece in Especes.Toutes)
            {
                if (espece.Id == especeId) table[espece.Id] = valeur;
                else if (especes.TryGetValue(espece.Id, out var vivante)) table[espece.Id] = vivante;
            }
            return table;
        }

        /// Débloquer une espèce. Une fois par espèce et par vie ; elle démarre au niveau 1.
        public static EtatJeu Debloquer(EtatJeu etat, string especeId)
        {
            var espece = Especes.ParId(especeId);
            if (espece == null) return etat;
            if (espece.Palier >= etat.Cycle.PaliersOuverts) return etat;
            if (etat.Cycle.Especes.TryGetValue(especeId, out var deja) && deja.Debloquee) return etat;
            var cout = Economie.CoutDeDeblocage(etat, espece);
            if (etat.Cycle.ManaCourant.Lt(cout)) return etat;
            var convaincue = etat with
            {
                Cycle = etat.Cycle with
                {
                    ManaCourant = etat.Cycle.ManaCourant.Sub(cout),
                    // « Élan » (arbre, Amélioration) : une espèce convaincue démarre plus haut.
                    Especes = AvecEspece(etat.Cycle.Especes, especeId, new EtatEspece(true, Economie.NiveauDeDepart(etat))),
                },
                Permanent = etat.Permanent with
                {
                    CompteursTechnique = Technique.CreditCompteur(etat.Permanent.CompteursTechnique, BrancheTechnique.Recrutement, 1),
                    // B (#164) : un accueil réussi fait la tribu connue, pour toujours.
                    TribusAccueillies = AvecDansLOrdre(etat.Permanent.TribusAccueillies, especeId, Especes.Toutes.Select(e => e.Id)),
                },
            };
            // Convaincre apprend à convaincre : le compteur vient de monter, un nœud peut tomber.
            return Technique.Apprendre(convaincue, BrancheTechnique.Recrutement);
        }

        /// <summary>
        /// Monter une espèce d'un niveau. L'achat répétable de la boucle, ×1.15.
        ///
        /// Le drapeau des cent tombe ICI, à l'achat du centième niveau, et plus au
        /// milieu d'un pas de tick : il n'y a plus de population qui le franchit toute
        /// seule. C'est ce qui rend le pas homogène.
        /// </summary>
        static EtatJeu AmeliorerSansApprendre(EtatJeu etat, string especeId)
        {
            var espece = Especes.ParId(especeId);
            if (espece == null) return etat;
            if (!etat.Cycle.Especes.TryGetValue(especeId, out var avant) || !avant.Debloquee) return etat;
            var cout = Economie.CoutDeNiveau(etat, espece, avant.Niveau);
            if (etat.Cycle.ManaCourant.Lt(cout)) return etat;
            var niveau = avant.Niveau + 1;
            var atteintCent =
                niveau >= Constantes.SEUIL_DU_DRAPEAU_PERMANENT &&
                !etat.Permanent.EspecesAyantAtteintCent.Contains(especeId);
            return etat with
            {
                Cycle = etat.Cycle with
                {
                    ManaCourant = etat.Cycle.ManaCourant.Sub(cout),
                    Especes = AvecEspece(etat.Cycle.Especes, especeId, new EtatEspece(true, niveau)),
                },
                Permanent = etat.Permanent with
                {
                    // Reconstruite dans l'ordre du registre, jamais dans l'ordre des achats :
                    // deux parties qui achètent les mêmes niveaux dans un ordre différent ne
                    // doivent pas se sérialiser différemment.
                    EspecesAyantAtteintCent = atteintCent
                        ? Especes.Toutes
                            .Where(e => e.Id == especeId || etat.Permanent.EspecesAyantAtteintCent.Contains(e.Id))
                            .Select(e => e.Id)
                            .ToArray()
                        : etat.Permanent.EspecesAyantAtteintCent,
                    CompteursTechnique = Technique.CreditCompteur(etat.Permanent.CompteursTechnique, BrancheTechnique.Amelioration, cout.ToNumber()),
                },
            };
        }

        /// <summary>
        /// Monter une espèce jusqu'à son prochain seuil, ou aussi loin que le mana le
        /// permet : `Ameliorer`, répété. Aucune règle de plus — chaque cran passe par le même
        /// réducteur, paie le même prix et crédite le même compteur. Rien de payable : l'état
        /// revient inchangé, comme pour un achat simple.
        /// </summary>
        public static EtatJeu AmeliorerJusquAuSeuil(EtatJeu etat, string especeId)
        {
            if (!etat.Cycle.Especes.TryGetValue(especeId ?? "", out var avant) || !avant.Debloquee) return etat;
            var cible = Economie.ProchainSeuilDeNiveau(avant.Niveau);
            var courant = etat;
            for (var niveau = avant.Niveau; niveau < cible; niveau += 1)
            {
                var suivant = Ameliorer(courant, especeId);
                if (ReferenceEquals(suivant, courant)) break;
                courant = suivant;
            }
            return courant;
        }

        /// <summary>
        /// Ticket #57 : monter une espèce d'exactement `crans` niveaux, ou de rien — pas d'achat
        /// partiel. `Ameliorer`, répété, atomique : le même réducteur, le même prix, le même compteur.
        /// L'état revient inchangé si un des crans n'est pas payable.
        /// </summary>
        public static EtatJeu AmeliorerDe(EtatJeu etat, string especeId, int crans)
        {
            if (crans <= 0 || !etat.Cycle.Especes.TryGetValue(especeId ?? "", out var avant) || !avant.Debloquee) return etat;
            var courant = etat;
            for (var i = 0; i < crans; i += 1)
            {
                var suivant = Ameliorer(courant, especeId);
                if (ReferenceEquals(suivant, courant)) return etat;
                courant = suivant;
            }
            return courant;
        }

        /// <summary>
        /// Ticket #57 : « Max » — monter une espèce d'autant de niveaux que le mana en paie
        /// (`Ameliorer`, répété). Rien de payable : l'état revient inchangé.
        /// </summary>
        public static EtatJeu AmeliorerAuMaximum(EtatJeu etat, string especeId)
        {
            if (!etat.Cycle.Especes.TryGetValue(especeId ?? "", out var avant) || !avant.Debloquee) return etat;
            var courant = etat;
            for (var i = 0; i < Economie.GARDE_DU_LOT_MAXIMAL; i += 1)
            {
                var suivant = Ameliorer(courant, especeId);
                if (ReferenceEquals(suivant, courant)) break;
                courant = suivant;
            }
            return courant;
        }

        /// <summary>
        /// Dépenser le Souffle d'un geste : le rang le moins cher d'abord, tant qu'un rang
        /// est payable. C'est `AcheterUneAmelioration`, répété — l'amélioration de séjour
        /// comprise, jusqu'à son dernier rang. Rien de payable : l'état revient inchangé.
        ///
        /// La borne n'est là que contre un défaut : chaque rang renchérit le suivant, la
        /// boucle termine d'elle-même.
        /// </summary>
        public static EtatJeu AcheterToutesLesAmeliorations(EtatJeu etat)
        {
            var courant = etat;
            for (var garde = 0; garde < 100_000; garde += 1)
            {
                AmeliorationDeRenaissance choisie = null;
                var meilleur = Decimal.Zero;
                foreach (var amelioration in AmeliorationsDeRenaissance.Toutes)
                {
                    if (Economie.AmeliorationAuMaximum(courant, amelioration)) continue;
                    var cout = Economie.CoutDAmelioration(courant, amelioration);
                    if (cout.Gt(courant.Permanent.Souffle)) continue;
                    if (choisie == null || cout.Lt(meilleur))
                    {
                        choisie = amelioration;
                        meilleur = cout;
                    }
                }
                if (choisie == null) return courant;
                var suivant = AcheterUneAmelioration(courant, choisie.Id);
                if (ReferenceEquals(suivant, courant)) return courant;
                courant = suivant;
            }
            return courant;
        }

        /// <summary>
        /// Faire grandir le héros d'un niveau — le quatrième achat, spec 2026-09-17.
        ///
        /// Même forme que les trois autres : payable ou rien ne change. Le compteur
        /// crédité est celui d'Amélioration : c'est du mana dépensé en niveaux, et
        /// l'arbre n'a pas de branche « héros ». Le niveau agit à l'instant où il est
        /// payé, jamais pendant un pas.
        /// </summary>
        static EtatJeu GrandirSansApprendre(EtatJeu etat)
        {
            var cout = Economie.CoutDeCroissance(etat, etat.Cycle.NiveauDuHeros);
            if (etat.Cycle.ManaCourant.Lt(cout)) return etat;
            return etat with
            {
                Cycle = etat.Cycle with
                {
                    ManaCourant = etat.Cycle.ManaCourant.Sub(cout),
                    NiveauDuHeros = etat.Cycle.NiveauDuHeros + 1,
                },
                Permanent = etat.Permanent with
                {
                    CompteursTechnique = Technique.CreditCompteur(etat.Permanent.CompteursTechnique, BrancheTechnique.Amelioration, cout.ToNumber()),
                },
            };
        }

        /// <summary>
        /// Acheter le rang suivant d'un bonus de lieu ou d'une technique — l'onglet
        /// « Débloquer », spec du 2026-10-10. Payé en MANA ; perdu à la renaissance avec lui.
        ///
        /// Même forme que les autres achats : refusé, l'état revient inchangé. Le bonus doit
        /// être ouvert (son lieu atteint et assez creusé), ne pas être au rang maximal, et
        /// payable. La table est reconstruite dans l'ordre du registre, pour que deux parties
        /// qui achètent les mêmes rangs dans un ordre différent se sérialisent à l'identique.
        /// </summary>
        public static EtatJeu AcheterUnBonus(EtatJeu etat, string id)
        {
            var bonus = RegistreDesBonus.ParId(id);
            if (bonus == null) return etat;
            if (!Economie.BonusOuvert(etat, bonus) || Economie.BonusAuMaximum(etat, bonus)) return etat;
            var cout = Economie.CoutDeBonus(etat, bonus);
            if (etat.Cycle.ManaCourant.Lt(cout)) return etat;
            var rangs = new Dictionary<string, int>();
            foreach (var autre in RegistreDesBonus.Tous)
            {
                var rang = Economie.RangDeBonus(etat, autre.Id) + (autre.Id == id ? 1 : 0);
                if (rang > 0) rangs[autre.Id] = rang;
            }
            return etat with
            {
                Cycle = etat.Cycle with
                {
                    ManaCourant = etat.Cycle.ManaCourant.Sub(cout),
                    Bonus = rangs,
                },
                // C (#164) : ce qui a été acheté une fois, « Le chemin connu » saura le racheter.
                Permanent = etat.Permanent.BonusAchetes.Contains(id)
                    ? etat.Permanent
                    : etat.Permanent with { BonusAchetes = AvecDansLOrdre(etat.Permanent.BonusAchetes, id, RegistreDesBonus.Tous.Select(b => b.Id)) },
            };
        }

        /// <summary>
        /// Une liste permanente avec `id` en plus, dans l'ordre du registre — jamais dans l'ordre
        /// des gestes : deux parties qui ont fait les mêmes choses se sérialisent pareil. La MÊME
        /// liste si `id` y est déjà.
        /// </summary>
        /// <summary>
        /// #88 : observer une bête de la faune — sa fiche s'écrit au Carnet, une fois, pour
        /// toujours. Rien d'autre ne change : ni mana, ni compteur, ni PRNG. Une bête qu'on
        /// n'observe pas encore (hors du pilote), ou déjà observée, laisse l'état tel quel.
        /// </summary>
        public static EtatJeu ObserverLaFaune(EtatJeu etat, string id)
        {
            if (!Observations.EstObservable(id) || etat.Permanent.FauneObservee.Contains(id)) return etat;
            return etat with
            {
                Permanent = etat.Permanent with { FauneObservee = AvecDansLOrdre(etat.Permanent.FauneObservee, id, Observations.Faune) },
            };
        }

        static IReadOnlyList<string> AvecDansLOrdre(IReadOnlyList<string> liste, string id, IEnumerable<string> registre)
        {
            if (liste.Contains(id)) return liste;
            return registre.Where(x => x == id || liste.Contains(x)).ToArray();
        }

        /// <summary>
        /// D (#164) : la pause générale des automatismes, décidée par le joueur. En pause, aucun
        /// verbe n'agit seul (ni la file, ni au retour d'absence) ; les creux demandés restent
        /// demandés, et tous les gestes à la main restent possibles. La reprise ne rattrape rien.
        /// </summary>
        public static EtatJeu MettreLesAutomatismesEnPause(EtatJeu etat, bool enPause) =>
            etat.Permanent.AutomatismesEnPause == enPause
                ? etat
                : etat with { Permanent = etat.Permanent with { AutomatismesEnPause = enPause } };

        /// <summary>
        /// Améliorer — noyau v1.0 §4. Payé en SOUFFLE, permanent, et le seul débouché du
        /// Souffle tant que les miracles sont gelés ([P26]).
        ///
        /// La table est reconstruite dans l'ordre du registre, jamais dans l'ordre des
        /// achats — même raison que `EspecesAyantAtteintCent` : l'ordre d'énumération
        /// d'un dictionnaire neuf est celui de ses insertions, et le test de
        /// déterminisme compare la chaîne de save.
        /// </summary>
        public static EtatJeu AcheterUneAmelioration(EtatJeu etat, string id)
        {
            var amelioration = AmeliorationsDeRenaissance.ParId(id);
            if (amelioration == null) return etat;
            if (Economie.AmeliorationAuMaximum(etat, amelioration)) return etat;
            var cout = Economie.CoutDAmelioration(etat, amelioration);
            if (etat.Permanent.Souffle.Lt(cout)) return etat;
            var rangs = new Dictionary<string, int>();
            foreach (var paire in etat.Permanent.AmeliorationsDeRenaissance) rangs[paire.Key] = paire.Value;
            rangs[id] = (etat.Permanent.AmeliorationsDeRenaissance.TryGetValue(id, out var actuel) ? actuel : 0) + 1;
            var ameliorations = new Dictionary<string, int>();
            foreach (var i in AmeliorationsDeRenaissance.Toutes)
                if (rangs.TryGetValue(i.Id, out var rang) && rang > 0) ameliorations[i.Id] = rang;
            return etat with
            {
                Permanent = etat.Permanent with
                {
                    Souffle = etat.Permanent.Souffle.Sub(cout),
                    AmeliorationsDeRenaissance = ameliorations,
                },
            };
        }
    }
}
