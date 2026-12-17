using System;
using System.Linq;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — les sprites du jeu, rangés par ce qu'ils montrent. Rempli par l'éditeur
    /// (« IdlePond ▸ Générer les sprites provisoires »), jamais à la main ; la scène le lit et
    /// ne charge aucun fichier. Toutes les lectures sont sûres : un dessin manquant rend
    /// null, et la scène ne dessine rien à cet endroit.
    /// </summary>
    public sealed class CatalogueDArt : ScriptableObject
    {
        [Serializable] public sealed class Images { public Sprite[] Sprites = Array.Empty<Sprite>(); }
        [Serializable] public sealed class MarqueDAssise { public string Assise; public Sprite[] ParStade = Array.Empty<Sprite>(); }
        [Serializable] public sealed class ImagesDEspece { public string Espece; public Sprite[] Images = Array.Empty<Sprite>(); }
        /// La troupe d'une tribu à l'un de ses stades II à IV (`StadesDesTribus`).
        [Serializable] public sealed class ImagesDeStade { public string Espece; public int Stade; public Sprite[] Images = Array.Empty<Sprite>(); }
        [Serializable] public sealed class ImagesDeFaune { public string Nom; public Sprite[] Images = Array.Empty<Sprite>(); }
        [Serializable] public sealed class DecorDAssise
        {
            public string Assise;
            /// Par rang de palier dans le lieu (le puits, 2026-11-25) : l'eau, les parois, la corniche.
            public Sprite[] Eaux = Array.Empty<Sprite>();
            public Sprite[] Parois = Array.Empty<Sprite>();
            public Sprite[] Corniches = Array.Empty<Sprite>();
            /// Le sol du fond du puits : la vase et ses herbes, ou les galets.
            public Sprite Lit;
            public Sprite Roche; public Sprite Berge; public Sprite Rayons; public Sprite Ambiance; public Sprite Seuil;

            /// Le dessin du `rang`-ième palier ; au-delà de ce qui est dessiné, le dernier.
            public Sprite EauDu(int rang) => Au(Eaux, rang);
            public Sprite ParoisDu(int rang) => Au(Parois, rang);
            public Sprite CornicheDu(int rang) => Au(Corniches, rang);
            static Sprite Au(Sprite[] dessins, int rang) =>
                dessins == null || dessins.Length == 0 ? null : dessins[Math.Max(0, Math.Min(rang, dessins.Length - 1))];
        }

        /// L'éveil d'un stade (bible v0.4) : ses runes, les deux images de son voile, l'anneau,
        /// l'aura. Tous sauf les runes sont sur le cadre d'éveil, plus grand que le corps.
        [Serializable] public sealed class EveilDUnStade { public Sprite Runes; public Sprite[] Voile = Array.Empty<Sprite>(); public Sprite Anneau; public Sprite Aura; }

        public Images[] Corps = Array.Empty<Images>();
        public EveilDUnStade[] Eveils = Array.Empty<EveilDUnStade>();
        /// Ce que le corps montre de ses achats (#63), par stade : le ventre (4 paliers), la
        /// croissance (4 paliers, au stade 2 seulement), le fil et la breloque de chaque emplacement.
        [Serializable] public sealed class AmeliorationsDUnStade
        {
            public Sprite[] Ventre = Array.Empty<Sprite>();
            public Sprite[] Croissance = Array.Empty<Sprite>();
            public Sprite[] Fils = Array.Empty<Sprite>();
            public Sprite[] Breloques = Array.Empty<Sprite>();
        }
        public AmeliorationsDUnStade[] Ameliorations = Array.Empty<AmeliorationsDUnStade>();
        public Sprite Etoile;
        /// Le renouveau (bible v0.4, d'après da-1), joué à chaque renaissance : l'œuf, l'œuf
        /// fendu, les deux images de la larve.
        public Sprite Oeuf;
        public Sprite OeufFendu;
        public Sprite[] Larve = Array.Empty<Sprite>();
        /// #140 : la sortie de l'œuf validée (`SortieDeLOeuf`), image par image ; et en mouvement réduit.
        public Sprite[] Sortie = Array.Empty<Sprite>();
        public Sprite[] SortieReduite = Array.Empty<Sprite>();

        /// La sortie de l'œuf est-elle là en entier ? Sinon, le renouveau d'avant se joue.
        public bool SortieComplete(bool reduit)
        {
            var images = reduit ? SortieReduite : Sortie;
            return images != null && images.Length == SortieDeLOeuf.NombreDImages(reduit) && Array.TrueForAll(images, s => s != null);
        }
        public MarqueDAssise[] Marques = Array.Empty<MarqueDAssise>();
        public ImagesDEspece[] Especes = Array.Empty<ImagesDEspece>();
        /// Les stades II à IV dessinés de la troupe ; le stade I est `Especes`.
        public ImagesDeStade[] StadesDesEspeces = Array.Empty<ImagesDeStade>();
        /// Le représentant de chaque tribu (Codex v1.4) : quatre images de nage, comme le héros.
        public ImagesDEspece[] Representants = Array.Empty<ImagesDEspece>();
        /// La faune d'ambiance (Codex v1.3) : une entrée par bête, ses images.
        public ImagesDeFaune[] Faune = Array.Empty<ImagesDeFaune>();
        public DecorDAssise[] Decors = Array.Empty<DecorDAssise>();
        public Sprite Voile;
        public Sprite Eclat;
        /// Les deux couches des caustiques (2026-11-25), deux motifs qui se croisent en glissant.
        public Sprite[] Caustiques = Array.Empty<Sprite>();
        /// Le matériau des sprites qui SONT de la lumière (les lueurs du lieu qui vient, les
        /// éclairs des gerbes) : `Sprite-Unlit-Default` d'URP. Sous les lumières 2D, un sprite
        /// éclairé dans la roche reste presque noir ; celui-ci garde sa couleur. Référencé ici
        /// pour que le build l'embarque. Null : ces sprites restent éclairés comme les autres.
        public Material SansLumiere;

        static T A<T>(T[] tableau, int i) where T : class =>
            tableau != null && i >= 0 && i < tableau.Length ? tableau[i] : null;

        public Sprite CorpsDe(int stade, int image) => A(A(Corps, stade)?.Sprites, image);

        public EveilDUnStade EveilDe(int stade) => A(Eveils, stade);

        public AmeliorationsDUnStade AmeliorationsDe(int stade) => A(Ameliorations, stade);

        public Sprite MarqueDe(string assise, int stade) =>
            A(Marques?.FirstOrDefault(m => m != null && m.Assise == assise)?.ParStade, stade);

        /// Les images d'une espèce, cherchées UNE fois : la scène les garde ensuite sur chaque
        /// nageur, au lieu de refaire la recherche à chaque image.
        public Sprite[] ImagesDeLEspece(string espece) =>
            Especes?.FirstOrDefault(e => e != null && e.Espece == espece)?.Images;

        /// Les images de la troupe à son stade (`StadesDesTribus`) : le stade demandé s'il est
        /// dessiné, sinon le plus proche en dessous, et au pire le stade I.
        public Sprite[] ImagesDeLEspece(string espece, int stade)
        {
            for (var s = stade; s > StadesDesTribus.SAUVAGE; s--)
            {
                var images = StadesDesEspeces?.FirstOrDefault(e => e != null && e.Espece == espece && e.Stade == s)?.Images;
                if (images != null && images.Length > 0 && images.All(i => i != null)) return images;
            }
            return ImagesDeLEspece(espece);
        }

        /// Les images du représentant d'une tribu, ou null s'il n'est pas dessiné.
        public Sprite[] ImagesDuRepresentant(string espece) =>
            Representants?.FirstOrDefault(e => e != null && e.Espece == espece)?.Images;

        /// Les images d'une bête de la faune d'ambiance, ou null.
        public Sprite[] ImagesDeLaFaune(string nom) => Faune?.FirstOrDefault(f => f != null && f.Nom == nom)?.Images;

        /// Son portrait : sa première image (la fiche du tiroir Espèces).
        public Sprite PortraitDe(string espece) => A(ImagesDuRepresentant(espece), 0);

        public Sprite EspeceDe(string espece, int image) =>
            A(Especes?.FirstOrDefault(e => e != null && e.Espece == espece)?.Images, image);

        /// Une assise sans dessin emprunte le décor de la première.
        public DecorDAssise DecorDe(string assise) =>
            Decors?.FirstOrDefault(d => d != null && d.Assise == assise) ?? A(Decors, 0);
    }
}
