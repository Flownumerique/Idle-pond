using System.Collections.Generic;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// Le dessin du cortège du premier retour à La Noue (#77) : ses propres vairons, posés pour
    /// la scène et retirés à sa fin. Ils ne sont pas la troupe de la partie — après la renaissance
    /// qui réveille au refuge, les tribus sont à rallier de nouveau et aucun vairon ne nage
    /// encore : ce sont les retrouvailles avec ceux du début. Le QUAND et le OÙ sont dans
    /// `Cortege`, pur ; ici, seulement le dessin. Sa racine est à part : le redessin des nageurs
    /// ne l'efface pas.
    /// </summary>
    public sealed class FileDuCortege
    {
        readonly Transform racine;
        readonly CatalogueDArt catalogue;
        readonly List<SpriteRenderer> file = new List<SpriteRenderer>();
        Sprite[] images;
        int largeur;
        int hauteur;

        public FileDuCortege(Transform parent, CatalogueDArt catalogue)
        {
            racine = new GameObject("Cortège").transform;
            racine.SetParent(parent, false);
            this.catalogue = catalogue;
        }

        public Cortege Cortege { get; private set; }

        /// Combien de vairons de la file sont dessinés à l'instant (pour les tests).
        public int Visibles
        {
            get
            {
                var n = 0;
                foreach (var r in file) if (r != null && r.enabled) n++;
                return n;
            }
        }

        /// Pose la file au départ. Faux sans dessin du vairon.
        public bool Lancer(Cortege cortege)
        {
            Arreter();
            images = catalogue != null ? catalogue.ImagesDeLEspece(Tribus.VAIRON) : null;
            if (images == null || images.Length == 0 || images[0] == null) return false;
            var espece = IdlePond.Noyau.Donnees.Especes.ParId(Tribus.VAIRON);
            var cadre = Gabarits.CadreDEspece(espece != null ? espece.Rang : 1);
            largeur = cadre.Largeur;
            hauteur = cadre.Hauteur;
            for (var rang = 0; rang < Cortege.DANS_LA_FILE; rang++)
                file.Add(Briques.Poser(racine, "vairon du cortège " + rang, images[0], 0, 0, OrdreDeRendu.NAGEURS));
            Cortege = cortege;
            return true;
        }

        public void Arreter()
        {
            Briques.Vider(racine);
            file.Clear();
            Cortege = null;
        }

        public void Animer(double secondes)
        {
            if (Cortege == null) return;
            if (Cortege.EstFini(secondes)) { Arreter(); return; }
            for (var rang = 0; rang < file.Count; rang++)
            {
                var rendu = file[rang];
                if (rendu == null) continue;
                var ou = Cortege.Position(rang, secondes);
                rendu.enabled = ou != null;
                if (ou == null) continue;
                var (milieu, versLaDroite) = ou.Value;
                var gauche = milieu.X - largeur / 2;
                rendu.flipX = !versLaDroite;
                rendu.transform.localPosition = new Vector3(versLaDroite ? gauche : gauche + largeur, milieu.Y - hauteur / 2, 0f);
                // Immobile, la queue ne bat pas ; sinon, comme la troupe.
                var image = Cortege.Immobile ? 0 : (int)((secondes * 4 + rang * 0.7) % Gabarits.IMAGES_D_ESPECE);
                if (image < images.Length && images[image] != null) rendu.sprite = images[image];
            }
        }
    }
}
