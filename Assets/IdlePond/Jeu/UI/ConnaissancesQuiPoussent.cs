using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// #164, choix E (validé le 2026-12-14) : en tête de Héros › Connaissances, l'organisme qui
    /// pousse d'une pousse par nœud appris (`OrganismeDesConnaissances`, pur). La liste reste
    /// dessous, pour les effets et les conditions.
    ///
    /// - Une pousse se joue une fois par nœud nouvellement appris, ici même : si la fiche n'était
    ///   pas ouverte, à la prochaine fois qu'elle se dessine. Rien au chargement d'une partie.
    /// - Toucher une ramification montre sa prochaine pousse en pointillé ; la toucher encore, ou
    ///   toucher ailleurs, la cache. Rien pour une branche terminée ou inactive (Construction).
    /// - Le cadrage est rapproché au début et s'élargit à mesure que l'organisme grandit.
    /// - En mouvement réduit, la pousse apparaît entière, l'extrémité claire, sans sortir.
    /// </summary>
    public sealed class ConnaissancesQuiPoussent
    {
        public const long PAS_MS = 40;

        readonly VisualElement racine;
        readonly Func<bool> mouvementReduit;
        readonly Queue<string> aFairePousser = new Queue<string>();
        List<string> dessines;
        string enTrain;
        // Le temps écoulé depuis le début de la pousse, compté par la minuterie de l'interface :
        // les panneaux ne lisent pas d'horloge.
        double ecoule;
        IVisualElementScheduledItem minuterie;
        Texture2D texture;
        Color32[] tampon;
        (int X, int Y, int Largeur, int Hauteur) cadre;

        public BrancheTechnique? Selection { get; private set; }
        /// Le nœud dont la pousse se joue, ou null.
        public string EnTrainDePousser => enTrain;
        /// Ceux qui attendent leur tour.
        public int EnAttente => aFairePousser.Count;
        /// La part de la toile montrée.
        public (int X, int Y, int Largeur, int Hauteur) Cadre => cadre;
        /// Les pixels montrés, ligne 0 en haut : pour les tests.
        public int[] Pixels { get; private set; }

        public ConnaissancesQuiPoussent(VisualElement parent, Func<bool> mouvementReduit = null)
        {
            this.mouvementReduit = mouvementReduit ?? (() => false);
            racine = Elements.Conteneur("organisme-des-connaissances", "organisme-des-connaissances");
            Clickable clic = null;
            clic = new Clickable(() => Toucher(clic.lastMousePosition));
            racine.AddManipulator(clic);
            parent.Add(racine);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var appris = etat.Permanent.NoeudsTechnique;
            if (dessines == null || appris.Count < dessines.Count || dessines.Any(id => !appris.Contains(id)))
            {
                // Le premier dessin, ou une partie remplacée : on montre l'état, sans rien rejouer.
                dessines = appris.ToList();
                aFairePousser.Clear();
                enTrain = null;
                Peindre();
                return;
            }
            foreach (var id in appris)
                if (!dessines.Contains(id) && id != enTrain && !aFairePousser.Contains(id)) aFairePousser.Enqueue(id);
            if (enTrain == null && aFairePousser.Count > 0) Suivante();
        }

        /// Fait avancer la pousse en cours de `secondes` ; appelé par la minuterie, et par les tests.
        public void Avancer(double secondes)
        {
            if (enTrain == null) return;
            ecoule += Math.Max(0, secondes);
            var image = OrganismeDesConnaissances.ImageDeLaPousse(ecoule, mouvementReduit());
            if (image == null)
            {
                dessines.Add(enTrain);
                enTrain = null;
                if (aFairePousser.Count > 0) Suivante();
                else
                {
                    minuterie?.Pause();
                    Peindre();
                }
                return;
            }
            Peindre(image.Value.Part, image.Value.Eclat);
        }

        void Suivante()
        {
            enTrain = aFairePousser.Dequeue();
            ecoule = 0;
            minuterie ??= racine.schedule.Execute(etat => Avancer(etat.deltaTime / 1000.0)).Every(PAS_MS);
            minuterie.Resume();
            Avancer(0);
        }

        /// Un toucher, en pixels de l'élément.
        public void Toucher(Vector2 local)
        {
            var w = racine.resolvedStyle.width;
            var h = racine.resolvedStyle.height;
            var (x, y) = PointDeLaToile(local.x, local.y, w, h, cadre);
            var branche = OrganismeDesConnaissances.BrancheSous(x, y);
            Choisir(branche == Selection ? null : branche);
        }

        public void Choisir(BrancheTechnique? branche)
        {
            Selection = branche;
            if (enTrain == null) Peindre();
        }

        /// Un point de l'élément, en pixels de la toile entière : l'image y est posée « contain ».
        public static (double X, double Y) PointDeLaToile(float x, float y, float largeur, float hauteur,
            (int X, int Y, int Largeur, int Hauteur) cadre)
        {
            if (largeur <= 0 || hauteur <= 0 || float.IsNaN(largeur) || float.IsNaN(hauteur) || cadre.Largeur <= 0)
                return (-1, -1);
            var echelle = Math.Min(largeur / cadre.Largeur, hauteur / cadre.Hauteur);
            var ox = (largeur - cadre.Largeur * echelle) / 2;
            var oy = (hauteur - cadre.Hauteur * echelle) / 2;
            return ((x - ox) / echelle + cadre.X, (y - oy) / echelle + cadre.Y);
        }

        void Peindre(double part = 1.0, int eclat = 0)
        {
            var toile = OrganismeDesConnaissances.Dessiner(dessines, enTrain, part, eclat, Selection);
            // Le cadrage tient compte de la pousse en cours : elle ne sort pas du cadre.
            cadre = OrganismeDesConnaissances.Cadrage(enTrain != null ? dessines.Append(enTrain) : dessines);
            Pixels = OrganismeDesConnaissances.Decouper(toile, cadre);
            if (texture == null || texture.width != cadre.Largeur || texture.height != cadre.Hauteur)
            {
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
                texture = new Texture2D(cadre.Largeur, cadre.Hauteur, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    name = "Connaissances",
                };
                tampon = new Color32[cadre.Largeur * cadre.Hauteur];
                racine.style.backgroundImage = new StyleBackground(texture);
            }
            // La texture a sa ligne 0 en bas.
            for (var y = 0; y < cadre.Hauteur; y++)
                for (var x = 0; x < cadre.Largeur; x++)
                {
                    var c = Pixels[y * cadre.Largeur + x];
                    tampon[(cadre.Hauteur - 1 - y) * cadre.Largeur + x] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                }
            texture.SetPixels32(tampon);
            texture.Apply(false);
        }
    }
}
