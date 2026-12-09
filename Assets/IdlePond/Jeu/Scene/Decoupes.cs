using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — découper et peindre sans nouveau dessin (#30). Le décor élargi de la Noue est
    /// fait des PNG existants : une partie de leur texture (`Sprite.Create` sur un rectangle,
    /// sans copier un pixel), posée ailleurs ; un pavage qui garde la phase d'origine, pour que
    /// l'élargir n'en décale aucun motif ; et le relief que les rangs ajoutent, peint dans une
    /// texture créée au dessin, comme `Eclairage` crée déjà les siennes.
    /// </summary>
    public static class Decoupes
    {
        static readonly Dictionary<(Sprite Source, int X, int Largeur), Sprite> PARTIES =
            new Dictionary<(Sprite, int, int), Sprite>();

        /// Les colonnes [x ; x + largeur[ d'un sprite, sur toute sa hauteur, pivot en bas à
        /// gauche. Créée une fois, puis gardée.
        public static Sprite Partie(Sprite source, int x, int largeur)
        {
            if (source == null || source.texture == null) return null;
            var r = source.rect;
            x = Math.Max(0, Math.Min(x, (int)r.width - 1));
            largeur = Math.Min(largeur, (int)r.width - x);
            if (largeur <= 0) return null;
            var clef = (source, x, largeur);
            if (PARTIES.TryGetValue(clef, out var partie) && partie != null) return partie;
            partie = Sprite.Create(source.texture, new Rect(r.x + x, r.y, largeur, r.height), Vector2.zero,
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            partie.name = source.name + " [" + x + "+" + largeur + "]";
            PARTIES[clef] = partie;
            return partie;
        }

        /// <summary>
        /// Pave `sprite` de `x0` à `x1`, dans la phase d'un pavage parti de `origine` : une
        /// première tuile partielle si `x0` tombe au milieu d'une tuile, puis le pavage ordinaire.
        /// Avec `x0 == origine`, c'est exactement `Briques.Paver`.
        /// </summary>
        public static List<SpriteRenderer> Paver(Transform parent, string nom, Sprite sprite, int origine, int x0, int x1,
            int y, int hauteur, int ordre)
        {
            var poses = new List<SpriteRenderer>();
            if (sprite == null || x1 <= x0) return poses;
            var periode = Math.Max(1, (int)sprite.rect.width);
            var dans = ((x0 - origine) % periode + periode) % periode;
            var x = x0;
            if (dans != 0)
            {
                var largeur = Math.Min(periode - dans, x1 - x0);
                var raccord = Partie(sprite, dans, largeur);
                if (raccord != null) poses.Add(Briques.Paver(parent, "Raccord de " + nom, raccord, x, y, largeur, hauteur, ordre));
                x += largeur;
            }
            if (x < x1) poses.Add(Briques.Paver(parent, nom, sprite, x, y, x1 - x, hauteur, ordre));
            return poses;
        }

        /// <summary>
        /// Une texture des `pixels` (pixels du monde, 0xRRGGBB), au plus juste ; transparente
        /// ailleurs. Le dernier pixel posé à une place l'emporte. Null s'il n'y a rien à peindre.
        /// À libérer par `Liberer`.
        /// </summary>
        public static (Texture2D Texture, Sprite Sprite, int X, int Y) Peindre(string nom, IEnumerable<PixelColore> pixels)
        {
            var liste = new List<PixelColore>(pixels ?? Array.Empty<PixelColore>());
            if (liste.Count == 0) return (null, null, 0, 0);
            int gauche = int.MaxValue, bas = int.MaxValue, droite = int.MinValue, haut = int.MinValue;
            foreach (var p in liste)
            {
                gauche = Math.Min(gauche, p.X);
                droite = Math.Max(droite, p.X);
                bas = Math.Min(bas, p.Y);
                haut = Math.Max(haut, p.Y);
            }
            var l = droite - gauche + 1;
            var h = haut - bas + 1;
            var couleurs = new Color32[l * h];
            foreach (var p in liste)
                couleurs[(p.Y - bas) * l + (p.X - gauche)] =
                    new Color32((byte)((p.Couleur >> 16) & 0xFF), (byte)((p.Couleur >> 8) & 0xFF), (byte)(p.Couleur & 0xFF), 255);
            var texture = new Texture2D(l, h, TextureFormat.RGBA32, false)
            {
                name = nom,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(couleurs);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, l, h), Vector2.zero, 1f, 0, SpriteMeshType.FullRect);
            sprite.name = nom;
            return (texture, sprite, gauche, bas);
        }

        public static void Liberer(Texture2D texture, Sprite sprite)
        {
            if (sprite != null) Object.Destroy(sprite);
            if (texture != null) Object.Destroy(texture);
        }
    }
}
