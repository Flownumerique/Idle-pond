using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — les retours visuels des événements de jeu (ROADMAP, chantier 6) : la roche qui
    /// cède quand on creuse, la couronne d'or d'un seuil, l'éclair d'une tribu ralliée, la vase
    /// qui monte quand l'eau se trouble. Des gerbes de points (l'éclat de deux pixels teinté),
    /// calculées par `Gerbes`, pur et testé. Un éclair, puis plus rien.
    /// </summary>
    public sealed class RetoursVisuels
    {
        /// Au-delà, une gerbe de plus ne se verrait pas : les verbes peuvent creuser ou monter
        /// des dizaines de fois d'un coup.
        public const int GERBES_AU_PLUS = 12;

        readonly Transform racine;
        readonly CatalogueDArt catalogue;
        readonly List<Gerbe> enCours = new List<Gerbe>();
        readonly List<SpriteRenderer> pieces = new List<SpriteRenderer>();
        /// Le matériau éclairé d'origine des pièces, pour y revenir quand une pièce qui
        /// brillait sert à une gerbe qui ne brille pas.
        Material eclaire;

        public RetoursVisuels(Transform parent, CatalogueDArt catalogue)
        {
            racine = new GameObject("Retours visuels").transform;
            racine.SetParent(parent, false);
            this.catalogue = catalogue;
        }

        public int EnCours => enCours.Count;

        /// #99 : l'écho des automatismes devient un point fixe en mouvement réduit.
        public Func<bool> MouvementReduit { get; set; }

        public void Recevoir(IEnumerable<EvenementDeJeu> evenements, double instant, int bandesOuvertes, Func<string, Pixel> centreDe)
        {
            var reduit = MouvementReduit != null && MouvementReduit();
            foreach (var e in evenements)
            {
                if (e.Genre == GenreDEvenement.Renaissance) { enCours.Clear(); continue; }
                // #141 : la relique rapportée a sa propre gerbe, en plus des étincelles du retour.
                Ajouter(Gerbes.DeLaRelique(e, instant, reduit));
                var gerbe = Gerbes.De(e, instant, bandesOuvertes, centreDe, reduit);
                if (gerbe == null || Gerbes.EchoDeTrop(enCours, gerbe)) continue;
                if (enCours.Count >= GERBES_AU_PLUS) enCours.RemoveAt(0);
                enCours.Add(gerbe);
            }
        }

        /// Une gerbe qui ne vient pas d'un événement de jeu : l'onde d'un toucher, le guidage
        /// des premiers gestes (ticket #21).
        public void Ajouter(Gerbe gerbe)
        {
            if (gerbe == null) return;
            if (enCours.Count >= GERBES_AU_PLUS) enCours.RemoveAt(0);
            enCours.Add(gerbe);
        }

        /// Les gerbes en cours de ce genre, pour les tests.
        public int EnCoursDe(GenreDeGerbe genre) => enCours.Count(g => g.Genre == genre);

        /// Retirer les gerbes en cours de ces genres (l'indice du refuge, quand le bord a bougé).
        public void Retirer(params GenreDeGerbe[] genres) => enCours.RemoveAll(g => Array.IndexOf(genres, g.Genre) >= 0);

        public void Animer(double instant)
        {
            enCours.RemoveAll(g => Gerbes.EstFinie(g, instant));
            var utilisees = 0;
            if (catalogue != null && catalogue.Eclat != null)
                foreach (var gerbe in enCours)
                {
                    var couleurs = Gerbes.CouleursDe(gerbe);
                    foreach (var p in Gerbes.Points(gerbe, instant))
                    {
                        if (utilisees == pieces.Count)
                        {
                            var neuve = Briques.Poser(racine, "eclat", catalogue.Eclat, 0, 0, OrdreDeRendu.PARTICULES);
                            if (eclaire == null) eclaire = neuve.sharedMaterial;
                            pieces.Add(neuve);
                        }
                        var piece = pieces[utilisees++];
                        if (!piece.gameObject.activeSelf) piece.gameObject.SetActive(true);
                        piece.transform.localPosition = new Vector3(p.X, p.Y, 0f);
                        piece.color = Briques.Couleur(couleurs[p.Couleur]);
                        var materiau = Gerbes.Brille(gerbe.Genre, p.Couleur) && catalogue.SansLumiere != null ? catalogue.SansLumiere : eclaire;
                        if (piece.sharedMaterial != materiau) piece.sharedMaterial = materiau;
                    }
                }
            for (var i = utilisees; i < pieces.Count; i++)
                if (pieces[i] != null && pieces[i].gameObject.activeSelf) pieces[i].gameObject.SetActive(false);
        }
    }
}
