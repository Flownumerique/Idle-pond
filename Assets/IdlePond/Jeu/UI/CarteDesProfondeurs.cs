using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    public sealed class CarteDesProfondeurs
    {
        sealed class Rangee
        {
            public VisualElement Racine;
            public Label EnTete;
            public VisualElement Lieu;
            public Label Maitrise;
            public Label Bonus;
            public Label Accueillis;
            /// #41 : la tribu qui voyage vers ce lieu, et quand elle revient.
            public Label Voyage;
            public Label Profondeur;
            public Label Faune;
            public Label Marque;
            public int Bande;
            /// Le lieu de la rangée, posé à chaque rafraîchissement : le lien des bonus le vise.
            public string LieuId;
        }

        readonly VisualElement racine;
        readonly ScrollView liste;
        readonly VisualElement aVenir;
        readonly List<Rangee> rangees = new List<Rangee>();
        readonly Func<Scene.SceneDeLaMare> scene;
        readonly Action<string> surBonus;
        readonly CoupeInteractive coupe;
        readonly ScrollView defilementCoupe;
        readonly Label resume;
        readonly VisualElement modeCoupe;
        readonly VisualElement modeListe;
        readonly Action<string> surCavite;
        readonly VisualElement passage;
        readonly Label etatPassage;
        VisualElement focusAvantCarte;
        bool enCoupe = true;
        bool toucheRetenue;
        public bool Ouverte { get; private set; }
        public bool EnCoupe => enCoupe;
        /// Une activation peut fermer la carte avant Update : sa touche ne doit pas alors
        /// devenir un raccourci de la mare dans la même image (notamment Espace pour creuser).
        /// Le planificateur d'UI Toolkit la relâche après les Update de l'image, sans lire `Time`.
        public bool RetientLesRaccourcis => Ouverte || toucheRetenue;
        public Func<string, UnityEngine.Sprite> SpriteDeLEspece { get => coupe.SpriteDeLEspece; set => coupe.SpriteDeLEspece = value; }

        /// `surBonus` : ouvre les bonus du lieu de la rangée (ticket #32 ; revue Exploration :
        /// le lien vise ce lieu-là, pas la liste en général), sans rien acheter.
        public CarteDesProfondeurs(VisualElement racine, Func<Scene.SceneDeLaMare> scene, Action<string> surBonus = null, Action<string> surCavite = null)
        {
            this.surBonus = surBonus;
            this.surCavite = surCavite;
            this.racine = racine;
            this.scene = scene;
            racine.AddToClassList("carte-des-profondeurs");
            racine.RegisterCallback<KeyDownEvent>(_ =>
            {
                toucheRetenue = true;
                racine.schedule.Execute(() => toucheRetenue = false);
            }, TrickleDown.TrickleDown);
            var tete = Elements.Conteneur("carte-des-profondeurs-tete");
            tete.Add(Elements.Texte("titre base carte-titre", E.CARTE_DES_PROFONDEURS));
            var fermer = Elements.Conteneur("carte-des-profondeurs-fermer", "carte-fermer");
            fermer.Add(new Icone(Icones.CROIX));
            fermer.AddManipulator(new Clic(() => Ouvrir(false)));
            tete.Add(fermer);
            racine.Add(tete);
            resume = Elements.Texte("doux sm carte-resume", "", "carte-resume");
            racine.Add(resume);
            var modes = Elements.Conteneur("filtres carte-modes");
            modeCoupe = Elements.Conteneur("filtre", "carte-mode-coupe");
            modeCoupe.Add(Elements.Texte("sm", E.CARTE_MODE_COUPE));
            modeCoupe.AddManipulator(new Clic(() => ChoisirLaVue(true)));
            modeListe = Elements.Conteneur("filtre", "carte-mode-liste");
            modeListe.Add(Elements.Texte("sm", E.CARTE_MODE_LISTE));
            modeListe.AddManipulator(new Clic(() => ChoisirLaVue(false)));
            modes.Add(modeCoupe);
            modes.Add(modeListe);
            racine.Add(modes);
            defilementCoupe = new ScrollView(ScrollViewMode.Vertical) { name = "carte-defilement-coupe" };
            defilementCoupe.AddToClassList("carte-des-profondeurs-liste");
            coupe = new CoupeInteractive { SurChoix = ChoisirLaCible };
            defilementCoupe.Add(coupe.Racine);
            defilementCoupe.Add(Elements.Texte("doux xs", E.CARTE_LEGENDE));
            racine.Add(defilementCoupe);
            liste = new ScrollView(ScrollViewMode.Vertical) { name = "carte-liste" };
            liste.AddToClassList("carte-des-profondeurs-liste");
            liste.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            liste.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            liste.RegisterCallback<FocusInEvent>(evt =>
            {
                if (evt.target is VisualElement cible && liste.contentContainer.Contains(cible)) liste.ScrollTo(cible);
            });
            racine.Add(liste);
            passage = Elements.Conteneur("carte-ligne", "carte-fiche-passage");
            passage.Add(Elements.Texte("sm", E.PASSAGE_DES_LOCHES_NOM));
            etatPassage = Elements.Texte("doux xs");
            passage.Add(etatPassage);
            passage.AddManipulator(new Clic(() =>
            {
                if (surCavite != null) { Ouvrir(false); surCavite(RegistreDesCavites.PASSAGE_DES_LOCHES); }
            }));
            aVenir = Elements.Conteneur("carte-ligne carte-a-venir", "carte-a-venir");
            aVenir.Add(Elements.Texte("doux sm", E.INCONNU));
            var auFond = Elements.Conteneur("lien carte-au-fond", "carte-au-fond");
            auFond.Add(Elements.Texte("sm", E.VISITE_AU_FOND));
            auFond.AddManipulator(new Clic(() => Aller(Math.Max(0, (scene()?.BandesOuvertes ?? 1) - 1))));
            var retours = Elements.Conteneur("carte-retours");
            retours.Add(auFond);
            var versHeros = Elements.Conteneur("lien carte-au-fond", "carte-vers-heros");
            versHeros.Add(Elements.Texte("sm", E.RECENTRER_HEROS));
            versHeros.AddManipulator(new Clic(() => { scene()?.RecentrerSurLeHeros(); Ouvrir(false); }));
            retours.Add(versHeros);
            racine.Add(retours);
            ChoisirLaVue(true);
            Elements.Montrer(racine, false);
        }

        public void Ouvrir(bool ouvrir)
        {
            if (Ouverte == ouvrir) return;
            if (ouvrir) focusAvantCarte = racine.panel?.focusController?.focusedElement as VisualElement;
            Ouverte = ouvrir;
            Elements.Montrer(racine, ouvrir);
            if (ouvrir) racine.schedule.Execute(() => { if (Ouverte) (enCoupe ? modeCoupe : modeListe).Focus(); });
            else RendreLeFocus();
        }

        static bool PeutRecevoirLeFocus(VisualElement element)
        {
            if (element?.panel == null || !element.focusable || !element.enabledInHierarchy) return false;
            for (var e = element; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }

        void RendreLeFocus()
        {
            // Le bouton d'ouverture peut appartenir au volet désormais fermé, ou le format
            // avoir changé. Rendre un accès visible, dans la navigation PC ou dans le dock.
            var arbre = racine.panel?.visualTree;
            var navigation = arbre?.Q<VisualElement>("navigation-debloquer")?.Q<VisualElement>(className: "navigation-categorie");
            var dock = arbre?.Q<VisualElement>("dock-explorer");
            foreach (var cible in new[] { focusAvantCarte, navigation, dock })
                if (PeutRecevoirLeFocus(cible)) { cible.Focus(); return; }
        }

        public void ChoisirLaVue(bool montrerCoupe)
        {
            enCoupe = montrerCoupe;
            Elements.Montrer(defilementCoupe, enCoupe);
            Elements.Montrer(liste, !enCoupe);
            Elements.Marquer(modeCoupe, "actif", enCoupe);
            Elements.Marquer(modeListe, "actif", !enCoupe);
        }

        void ChoisirLaCible(CibleDeLaCoupe cible)
        {
            var s = scene();
            if (s == null) return;
            if (cible.Cavite != null)
            {
                // Revalidation de l'accès au clic ; les données de l'image peuvent être périmées.
                if (s.ObserverLaCavite(cible.Cavite)) Ouvrir(false);
                else if (surCavite != null) { Ouvrir(false); surCavite(cible.Cavite); }
                return;
            }
            Aller(cible.Bande);
        }

        void Aller(int? bande)
        {
            var s = scene();
            if (s == null) return;
            s.Observer(bande);
            s.MontrerLEnsemble(false);
            Ouvrir(false);
        }

        Rangee Creer(int index)
        {
            var r = new Rangee { Bande = index };
            r.Racine = Elements.Conteneur("carte-ligne", "carte-bande-" + index);
            r.EnTete = Elements.Texte("titre sm carte-lieu");
            r.Profondeur = Elements.Texte("chiffre doux xs carte-profondeur");
            r.Faune = Elements.Texte("sm carte-faune");
            r.Marque = Elements.Texte("xs carte-marque");
            r.Racine.Add(r.EnTete);
            // Sous le nom du lieu : sa maîtrise, ses bonus à prendre, et le lien vers eux.
            r.Lieu = Elements.Conteneur("carte-etat-du-lieu");
            r.Maitrise = Elements.Texte("doux xs carte-maitrise", "", "carte-maitrise-" + index);
            r.Bonus = Elements.Texte("souffle-doux xs carte-bonus", "", "carte-bonus-" + index);
            r.Accueillis = Elements.Texte("doux xs carte-accueillis", "", "carte-accueillis-" + index);
            r.Voyage = Elements.Texte("mana xs carte-voyage", "", "carte-voyage-" + index);
            r.Lieu.Add(r.Maitrise);
            r.Lieu.Add(r.Accueillis);
            r.Lieu.Add(r.Voyage);
            r.Lieu.Add(r.Bonus);
            if (surBonus != null)
            {
                var lien = Elements.Conteneur("lien carte-vers-les-bonus", "carte-vers-les-bonus-" + index);
                lien.Add(Elements.Texte("xs", E.CARTE_BONUS_DU_LIEU));
                lien.AddManipulator(new Clic(() =>
                {
                    Ouvrir(false);
                    if (r.LieuId != null) surBonus(r.LieuId);
                }));
                r.Lieu.Add(lien);
            }
            r.Racine.Add(r.Lieu);
            var ligne = Elements.Conteneur("carte-ligne-corps");
            ligne.Add(r.Profondeur);
            ligne.Add(r.Faune);
            ligne.Add(r.Marque);
            r.Racine.Add(ligne);
            r.Racine.AddManipulator(new Clic(() => Aller(r.Bande)));
            return r;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var s = scene();
            // La consultation conserve le cadrage choisi, y compris avec un seul creux.
            if (Ouverte && s == null) Ouvrir(false);
            if (!Ouverte) return;
            var position = s.Heros != null ? new PointDeNage(s.Heros.Centre.X, s.Heros.Centre.Y) : (PointDeNage?)null;
            var lecture = CoupeDuRoyaume.Lire(etat, s.BandeObservee, position);
            coupe.Rafraichir(lecture, s.Rendu?.Champ);
            Elements.Poser(resume, Format.Remplir(E.CARTE_RESUME, Format.Profondeur(lecture.Observee),
                Format.Profondeur(lecture.Heros), Format.Profondeur(lecture.Bandes - 1)));
            var lignes = LectureDeLaCarte.Lire(etat, lecture.Observee, lecture.Heros);
            while (rangees.Count < lignes.Count)
            {
                var r = Creer(rangees.Count);
                rangees.Add(r);
                liste.Add(r.Racine);
            }
            for (var i = 0; i < rangees.Count; i++)
            {
                var r = rangees[i];
                var visible = i < lignes.Count;
                Elements.Montrer(r.Racine, visible);
                if (!visible) continue;
                var l = lignes[i];
                r.LieuId = l.Lieu;
                Elements.Montrer(r.EnTete, l.Lieu != null);
                Elements.Montrer(r.Lieu, l.Lieu != null);
                if (l.Lieu != null)
                {
                    Elements.Poser(r.EnTete, Format.NomDeLAssiseCapitale(l.Lieu));
                    var lieu = LectureDeLaCarte.DuLieu(etat, l.Lieu);
                    Elements.Poser(r.Maitrise, Format.Remplir(E.CARTE_MAITRISE, lieu.Maitrise, lieu.Creux));
                    var accueillis = LectureDeLaCarte.Accueillis(etat, l.Lieu);
                    Elements.Montrer(r.Accueillis, accueillis > 0);
                    if (accueillis > 0) Elements.Poser(r.Accueillis, accueillis == 1 ? E.CARTE_UNE_TRIBU_ACCUEILLIE : Format.Remplir(E.CARTE_TRIBUS_ACCUEILLIES, accueillis));
                    var bonus = lieu.BonusAPrendre > 1 ? Format.Remplir(E.CARTE_BONUS_A_PRENDRE, lieu.BonusAPrendre)
                        : lieu.BonusAPrendre == 1 ? E.CARTE_UN_BONUS_A_PRENDRE
                        : lieu.ProchaineMaitrise.HasValue ? Format.Remplir(E.CARTE_BONUS_S_OUVRE, lieu.ProchaineMaitrise.Value)
                        : null;
                    Elements.Montrer(r.Bonus, bonus != null);
                    if (bonus != null) Elements.Poser(r.Bonus, bonus);
                    // #41 (revue Expéditions) : le voyage en cours, symboliquement, sur son lieu de
                    // destination — sans position simulée, sans lien : la carte ne fait que le dire.
                    var voyage = Voyages.EnCours(etat).FirstOrDefault(v => v.Assise == l.Lieu);
                    var ici = voyage != null;
                    Elements.Montrer(r.Voyage, ici);
                    if (ici) Elements.Poser(r.Voyage, Format.Remplir(E.CARTE_EN_VOYAGE,
                        Format.Capitale(Format.NomDeLEspece(voyage.Espece)), Format.Duree(voyage.SecondesRestantes)));
                }
                Elements.Poser(r.Profondeur, Format.Profondeur(l.Bande));
                Elements.Poser(r.Faune, l.Espece == null ? "" : l.Accueillie ? Format.Capitale(Format.NomDeLEspece(l.Espece)) : E.TRIBU_INCONNUE);
                var reperes = new List<string>();
                if (l.Fond) reperes.Add(E.CARTE_FOND);
                if (l.Heros) reperes.Add(E.CARTE_HEROS);
                if (l.Observee) reperes.Add(E.CARTE_ICI);
                Elements.Poser(r.Marque, string.Join(" · ", reperes));
                Elements.Marquer(r.Racine, "carte-observee", l.Observee);
            }
            var connu = surCavite != null && Cavites.Lire(etat, RegistreDesCavites.PASSAGE_DES_LOCHES) != EtatDeCavite.Inconnue
                && etat.Cycle.PaliersOuverts > RegistreDesCavites.ParId(RegistreDesCavites.PASSAGE_DES_LOCHES).Creux;
            if (connu)
            {
                if (passage.parent != liste) liste.Add(passage);
                passage.BringToFront();
                Elements.Poser(etatPassage, Cavites.Lire(etat, RegistreDesCavites.PASSAGE_DES_LOCHES) == EtatDeCavite.Ouverte ? E.CAVITE_OUVERTE : E.CAVITE_DECOUVERTE);
            }
            else passage.RemoveFromHierarchy();
            if (LectureDeLaCarte.RocheAVenir(etat))
            {
                if (aVenir.parent != liste) liste.Add(aVenir);
                aVenir.BringToFront();
            }
            else aVenir.RemoveFromHierarchy();
        }
    }
}
