using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — le héros (spec DA §3) : son corps au stade de son niveau, et par-dessus une
    /// marque par assise traversée, dans l'ordre. Une marque peut teinter tout le corps et
    /// émettre une lumière. Quand le stade monte, il mue : un éclair et des écailles qui
    /// tombent. Il ne mue ni au chargement ni à la renaissance (`VueDeScene.EstUneMue`) :
    /// à la renaissance, il rentre dans son œuf et en ressort (le renouveau).
    /// </summary>
    public sealed class HerosEnPixels
    {
        const int ECLATS = 8;
        const float DUREE_DE_L_ECLAIR = 0.4f;
        const float DUREE_DES_ECLATS = 0.8f;
        const float INTENSITE_DE_L_ECLAIR = 3f;

        /// Le renouveau (bible v0.4, d'après da-1 ; Codex, acte III), joué à chaque renaissance, jamais au
        /// chargement : l'œuf tremble, se fend, éclate ; la larve nage ; l'alevin paraît.
        public enum PhaseDuRenouveau { Oeuf, OeufFendu, Larve, Finie }
        public const float FIN_DE_L_OEUF = 1.2f;
        public const float ECLATEMENT = 1.7f;
        public const float DUREE_DU_RENOUVEAU = 3.1f;

        public static PhaseDuRenouveau PhaseA(float age) =>
            age < FIN_DE_L_OEUF ? PhaseDuRenouveau.Oeuf
            : age < ECLATEMENT ? PhaseDuRenouveau.OeufFendu
            : age < DUREE_DU_RENOUVEAU ? PhaseDuRenouveau.Larve
            : PhaseDuRenouveau.Finie;

        sealed class Eclat
        {
            public SpriteRenderer Rendu;
            public Vector2Int Depart;
            public int Sens;
        }

        readonly Transform racine;
        readonly CatalogueDArt catalogue;
        readonly List<SpriteRenderer> marques = new List<SpriteRenderer>();
        readonly List<Light2D> lueurs = new List<Light2D>();
        readonly List<Eclat> eclats = new List<Eclat>();
        readonly List<SpriteRenderer> eveil = new List<SpriteRenderer>();
        /// Ce que son corps montre de ses achats (#63) : ventre, croissance, fils et breloques.
        readonly List<SpriteRenderer> ameliorations = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> etoiles = new List<SpriteRenderer>();
        SpriteRenderer corps;
        SpriteRenderer rubans;
        SpriteRenderer renouveau;
        bool renouveauPendant;
        double debutDuRenouveau = -10.0;
        bool larveSortie;
        /// #140 : la sortie de l'œuf se joue sous l'arche du refuge bâti (décidé à la renaissance).
        bool sousLArche;
        /// La durée du trajet de l'alevin de l'arche à sa place, décidée au début de la séquence
        /// (0 hors de l'arche ou en mouvement réduit : la séquence finit avec ses images).
        double trajetDeLaSortie;
        bool premiereSortieAuRefuge;
        /// Le jeu de la séquence décidé à son début : le mouvement réduit ne change pas en route.
        bool sortieReduite;
        bool sortieDeLOeuf;
        bool passerDemande;
        Light2D eclair;
        Light2D sienne;
        bool muePendante;
        double debutDeLaMue = -10.0;
        int stade;
        int x, y;

        /// Son milieu, en pixels de la scène : d'où part l'onde d'un toucher (ticket #21).
        public PointDeNage? PositionLibre { get; set; }
        public bool VersLaDroite { get; set; } = true;

        public void EclairerLaBande(int bande)
        {
            if (sienne == null) return;
            sienne.intensity = (float)RegistreDArt.IntensiteDuHeros(RegistreDArt.LumiereDuPalier(bande));
            sienne.enabled = sienne.intensity > 0;
        }

        public Pixel Centre
        {
            get
            {
                if (PositionLibre.HasValue && !EnRenouveau && !EnPlongee(Time.timeAsDouble))
                    return new Pixel((int)PositionLibre.Value.X, (int)PositionLibre.Value.Y);
                var c = Gabarits.CadreDuCorps(stade);
                return new Pixel(x + c.Largeur / 2, y + c.Hauteur / 2);
            }
        }

        public int? StadeAffiche { get; private set; }
        /// La bande où il vit à l'écran, et les plongées jouées (ticket #22).
        public int? BandeAffichee { get; private set; }
        public int PlongeesJouees { get; private set; }
        /// Le mouvement réduit du joueur : il se pose d'emblée dans le creux, sans plongée ni
        /// caméra qui suit ; le fond s'ouvre toujours, et rien n'est ni dépensé ni retenu de plus.
        public System.Func<bool> MouvementReduit { get; set; }
        int chuteDeLaPlongee;
        bool plongeePendante;
        double debutDeLaPlongee = double.NegativeInfinity;

        /// Combien de pixels au-dessus de sa place il est encore : la caméra le suit.
        public int DecalageDePlongee(double horloge) => Plongee.Decalage(horloge - debutDeLaPlongee, chuteDeLaPlongee);
        /// La chute de la plongée en cours (0 sans plongée).
        public int ChuteDeLaPlongee => chuteDeLaPlongee;
        public bool EnPlongee(double horloge) => chuteDeLaPlongee > 0 && horloge - debutDeLaPlongee < Plongee.DUREE;
        public int MuesJouees { get; private set; }
        public int? RenaissancesAffichees { get; private set; }
        public int RenouveauxJoues { get; private set; }
        /// Pendant le renouveau, l'œuf puis la larve tiennent sa place : son corps, ses marques
        /// et son éveil sont cachés.
        public bool EnRenouveau { get; private set; }
        public int NombreDeMarques => marques.Count;
        /// Son éveil (bible v0.4) : 0 à 4, porté par ses renaissances.
        public int Eveil { get; private set; }
        public int NombreDEtoiles => etoiles.Count;
        /// Les calques d'éveil posés : runes, rubans, anneau, aura (les étoiles à part).
        public int NombreDeCalquesDEveil => eveil.Count;

        /// Les calques du corps posés (#63), pour les tests.
        public int NombreDeCalquesDuCorps => ameliorations.Count;
        public bool EclairAllume => eclair != null && eclair.enabled;
        /// L'intensité de sa lumière propre ; 0 si elle est éteinte (près du jour).
        public float IntensiteDeSaLumiere => sienne != null && sienne.enabled ? sienne.intensity : 0f;

        public HerosEnPixels(Transform parent, CatalogueDArt catalogue)
        {
            racine = new GameObject("Heros").transform;
            racine.SetParent(parent, false);
            this.catalogue = catalogue;
        }

        public void Dessiner(VueDeScene vue)
        {
            var heros = vue.Heros;
            if (VueDeScene.EstUneMue(StadeAffiche, heros.Stade))
            {
                MuesJouees += 1;
                muePendante = true;
            }
            StadeAffiche = heros.Stade;
            if (RenaissancesAffichees.HasValue && heros.Renaissances > RenaissancesAffichees.Value)
            {
                RenouveauxJoues += 1;
                renouveauPendant = true;
                EnRenouveau = true;
                passerDemande = false;
                // #140 : au refuge bâti, et sa cavité ouverte, l'œuf est posé sous l'arche.
                sousLArche = vue.RefugeRealise && vue.Paliers.Count > RegistreDArt.CAVITE_DU_REFUGE.Bande;
                premiereSortieAuRefuge = vue.PremiereSortieAuRefuge;
            }
            RenaissancesAffichees = heros.Renaissances;
            stade = heros.Stade;

            foreach (var m in marques) if (m != null) Object.Destroy(m.gameObject);
            marques.Clear();
            foreach (var l in lueurs) if (l != null) Object.Destroy(l.gameObject);
            lueurs.Clear();
            if (corps == null) corps = Briques.Poser(racine, "Corps", null, 0, 0, OrdreDeRendu.CORPS);

            // Dans la bande la plus basse, centré verticalement : c'est là qu'il vit.
            var cadre = Gabarits.CadreDuCorps(stade);
            var bandeDuBas = Mathf.Max(0, vue.Paliers.Count - 1);
            // Une bande de plus pendant qu'on regarde : il y plonge (ticket #22). Pas au
            // chargement (aucune bande affichée), pas en renaissant (le nombre baisse).
            if (BandeAffichee.HasValue && bandeDuBas > BandeAffichee.Value && !EnRenouveau && !PositionLibre.HasValue && !(MouvementReduit?.Invoke() ?? false))
            {
                chuteDeLaPlongee = (bandeDuBas - BandeAffichee.Value) * Gabarits.HAUTEUR_DE_BANDE;
                plongeePendante = true;
                PlongeesJouees += 1;
            }
            else if (BandeAffichee.HasValue && bandeDuBas < BandeAffichee.Value) chuteDeLaPlongee = 0;
            BandeAffichee = bandeDuBas;
            // #140 : la sortie sous l'arche n'a de sens que s'il vit près du refuge ; si les galeries
            // rouvertes l'emmènent plus bas, la caméra le suit : la séquence revient à sa place.
            if (sousLArche && bandeDuBas - RegistreDArt.CAVITE_DU_REFUGE.Bande > ECART_DE_BANDES_SOUS_L_ARCHE) sousLArche = false;
            x = Gabarits.X_DU_HEROS - cadre.Largeur / 2;
            y = -(bandeDuBas + 1) * Gabarits.HAUTEUR_DE_BANDE + (Gabarits.HAUTEUR_DE_BANDE - cadre.Hauteur) / 2;

            PoserSaLumiere(vue, bandeDuBas, cadre);

            var rang = 0;
            foreach (var assise in heros.Couches ?? new string[0])
            {
                var art = RegistreDArt.MarqueDe(assise);
                if (art != null)
                {
                    var sprite = catalogue != null ? catalogue.MarqueDe(assise, stade) : null;
                    if (sprite != null) marques.Add(Briques.Poser(racine, "Marque " + assise, sprite, 0, 0, OrdreDeRendu.MARQUES + rang));
                    if (art.Lumiere != null) lueurs.Add(Lueur(assise, art));
                }
                rang += 1;
            }
            corps.color = TeinteDuCorps(heros.Couches);
            PoserSonCorps(heros.Corps, corps.color);
            PoserSonEveil(heros.Renaissances);
            if (EnRenouveau) Montrer(false);
        }

        /// La teinte que ses marques posent sur tout son corps : la scène et sa fiche (ticket
        /// #20) la lisent ici, pour qu'on y voie le même poisson.
        public static Color TeinteDuCorps(IEnumerable<string> couches)
        {
            var teinte = Color.white;
            foreach (var assise in couches ?? new string[0])
            {
                var art = RegistreDArt.MarqueDe(assise);
                if (art != null && art.Teinte.HasValue) teinte *= Briques.Couleur(art.Teinte.Value);
            }
            return teinte;
        }

        /// Son corps, ses marques et son éveil : cachés pendant le renouveau.
        void Montrer(bool visible)
        {
            if (corps != null) corps.enabled = visible;
            foreach (var m in marques) if (m != null) m.enabled = visible;
            foreach (var a in ameliorations) if (a != null) a.enabled = visible;
            foreach (var r in eveil) if (r != null) r.enabled = visible;
            foreach (var e in etoiles) if (e != null) e.enabled = visible;
        }

        /// Au plus une bande entre la cavité du refuge et la sienne : l'arche reste dans le champ.
        public const int ECART_DE_BANDES_SOUS_L_ARCHE = 1;

        /// La sortie de l'œuf joue-t-elle sous l'arche ? Pour les tests.
        public bool SousLArche => EnRenouveau && sousLArche;

        /// #140 : où la caméra doit regarder pendant la sortie sous l'arche (le milieu de l'œuf, puis
        /// de l'alevin qui nage jusqu'à sa place), en pixels de la scène ; null sinon.
        public int? XDeLaSortie { get; private set; }

        /// #140 : un toucher passe la sortie de l'œuf ; l'alevin est aussitôt à sa place.
        public void PasserLeRenouveau()
        {
            if (EnRenouveau) passerDemande = true;
        }

        /// <summary>
        /// Au refuge, d'où part la toile de la sortie (en pixels de la scène, relatif à sa place) :
        /// l'œuf posé au milieu du seuil de l'arche. Hors du refuge, à sa place : la toile centrée
        /// sur son corps.
        /// </summary>
        Vector2Int DecalageSousLArche()
        {
            if (!sousLArche) return Vector2Int.zero;
            var seuil = NoueElargie.MesureDeLArcheTenue.Seuil;
            var c = Gabarits.CadreDuCorps(stade);
            var baseX = x + (c.Largeur - SortieDeLOeuf.LARGEUR) / 2;
            var baseY = y + (c.Hauteur - SortieDeLOeuf.HAUTEUR) / 2;
            return new Vector2Int(seuil.X - SortieDeLOeuf.LARGEUR / 2 - baseX, seuil.Y - SortieDeLOeuf.BAS_DE_L_OEUF - baseY);
        }

        /// Le décalage de son corps pendant qu'il nage de l'arche à sa place.
        Vector2Int DecalageDuReveil(double horloge)
        {
            if (!EnRenouveau || !sortieDeLOeuf || !sousLArche || renouveauPendant) return Vector2Int.zero;
            // Pendant les images de l'œuf, c'est la toile qui est sous l'arche, pas lui.
            if (SortieDeLOeuf.ImageA(horloge - debutDuRenouveau, sortieReduite) >= 0) return Vector2Int.zero;
            var reste = 1 - SortieDeLOeuf.PartDuChemin(horloge - debutDuRenouveau, sortieReduite, trajetDeLaSortie);
            var d = DecalageSousLArche();
            return new Vector2Int(Mathf.RoundToInt((float)(d.x * reste)), Mathf.RoundToInt((float)(d.y * reste)));
        }

        void AnimerLeRenouveau(double horloge)
        {
            if (renouveauPendant)
            {
                renouveauPendant = false;
                debutDuRenouveau = horloge;
                larveSortie = false;
                if (renouveau == null) renouveau = Briques.Poser(racine, "Renouveau", null, 0, 0, OrdreDeRendu.CORPS);
                sortieReduite = MouvementReduit?.Invoke() ?? false;
                sortieDeLOeuf = catalogue != null && catalogue.SortieComplete(sortieReduite);
                trajetDeLaSortie = sousLArche ? SortieDeLOeuf.DureeDuTrajet(premiereSortieAuRefuge, sortieReduite) : 0;
            }
            if (!EnRenouveau) return;
            if (passerDemande)
            {
                passerDemande = false;
                debutDuRenouveau = double.NegativeInfinity;
            }
            if (sortieDeLOeuf)
            {
                AnimerLaSortieDeLOeuf(horloge);
                return;
            }
            var age = (float)(horloge - debutDuRenouveau);
            var phase = PhaseA(age);
            if (phase == PhaseDuRenouveau.Finie)
            {
                EnRenouveau = false;
                renouveau.enabled = false;
                Montrer(true);
                // L'alevin paraît dans un éclair, sans écailles.
                Eclater(horloge, false);
                return;
            }
            Montrer(false);
            if (phase == PhaseDuRenouveau.Larve && !larveSortie)
            {
                larveSortie = true;
                Eclater(horloge, true); // la coquille éclate
            }
            Sprite sprite;
            var dx = 0;
            switch (phase)
            {
                case PhaseDuRenouveau.Oeuf:
                    sprite = catalogue != null ? catalogue.Oeuf : null;
                    // Il tremble d'un pixel, de plus en plus souvent.
                    if (age > 0.5f) dx = (int)(age * 6) % 2;
                    break;
                case PhaseDuRenouveau.OeufFendu:
                    sprite = catalogue != null ? catalogue.OeufFendu : null;
                    dx = (int)(age * 12) % 2;
                    break;
                default:
                    var larves = catalogue != null ? catalogue.Larve : null;
                    sprite = larves != null && larves.Length > 0 ? larves[(int)(age * 6) % larves.Length] : null;
                    // Elle nage de quatre pixels vers l'avant.
                    dx = Mathf.RoundToInt(4f * (age - ECLATEMENT) / (DUREE_DU_RENOUVEAU - ECLATEMENT)) - 4;
                    break;
            }
            renouveau.enabled = sprite != null;
            renouveau.sprite = sprite;
            if (sprite == null) return;
            var c = Gabarits.CadreDuCorps(stade);
            var w = Mathf.RoundToInt(sprite.rect.width);
            var h = Mathf.RoundToInt(sprite.rect.height);
            renouveau.transform.localPosition = new Vector3((c.Largeur - w) / 2 + dx, (c.Hauteur - h) / 2, 0f);
        }

        /// #140 : la séquence validée, image par image ; le vrai corps dès qu'il paraît.
        void AnimerLaSortieDeLOeuf(double horloge)
        {
            var age = horloge - debutDuRenouveau;
            if (SortieDeLOeuf.EstFinie(age, sortieReduite, trajetDeLaSortie))
            {
                EnRenouveau = false;
                renouveau.enabled = false;
                Montrer(true);
                return;
            }
            var image = SortieDeLOeuf.ImageA(age, sortieReduite);
            if (image < 0)
            {
                renouveau.enabled = false;
                Montrer(true);
                return;
            }
            Montrer(false);
            var sprite = (sortieReduite ? catalogue.SortieReduite : catalogue.Sortie)[image];
            renouveau.enabled = true;
            renouveau.sprite = sprite;
            var c = Gabarits.CadreDuCorps(stade);
            var d = DecalageSousLArche();
            renouveau.transform.localPosition = new Vector3(
                (c.Largeur - SortieDeLOeuf.LARGEUR) / 2 + d.x, (c.Hauteur - SortieDeLOeuf.HAUTEUR) / 2 + d.y, 0f);
        }

        /// <summary>
        /// Ce que son corps montre de ses achats (#63, phase A) : le ventre réchauffé et les
        /// détails de croissance, teintés comme le corps, sous ses marques ; les fils des
        /// pendeloques, et la breloque de chaque relique tenue, de la couleur de son lieu. Les
        /// calques sont posés en avant de la queue : ils ne bougent pas pendant la nage. Les
        /// fils dépassent sous le ventre : leur image a quatre pixels de plus, en bas.
        /// </summary>
        void PoserSonCorps(VueDuCorps vue, Color teinte)
        {
            foreach (var a in ameliorations) if (a != null) Object.Destroy(a.gameObject);
            ameliorations.Clear();
            var art = catalogue != null ? catalogue.AmeliorationsDe(stade) : null;
            if (vue == null || art == null) return;
            const int SOUS_LE_VENTRE = -4;
            void PoserUnCalque(string nom, Sprite sprite, int y, int ordre, Color couleur)
            {
                if (sprite == null) return;
                var rendu = Briques.Poser(racine, nom, sprite, 0, y, ordre);
                rendu.color = couleur;
                ameliorations.Add(rendu);
            }
            if (vue.Ventre > 0) PoserUnCalque("Ventre", Au(art.Ventre, vue.Ventre - 1), 0, OrdreDeRendu.VENTRE, teinte);
            if (vue.Croissance > 0) PoserUnCalque("Croissance", Au(art.Croissance, vue.Croissance - 1), 0, OrdreDeRendu.CROISSANCE, teinte);
            for (var e = 0; e < vue.Emplacements; e++)
            {
                PoserUnCalque("Fil " + e, Au(art.Fils, e), SOUS_LE_VENTRE, OrdreDeRendu.PENDELOQUES, Color.white);
                if (vue.Breloques != null && e < vue.Breloques.Count)
                    PoserUnCalque("Breloque " + e, Au(art.Breloques, e), SOUS_LE_VENTRE, OrdreDeRendu.PENDELOQUES + 1,
                        Briques.Couleur(CorpsDeLAlevin.CouleurDeLaBreloque(vue.Breloques[e])));
            }
        }

        static Sprite Au(Sprite[] images, int i) => images != null && i >= 0 && i < images.Length ? images[i] : null;

        /// Son éveil (bible v0.4, d'après da-3) : I les runes sur lui ; II les rubans du voile
        /// qui sortent de sa queue ; III l'anneau et les étoiles qui y tournent ; IV l'aura. Les
        /// calques débordent du corps d'une marge : ils se posent à (-marge, -marge).
        void PoserSonEveil(int renaissances)
        {
            foreach (var r in eveil) if (r != null) Object.Destroy(r.gameObject);
            eveil.Clear();
            foreach (var e in etoiles) if (e != null) Object.Destroy(e.gameObject);
            etoiles.Clear();
            rubans = null;
            Eveil = Gabarits.EveilDe(renaissances);
            var art = catalogue != null ? catalogue.EveilDe(stade) : null;
            if (art == null) return;
            var m = Gabarits.MARGES_D_EVEIL[stade];
            if (Eveil >= 1 && art.Runes != null) eveil.Add(Briques.Poser(racine, "Runes", art.Runes, 0, 0, OrdreDeRendu.RUNES));
            if (Eveil >= 2)
            {
                rubans = Briques.Poser(racine, "Rubans", art.Voile.Length > 0 ? art.Voile[0] : null, -m, -m, OrdreDeRendu.RUBANS);
                eveil.Add(rubans);
            }
            if (Eveil >= 3 && art.Anneau != null) eveil.Add(Briques.Poser(racine, "Anneau", art.Anneau, -m, -m, OrdreDeRendu.ANNEAU));
            if (Eveil >= 4 && art.Aura != null) eveil.Add(Briques.Poser(racine, "Aura", art.Aura, -m, -m, OrdreDeRendu.AURA));
            for (var i = 0; i < Gabarits.EtoilesDe(renaissances); i++)
                etoiles.Add(Briques.Poser(racine, "Etoile", catalogue.Etoile, 0, 0, OrdreDeRendu.ETOILES));
            // Son halo s'élargit d'un cran par éveil.
            if (sienne != null) sienne.pointLightOuterRadius = Gabarits.CadreDuCorps(stade).Largeur * (1.5f + 0.25f * Eveil);
        }

        /// Les rubans ondulent (deux images) ; les étoiles tournent sur l'anneau, toujours au
        /// pixel entier.
        void AnimerLEveil(float secondes)
        {
            if (rubans != null)
            {
                var art = catalogue.EveilDe(stade);
                if (art != null && art.Voile.Length > 1) rubans.sprite = art.Voile[(int)(secondes * 3) % 2];
            }
            if (etoiles.Count == 0) return;
            var c = Gabarits.CadreDuCorps(stade);
            var m = Gabarits.MARGES_D_EVEIL[stade];
            var demi = Gabarits.COTE_D_ETOILE / 2;
            float cx = c.Largeur / 2f, cy = c.Hauteur / 2f;
            float rx = c.Largeur / 2f + m - 2, ry = c.Hauteur / 2f + m - 2;
            for (var i = 0; i < etoiles.Count; i++)
            {
                var a = secondes * 0.6f + i * Mathf.PI * 2f / etoiles.Count;
                etoiles[i].transform.localPosition = new Vector3(
                    Mathf.RoundToInt(cx + rx * Mathf.Cos(a)) - demi, Mathf.RoundToInt(cy + ry * Mathf.Sin(a)) - demi, 0f);
            }
        }

        /// Sa lumière propre : elle comble ce qui manque à sa bande pour qu'il reste d'or. Pleine
        /// sur tout le corps, elle déborde un peu sur l'eau autour de lui — un halo chaud, plus
        /// visible à mesure que la mare s'assombrit.
        void PoserSaLumiere(VueDeScene vue, int bandeDuBas, Cadre cadre)
        {
            if (sienne == null)
            {
                var go = new GameObject("Sa lumiere");
                go.transform.SetParent(racine, false);
                sienne = go.AddComponent<Light2D>();
                sienne.lightType = Light2D.LightType.Point;
                sienne.color = Briques.Couleur(RegistreDArt.LUMIERE_DU_HEROS);
            }
            var lumiereDeSaBande = vue.Paliers.Count > 0 ? RegistreDArt.LumiereDuPalier(vue.Paliers[bandeDuBas].Index) : 1.0;
            sienne.intensity = (float)RegistreDArt.IntensiteDuHeros(lumiereDeSaBande);
            sienne.enabled = sienne.intensity > 0f;
            sienne.transform.localPosition = new Vector3(cadre.Largeur / 2f, cadre.Hauteur / 2f, 0f);
            sienne.pointLightInnerRadius = cadre.Largeur * 0.8f;
            sienne.pointLightOuterRadius = cadre.Largeur * (1.5f + 0.25f * Eveil);
        }

        Light2D Lueur(string assise, MarqueDArt art)
        {
            var a = Gabarits.Ancrage(stade, art.Ancrage);
            var go = new GameObject("Lueur " + assise);
            go.transform.SetParent(racine, false);
            go.transform.localPosition = new Vector3(a.X + 0.5f, a.Y + 0.5f, 0f);
            var lueur = go.AddComponent<Light2D>();
            lueur.lightType = Light2D.LightType.Point;
            lueur.color = Briques.Couleur(art.Lumiere.Couleur);
            lueur.intensity = (float)art.Lumiere.Intensite;
            lueur.pointLightOuterRadius = art.Lumiere.Rayon;
            return lueur;
        }

        /// Un toucher sur la mare : il sursaute de deux pixels, un quart de seconde (ticket #18).
        /// Le premier de la séance (ticket #20), il s'allume en plus d'un éclair, sans
        /// écailles, et bondit plus haut : c'est à lui que le doigt a parlé. Une séance qui
        /// reprend une sauvegarde le rejoue, pour qu'on le retrouve parmi les vairons.
        public void Sursauter(double horloge)
        {
            // #140 : pendant la sortie de l'œuf, le toucher la passe.
            if (EnRenouveau) PasserLeRenouveau();
            debutDuSursaut = horloge;
            premierSursaut = false;
            if (PremierToucherRecu || corps == null || EnRenouveau) return;
            PremierToucherRecu = true;
            premierSursaut = true;
            Eclater(horloge, false);
        }

        /// Le premier toucher de la séance a eu sa réponse : l'éclair et le grand bond.
        public bool PremierToucherRecu { get; private set; }
        /// La hauteur du sursaut à cet instant, en pixels (0 au repos).
        public int SursautA(double horloge)
        {
            var age = horloge - debutDuSursaut;
            if (premierSursaut) return age < DUREE_DU_PREMIER_SURSAUT_S ? HAUTEUR_DU_PREMIER_SURSAUT_PX : 0;
            return age < DUREE_DU_SURSAUT_S ? HAUTEUR_DU_SURSAUT_PX : 0;
        }

        const double DUREE_DU_SURSAUT_S = 0.25;
        const int HAUTEUR_DU_SURSAUT_PX = 2;
        const double DUREE_DU_PREMIER_SURSAUT_S = 0.4;
        const int HAUTEUR_DU_PREMIER_SURSAUT_PX = 4;
        double debutDuSursaut = double.NegativeInfinity;
        bool premierSursaut;

        public void Animer(double horloge)
        {
            if (corps == null) return;
            // Le calcul d'image et de respiration reste en float, mais sur une valeur bornée :
            // un float brut perd sa précision après des heures de jeu.
            var secondes = (float)(horloge % 3600.0);
            var image = (int)(secondes * 6) % Gabarits.IMAGES_DE_NAGE;
            corps.sprite = catalogue != null ? catalogue.CorpsDe(stade, image) : null;
            // Il respire d'un pixel, sur 2,2 s : jamais d'un demi-pixel.
            var monte = Mathf.Repeat(secondes, 2.2f) < 1.1f ? 1 : 0;
            var sursaut = SursautA(horloge);
            if (plongeePendante)
            {
                plongeePendante = false;
                debutDeLaPlongee = horloge;
            }
            var plongee = DecalageDePlongee(horloge);
            if (plongee == 0 && chuteDeLaPlongee > 0 && horloge - debutDeLaPlongee >= Plongee.DUREE) chuteDeLaPlongee = 0;
            var reveil = DecalageDuReveil(horloge);
            XDeLaSortie = SousLArche && sortieDeLOeuf
                ? x + Gabarits.CadreDuCorps(stade).Largeur / 2 + (SortieDeLOeuf.ImageA(horloge - debutDuRenouveau, sortieReduite) >= 0 ? DecalageSousLArche().x : reveil.x)
                : (int?)null;
            if (PositionLibre.HasValue && !EnRenouveau && plongee == 0)
            {
                var libre = PositionLibre.Value;
                var taille = Gabarits.CadreDuCorps(stade);
                racine.localScale = new Vector3(VersLaDroite ? 1 : -1, 1, 1);
                racine.localPosition = new Vector3(Mathf.RoundToInt((float)libre.X) + (VersLaDroite ? -taille.Largeur / 2 : taille.Largeur / 2),
                    Mathf.RoundToInt((float)libre.Y) - taille.Hauteur / 2 + ((MouvementReduit?.Invoke() ?? false) ? 0 : monte), 0f);
            }
            else
            {
                racine.localScale = Vector3.one;
                racine.localPosition = new Vector3(x + reveil.x, y + monte + sursaut + plongee + reveil.y, 0f);
            }
            AnimerLEveil(secondes);
            AnimerLeRenouveau(horloge);
            AnimerLaMue(horloge);
        }

        // La mue se date sur l'horloge entière (double) : le retour à zéro de la valeur bornée
        // ne doit pas fausser son âge.
        void AnimerLaMue(double secondes)
        {
            if (muePendante)
            {
                muePendante = false;
                Eclater(secondes, true);
            }
            AnimerLEclair(secondes);
        }

        /// Un éclair blanc sur lui ; avec des éclats, des écailles (ou des bouts de coquille) qui
        /// tombent. La mue, l'œuf qui éclate et l'alevin qui paraît le partagent.
        void Eclater(double secondes, bool avecDesEclats)
        {
            debutDeLaMue = secondes;
            var cadre = Gabarits.CadreDuCorps(stade);
            if (eclair == null)
            {
                var go = new GameObject("Eclair");
                go.transform.SetParent(racine, false);
                eclair = go.AddComponent<Light2D>();
                eclair.lightType = Light2D.LightType.Point;
                eclair.color = Color.white;
            }
            eclair.enabled = true;
            eclair.transform.localPosition = new Vector3(cadre.Largeur / 2f, cadre.Hauteur / 2f, 0f);
            eclair.pointLightOuterRadius = cadre.Largeur;
            foreach (var e in eclats) if (e.Rendu != null) Object.Destroy(e.Rendu.gameObject);
            eclats.Clear();
            for (var i = 0; avecDesEclats && i < ECLATS; i++)
            {
                // Des écailles réparties sur le dos, sans hasard : (7i + 3) mod largeur.
                var depart = new Vector2Int((i * 7 + 3) % cadre.Largeur, cadre.Hauteur / 2 + (i * 5) % (cadre.Hauteur / 2));
                var rendu = Briques.Poser(racine, "Eclat", catalogue != null ? catalogue.Eclat : null, depart.x, depart.y, OrdreDeRendu.PARTICULES);
                eclats.Add(new Eclat { Rendu = rendu, Depart = depart, Sens = i % 2 == 0 ? -1 : 1 });
            }
        }

        void AnimerLEclair(double secondes)
        {
            var age = (float)(secondes - debutDeLaMue);
            // L'éclair éteint ne coûte plus rien au rendu ; le prochain réveille la lumière.
            if (eclair != null) eclair.enabled = age < DUREE_DE_L_ECLAIR;
            if (eclair != null) eclair.intensity = Mathf.Max(0f, INTENSITE_DE_L_ECLAIR * (1f - age / DUREE_DE_L_ECLAIR));
            for (var i = eclats.Count - 1; i >= 0; i--)
            {
                var e = eclats[i];
                if (e.Rendu == null) { eclats.RemoveAt(i); continue; }
                if (age > DUREE_DES_ECLATS)
                {
                    Object.Destroy(e.Rendu.gameObject);
                    eclats.RemoveAt(i);
                    continue;
                }
                var t = age / DUREE_DES_ECLATS;
                e.Rendu.transform.localPosition = new Vector3(e.Depart.x + e.Sens * Mathf.RoundToInt(t * 4), e.Depart.y - Mathf.RoundToInt(t * 14), 0f);
                e.Rendu.color = new Color(1f, 1f, 1f, 1f - t);
            }
        }
    }
}
