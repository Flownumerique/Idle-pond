using System;
using IdlePond.Noyau;
using UnityEngine;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Revisiter les profondeurs découvertes (ticket #28) et les voir d'un coup d'œil (#29).
    /// Rien que la caméra : ni achat, ni récompense, ni progression. Dès qu'une deuxième
    /// profondeur est ouverte, deux gestes en haut à droite de la mare : remonter / redescendre
    /// d'une bande, et la vue d'ensemble. Loin du fond, « Revenir au fond » ramène à l'alevin ;
    /// une descente l'y ramène d'elle-même. Dans la vue d'ensemble, toucher une profondeur y
    /// va (la couche du toucher demande `Intercepter`), et la récolte attend le retour de près.
    /// </summary>
    public sealed class Visite
    {
        readonly VisualElement racine;
        readonly Func<Scene.SceneDeLaMare> scene;
        readonly VisualElement plusHaut;
        readonly VisualElement plusBas;
        readonly VisualElement auFond;
        readonly VisualElement ensemble;
        readonly VisualElement carte;
        readonly Label libelleDeLEnsemble;
        readonly Label ici;
        readonly Label aide;

        /// `ouvrirLaCarte` (ticket #41) : dans la vue d'ensemble, la carte des profondeurs.
        public Visite(VisualElement racine, Func<Scene.SceneDeLaMare> scene, Action ouvrirLaCarte = null)
        {
            this.racine = racine;
            this.scene = scene;
            racine.AddToClassList("visite");
            ensemble = Geste(E.VUE_D_ENSEMBLE, "visite-ensemble", BasculerLEnsemble, out libelleDeLEnsemble);
            carte = Geste(E.OUVRIR_LA_CARTE, "visite-carte", () => ouvrirLaCarte?.Invoke(), out _);
            plusHaut = Geste(E.VISITE_PLUS_HAUT, "visite-plus-haut", () => Aller(-1), out _);
            plusBas = Geste(E.VISITE_PLUS_BAS, "visite-plus-bas", () => Aller(+1), out _);
            auFond = Geste(E.VISITE_AU_FOND, "visite-au-fond", () => scene()?.Observer(null), out _);
            ici = Elements.Texte("doux sm visite-ici");
            aide = Elements.Texte("doux sm visite-aide", E.VUE_D_ENSEMBLE_AIDE);
            racine.Add(ici);
            racine.Add(aide);
            Elements.Montrer(racine, false);
        }

        VisualElement Geste(string texte, string nom, Action action, out Label libelle)
        {
            var geste = Elements.Conteneur("visite-geste", nom);
            libelle = Elements.Texte("sm", texte);
            geste.Add(libelle);
            geste.AddManipulator(new Clickable(action));
            racine.Add(geste);
            return geste;
        }

        void Aller(int sens)
        {
            var s = scene();
            if (s == null || s.BandesOuvertes <= 1) return;
            var fond = s.BandesOuvertes - 1;
            var actuelle = s.BandeObservee ?? fond;
            s.Observer(Math.Max(0, Math.Min(fond, actuelle + sens)));
        }

        void BasculerLEnsemble()
        {
            var s = scene();
            s?.MontrerLEnsemble(!s.VueDEnsemble);
        }

        /// La couche du toucher le demande avant de récolter : dans la vue d'ensemble, le toucher
        /// choisit une profondeur et revient de près. Hors d'elle, il ne prend rien.
        public bool Intercepter(Vector2 pointDuPanneau)
        {
            var s = scene();
            if (s == null || !s.VueDEnsemble) return false;
            var bande = s.BandeAuPoint(pointDuPanneau);
            if (bande.HasValue) s.Observer(bande);
            s.MontrerLEnsemble(false);
            return true;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var s = scene();
            var visible = s != null && etat.Cycle.PaliersOuverts > 1;
            Elements.Montrer(racine, visible);
            if (!visible) return;
            var vueDEnsemble = s.VueDEnsemble;
            var fond = Math.Max(0, etat.Cycle.PaliersOuverts - 1);
            var regardee = s.BandeObservee ?? fond;
            Elements.Poser(libelleDeLEnsemble, vueDEnsemble ? E.VUE_DE_PRES : E.VUE_D_ENSEMBLE);
            Elements.Montrer(plusHaut, !vueDEnsemble && regardee > 0);
            Elements.Montrer(plusBas, !vueDEnsemble && regardee < fond);
            Elements.Montrer(auFond, !vueDEnsemble && regardee < fond - 1);
            Elements.Montrer(ici, !vueDEnsemble && regardee < fond);
            Elements.Poser(ici, Format.Remplir(E.VISITE_ICI, Format.Profondeur(regardee)));
            Elements.Montrer(aide, vueDEnsemble);
            Elements.Montrer(carte, vueDEnsemble);
        }
    }
}
