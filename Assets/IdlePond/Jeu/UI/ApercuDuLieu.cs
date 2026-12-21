using System;
using System.Collections.Generic;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// #41 — la miniature vivante d'un lieu, dans sa fiche d'Explorer (arbitrage de l'auteur du
    /// 2026-12-16, variante B en pixel art). Le fond est peint par `MiniatureDuLieu` (pur) ; les
    /// sprites réels s'y posent par-dessus : chaque tribu (silhouette sombre, désaturée, ou en
    /// couleur avec sa troupe), et le héros dans son anneau d'or. À gauche, le numéro de chaque
    /// creux ouvert, discret ; celui que montre la caméra en or.
    ///
    /// Toucher un creux ouvert y va (`SurCreux`) : rien que la caméra, aucune dépense. Un creux
    /// fermé ne répond pas. La hauteur suit le volet (`Mare.uss`) : masquée en compact, 120 px
    /// à l'intermédiaire (repliable), 170 px étendu.
    /// </summary>
    public sealed class ApercuDuLieu
    {
        /// Sous cette hauteur, un creux est trop petit pour être choisi au doigt du premier coup :
        /// le premier toucher agrandit le volet (arbitrage, point 3). En px de l'interface (référence
        /// 1080 de large) : ~22 px CSS sur un téléphone de 390.
        public const float HAUTEUR_MIN_D_UN_CREUX = 60f;

        /// La teinte d'une tribu jamais accueillie : une silhouette sombre, anonyme.
        static readonly Color SILHOUETTE = new Color(0.05f, 0.07f, 0.08f, 0.9f);
        /// D'une tribu accueillie dans une vie passée, pas encore dans celle-ci : éteinte.
        static readonly Color DESATUREE = new Color(0.62f, 0.66f, 0.68f, 0.85f);

        readonly string lieu;
        readonly Func<string, Sprite> spriteDeLEspece;
        readonly Func<int, Sprite> spriteDuHeros;
        readonly VisualElement toile;
        readonly VisualElement dessus;
        readonly ToucherUneCarte toucher;
        Texture2D texture;
        Color32[] tampon;
        string cle;
        string cleDuDecor;

        public VisualElement Racine { get; }
        public LectureDeLaMiniature Lecture { get; private set; }
        /// Les pixels montrés (ligne 0 en haut) : pour les tests.
        public int[] Pixels { get; private set; }

        /// La bande du creux touché, et la hauteur (px) d'un creux à l'écran.
        public Action<int, float> SurCreux { get; set; }

        public ApercuDuLieu(string lieu, Func<string, Sprite> spriteDeLEspece, Func<int, Sprite> spriteDuHeros)
        {
            this.lieu = lieu;
            this.spriteDeLEspece = spriteDeLEspece ?? (_ => null);
            this.spriteDuHeros = spriteDuHeros ?? (_ => null);
            Racine = Elements.Conteneur("apercu-du-lieu", "apercu-" + lieu);
            toile = Elements.Conteneur("apercu-du-lieu-toile");
            toile.pickingMode = PickingMode.Ignore;
            dessus = Elements.Conteneur("apercu-du-lieu-dessus");
            dessus.pickingMode = PickingMode.Ignore;
            Racine.Add(toile);
            Racine.Add(dessus);
            toucher = new ToucherUneCarte(Racine, Toucher);
            Racine.RegisterCallback<GeometryChangedEvent>(_ => Poser());
            Racine.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (Lecture == null || texture != null) return;
                Peindre();
                Poser();
            });
            Racine.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                LibererLaTexture();
                cle = null;
                dessus.Clear();
            });
        }

        /// Le repli est un choix de consultation ; l'état de la miniature et ses accès restent lus.
        public void Replier(bool replie)
        {
            if (replie) toucher.Annuler();
            Elements.Marquer(Racine, "apercu-du-lieu-replie", replie);
        }

        public void Rafraichir(EtatJeu etat, int? observee, int? heros = null)
        {
            var lecture = MiniatureDuLieu.Lire(etat, lieu, observee, heros);
            if (lecture == null) return;
            Lecture = lecture;
            // Une lecture hors panneau ne doit pas créer une texture sans événement de
            // détachement pour la libérer. L'attachement peindra la dernière lecture reçue.
            if (Racine.panel == null) return;
            var nouvelle = lecture.Cle;
            if (nouvelle == cle && texture != null) return;
            cle = nouvelle;
            if (cleDuDecor != lecture.CleDuDecor || texture == null)
            {
                toucher.Annuler();
                Peindre();
            }
            Poser();
        }

        /// La part de l'élément où la toile est posée (« contain », centrée), en px.
        (float Echelle, float X, float Y) Cadre()
        {
            var w = Racine.resolvedStyle.width;
            var h = Racine.resolvedStyle.height;
            if (Lecture == null || !(w > 0) || !(h > 0)) return (0, 0, 0);
            var lw = MiniatureDuLieu.Largeur(lieu);
            var lh = MiniatureDuLieu.Hauteur(Lecture);
            var e = Math.Min(w / lw, h / lh);
            return (e, (w - lw * e) / 2, (h - lh * e) / 2);
        }

        /// La hauteur d'un creux à l'écran, en px.
        public float HauteurDUnCreux => Cadre().Echelle * MiniatureDuLieu.HAUTEUR_D_UN_CREUX;

        /// Un toucher, en pixels de l'élément : le creux ouvert dessous, s'il y en a un.
        public void Toucher(Vector2 local)
        {
            var (e, _, oy) = Cadre();
            if (!(e > 0)) return;
            var creux = MiniatureDuLieu.CreuxSous(Lecture, (local.y - oy) / e);
            if (creux != null) SurCreux?.Invoke(creux.Bande, HauteurDUnCreux);
        }

        void LibererLaTexture()
        {
            toile.style.backgroundImage = new StyleBackground(StyleKeyword.Null);
            if (texture != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
                else UnityEngine.Object.DestroyImmediate(texture);
            }
            texture = null;
            tampon = null;
            Pixels = null;
            cleDuDecor = null;
        }

        void Peindre()
        {
            var w = MiniatureDuLieu.Largeur(lieu);
            var h = MiniatureDuLieu.Hauteur(Lecture);
            if (texture == null || texture.width != w || texture.height != h)
            {
                LibererLaTexture();
                texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    name = "Miniature " + lieu,
                };
                tampon = new Color32[w * h];
                toile.style.backgroundImage = new StyleBackground(texture);
            }
            Pixels = MiniatureDuLieu.Dessiner(Lecture);
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var c = Pixels[y * w + x];
                    tampon[(h - 1 - y) * w + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                }
            texture.SetPixels32(tampon);
            texture.Apply(false);
            cleDuDecor = Lecture.CleDuDecor;
            // Le fond de l'élément : la roche sombre du lieu, sous les bandes que laisse la toile.
            var roche = MiniatureDuLieu.TeintesDe(lieu).ParoiSombre;
            Racine.style.backgroundColor = (Color)new Color32((byte)(roche >> 16), (byte)(roche >> 8), (byte)roche, 255);
        }

        /// Pose les sprites et les numéros sur la toile, à l'échelle de l'élément.
        void Poser()
        {
            dessus.Clear();
            var (e, ox, oy) = Cadre();
            if (!(e > 0) || Lecture == null) return;
            var creux = HauteurDUnCreux;

            for (var rang = 0; rang < Lecture.Lignes; rang++)
            {
                var c = Lecture.Creux[rang];
                if (!c.Ouvert) continue;
                var yMilieu = oy + MiniatureDuLieu.MilieuDuCreux(rang) * e;

                // Le numéro, discret à gauche ; en or si la caméra le montre.
                var numero = Elements.Texte("xs apercu-du-lieu-numero", c.Numero.ToString());
                numero.name = "apercu-numero-" + c.Bande;
                if (Lecture.BandeObservee == c.Bande) numero.AddToClassList("apercu-du-lieu-numero-observe");
                numero.style.top = yMilieu - creux / 2;
                numero.style.height = creux;
                numero.style.left = ox + 2;
                dessus.Add(numero);

                if (c.Tribu == TribuDeLaMiniature.Aucune) continue;
                var sprite = spriteDeLEspece(c.Espece);
                if (sprite == null) continue;
                var (tx, _) = MiniatureDuLieu.PositionDeLaTribu(Lecture, rang);
                var hauteur = Mathf.Min(creux * 0.7f, 50f);
                var largeur = hauteur * sprite.rect.width / Math.Max(1f, sprite.rect.height);
                for (var i = 0; i < c.Effectif; i++)
                {
                    var poisson = new VisualElement { name = $"apercu-tribu-{c.Espece}-{i}", pickingMode = PickingMode.Ignore };
                    poisson.AddToClassList("apercu-du-lieu-sprite");
                    poisson.AddToClassList("apercu-du-lieu-tribu-" + c.Tribu.ToString().ToLowerInvariant());
                    poisson.style.backgroundImage = new StyleBackground(sprite);
                    poisson.style.width = largeur;
                    poisson.style.height = hauteur;
                    // La troupe : un peu décalée, de plus en plus petite.
                    var decalage = i == 0 ? 0f : (i == 1 ? -0.8f : 0.7f) * largeur;
                    poisson.style.left = ox + tx * e - largeur / 2 + decalage;
                    poisson.style.top = yMilieu - hauteur / 2 + (i == 0 ? 0 : (i == 1 ? -hauteur * 0.25f : hauteur * 0.25f));
                    if (i > 0) poisson.style.scale = new Scale(new Vector3(0.75f, 0.75f, 1));
                    if (c.Tribu == TribuDeLaMiniature.Inconnue) poisson.style.unityBackgroundImageTintColor = SILHOUETTE;
                    else if (c.Tribu == TribuDeLaMiniature.Decouverte) poisson.style.unityBackgroundImageTintColor = DESATUREE;
                    dessus.Add(poisson);
                }
            }

            // Le héros, dans son anneau d'or.
            var position = MiniatureDuLieu.PositionDuHeros(Lecture);
            if (position.HasValue)
            {
                var (hx, hy) = position.Value;
                var diametre = Mathf.Max(40f, creux * 0.95f);
                var anneau = new VisualElement { name = "apercu-heros", pickingMode = PickingMode.Ignore };
                anneau.AddToClassList("apercu-du-lieu-heros");
                anneau.style.width = diametre;
                anneau.style.height = diametre;
                anneau.style.left = ox + hx * e - diametre / 2;
                anneau.style.top = oy + hy * e - diametre / 2;
                var corps = spriteDuHeros(Lecture.StadeDuHeros);
                if (corps != null)
                {
                    var heros = new VisualElement { pickingMode = PickingMode.Ignore };
                    heros.AddToClassList("apercu-du-lieu-sprite");
                    heros.AddToClassList("apercu-du-lieu-heros-corps");
                    heros.style.backgroundImage = new StyleBackground(corps);
                    anneau.Add(heros);
                }
                dessus.Add(anneau);
            }
        }
    }
}
