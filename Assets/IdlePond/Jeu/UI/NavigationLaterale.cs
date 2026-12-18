using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Raccourcis PC vers les contrôleurs existants ; le dock demeure la navigation commune.
    public sealed class NavigationLaterale
    {
        readonly Dock dock;
        readonly List<(Tiroir Tiroir, VisualElement Groupe)> groupes = new List<(Tiroir, VisualElement)>();
        /// Au PC, la colonne remplace le dock (recette du 18 décembre) : elle porte sa pastille.
        readonly Label pastille;

        public NavigationLaterale(VisualElement racine, Dock dock, Action<PageDeLaMare> mare,
            Action carte, Action<PageDeLOeuf> oeuf)
        {
            this.dock = dock;
            var panneau = racine.Q<VisualElement>("navigation-laterale");
            var replier = Elements.Conteneur("visite-geste navigation-replier", "navigation-replier");
            replier.tooltip = E.NAVIGATION_CATEGORIES;
            replier.Add(new Icone(Icones.REPLIER)); // « ☰ » n'est pas dans la police du jeu
            replier.Add(Elements.Texte("sm navigation-titre", E.NAVIGATION_CATEGORIES));
            replier.AddManipulator(new Clic(() => racine.EnableInClassList("navigation-repliee", !racine.ClassListContains("navigation-repliee"))));
            panneau.Add(replier);
            var liste = new ScrollView();
            panneau.Add(liste);
            Groupe(liste, Tiroir.Toi, E.DOCK_TOI);
            var gestion = Groupe(liste, Tiroir.Especes, E.DOCK_MARE);
            Lien(gestion, E.PAGE_DE_LA_MARE_TRIBUS, () => mare(PageDeLaMare.Tribus));
            Lien(gestion, E.PAGE_DE_LA_MARE_AMELIORATIONS, () => mare(PageDeLaMare.Ameliorations));
            var explorer = Groupe(liste, Tiroir.Debloquer, E.DOCK_EXPLORER);
            Lien(explorer, E.EXPLORER_LA_CARTE, carte);
            var journal = Groupe(liste, Tiroir.Journal, E.DOCK_JOURNAL);
            pastille = Elements.Texte("chiffre xs dock-pastille navigation-pastille", "", "navigation-pastille");
            journal[0].Add(pastille);
            Elements.Montrer(pastille, false);
            var naissance = Groupe(liste, Tiroir.Oeuf, E.DOCK_OEUF);
            Lien(naissance, E.PAGE_DE_L_OEUF_RENTRER, () => oeuf(PageDeLOeuf.Rentrer));
            Lien(naissance, E.PAGE_DE_L_OEUF_SOUFFLE, () => oeuf(PageDeLOeuf.Souffle));
        }

        VisualElement Groupe(VisualElement parent, Tiroir tiroir, string texte)
        {
            var groupe = Elements.Conteneur("navigation-groupe", "navigation-" + tiroir.ToString().ToLowerInvariant());
            var bouton = Elements.Conteneur("visite-geste navigation-categorie");
            bouton.Add(Elements.Texte("base titre", texte));
            bouton.AddManipulator(new Clic(() => dock.Choisir(dock.Actif == tiroir ? Tiroir.Aucun : tiroir)));
            groupe.Add(bouton);
            parent.Add(groupe);
            groupes.Add((tiroir, groupe));
            return groupe;
        }

        static void Lien(VisualElement groupe, string texte, Action action)
        {
            var lien = Elements.Conteneur("visite-geste navigation-sous-menu");
            lien.Add(Elements.Texte("sm", texte));
            lien.AddManipulator(new Clic(action));
            groupe.Add(lien);
        }

        public void Rafraichir(EtatJeu etat)
        {
            foreach (var groupe in groupes)
            {
                Elements.Montrer(groupe.Groupe, dock.EstMontre(groupe.Tiroir));
                Elements.Marquer(groupe.Groupe, "actif", dock.Actif == groupe.Tiroir);
            }
            var nouveaux = dock.SuccesNouveaux;
            Elements.Montrer(pastille, nouveaux > 0);
            if (nouveaux > 0) Elements.Poser(pastille, nouveaux.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
