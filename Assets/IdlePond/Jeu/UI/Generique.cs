using System;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le générique (2026-12-02, spec « la fin ») : à l'ouverture du chapitre « Franchir », il
    /// passe devant tout — ce qu'il est devenu, « Merci d'avoir joué », puis « La mare
    /// continue », qui rend la partie intacte (décidé par l'auteur : la partie continue). Une
    /// couche comme l'accueil et la pause ; la mare vit derrière.
    /// </summary>
    public sealed class Generique
    {
        const long DUREE_DU_FONDU_MS = 250;

        readonly VisualElement racine;
        readonly Func<bool> mouvementReduit;
        readonly Action surFermeture;

        public bool Ouvert { get; private set; }

        public Generique(VisualElement racine, Func<bool> mouvementReduit, Action surFermeture)
        {
            this.racine = racine;
            this.mouvementReduit = mouvementReduit;
            this.surFermeture = surFermeture;
            racine.AddToClassList("accueil");
            racine.AddToClassList("generique");

            var colonne = Elements.Conteneur("accueil-colonne");
            colonne.Add(Elements.Texte("titre accueil-titre generique-titre", E.GENERIQUE_TITRE));
            foreach (var texte in new[] { E.GENERIQUE_TEXTE_1, E.GENERIQUE_TEXTE_2, E.GENERIQUE_TEXTE_3 })
                colonne.Add(Elements.Texte("base generique-texte", texte));
            colonne.Add(Elements.Texte("doux base accueil-sous-titre generique-merci", E.GENERIQUE_MERCI));

            var continuer = Elements.Conteneur("bouton accueil-principal", "generique-continuer");
            continuer.Add(Elements.Texte("base titre accueil-principal-texte", E.GENERIQUE_CONTINUER));
            continuer.AddManipulator(new Clickable(Fermer));
            colonne.Add(continuer);

            // Le texte est long pour un téléphone en paysage : il défile, et le bouton reste atteignable.
            var defilement = new ScrollView(ScrollViewMode.Vertical) { name = "generique-defilement" };
            defilement.AddToClassList("generique-defilement");
            defilement.Add(colonne);
            racine.Add(defilement);
            Elements.Montrer(racine, false);
        }

        public void Ouvrir()
        {
            Ouvert = true;
            racine.RemoveFromClassList("accueil-sortant");
            Elements.Montrer(racine, true);
        }

        /// « La mare continue » : la couche se fond, puis disparaît.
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
