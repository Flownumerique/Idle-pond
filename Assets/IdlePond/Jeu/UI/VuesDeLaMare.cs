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
    ///
    /// Revue #66 (§6) : les gestes de cadrage (#28/#29 — de près, plus haut/plus bas, vue
    /// d'ensemble) restent accessibles à la demande dans ces vues, par un bouton « Cadrer »
    /// discret, dès qu'une deuxième profondeur est ouverte. Ils ne touchent que la caméra.
    /// </summary>
    public enum VueDeLaMare { Normale, Minimaliste, Contemplation }

    public sealed class VuesDeLaMare
    {
        public const string CLASSE_MINIMALISTE = "vue-minimaliste";
        public const string CLASSE_CONTEMPLATION = "vue-contemplation";
        /// Posée sur la racine quand le joueur a demandé les gestes de cadrage dans une vue réduite.
        public const string CLASSE_CADRAGE = "cadrage-demande";

        readonly VisualElement racine;
        readonly VisualElement retour;
        readonly VisualElement cadrer;
        readonly Label libelleDeCadrer;
        readonly Action<VueDeLaMare> surChangement;
        bool cadragePossible;

        /// Vrai quand les gestes de cadrage sont montrés dans une vue réduite.
        public bool CadrageDemande { get; private set; }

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

            cadrer = Elements.Conteneur("retour-de-vue cadrer-la-vue", "cadrer-la-vue");
            libelleDeCadrer = Elements.Texte("sm", E.CADRER_LA_VUE);
            cadrer.Add(libelleDeCadrer);
            cadrer.AddManipulator(new Clickable(() => DemanderLeCadrage(!CadrageDemande)));
            racine?.Add(cadrer);
            Elements.Montrer(cadrer, false);
        }

        /// Montre ou cache les gestes de cadrage dans la vue réduite ; sans effet en vue normale.
        public void DemanderLeCadrage(bool demande)
        {
            CadrageDemande = demande && Reduite && cadragePossible;
            racine?.EnableInClassList(CLASSE_CADRAGE, CadrageDemande);
            Elements.Poser(libelleDeCadrer, CadrageDemande ? E.CADRER_FINI : E.CADRER_LA_VUE);
        }

        /// L'état de la partie : le cadrage n'a de sens qu'à partir de deux profondeurs ouvertes.
        public void Rafraichir(IdlePond.Noyau.EtatJeu etat)
        {
            var possible = etat != null && etat.Cycle.PaliersOuverts > 1;
            if (possible == cadragePossible) return;
            cadragePossible = possible;
            Elements.Montrer(cadrer, Reduite && cadragePossible);
            if (!possible) DemanderLeCadrage(false);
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
                cadrer.BringToFront();
            }
            Elements.Montrer(retour, Reduite);
            Elements.Montrer(cadrer, Reduite && cadragePossible);
            DemanderLeCadrage(false);
            surChangement?.Invoke(vue);
        }
    }
}
