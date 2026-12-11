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
    ///
    /// Navigation du 2026-12-08 : trois cadrages indépendants des menus, en puces — le héros
    /// de près, le lieu (la vue principale), l'ensemble de la mare et de ses profondeurs. Le
    /// héros et le lieu se choisissent dès la première profondeur ; l'ensemble, dès la
    /// deuxième. Remonter, redescendre et la carte complètent ces cadrages.
    /// </summary>
    public sealed class Visite
    {
        readonly VisualElement racine;
        readonly Func<Scene.SceneDeLaMare> scene;
        readonly VisualElement plusHaut;
        readonly VisualElement plusBas;
        readonly VisualElement auFond;
        readonly VisualElement ensemble;
        readonly VisualElement surLeHeros;
        readonly VisualElement surLeLieu;
        readonly VisualElement carte;
        readonly VisualElement aGauche;
        readonly VisualElement aDroite;
        readonly Label ici;
        readonly Label aide;

        /// `ouvrirLaCarte` (ticket #41) : dans la vue d'ensemble, la carte des profondeurs.
        public Visite(VisualElement racine, Func<Scene.SceneDeLaMare> scene, Action ouvrirLaCarte = null)
        {
            this.racine = racine;
            this.scene = scene;
            racine.AddToClassList("visite");
            var cadrages = Elements.Conteneur("visite-cadrages", "visite-cadrages");
            racine.Add(cadrages);
            surLeHeros = PuceDeCadrage(cadrages, E.CADRAGE_HEROS, "cadrage-heros", () => scene()?.Choisir(Scene.ModeDeCadrage.Heros));
            surLeLieu = PuceDeCadrage(cadrages, E.CADRAGE_LIEU, "cadrage-lieu", () => scene()?.Choisir(Scene.ModeDeCadrage.Lieu));
            ensemble = PuceDeCadrage(cadrages, E.VUE_D_ENSEMBLE, "visite-ensemble", BasculerLEnsemble);
            // #30 : explorer la Noue élargie, en largeur, dans le cadrage « le lieu ».
            var lateral = Elements.Conteneur("visite-lateral", "visite-lateral");
            racine.Add(lateral);
            aGauche = PuceDeCadrage(lateral, E.EXPLORER_A_GAUCHE, "visite-a-gauche", () => Explorer(-1));
            aDroite = PuceDeCadrage(lateral, E.EXPLORER_A_DROITE, "visite-a-droite", () => Explorer(+1));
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
            geste.AddManipulator(new Clic(action));
            racine.Add(geste);
            return geste;
        }

        /// Une puce de cadrage : allumée quand c'est le cadrage choisi.
        static VisualElement PuceDeCadrage(VisualElement parent, string texte, string nom, Action action)
        {
            var puce = Elements.Conteneur("visite-geste visite-cadrage", nom);
            puce.Add(Elements.Texte("sm", texte));
            puce.AddManipulator(new Clic(action));
            parent.Add(puce);
            return puce;
        }

        void Aller(int sens)
        {
            var s = scene();
            if (s == null || s.BandesOuvertes <= 1) return;
            var fond = s.BandesOuvertes - 1;
            var actuelle = s.BandeObservee ?? fond;
            s.Observer(Math.Max(0, Math.Min(fond, actuelle + sens)));
        }

        /// Un pas d'exploration, puis les flèches disent ce qui reste à voir de chaque côté.
        void Explorer(int sens)
        {
            scene()?.Explorer(sens);
            MontrerLExploration();
        }

        void MontrerLExploration()
        {
            var s = scene();
            Elements.Montrer(aGauche, s != null && s.PeutExplorer(-1));
            Elements.Montrer(aDroite, s != null && s.PeutExplorer(+1));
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

        /// <summary>
        /// Le glisser du doigt (#30) : un geste surtout horizontal et assez long explore la Noue
        /// élargie d'un pas, comme les flèches — le doigt tire l'eau : glisser vers la gauche
        /// montre ce qui est à droite. Le toucher du départ a déjà récolté (il récolte à l'appui) :
        /// c'est le geste de base de la mare, glisser ne le retire pas. Faux si ce n'est pas un
        /// glisser, ou s'il n'y a rien à voir de ce côté.
        /// </summary>
        public bool Glisser(Vector2 depart, Vector2 arrivee)
        {
            var s = scene();
            var d = arrivee - depart;
            if (s == null || s.VueDEnsemble || !EstUnGlisser(d)) return false;
            var sens = d.x < 0 ? +1 : -1;
            if (!s.PeutExplorer(sens)) return false;
            Explorer(sens);
            return true;
        }

        /// Assez long (en unités du panneau) et deux fois plus large que haut.
        public static bool EstUnGlisser(Vector2 d) => Math.Abs(d.x) >= SEUIL_DU_GLISSER && Math.Abs(d.x) >= 2 * Math.Abs(d.y);

        public const float SEUIL_DU_GLISSER = 80f;

        long derniereMolette = long.MinValue;
        const long PAUSE_DE_LA_MOLETTE_MS = 250;

        /// La molette de la souris change de cadrage d'un cran (alternative aux puces, #29).
        /// Les rafales d'une molette libre ou d'un pavé tactile ne comptent que pour un cran.
        /// La molette horizontale (#30) explore la Noue élargie d'un pas, quand elle est explorable.
        public bool Molette(float deltaY, long horodatageMs, float deltaX = 0f)
        {
            var s = scene();
            var lateral = Math.Abs(deltaX) > Math.Abs(deltaY);
            if (s == null || (lateral ? deltaX : deltaY) == 0f) return false;
            if (lateral && !s.PeutExplorer(Math.Sign(deltaX))) return false;
            if (derniereMolette != long.MinValue && horodatageMs >= derniereMolette && horodatageMs - derniereMolette < PAUSE_DE_LA_MOLETTE_MS) return true;
            derniereMolette = horodatageMs;
            if (lateral) Explorer(Math.Sign(deltaX));
            else s.Choisir(Scene.Cadrage.ApresLaMolette(s.Mode, deltaY, s.BandesOuvertes > 1));
            return true;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var s = scene();
            Elements.Montrer(racine, s != null);
            if (s == null) return;
            var plusieurs = etat.Cycle.PaliersOuverts > 1;
            var vueDEnsemble = s.VueDEnsemble;
            Elements.Marquer(surLeHeros, "actif", s.Mode == Scene.ModeDeCadrage.Heros);
            Elements.Marquer(surLeLieu, "actif", s.Mode == Scene.ModeDeCadrage.Lieu);
            Elements.Marquer(ensemble, "actif", vueDEnsemble);
            Elements.Montrer(ensemble, plusieurs);
            MontrerLExploration();
            var fond = Math.Max(0, etat.Cycle.PaliersOuverts - 1);
            var regardee = s.BandeObservee ?? fond;
            if (!plusieurs)
            {
                foreach (var e in new VisualElement[] { plusHaut, plusBas, auFond, ici, aide, carte }) Elements.Montrer(e, false);
                return;
            }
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
