using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using T = IdlePond.Noyau.Donnees.Textes;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le préambule (navigation du 2026-12-08, tickets #21/#22) : à la toute première entrée
    /// dans la mare, le premier chapitre du récit — celui qui s'ouvre à la naissance, « La
    /// première heure » — se lit en grand, une fois, avant le premier geste. Aucun texte neuf :
    /// le titre et le texte sont ceux du chapitre ; ni voix, ni guide, ni esprit du Sel.
    ///
    /// Il prend la place de l'annonce de ce chapitre (elle ne se montre pas en plus) et ne
    /// paraît que si l'on est entré par l'accueil d'une première partie : une partie reprise,
    /// une renaissance ou un retour ne le rejouent jamais. Passable d'un toucher, d'Échap ou
    /// d'Entrée ; il se relit ensuite dans le Carnet. Le guidage dans la mare prend la suite.
    /// </summary>
    public sealed class Preambule
    {
        public const string CHAPITRE = "chapitre-la-premiere-heure";
        public const string ANNONCE = Partie.ANNONCE_DE_CHAPITRE + CHAPITRE;

        const long DUREE_DU_FONDU_MS = 250;

        readonly VisualElement racine;
        readonly Func<bool> mouvementReduit;
        readonly Action surFermeture;

        public bool Ouvert { get; private set; }

        /// Le préambule s'ouvre-t-il ? Seulement attendu (première partie, entrée par l'accueil)
        /// et si le premier chapitre attend d'être annoncé.
        public static bool AOuvrir(bool attendu, IReadOnlyCollection<string> aAnnoncer) =>
            attendu && aAnnoncer != null && System.Linq.Enumerable.Contains(aAnnoncer, ANNONCE);

        public Preambule(VisualElement racine, Func<bool> mouvementReduit, Action surFermeture)
        {
            this.racine = racine;
            this.mouvementReduit = mouvementReduit;
            this.surFermeture = surFermeture;
            racine.AddToClassList("accueil");
            racine.AddToClassList("generique");
            racine.AddToClassList("preambule");

            var (titre, texte) = T.DuChapitre(CHAPITRE);
            var colonne = Elements.Conteneur("accueil-colonne");
            colonne.Add(Elements.Texte("titre accueil-titre preambule-titre", titre, "preambule-titre"));
            colonne.Add(Elements.Texte("base generique-texte", texte, "preambule-texte"));

            var entrer = Elements.Conteneur("bouton accueil-principal", "preambule-entrer");
            entrer.Add(Elements.Texte("base titre accueil-principal-texte", E.PREAMBULE_ENTRER));
            entrer.AddManipulator(new Clickable(Fermer));
            colonne.Add(entrer);

            var defilement = new ScrollView(ScrollViewMode.Vertical) { name = "preambule-defilement" };
            defilement.AddToClassList("generique-defilement");
            defilement.Add(colonne);
            racine.Add(defilement);
            // Passable : un toucher n'importe où suffit.
            racine.AddManipulator(new Clickable(Fermer));
            Elements.Montrer(racine, false);
        }

        public void Ouvrir()
        {
            Ouvert = true;
            racine.RemoveFromClassList("accueil-sortant");
            Elements.Montrer(racine, true);
        }

        public void Fermer()
        {
            if (!Ouvert) return;
            Ouvert = false;
            racine.AddToClassList("accueil-sortant");
            surFermeture?.Invoke();
            racine.schedule.Execute(() =>
            {
                if (!Ouvert) Elements.Montrer(racine, false);
            }).StartingIn(mouvementReduit() ? 0 : DUREE_DU_FONDU_MS);
        }
    }
}
