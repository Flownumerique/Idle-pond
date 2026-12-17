using System;
using IdlePond.Jeu.Scene;
using UnityEngine;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Carte schématique continue, peinte depuis les miniatures réelles. Repères mobiles séparés
    /// du fond graphique : déplacer le héros ou la caméra ne recrée pas la texture.
    public sealed class CoupeInteractive
    {
        public VisualElement Racine { get; }
        public Action<CibleDeLaCoupe> SurChoix { get; set; }
        public Func<string, Sprite> SpriteDeLEspece { get; set; }
        readonly VisualElement toile;
        readonly VisualElement habitants;
        readonly VisualElement heros;
        readonly VisualElement regard;
        readonly VisualElement fond;
        readonly Label inconnu;
        Texture2D texture;
        Color32[] tampon;
        string cle;
        LectureDeLaCoupe lecture;
        ChampDeCamera champ;
        Vector2? appui;
        int pointeur;
        bool glisse;

        public CoupeInteractive()
        {
            Racine = Elements.Conteneur("coupe-royaume", "carte-coupe");
            toile = Elements.Conteneur("coupe-toile");
            habitants = Elements.Conteneur("coupe-habitants");
            heros = Elements.Conteneur("coupe-heros", "carte-repere-heros");
            heros.tooltip = E.CARTE_HEROS;
            regard = Elements.Conteneur("coupe-regard", "carte-repere-camera");
            regard.tooltip = E.CARTE_ICI;
            fond = Elements.Conteneur("coupe-fond", "carte-repere-fond");
            fond.tooltip = E.CARTE_FOND;
            inconnu = Elements.Texte("doux sm coupe-inconnu", E.INCONNU, "coupe-inconnu");
            foreach (var e in new VisualElement[] { toile, habitants, regard, fond, heros, inconnu })
            {
                e.pickingMode = PickingMode.Ignore;
                Racine.Add(e);
            }
            Racine.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                if (appui.HasValue) { glisse = true; return; }
                appui = e.position;
                pointeur = e.pointerId;
                glisse = false;
            });
            Racine.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (appui.HasValue && e.pointerId == pointeur && Vector2.Distance(appui.Value, e.position) >= GestesSurLaMare.SEUIL) glisse = true;
            });
            Racine.RegisterCallback<PointerCancelEvent>(_ => appui = null);
            Racine.RegisterCallback<PointerLeaveEvent>(_ => appui = null);
            Racine.RegisterCallback<PointerCaptureOutEvent>(_ => { glisse = true; appui = null; });
            Racine.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!appui.HasValue || e.pointerId != pointeur) return;
                var clic = !glisse && Vector2.Distance(appui.Value, e.position) < GestesSurLaMare.SEUIL;
                appui = null;
                if (!clic) return;
                var local = Racine.WorldToLocal(e.position);
                var largeur = Racine.resolvedStyle.width;
                if (lecture == null || !(largeur > 0)) return;
                var echelle = largeur / CoupeDuRoyaume.LARGEUR;
                var cible = CoupeDuRoyaume.Sous(lecture, local.x / echelle, local.y / echelle);
                if (cible != null) SurChoix?.Invoke(cible);
                e.StopPropagation();
            });
            Racine.RegisterCallback<GeometryChangedEvent>(_ => Poser());
            Racine.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                appui = null;
                Liberer();
                cle = null;
            });
        }

        public void Rafraichir(LectureDeLaCoupe l, ChampDeCamera camera)
        {
            lecture = l;
            champ = camera;
            if (cle != l.CleDuDecor)
            {
                cle = l.CleDuDecor;
                Peindre();
                PoserLesHabitants();
            }
            Poser();
        }

        void Liberer()
        {
            if (texture != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
                else UnityEngine.Object.DestroyImmediate(texture);
            }
            texture = null;
            tampon = null;
        }

        void Peindre()
        {
            var hauteur = CoupeDuRoyaume.Hauteur(lecture);
            if (texture == null || texture.height != hauteur)
            {
                Liberer();
                texture = new Texture2D(CoupeDuRoyaume.LARGEUR, hauteur, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Coupe du royaume" };
                tampon = new Color32[texture.width * hauteur];
                toile.style.backgroundImage = new StyleBackground(texture);
            }
            var pixels = CoupeDuRoyaume.Dessiner(lecture);
            for (var y = 0; y < hauteur; y++)
                for (var x = 0; x < texture.width; x++)
                {
                    var c = pixels[y * texture.width + x];
                    tampon[(hauteur - 1 - y) * texture.width + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                }
            texture.SetPixels32(tampon);
            texture.Apply(false);
        }

        void PoserLesHabitants()
        {
            habitants.Clear();
            foreach (var t in lecture.Territoires)
            {
                var nom = Elements.Texte("xs coupe-territoire", Format.NomDeLAssiseCapitale(t.Id));
                nom.pickingMode = PickingMode.Ignore;
                nom.style.top = Length.Percent((float)(100 * CoupeDuRoyaume.Milieu(t.PremiereBande) / CoupeDuRoyaume.Hauteur(lecture)));
                habitants.Add(nom);
                foreach (var c in t.Miniature.Creux)
                {
                    if (c.Tribu == TribuDeLaMiniature.Aucune) continue;
                    var sprite = SpriteDeLEspece?.Invoke(c.Espece);
                    if (sprite == null) continue;
                    var (x, _) = MiniatureDuLieu.PositionDeLaTribu(t.Miniature, c.Bande - t.PremiereBande);
                    x += (MiniatureDuLieu.Fenetre(t.Id).Gauche - CoupeDuRoyaume.GAUCHE) / MiniatureDuLieu.ECHELLE_X;
                    var poisson = new VisualElement { pickingMode = PickingMode.Ignore };
                    poisson.AddToClassList("coupe-tribu");
                    poisson.style.left = Length.Percent(100f * x / CoupeDuRoyaume.LARGEUR);
                    poisson.style.top = Length.Percent((float)(100 * CoupeDuRoyaume.Milieu(c.Bande) / CoupeDuRoyaume.Hauteur(lecture)));
                    poisson.style.backgroundImage = new StyleBackground(sprite);
                    if (c.Tribu == TribuDeLaMiniature.Inconnue) poisson.style.unityBackgroundImageTintColor = new Color(0.06f, 0.08f, 0.09f);
                    else if (c.Tribu == TribuDeLaMiniature.Decouverte) poisson.style.unityBackgroundImageTintColor = Color.gray;
                    habitants.Add(poisson);
                }
            }
        }

        void Poser()
        {
            if (lecture == null || !(Racine.resolvedStyle.width > 0)) return;
            var k = Racine.resolvedStyle.width / CoupeDuRoyaume.LARGEUR;
            Racine.style.height = CoupeDuRoyaume.Hauteur(lecture) * k;
            heros.style.left = (float)CoupeDuRoyaume.X(lecture.PositionDuHeros.X) * k - 12;
            heros.style.top = (float)CoupeDuRoyaume.Y(lecture.PositionDuHeros.Y) * k - 12;
            fond.style.top = (CoupeDuRoyaume.MARGE + lecture.Bandes * CoupeDuRoyaume.H) * k;
            inconnu.style.top = (float)CoupeDuRoyaume.Milieu(lecture.Bandes) * k;
            Elements.Montrer(inconnu, lecture.Inconnu);
            Elements.Montrer(regard, champ != null);
            if (champ == null) return;
            var x0 = Math.Max(0, Math.Min(CoupeDuRoyaume.LARGEUR, CoupeDuRoyaume.X(champ.Gauche)));
            var x1 = Math.Max(x0, Math.Min(CoupeDuRoyaume.LARGEUR, CoupeDuRoyaume.X(champ.Gauche + champ.Largeur)));
            var y0 = Math.Max(CoupeDuRoyaume.MARGE, Math.Min(CoupeDuRoyaume.Y(champ.Haut), CoupeDuRoyaume.MARGE + lecture.Bandes * CoupeDuRoyaume.H));
            var y1 = Math.Max(y0, Math.Min(CoupeDuRoyaume.MARGE + lecture.Bandes * CoupeDuRoyaume.H, CoupeDuRoyaume.Y(champ.Bas)));
            regard.style.left = (float)x0 * k;
            regard.style.top = (float)y0 * k;
            regard.style.width = (float)(x1 - x0) * k;
            regard.style.height = (float)(y1 - y0) * k;
        }
    }
}
