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
        readonly ScrollView defilement;
        readonly VisualElement contenu;
        VisualElement cadreDeScene;
        VisualElement informations;
        VisualElement creuser;
        VisualElement pierre;
        float largeurVoulue;
        static readonly CustomStyleProperty<float> LARGEUR_DES_COMMANDES = new CustomStyleProperty<float>("--largeur-commandes");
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
        readonly VisualElement appel;
        readonly Label repere;

        /// `ouvrirLaCarte` (ticket #41) : dans la vue d'ensemble, la carte des profondeurs.
        public Visite(VisualElement racine, Func<Scene.SceneDeLaMare> scene, Action ouvrirLaCarte = null)
        {
            this.racine = racine;
            this.scene = scene;
            racine.AddToClassList("visite");
            defilement = new ScrollView(ScrollViewMode.Vertical) { name = "visite-defilement" };
            defilement.AddToClassList("visite-defilement");
            defilement.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            defilement.verticalScrollerVisibility = ScrollerVisibility.Auto;
            contenu = defilement.contentContainer;
            racine.Add(defilement);
            contenu.RegisterCallback<GeometryChangedEvent>(_ => Disposer());
            racine.RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                if (e.customStyle.TryGetValue(LARGEUR_DES_COMMANDES, out var largeur) && largeur > 0)
                {
                    largeurVoulue = largeur;
                    racine.style.width = largeur;
                    Disposer();
                }
            });
            racine.RegisterCallback<AttachToPanelEvent>(_ => BrancherLaDisposition());
            racine.RegisterCallback<DetachFromPanelEvent>(_ => DebrancherLaDisposition());
            racine.RegisterCallback<GeometryChangedEvent>(_ => Disposer());
            var cadrages = Elements.Conteneur("visite-cadrages", "visite-cadrages");
            contenu.Add(cadrages);
            surLeHeros = PuceDeCadrage(cadrages, E.CADRAGE_HEROS, "cadrage-heros", () => scene()?.Choisir(Scene.ModeDeCadrage.Heros));
            surLeLieu = PuceDeCadrage(cadrages, E.CADRAGE_LIEU, "cadrage-lieu", () => scene()?.Choisir(Scene.ModeDeCadrage.Lieu));
            ensemble = PuceDeCadrage(cadrages, E.VUE_D_ENSEMBLE, "visite-ensemble", BasculerLEnsemble);
            // #30 : explorer la Noue élargie, en largeur, dans le cadrage « le lieu ».
            var lateral = Elements.Conteneur("visite-lateral", "visite-lateral");
            contenu.Add(lateral);
            aGauche = PuceDeCadrage(lateral, E.EXPLORER_A_GAUCHE, "visite-a-gauche", () => Explorer(-1));
            aDroite = PuceDeCadrage(lateral, E.EXPLORER_A_DROITE, "visite-a-droite", () => Explorer(+1));
            carte = Geste(E.OUVRIR_LA_CARTE, "visite-carte", () => ouvrirLaCarte?.Invoke(), out _);
            plusHaut = Geste(E.VISITE_PLUS_HAUT, "visite-plus-haut", () => Aller(-1), out _);
            plusBas = Geste(E.VISITE_PLUS_BAS, "visite-plus-bas", () => Aller(+1), out _);
            auFond = Geste(E.RECENTRER_HEROS, "visite-au-fond", () => scene()?.RecentrerSurLeHeros(), out _);
            appel = Geste(E.FAIRE_VENIR_HEROS, "visite-appel", () => scene()?.FaireVenirLeHeros(), out _);
            repere = Elements.Texte("doux sm visite-repere", "", "visite-repere");
            contenu.Add(repere);
            var zoom = Elements.Conteneur("visite-cadrages");
            contenu.Add(zoom);
            PuceDeCadrage(zoom, E.ZOOM_MOINS, "visite-dezoomer", () => scene()?.ZoomerLaCamera(0.8));
            PuceDeCadrage(zoom, E.ZOOM_PLUS, "visite-zoomer", () => scene()?.ZoomerLaCamera(1.25));
            ici = Elements.Texte("doux sm visite-ici");
            aide = Elements.Texte("doux sm visite-aide", E.AIDE_NAVIGATION_LIBRE);
            contenu.Add(ici);
            contenu.Add(aide);
            Elements.Montrer(racine, false);
        }

        void BrancherLaDisposition()
        {
            if (cadreDeScene != null || racine.panel == null) return;
            var parent = racine.parent;
            cadreDeScene = parent?.Q<VisualElement>("scene");
            informations = parent?.Q<VisualElement>("informations-de-la-mare");
            creuser = parent?.Q<VisualElement>("creuser");
            pierre = parent?.Q<VisualElement>("pierre");
            foreach (var e in new[] { cadreDeScene, informations, creuser, pierre })
                e?.RegisterCallback<GeometryChangedEvent>(SurGeometrie);
        }

        void DebrancherLaDisposition()
        {
            foreach (var e in new[] { cadreDeScene, informations, creuser, pierre })
                e?.UnregisterCallback<GeometryChangedEvent>(SurGeometrie);
            cadreDeScene = informations = creuser = pierre = null;
        }

        void SurGeometrie(GeometryChangedEvent _) => Disposer();

        static RectangleDeLaVisite RectangleLu(VisualElement e)
        {
            if (e == null || e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return null;
            var b = e.worldBound;
            return new RectangleDeLaVisite(b.x, b.y, b.width, b.height);
        }

        void Disposer()
        {
            var cadre = RectangleLu(cadreDeScene);
            if (racine.parent == null || cadre == null || !(cadre.Largeur > 0) || !(cadre.Hauteur > 0)) return;
            // Les dimensions voulues viennent des jetons USS. La hauteur du ScrollView seule
            // change : une liste longue se parcourt sans passer sur les autres commandes.
            var largeur = largeurVoulue;
            if (!(largeur > 0)) return;
            var marge = racine.resolvedStyle.marginRight;
            var bas = cadre.Bas;
            foreach (var e in new[] { creuser, pierre })
            {
                var obstacle = RectangleLu(e);
                if (obstacle != null && obstacle.Largeur > 0 && obstacle.Hauteur > 0)
                    bas = Math.Min(bas, obstacle.Y);
            }
            var disposition = DispositionDeLaVisite.Placer(cadre, RectangleLu(informations), largeur, largeur / 2, marge, bas);
            var origine = racine.parent.worldBound.position;
            racine.style.left = (float)disposition.X - origine.x - racine.resolvedStyle.marginLeft;
            racine.style.top = (float)disposition.Y - origine.y - racine.resolvedStyle.marginTop;
            racine.style.right = StyleKeyword.Auto;
            // MaxWidth garde la largeur USS comme souhait, même après un panneau étroit.
            racine.style.maxWidth = (float)disposition.Largeur;
            var bord = racine.resolvedStyle.paddingTop + racine.resolvedStyle.paddingBottom;
            var disponible = (float)Math.Max(0, disposition.Hauteur - bord);
            var hauteurDuContenu = contenu.resolvedStyle.height;
            defilement.style.height = hauteurDuContenu > 0 ? Math.Min(hauteurDuContenu, disponible) : disponible;
            defilement.style.maxHeight = disponible;
        }

        VisualElement Geste(string texte, string nom, Action action, out Label libelle)
        {
            var geste = Elements.Conteneur("visite-geste", nom);
            libelle = Elements.Texte("sm", texte);
            geste.Add(libelle);
            geste.AddManipulator(new Clic(action));
            contenu.Add(geste);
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

        /// Compatibilité des commandes de visite : le geste parcourt les deux axes.
        public bool Glisser(Vector2 depart, Vector2 arrivee)
        {
            if (!EstUnGlisser(arrivee - depart)) return false;
            scene()?.GlisserLaCamera(arrivee - depart);
            return true;
        }

        public const float SEUIL_DU_GLISSER = GestesSurLaMare.SEUIL;
        public static bool EstUnGlisser(Vector2 d) => d.sqrMagnitude >= SEUIL_DU_GLISSER * SEUIL_DU_GLISSER;

        public bool Molette(float deltaY, long horodatageMs, float deltaX = 0f, bool controle = false)
        {
            var s = scene();
            if (s == null) return false;
            if (controle) s.ZoomerLaCamera(Math.Exp(-deltaY * 0.06));
            else s.DeplacerLaCamera(deltaX * 12, -deltaY * 12, false);
            return true;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var s = scene();
            Elements.Montrer(racine, s != null);
            if (s == null) return;
            BrancherLaDisposition();
            Disposer();
            var plusieurs = etat.Cycle.PaliersOuverts > 1;
            var vueDEnsemble = s.VueDEnsemble;
            Elements.Marquer(surLeHeros, "actif", s.Mode == Scene.ModeDeCadrage.Heros);
            Elements.Marquer(surLeLieu, "actif", s.Mode == Scene.ModeDeCadrage.Lieu);
            Elements.Marquer(ensemble, "actif", vueDEnsemble);
            Elements.Montrer(ensemble, plusieurs);
            MontrerLExploration();
            var fond = Math.Max(0, etat.Cycle.PaliersOuverts - 1);
            var regardee = s.BandeObservee ?? fond;
            Elements.Montrer(auFond, !s.Navigation.SuitLeHeros || s.HerosHorsChamp);
            Elements.Montrer(appel, !s.Navigation.SuitLeHeros);
            appel.SetEnabled(s.Heros != null && !s.Heros.EnRenouveau);
            Elements.Montrer(repere, s.HerosHorsChamp);
            if (s.HerosHorsChamp && s.Rendu?.Champ != null && s.Heros != null)
            {
                var c = s.Rendu.Champ;
                var p = s.Heros.Centre;
                var dx = p.X < c.Gauche ? "←" : p.X > c.Gauche + c.Largeur ? "→" : "";
                var dy = p.Y > c.Haut ? "↑" : p.Y < c.Bas ? "↓" : "";
                Elements.Poser(repere, Format.Remplir(E.DIRECTION_HEROS, dy + dx, Format.Profondeur(s.BandeDuHeros)));
            }
            if (!plusieurs)
            {
                foreach (var e in new VisualElement[] { plusHaut, plusBas, ici, aide, carte }) Elements.Montrer(e, false);
                return;
            }
            Elements.Montrer(plusHaut, !vueDEnsemble && regardee > 0);
            Elements.Montrer(plusBas, !vueDEnsemble && regardee < fond);
            Elements.Montrer(ici, !vueDEnsemble && regardee < fond);
            Elements.Poser(ici, Format.Remplir(E.VISITE_ICI, Format.Profondeur(regardee)));
            Elements.Montrer(aide, vueDEnsemble);
            Elements.Montrer(carte, vueDEnsemble);
        }
    }
}
