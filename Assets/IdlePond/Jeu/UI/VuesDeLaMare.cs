using System;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Les vues de la mare (ticket #46) :
    /// - **normale** : tout ;
    /// - **minimaliste** : le mana et son débit, et un retour ;
    /// - **contemplation** : le décor et les poissons seuls, et un retour discret.
    ///
    /// Le moteur ne s'arrête pas : la mare produit, et toucher l'eau récolte comme avant. Rien ne
    /// s'achète sans bouton visible, car les raccourcis (Espace creuse) sont coupés dans ces vues.
    /// Les annonces attendent le retour. Ces vues se choisissent dans la pause ; Échap, ou le
    /// toucher du retour, les quitte. Ce sont des choix d'écran : elles ne sont pas gardées, et
    /// le jeu se relance en vue normale.
    /// </summary>
    public enum VueDeLaMare { Normale, Minimaliste, Contemplation }

    public sealed class VuesDeLaMare
    {
        public const string CLASSE_MINIMALISTE = "vue-minimaliste";
        public const string CLASSE_CONTEMPLATION = "vue-contemplation";

        readonly VisualElement racine;
        readonly VisualElement retour;
        readonly Action<VueDeLaMare> surChangement;

        public VueDeLaMare Vue { get; private set; } = VueDeLaMare.Normale;
        public bool Reduite => Vue != VueDeLaMare.Normale;

        public VuesDeLaMare(VisualElement racine, Action<VueDeLaMare> surChangement = null)
        {
            this.racine = racine;
            this.surChangement = surChangement;
            retour = Elements.Conteneur("retour-de-vue", "retour-de-vue");
            retour.Add(Elements.Texte("sm", E.REVENIR_A_LA_MARE));
            retour.AddManipulator(new Clickable(() => Choisir(VueDeLaMare.Normale)));
            racine?.Add(retour);
            Elements.Montrer(retour, false);
        }

        /// La classe posée sur la racine pour une vue, ou null pour la vue normale.
        public static string ClasseDe(VueDeLaMare vue) => vue switch
        {
            VueDeLaMare.Minimaliste => CLASSE_MINIMALISTE,
            VueDeLaMare.Contemplation => CLASSE_CONTEMPLATION,
            _ => null,
        };

        public void Choisir(VueDeLaMare vue)
        {
            if (vue == Vue) return;
            Vue = vue;
            if (racine != null)
            {
                racine.EnableInClassList(CLASSE_MINIMALISTE, vue == VueDeLaMare.Minimaliste);
                racine.EnableInClassList(CLASSE_CONTEMPLATION, vue == VueDeLaMare.Contemplation);
                retour.BringToFront();
            }
            Elements.Montrer(retour, Reduite);
            surChangement?.Invoke(vue);
        }
    }
}
