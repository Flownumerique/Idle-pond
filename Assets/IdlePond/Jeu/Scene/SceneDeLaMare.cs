using System.Collections.Generic;
using IdlePond.Noyau;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — la scène de la mare, en pixel art (spec DA). Elle ne connaît pas l'état du
    /// jeu : elle écoute `Partie.EtatChange`, en tire une `VueDeScene`, et ne redessine que si
    /// la vue a changé. Elle distribue le dessin à des pièces qui ont chacune un rôle, et
    /// affiche la texture du rendu pixel en fond de l'élément #scene de l'interface.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class SceneDeLaMare : MonoBehaviour
    {
        [SerializeField] CatalogueDArt catalogue;
        /// Les sons (spec du 2026-11-29) ; absent, la mare est muette.
        [SerializeField] CatalogueDeSons sons;

        /// Le catalogue d'art : l'interface y prend le portrait des représentants.
        public CatalogueDArt Catalogue => catalogue;

        public RenduPixel Rendu { get; private set; }
        public VueDeScene Vue { get; private set; }
        public Eclairage Eclairage { get; private set; }
        public Nageurs Nageurs { get; private set; }
        public Voile Voile { get; private set; }
        public HerosEnPixels Heros { get; private set; }
        public ComportementsDesTribus Tribus { get; private set; }
        public FauneDAmbiance FauneDAmbiance { get; private set; }
        public RetoursVisuels RetoursVisuels { get; private set; }
        public PassagesEntreLieux Passages { get; private set; }
        public EauVivante EauVivante { get; private set; }
        public JoueurDeSons JoueurDeSons { get; private set; }

        /// Ce que l'état dit des tribus (pétrifiés, agitées, nids), relu à chaque changement.
        public EtatDesTribus EtatDesTribus { get; private set; } = Scene.EtatDesTribus.CALME;

        /// Le décor : le puits, ses parois, ses corniches, et le sol qui s'ouvre.
        public Decor Decor => decor;

        /// Les éclairs des tribus en cours : la vague, les fils, les mirages.
        public ReactionsDesTribus Reactions { get; } = new ReactionsDesTribus();

        Partie partie;
        bool vueAJour;
        Decor decor;

        UIDocument document;
        VisualElement cadre;
        float prochaineRecherche;
        (DimensionsDuRendu Dimensions, int Largeur, int Hauteur) affichee;
        // Le dernier cadrage appliqué : on ne le refait que si la taille ou le nombre de bandes
        // change, ou si un redessin a recréé les lumières.
        DimensionsDuRendu cadrageDe;
        int cadrageBandes = -1;
        int cadrageRoches = -1;
        int premiereVisible, derniereVisible = int.MaxValue;
        Vector2Int? tailleImposee;

        void Awake()
        {
            Rendu = new RenduPixel(transform);
            decor = new Decor(transform, catalogue);
            Eclairage = new Eclairage(transform);
            Nageurs = new Nageurs(transform, catalogue);
            Voile = new Voile(transform, catalogue);
            Heros = new HerosEnPixels(transform, catalogue) { MouvementReduit = MouvementReduitPermis };
            Tribus = new ComportementsDesTribus(transform, catalogue);
            FauneDAmbiance = new FauneDAmbiance(transform, catalogue) { MouvementReduit = MouvementReduitPermis };
            RetoursVisuels = new RetoursVisuels(transform, catalogue) { MouvementReduit = MouvementReduitPermis };
            Reactions.MouvementReduit = MouvementReduitPermis;
            FileDuCortege = new FileDuCortege(transform, catalogue);
            Passages = new PassagesEntreLieux(transform, catalogue);
            EauVivante = new EauVivante(transform, catalogue)
            {
                MouvementReduit = MouvementReduitPermis,
                CentreDuHeros = () => Heros?.Centre,
            };
            JoueurDeSons = new JoueurDeSons(transform, sons);
        }

        void OnEnable()
        {
            partie = Boucle.ObtenirOuCreerLaPartie();
            partie.EtatChange += SurEtatChange;
            partie.EvenementsDeJeu += SurEvenements;
            partie.Touchee += SurToucher;
            vueAJour = false;
            // La saison du calendrier de l'appareil (décision du 2026-11-18) : relue à chaque
            // activation de la scène, par l'horloge du jeu ; rien de la partie n'en dépend.
            var saison = Saisons.De(Horloge.MoisLocal(new HorlogeSysteme()));
            if (FauneDAmbiance != null) FauneDAmbiance.Saison = saison;
        }

        void OnDisable()
        {
            if (partie == null) return;
            partie.EtatChange -= SurEtatChange;
            partie.EvenementsDeJeu -= SurEvenements;
            partie.Touchee -= SurToucher;
        }

        void SurToucher(GainDuToucher _)
        {
            JoueurDeSons?.Toucher(Time.timeAsDouble);
            Heros?.Sursauter(Time.timeAsDouble);
            // L'eau réagit au toucher (ticket #21) : une onde autour de l'alevin.
            // #59 : elle dit ce qu'il a acquis — sa taille, sa dernière marque, son éveil.
            if (Heros != null && Vue != null)
                RetoursVisuels?.Ajouter(new Gerbe(GenreDeGerbe.Onde, Heros.Centre, Time.timeAsDouble, OndeDuHeros.De(Vue.Heros, MouvementReduitPermis())));
            if (VibrationsPermises()) Vibreur.Vibrer(Vibrations.TOUCHER_MS);
        }

        /// Le réglage du joueur (2026-12-01) ; sans magasin de réglages (un test), rien ne vibre.
        static bool VibrationsPermises() =>
            ServicesDePartie.EstInstallee && Boucle.ObtenirOuCreerLesReglages().Courants.Vibrations;

        /// Le guidage des premiers gestes (ticket #21) : l'étape, lue à chaque changement d'état,
        /// et l'instant de sa prochaine gerbe. Sans magasin de réglages (un test), il est actif.
        public EtapeDuGuidage EtapeDuGuidage { get; private set; }
        double prochaineIndication;

        /// La caméra suit l'alevin qui plonge (ticket #22) ; à la fin, le cadrage se refait.
        int reculDeLaCamera;

        void Suivre(double horloge)
        {
            if (reculDeLaCamera <= 0 || Heros == null || Rendu == null) return;
            var age = Heros.EnPlongee(horloge) ? Heros.DecalageDePlongee(horloge) : 0;
            Rendu.Decaler(Mathf.Min(age, reculDeLaCamera));
            if (age > 0) return;
            reculDeLaCamera = 0;
            cadrageBandes = -1;
        }

        /// Le réglage « mouvement réduit » ; sans magasin de réglages (un test), la plongée se joue.
        static bool MouvementReduitPermis() =>
            ServicesDePartie.EstInstallee && Boucle.ObtenirOuCreerLesReglages().Courants.MouvementReduit;

        static bool IndicationsPermises() =>
            !ServicesDePartie.EstInstallee || Boucle.ObtenirOuCreerLesReglages().Courants.Indications;

        void Guider(double horloge)
        {
            if (EtapeDuGuidage == EtapeDuGuidage.Aucune || horloge < prochaineIndication || partie == null) return;
            prochaineIndication = horloge + Guidage.EcartDe(EtapeDuGuidage);
            if (!IndicationsPermises()) return;
            var compagnon = Guidage.PremierCompagnon(partie.Etat);
            var gerbe = Guidage.GerbeDe(EtapeDuGuidage, horloge, Heros?.Centre,
                compagnon != null ? Nageurs?.CentreDuPremier(compagnon) : null, Vue != null ? Vue.Paliers.Count : 1);
            RetoursVisuels?.Ajouter(gerbe);
        }

        void OnDestroy()
        {
            Rendu?.Dispose();
            Eclairage?.Dispose();
        }

        void Update()
        {
            var horloge = Time.timeAsDouble;
            Reactions.Avancer(horloge);
            Nageurs?.Animer(horloge, premiereVisible, derniereVisible, EtatDesTribus, Reactions);
            FileDuCortege?.Animer(horloge);
            Tribus?.Animer(horloge, Reactions.EnCours, Nageurs);
            FauneDAmbiance?.Animer(horloge, premiereVisible, derniereVisible, Reactions.EnCours);
            Guider(horloge);
            AnimerLIndice(horloge);
            Suivre(horloge);
            RetoursVisuels?.Animer(horloge);
            decor?.Animer(horloge);
            Passages?.Animer(horloge, Rendu?.Champ);
            EauVivante?.Animer(horloge, premiereVisible, derniereVisible);
            Voile?.Animer(Time.deltaTime);
            Heros?.Animer(horloge);
            JoueurDeSons?.Animer(horloge);
        }

        void SurEtatChange(EtatJeu etat)
        {
            vueAJour = false;
            // La danse du Courant (#85) est plus riche avec l'amélioration de production du Gour.
            if (EauVivante != null) EauVivante.RangsDuCourant = Economie.RangDeBonus(etat, "gour-courant");
            // Une nouvelle étape se montre tout de suite ; la même garde son rythme.
            var etape = Guidage.Lire(etat);
            if (etape != EtapeDuGuidage) prochaineIndication = 0;
            EtapeDuGuidage = etape;
            var tribus = Scene.Tribus.Lire(etat);
            if (tribus == EtatDesTribus) return;
            EtatDesTribus = tribus;
            if (Vue != null) Tribus?.DessinerLesNids(Vue, tribus);
        }

        /// Les tribus qui nagent dans cette vie : seules elles réagissent.
        readonly HashSet<string> presentes = new HashSet<string>();

        void SurEvenements(IReadOnlyList<IdlePond.Jeu.EvenementDeJeu> evenements)
        {
            Reactions.Recevoir(evenements, Time.timeAsDouble, presentes);
            // Le sol qui s'ouvre (le puits, 2026-11-25).
            foreach (var e in evenements)
                if (e.Genre == IdlePond.Jeu.GenreDEvenement.CreuxOuvert) decor?.Ouvrir((int)e.Valeur, Time.timeAsDouble);
            RetoursVisuels?.Recevoir(evenements, Time.timeAsDouble, Vue != null ? Vue.Paliers.Count : 1, Nageurs != null ? Nageurs.CentreDuPremier : null);
            JoueurDeSons?.Recevoir(evenements, Time.timeAsDouble);
            if (VibrationsPermises()) Vibreur.Vibrer(Vibrations.DuLot(evenements));
        }

        /// Pour les tests et les captures : une taille de cadre en pixels d'écran, à la place
        /// de celle de #scene.
        public void ImposerLaTaille(int largeurPx, int hauteurPx) => tailleImposee = new Vector2Int(largeurPx, hauteurPx);

        // Après tous les `Update` : la partie a fini d'avancer pour cette image, et
        // l'interface a eu sa mise en page.
        void LateUpdate()
        {
            if (!vueAJour && partie != null)
            {
                vueAJour = true;
                var nouvelle = VueDeScene.Depuis(partie.Etat);
                if (Vue == null || nouvelle.Clef != Vue.Clef)
                {
                    Vue = nouvelle;
                    Redessiner(nouvelle);
                }
            }
            Cadrer();
        }

        void Redessiner(VueDeScene v)
        {
            decor.Dessiner(v);
            Eclairage.Dessiner(v);
            Nageurs.Dessiner(v);
            Heros.Dessiner(v);
            presentes.Clear();
            // #141 : une tribu en expédition n'est pas là : elle ne réagit à rien.
            foreach (var p in v.Paliers) if (p.Espece != null && !p.EnVoyage) presentes.Add(p.Espece.Id);
            Tribus.DessinerLesNids(v, EtatDesTribus);
            FauneDAmbiance.Dessiner(v);
            Passages.Dessiner(v);
            EauVivante.Dessiner(v);
            var assiseDuBas = v.Paliers.Count > 0 ? v.Paliers[v.Paliers.Count - 1].Assise : RegistreDArt.ASSISES_DESSINEES[0];
            Voile.Viser(v.EauTroublee, RegistreDArt.DecorDe(assiseDuBas).Voile);
            // L'ambiance est celle du lieu du bas : elle change à la percée et à la renaissance.
            JoueurDeSons.Lieu(assiseDuBas, Time.timeAsDouble);
            // Le redessin remet les pièces au départ : on les replace avant que l'image soit rendue.
            Nageurs.Animer(Time.timeAsDouble, premiereVisible, derniereVisible, EtatDesTribus, Reactions);
            Heros.Animer(Time.timeAsDouble);
            // Les lumières viennent d'être recréées : le cadrage doit les rallumer.
            cadrageBandes = -1;
        }

        /* ─── Revisiter les bandes découvertes (ticket #28), la vue d'ensemble (#29) ─── */

        /// La bande que la caméra visite, ou null : le fond, où vit l'alevin. Gratuit : rien que
        /// la caméra, ni achat, ni récompense.
        public int? BandeObservee { get; private set; }
        /// Le cadrage choisi (navigation du 2026-12-08) : le lieu par défaut, le héros de près,
        /// ou l'ensemble. Consulter un menu ne le change pas.
        public ModeDeCadrage Mode { get; private set; } = ModeDeCadrage.Lieu;
        /// Le recul volontaire : toutes les bandes ouvertes d'un coup d'œil.
        public bool VueDEnsemble => Mode == ModeDeCadrage.Ensemble;
        /// Le cadrage d'avant la vue d'ensemble, rendu quand on la quitte.
        ModeDeCadrage avantLEnsemble = ModeDeCadrage.Lieu;
        /// Les bandes ouvertes que la scène connaît : en descendre une ramène la caméra au fond.
        public int BandesOuvertes => Vue != null ? Vue.Paliers.Count : 0;
        int bandesConnues = -1;
        int? cadrageObservee;

        /// Va voir la bande `bande` (null : revenir au fond). Bornée aux bandes ouvertes ; la
        /// dernière, c'est le fond.
        public void Observer(int? bande)
        {
            if (bande.HasValue && (BandesOuvertes == 0 || bande.Value >= BandesOuvertes - 1)) bande = null;
            if (bande.HasValue && bande.Value < 0) bande = 0;
            BandeObservee = bande;
            // Aller voir une autre bande, c'est regarder le lieu : la vue du héros la céderait.
            if (bande.HasValue && Mode == ModeDeCadrage.Heros) Choisir(ModeDeCadrage.Lieu);
        }

        /// Ticket #31 : la bande ouverte où vit le banc d'une espèce, ou null s'il n'y est pas
        /// (pas encore creusée, ou pas encore ralliée).
        public int? BandeDeLEspece(string espece)
        {
            var paliers = Vue?.Paliers;
            if (paliers == null) return null;
            for (var i = 0; i < paliers.Count; i++)
                if (paliers[i].Espece?.Id == espece) return i;
            return null;
        }

        /// <summary>
        /// Ticket #31 : le banc observé se signale une fois, par un anneau d'eau claire autour de
        /// son représentant (`GenreDeGerbe.Regard`), un instant après que la caméra s'est posée.
        /// Pas d'étiquette permanente, rien qui touche à la partie. Faux si la tribu ne nage pas.
        /// </summary>
        public bool Regarder(string espece)
        {
            var centre = Nageurs?.CentreDuPremier(espece);
            if (centre == null || RetoursVisuels == null) return false;
            RetoursVisuels.Ajouter(new Gerbe(GenreDeGerbe.Regard, centre, Time.timeAsDouble + DELAI_DU_REGARD_S));
            return true;
        }

        /// <summary>
        /// #77 : lance le cortège des vairons, de la berge au refuge. Il faut que le fond de la
        /// Noue, où est l'arche, soit ouvert. Faux sinon.
        /// </summary>
        public bool LancerLeCortege()
        {
            if (FileDuCortege == null || BandesOuvertes <= RegistreDArt.CAVITE_DU_REFUGE.Bande) return false;
            return FileDuCortege.Lancer(new Cortege(Time.timeAsDouble, MouvementReduitPermis()));
        }

        /// #77 : le dessin du cortège (ses propres vairons), à côté des nageurs de la partie.
        public FileDuCortege FileDuCortege { get; private set; }

        /// Le temps que la caméra arrive à la bande avant que l'anneau s'ouvre.
        public const double DELAI_DU_REGARD_S = 0.3;

        /// Choisir un cadrage. La vue d'ensemble demande deux profondeurs ; avant, le lieu la remplace.
        public void Choisir(ModeDeCadrage mode)
        {
            if (mode == ModeDeCadrage.Ensemble && BandesOuvertes <= 1) mode = ModeDeCadrage.Lieu;
            if (Mode == mode) return;
            if (mode == ModeDeCadrage.Ensemble) avantLEnsemble = Mode;
            Mode = mode;
            // Le cadre change de taille de pixel : la texture et le cadrage se refont.
            cadrageDe = null;
        }

        /// Entrer dans la vue d'ensemble, ou en revenir au cadrage d'avant (#29).
        public void MontrerLEnsemble(bool ensemble)
        {
            if (VueDEnsemble == ensemble) return;
            if (ensemble) Choisir(ModeDeCadrage.Ensemble);
            else Choisir(avantLEnsemble);
        }

        /// La bande ouverte sous un point du panneau (coordonnées du monde de l'interface), ou
        /// null : toucher une bande dans la vue d'ensemble pour y aller (ticket #29).
        public int? BandeAuPoint(Vector2 pointDuPanneau)
        {
            if (cadre == null || cadre.panel == null || Rendu?.Dimensions == null || Rendu.Champ == null) return null;
            var b = cadre.worldBound;
            var panneau = cadre.panel.visualTree.worldBound;
            if (!(panneau.width > 0f)) return null;
            var parUnite = Screen.width / panneau.width;
            var d = Rendu.Dimensions;
            var hauteurPx = Mathf.FloorToInt(b.height * parUnite);
            var decalageY = (hauteurPx - d.Hauteur * d.Facteur) / 2;
            var y = Mathf.FloorToInt(((pointDuPanneau.y - b.y) * parUnite - decalageY) / d.Facteur);
            return Cadrage.BandeAuPoint(Rendu.Champ, y, BandesOuvertes);
        }

        /// Le pixel de la scène sous un point du panneau, ou null hors du dessin (#74). Le dessin
        /// est centré dans le cadre, au facteur entier près, comme pour `BandeAuPoint`.
        public Pixel PixelAuPoint(Vector2 pointDuPanneau)
        {
            if (cadre == null || cadre.panel == null || Rendu?.Dimensions == null || Rendu.Champ == null) return null;
            var b = cadre.worldBound;
            var panneau = cadre.panel.visualTree.worldBound;
            if (!(panneau.width > 0f)) return null;
            var parUnite = Screen.width / panneau.width;
            var d = Rendu.Dimensions;
            var largeurPx = Mathf.FloorToInt(b.width * parUnite);
            var hauteurPx = Mathf.FloorToInt(b.height * parUnite);
            var decalageX = (largeurPx - d.Largeur * d.Facteur) / 2;
            var decalageY = (hauteurPx - d.Hauteur * d.Facteur) / 2;
            var x = Mathf.FloorToInt(((pointDuPanneau.x - b.x) * parUnite - decalageX) / d.Facteur);
            var y = Mathf.FloorToInt(((pointDuPanneau.y - b.y) * parUnite - decalageY) / d.Facteur);
            return Cadrage.PixelAuPoint(Rendu.Champ, x, y);
        }

        /// Le toucher tombe-t-il sur l'arche du refuge, découverte ou tenue (#74) ?
        public bool SurLArche(Vector2 pointDuPanneau)
        {
            if (Vue == null || VueDEnsemble) return false;
            var point = PixelAuPoint(pointDuPanneau);
            return point != null && NoueElargie.SurLArche(point, HabitantsDuRefuge.Arche(Vue.Egares), BandesOuvertes);
        }

        /// <summary>
        /// #88 : le gerris sous le doigt, s'il y en a un à la surface de la Noue dessinée — le
        /// milieu du gerris, ou null. Rien en vue d'ensemble (trop petit pour être visé).
        /// </summary>
        public Pixel GerrisAuPoint(Vector2 pointDuPanneau)
        {
            if (Vue == null || VueDEnsemble || Vue.Paliers.Count == 0 || !NoueElargie.EstDeLaNoue(Vue.Paliers[0].Assise)) return null;
            var point = PixelAuPoint(pointDuPanneau);
            var instant = Time.timeAsDouble;
            var numero = Faune.GerrisSous(point, instant);
            return numero.HasValue ? Faune.CentreDuGerris(numero.Value, instant) : null;
        }

        /// #88 : l'anneau d'eau claire du regard, autour de la bête observée — une fois.
        public void RegarderLaFaune(Pixel centre)
        {
            if (centre != null) RetoursVisuels?.Ajouter(new Gerbe(GenreDeGerbe.Regard, centre, Time.timeAsDouble));
        }

        /* ─── Explorer la Noue élargie (#30) ─── */

        /// Le décalage latéral du cadrage « le lieu », en pixels du monde (négatif : à gauche).
        /// Rien que la caméra : borné au décor réel, jamais sauvegardé.
        public int DecalageDuLieu { get; private set; }
        int cadrageDecalage;
        int cadrageExtension = -1;

        int ExtensionDeLaNoue => Vue != null && Vue.Noue != null ? Vue.Noue.Extension : 0;

        /// Le milieu du cadrage ordinaire du lieu : la largeur visée, ou l'alevin en portrait.
        int CentreDuLieu => Rendu?.Dimensions != null && Rendu.Dimensions.Rapproche ? Gabarits.X_DU_HEROS : Gabarits.LARGEUR_VISEE / 2;

        /// Le lieu se parcourt en largeur : cadrage « le lieu », sur une bande de la Noue élargie.
        /// Le creux du refuge, dès sa découverte, se parcourt aussi dans la Noue naturelle : l'arche
        /// entre dans le cadrage du lieu (#74, spec du refuge §6.5 et §6.6).
        bool Explorable(out BordsDuDecor bords)
        {
            bords = null;
            var extension = ExtensionDeLaNoue;
            if (Mode != ModeDeCadrage.Lieu || Vue == null || Vue.Paliers.Count == 0) return false;
            var bande = Mathf.Clamp(BandeObservee ?? Vue.Paliers.Count - 1, 0, Vue.Paliers.Count - 1);
            var versLeRefuge = Vue.Egares != PresenceDesEgares.Aucun && bande == HabitantsDuRefuge.Bande;
            if (extension <= 0 && !versLeRefuge) return false;
            if (!NoueElargie.EstDeLaNoue(Vue.Paliers[bande].Assise)) return false;
            bords = NoueElargie.Bords(extension);
            return true;
        }

        /// Peut-on aller voir plus loin de ce côté (`sens` &lt; 0 : à gauche) ?
        public bool PeutExplorer(int sens)
        {
            if (sens == 0 || Rendu?.Dimensions == null || !Explorable(out var bords)) return false;
            var d = Rendu.Dimensions;
            var ici = Cadrage.DecalageBorne(CentreDuLieu, d.Largeur, bords, DecalageDuLieu, d.Rapproche);
            return Cadrage.DecalageBorne(CentreDuLieu, d.Largeur, bords, ici + System.Math.Sign(sens), d.Rapproche) != ici;
        }

        /// Revenir au cadrage ordinaire du lieu, sans décalage.
        public void Recentrer() => DecalageDuLieu = 0;

        /// #124 : reprendre un décalage gardé ; le cadrage le reborne aux limites réelles du décor.
        public void PoserLeDecalage(int decalage) => DecalageDuLieu = decalage;

        /// Un pas d'exploration de ce côté, borné au décor.
        public void Explorer(int sens)
        {
            if (sens == 0 || Rendu?.Dimensions == null || !Explorable(out var bords)) return;
            var d = Rendu.Dimensions;
            DecalageDuLieu = Cadrage.DecalageBorne(CentreDuLieu, d.Largeur, bords,
                DecalageDuLieu + System.Math.Sign(sens) * Cadrage.PasLateral(d.Largeur), d.Rapproche);
        }

        void Cadrer()
        {
            if (!TailleDuCadre(out var largeur, out var hauteur)) return;
            var bandes = Vue != null ? Vue.Paliers.Count : 0;
            var roches = Vue != null ? Vue.Roches.Count : 0;
            // Une descente ramène au fond : on suit l'alevin, pas la visite.
            if (bandesConnues >= 0 && bandes > bandesConnues) BandeObservee = null;
            bandesConnues = bandes;
            var extension = ExtensionDeLaNoue;
            var dimensions = Mode == ModeDeCadrage.Ensemble ? Cadrage.DimensionsDEnsemble(largeur, hauteur, bandes, Cadrage.LargeurDEnsemble(extension))
                : Mode == ModeDeCadrage.Heros ? Cadrage.DimensionsDuHeros(largeur, hauteur)
                : Cadrage.Dimensions(largeur, hauteur);
            if (Rendu.Redimensionner(dimensions)) affichee = default;
            if (Rendu.Dimensions == null) return;
            // La largeur (#30) : le lieu se parcourt dans une Noue élargie ; l'ensemble la montre entière.
            BordsDuDecor bords = null;
            int? centre = null;
            var decalage = 0;
            if (Explorable(out var bordsDuLieu))
            {
                DecalageDuLieu = Cadrage.DecalageBorne(CentreDuLieu, Rendu.Dimensions.Largeur, bordsDuLieu, DecalageDuLieu, Rendu.Dimensions.Rapproche);
                bords = bordsDuLieu;
                decalage = Cadrage.DecalageBorne(CentreDuLieu, Rendu.Dimensions.Largeur, bordsDuLieu, DecalageDuLieu + decalageAuto, Rendu.Dimensions.Rapproche);
            }
            else if (Mode == ModeDeCadrage.Ensemble && extension > 0)
            {
                bords = NoueElargie.Bords(extension);
                centre = Cadrage.CentreDEnsemble(extension);
            }
            // #140 : la sortie de l'œuf sous l'arche du refuge se regarde. Au lieu, la caméra suit
            // l'œuf, puis l'alevin jusqu'à sa place, dans les bords du décor (la Noue de la vie
            // nouvelle n'est pas encore élargie), sans toucher au décalage choisi.
            if (Mode == ModeDeCadrage.Lieu && Heros?.XDeLaSortie is int xSortie)
            {
                bords ??= NoueElargie.Bords(extension);
                decalage = Cadrage.DecalageBorne(CentreDuLieu, Rendu.Dimensions.Largeur, bords, xSortie - CentreDuLieu, Rendu.Dimensions.Rapproche);
            }
            if (cadrageDe != Rendu.Dimensions || cadrageBandes != bandes || cadrageRoches != roches || cadrageObservee != BandeObservee
                || cadrageDecalage != decalage || cadrageExtension != extension)
            {
                cadrageObservee = BandeObservee;
                cadrageDecalage = decalage;
                cadrageExtension = extension;
                var hautAvant = Rendu.Champ != null && cadrageDe == Rendu.Dimensions ? Rendu.Champ.Haut : (int?)null;
                cadrageDe = Rendu.Dimensions;
                cadrageBandes = bandes;
                cadrageRoches = roches;
                // La roche est dessinée, mais n'a ni lumière ni nageur : seules les bandes
                // d'eau comptent pour ce qui s'allume.
                Rendu.Cadrer(bandes, bandes + roches, BandeObservee, bords, decalage, centre);
                // Une plongée (ticket #22) : la caméra part d'où elle était, et ce qui s'allume
                // couvre le chemin, de l'ancien champ au nouveau.
                reculDeLaCamera = Heros != null && Heros.ChuteDeLaPlongee > 0 && hautAvant.HasValue ? Mathf.Max(0, hautAvant.Value - Rendu.Champ.Haut) : 0;
                var champ = Rendu.Champ;
                if (reculDeLaCamera > 0) champ = champ with { Haut = champ.Haut + reculDeLaCamera, Hauteur = champ.Hauteur + reculDeLaCamera };
                (premiereVisible, derniereVisible) = Cadrage.BandesVisibles(champ, bandes);
                if (reculDeLaCamera > 0) Rendu.Decaler(reculDeLaCamera);
                Eclairage.Activer(premiereVisible, derniereVisible);
                Voile.Couvrir(Rendu.Champ);
            }
            if (Rendu.Texture != null && cadre != null && cadre.panel != null && affichee != (Rendu.Dimensions, largeur, hauteur)) Afficher(largeur, hauteur);
        }

        /// La taille de #scene en pixels d'écran. Le panneau couvre tout l'écran, quelle que
        /// soit son échelle : une fraction du panneau est une fraction de l'écran.
        bool TailleDuCadre(out int largeur, out int hauteur)
        {
            largeur = hauteur = 0;
            if (cadre == null || cadre.panel == null) TrouverLeCadre();
            if (tailleImposee.HasValue)
            {
                largeur = tailleImposee.Value.x;
                hauteur = tailleImposee.Value.y;
                return true;
            }
            if (cadre == null || cadre.panel == null) return false;
            var panneau = cadre.panel.visualTree.worldBound;
            var b = cadre.worldBound;
            if (!(panneau.width > 0f && b.width > 0f && b.height > 0f)) return false;
            var parUnite = Screen.width / panneau.width;
            largeur = Mathf.FloorToInt(b.width * parUnite);
            hauteur = Mathf.FloorToInt(b.height * parUnite);
            return true;
        }

        void TrouverLeCadre()
        {
            // Une recherche par demi-seconde : l'élément n'existe qu'après l'activation du
            // UIDocument, qui peut venir après la nôtre.
            if (Time.unscaledTime < prochaineRecherche) return;
            prochaineRecherche = Time.unscaledTime + 0.5f;
            if (document == null) document = FindAnyObjectByType<UIDocument>();
            var trouve = document != null && document.rootVisualElement != null
                ? document.rootVisualElement.Q<VisualElement>("scene")
                : null;
            // Un #scene reconstruit est un autre élément, sans fond : il faut le lui reposer.
            if (trouve != cadre) affichee = default;
            cadre = trouve;
        }

        /// La texture en fond de #scene, à sa taille exacte de k × texture : chaque pixel du
        /// dessin couvre k × k pixels d'écran. Centrée à un nombre ENTIER de pixels d'écran :
        /// `Center` pourrait tomber sur un demi-pixel et brouiller le pixel art.
        void Afficher(int largeurPx, int hauteurPx)
        {
            var d = Rendu.Dimensions;
            var parPixel = cadre.panel.visualTree.worldBound.width / Screen.width;
            cadre.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(Rendu.Texture));
            cadre.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(
                new Length(d.Largeur * d.Facteur * parPixel), new Length(d.Hauteur * d.Facteur * parPixel)));
            cadre.style.backgroundRepeat = new StyleBackgroundRepeat(new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat));
            var decalageX = (largeurPx - d.Largeur * d.Facteur) / 2;
            var decalageY = (hauteurPx - d.Hauteur * d.Facteur) / 2;
            cadre.style.backgroundPositionX = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Left, new Length(decalageX * parPixel)));
            cadre.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Top, new Length(decalageY * parPixel)));
            affichee = (d, largeurPx, hauteurPx);
        }
    }
}
