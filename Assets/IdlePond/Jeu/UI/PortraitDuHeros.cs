using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using UnityEngine;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le portrait de la fiche du héros (tickets #20, revue Alevin) : la même apparence que dans
    /// la mare — le corps du stade, ses marques et son éveil (runes, voile, anneau, étoiles, aura) — posée
    /// sur une seule toile de pixels, pour que chaque calque tombe là où la scène le met. Il nage
    /// (les quatre images de la nage, le voile qui ondule) sauf en mouvement réduit.
    ///
    /// Pur pour sa géométrie (`Disposition`, `Echelle`) ; la toile se refait seulement quand le
    /// stade, les marques, l'éveil ou le catalogue changent.
    /// </summary>
    public sealed class PortraitDuHeros
    {
        /// La toile et où s'y pose le corps : avec le voile, l'anneau ou l'aura (éveil II et
        /// plus), la toile déborde du corps de la marge d'éveil, comme dans la scène ; sinon elle
        /// est le corps seul, pour qu'il reste grand dans la vignette.
        public static (Scene.Cadre Toile, int Decalage) Disposition(int stade, int eveil) =>
            eveil >= 2
                ? (Scene.Gabarits.CadreDEveil(stade), Scene.Gabarits.MARGES_D_EVEIL[stade])
                : (Scene.Gabarits.CadreDuCorps(stade), 0);

        /// L'échelle qui fait tenir la toile dans la place donnée, sans la déformer.
        public static float Echelle(float largeur, float hauteur, Scene.Cadre toile) =>
            toile.Largeur <= 0 || toile.Hauteur <= 0 || largeur <= 0 || hauteur <= 0
                ? 0f
                : Mathf.Min(largeur / toile.Largeur, hauteur / toile.Hauteur);

        public const long PAS_DE_NAGE_MS = 1000 / 6;

        /// Où se pose l'étoile `i` sur `n` à l'instant `secondes`, en pixels de la toile d'éveil :
        /// la même ellipse et la même vitesse que dans la mare (`HerosEnPixels.AnimerLEveil`),
        /// décalées de la marge d'éveil. Toujours au pixel entier, toujours dans la toile.
        public static (int X, int Y) PositionDEtoile(int stade, int i, int n, float secondes)
        {
            var c = Scene.Gabarits.CadreDuCorps(stade);
            var m = Scene.Gabarits.MARGES_D_EVEIL[stade];
            var demi = Scene.Gabarits.COTE_D_ETOILE / 2;
            float cx = c.Largeur / 2f, cy = c.Hauteur / 2f;
            // L'anneau passe à `demi + 1` px du bord : une étoile (7 px) ne déborde jamais la toile.
            float rx = c.Largeur / 2f + m - (demi + 1), ry = c.Hauteur / 2f + m - (demi + 1);
            var a = secondes * 0.6f + i * Mathf.PI * 2f / Mathf.Max(1, n);
            return (Mathf.RoundToInt(cx + rx * Mathf.Cos(a)) - demi + m, Mathf.RoundToInt(cy + ry * Mathf.Sin(a)) - demi + m);
        }

        readonly VisualElement racine;
        readonly VisualElement toile;
        readonly Func<Scene.CatalogueDArt> catalogue;
        readonly Func<bool> mouvementReduit;
        readonly List<(VisualElement Element, int X, int Y, int L, int H)> calques = new List<(VisualElement, int, int, int, int)>();
        readonly List<VisualElement> etoiles = new List<VisualElement>();
        readonly List<(VisualElement Element, LectureDesMarques.Marque Marque, int Rang)> points =
            new List<(VisualElement, LectureDesMarques.Marque, int)>();
        readonly Action<string> surMarque;
        string marqueChoisie;
        float secondes;
        VisualElement corps;
        VisualElement voile;
        string pose;
        int stade;
        int marge;
        Scene.Cadre cadre;
        int image;

        /// Le portrait est-il dessiné ? Sans catalogue (un test d'interface seul), non.
        public bool Dessine { get; private set; }

        /// Le côté (en pixels d'écran) d'un point de marque : assez grand pour un doigt, discret
        /// par son dessin (un anneau clair, pas un bouton plein).
        public const float COTE_DE_POINT = 28f;

        /// Les points de marque, un par marque acquise, dans l'ordre des lieux : rien pour une
        /// marque pas encore gagnée. Ils n'existent que lorsque le portrait est dessiné.
        public IReadOnlyList<VisualElement> Points => points.Select(p => p.Element).ToList();

        /// Où tombe, en pixels de la toile, le centre du point d'une marque : le pixel d'ancrage
        /// du corps du stade (origine en bas à gauche dans le sprite, en haut à gauche dans la
        /// toile), décalé de la marge d'éveil. Les marques qui partagent un ancrage s'écartent
        /// d'un `rang` de points vers l'avant, pour ne pas se recouvrir.
        public static (float X, float Y) CentreDePoint(int stade, int decalage, Scene.AncrageId ancrage, int rang, float echelle)
        {
            var c = Scene.Gabarits.CadreDuCorps(stade);
            var a = Scene.Gabarits.Ancrage(stade, ancrage);
            var x = (decalage + a.X + 0.5f) * echelle + rang * (COTE_DE_POINT + 2f);
            var y = (decalage + c.Hauteur - a.Y - 0.5f) * echelle;
            return (x, y);
        }

        public PortraitDuHeros(VisualElement racine, Func<Scene.CatalogueDArt> catalogue, Func<bool> mouvementReduit,
            Action<string> surMarque = null)
        {
            this.surMarque = surMarque;
            this.racine = racine;
            this.catalogue = catalogue;
            this.mouvementReduit = mouvementReduit;
            toile = Elements.Conteneur("portrait-toile", "portrait-toile");
            toile.pickingMode = PickingMode.Ignore;
            racine.Add(toile);
            racine.RegisterCallback<GeometryChangedEvent>(_ => Disposer());
            racine.schedule.Execute(Nager).Every(PAS_DE_NAGE_MS);
        }

        /// Rend vrai si le portrait est dessiné (sinon la fiche garde son icône).
        public bool Poser(EtatJeu etat)
        {
            var art = catalogue?.Invoke();
            var s = Scene.Gabarits.StadeDuNiveau(etat.Cycle.NiveauDuHeros);
            var couches = etat.Permanent.Couches ?? Array.Empty<string>();
            var eveil = Scene.Gabarits.EveilDe(etat.Permanent.NombreDeRenaissances);
            var nombreDEtoiles = Scene.Gabarits.EtoilesDe(etat.Permanent.NombreDeRenaissances);
            var premier = art != null ? art.CorpsDe(s, 0) : null;
            // Ce que son corps montre de ses achats (#63) : les mêmes données que la scène.
            var vueDuCorps = Scene.CorpsDeLAlevin.De(etat);
            var clef = premier == null ? "" : s + "|" + eveil + "|" + nombreDEtoiles + "|" + string.Join(",", couches) + "|" + vueDuCorps.Clef + "|" + art.GetEntityId();
            if (clef == pose) return Dessine;
            pose = clef;
            Dessine = premier != null;
            toile.Clear();
            calques.Clear();
            etoiles.Clear();
            points.Clear();
            corps = voile = null;
            if (!Dessine) return false;

            stade = s;
            marge = Disposition(s, eveil).Decalage;
            var (toileDuStade, m) = Disposition(s, eveil);
            cadre = toileDuStade;
            var c = Scene.Gabarits.CadreDuCorps(s);
            var ev = art.EveilDe(s);
            // Dans l'ordre de rendu de la scène : aura, anneau, rubans, corps, marques, runes, étoiles.
            if (eveil >= 4 && ev?.Aura != null) Ajouter("portrait-aura", ev.Aura, 0, 0);
            if (eveil >= 3 && ev?.Anneau != null) Ajouter("portrait-anneau", ev.Anneau, 0, 0);
            if (eveil >= 2 && ev != null && ev.Voile.Length > 0) voile = Ajouter("portrait-voile", ev.Voile[0], 0, 0);
            corps = Ajouter("portrait-corps", premier, m, m, c.Largeur, c.Hauteur);
            var teinte = Scene.HerosEnPixels.TeinteDuCorps(couches);
            Calque(corps, premier, teinte);
            AjouterLeCorps(art.AmeliorationsDe(s), vueDuCorps, m, teinte);
            foreach (var assise in couches)
            {
                var marque = art.MarqueDe(assise, s);
                if (marque != null) Ajouter("portrait-marque-" + assise, marque, m, m, c.Largeur, c.Hauteur);
            }
            if (eveil >= 1 && ev?.Runes != null) Ajouter("portrait-runes", ev.Runes, m, m, c.Largeur, c.Hauteur);
            PoserLesPoints(couches);
            Disposer();
            return true;
        }

        /// Un point discret par marque acquise, au-dessus de tous les calques.
        void PoserLesPoints(IReadOnlyList<string> acquises)
        {
            var marques = LectureDesMarques.Acquises(acquises);
            var rangs = LectureDesMarques.RangsSurLAncrage(marques);
            for (var i = 0; i < marques.Count; i++)
            {
                var marque = marques[i];
                var point = Elements.Conteneur("portrait-point", "portrait-point-" + marque.Id);
                point.focusable = true;
                point.tooltip = Format.Remplir(E.MARQUES_POINT, marque.Libelle);
                var id = marque.Id;
                point.AddManipulator(new Clic(() => surMarque?.Invoke(id)));
                toile.Add(point);
                points.Add((point, marque, rangs[i]));
            }
            Choisir(marqueChoisie);
        }

        /// Met en valeur le point de la marque choisie (null : aucun).
        public void Choisir(string id)
        {
            marqueChoisie = id;
            foreach (var (element, marque, _) in points) Elements.Marquer(element, "choisi", marque.Id == id);
        }

        /// Le ventre et la croissance, teintés comme le corps ; les fils des pendeloques et leurs
        /// breloques, de la couleur du lieu, qui dépassent de quatre pixels sous le ventre.
        void AjouterLeCorps(Scene.CatalogueDArt.AmeliorationsDUnStade art, Scene.VueDuCorps vue, int m, Color teinte)
        {
            if (art == null || vue == null) return;
            Sprite Au(Sprite[] images, int i) => images != null && i >= 0 && i < images.Length ? images[i] : null;
            void PoserUnCalque(string nom, Sprite sprite, Color couleur)
            {
                if (sprite == null) return;
                Calque(Ajouter(nom, sprite, m, m), sprite, couleur);
            }
            if (vue.Ventre > 0) PoserUnCalque("portrait-ventre", Au(art.Ventre, vue.Ventre - 1), teinte);
            if (vue.Croissance > 0) PoserUnCalque("portrait-croissance", Au(art.Croissance, vue.Croissance - 1), teinte);
            for (var e = 0; e < vue.Emplacements; e++)
            {
                PoserUnCalque("portrait-fil-" + e, Au(art.Fils, e), Color.white);
                if (vue.Breloques != null && e < vue.Breloques.Count)
                    PoserUnCalque("portrait-breloque-" + e, Au(art.Breloques, e), Scene.Briques.Couleur(Scene.CorpsDeLAlevin.CouleurDeLaBreloque(vue.Breloques[e])));
            }
        }

        VisualElement Ajouter(string nom, Sprite sprite, int x, int y, int largeur = -1, int hauteur = -1)
        {
            var element = Elements.Conteneur("portrait-calque", nom);
            element.pickingMode = PickingMode.Ignore;
            Calque(element, sprite, Color.white);
            var l = largeur > 0 ? largeur : Mathf.RoundToInt(sprite.rect.width);
            var h = hauteur > 0 ? hauteur : Mathf.RoundToInt(sprite.rect.height);
            toile.Add(element);
            calques.Add((element, x, y, l, h));
            return element;
        }

        static void Calque(VisualElement element, Sprite sprite, Color teinte)
        {
            element.style.backgroundImage = new StyleBackground(sprite);
            element.style.unityBackgroundImageTintColor = teinte;
        }

        /// La toile centrée dans la place, chaque calque à sa position de pixel, à l'échelle.
        void Disposer()
        {
            if (cadre == null) return;
            var espace = racine.contentRect;
            var k = Echelle(espace.width, espace.height, cadre);
            if (k <= 0) return;
            toile.style.width = cadre.Largeur * k;
            toile.style.height = cadre.Hauteur * k;
            toile.style.left = (espace.width - cadre.Largeur * k) / 2f;
            toile.style.top = (espace.height - cadre.Hauteur * k) / 2f;
            foreach (var (element, x, y, l, h) in calques)
            {
                element.style.left = x * k;
                element.style.top = y * k;
                element.style.width = l * k;
                element.style.height = h * k;
            }
            PlacerLesEtoiles(k);
            var decalage = marge;
            foreach (var (element, marque, rang) in points)
            {
                var (cx, cy) = CentreDePoint(stade, decalage, marque.Ancrage, rang, k);
                element.style.width = COTE_DE_POINT;
                element.style.height = COTE_DE_POINT;
                element.style.left = cx - COTE_DE_POINT / 2f;
                element.style.top = cy - COTE_DE_POINT / 2f;
            }
        }

        /// Les étoiles tournent sur l'anneau ; en mouvement réduit, elles restent à leur départ.
        void PlacerLesEtoiles(float k)
        {
            var cote = Scene.Gabarits.COTE_D_ETOILE * k;
            for (var i = 0; i < etoiles.Count; i++)
            {
                var (x, y) = PositionDEtoile(stade, i, etoiles.Count, secondes);
                etoiles[i].style.left = x * k;
                etoiles[i].style.top = y * k;
                etoiles[i].style.width = cote;
                etoiles[i].style.height = cote;
            }
        }

        /// Six images par seconde pour la nage, trois pour le voile — comme dans la mare.
        void Nager()
        {
            if (!Dessine || corps == null || racine.panel == null) return;
            if (mouvementReduit != null && mouvementReduit())
            {
                if (image == 0 && secondes == 0f) return;
                image = 0;
                secondes = 0f;
            }
            else
            {
                image = (image + 1) % (Scene.Gabarits.IMAGES_DE_NAGE * 2);
                // Un tour complet de l'anneau, puis on repart : la précision ne dérive pas.
                secondes = (secondes + PAS_DE_NAGE_MS / 1000f) % (Mathf.PI * 2f / 0.6f);
            }
            if (etoiles.Count > 0 && cadre != null)
            {
                var k = Echelle(racine.contentRect.width, racine.contentRect.height, cadre);
                if (k > 0) PlacerLesEtoiles(k);
            }
            var art = catalogue?.Invoke();
            if (art == null) return;
            var sprite = art.CorpsDe(stade, image % Scene.Gabarits.IMAGES_DE_NAGE);
            if (sprite != null) corps.style.backgroundImage = new StyleBackground(sprite);
            var ev = art.EveilDe(stade);
            if (voile != null && ev != null && ev.Voile.Length > 1)
                voile.style.backgroundImage = new StyleBackground(ev.Voile[(image / 2) % 2]);
        }
    }
}
