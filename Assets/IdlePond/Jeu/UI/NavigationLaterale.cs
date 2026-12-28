using System;
using System.Collections.Generic;
using System.Globalization;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using B = IdlePond.Noyau.Donnees.TextesDeLaBoucle.Ecran;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La navigation du PC en paysage (option D, recette du 18 décembre) : la colonne de gauche
    /// tient lieu de dock. Même langage que lui — icône pixel, libellé, tuile allumée au mana,
    /// L'œuf en or — et la maquette « PC large » (`docs/da/inspirations/ui-ux-v2/navigation.svg`) :
    /// des tuiles empilées. Sous la tuile ouverte, ses pages, en liens discrets. Repliée, la
    /// colonne garde ses icônes. Tout passe par les contrôleurs existants ; la révélation est
    /// celle du dock.
    /// </summary>
    public sealed class NavigationLaterale
    {
        readonly Dock dock;
        readonly List<(Tiroir Tiroir, VisualElement Groupe)> groupes = new List<(Tiroir, VisualElement)>();
        readonly List<(VisualElement Lien, Func<bool> Ouvert)> liens = new List<(VisualElement, Func<bool>)>();
        readonly Label pastille;
        readonly VisualElement versLesSavoirs, versLeCorail, versLeRoyaume;

        public NavigationLaterale(VisualElement racine, Dock dock, Action<PageDeLaMare> mare, Func<PageDeLaMare> pageDeLaMare,
            Action carte, Action<PageDeLOeuf> oeuf, Func<PageDeLOeuf> pageDeLOeuf)
        {
            this.dock = dock;
            var panneau = racine.Q<VisualElement>("navigation-laterale");
            var liste = new ScrollView { name = "navigation-liste" };
            liste.AddToClassList("navigation-liste");
            panneau.Add(liste);

            Groupe(liste, Tiroir.Toi, Icones.TOI, E.DOCK_TOI);
            var gestion = Groupe(liste, Tiroir.Especes, Icones.ESPECES, E.DOCK_MARE);
            Lien(gestion, E.PAGE_DE_LA_MARE_TRIBUS, () => mare(PageDeLaMare.Tribus), () => pageDeLaMare() == PageDeLaMare.Tribus);
            Lien(gestion, E.PAGE_DE_LA_MARE_AMELIORATIONS, () => mare(PageDeLaMare.Ameliorations), () => pageDeLaMare() == PageDeLaMare.Ameliorations);
            versLeRoyaume = Lien(gestion, IdlePond.Noyau.Donnees.TextesDuRoyaume.Ecran.PAGE, () => mare(PageDeLaMare.Royaume), () => pageDeLaMare() == PageDeLaMare.Royaume);
            var explorer = Groupe(liste, Tiroir.Debloquer, Icones.BOUSSOLE, E.DOCK_EXPLORER);
            Lien(explorer, E.EXPLORER_LA_CARTE, carte, () => false);
            var journal = Groupe(liste, Tiroir.Journal, Icones.JOURNAL, E.DOCK_JOURNAL);
            pastille = Elements.Texte("chiffre xs navigation-pastille", "", "navigation-pastille");
            journal[0].Add(pastille);
            Elements.Montrer(pastille, false);
            var naissance = Groupe(liste, Tiroir.Oeuf, Icones.OEUF, E.DOCK_OEUF);
            naissance.AddToClassList("navigation-doree");
            Lien(naissance, E.PAGE_DE_L_OEUF_RENTRER, () => oeuf(PageDeLOeuf.Rentrer), () => pageDeLOeuf() == PageDeLOeuf.Rentrer);
            Lien(naissance, E.PAGE_DE_L_OEUF_SOUFFLE, () => oeuf(PageDeLOeuf.Souffle), () => pageDeLOeuf() == PageDeLOeuf.Souffle);
            versLesSavoirs = Lien(naissance, B.PAGE_SAVOIRS, () => oeuf(PageDeLOeuf.Savoirs), () => pageDeLOeuf() == PageDeLOeuf.Savoirs);
            versLeCorail = Lien(naissance, B.PAGE_CORAIL, () => oeuf(PageDeLOeuf.Corail), () => pageDeLOeuf() == PageDeLOeuf.Corail);

            // Replier : un chevron au pied de la colonne ; repliée, il ne reste que les icônes.
            var replier = Elements.Conteneur("navigation-replier", "navigation-replier");
            replier.tooltip = E.NAVIGATION_CATEGORIES;
            replier.Add(new Icone(Icones.REPLIER));
            replier.AddManipulator(new Clic(() => racine.EnableInClassList("navigation-repliee", !racine.ClassListContains("navigation-repliee"))));
            panneau.Add(replier);
        }

        VisualElement Groupe(VisualElement parent, Tiroir tiroir, string[] icone, string texte)
        {
            var groupe = Elements.Conteneur("navigation-groupe", "navigation-" + tiroir.ToString().ToLowerInvariant());
            var bouton = Elements.Conteneur("navigation-categorie");
            bouton.tooltip = texte;
            bouton.Add(new Icone(icone));
            bouton.Add(Elements.Texte("base navigation-libelle", texte));
            bouton.AddManipulator(new Clic(() => dock.Choisir(dock.Actif == tiroir ? Tiroir.Aucun : tiroir)));
            groupe.Add(bouton);
            parent.Add(groupe);
            groupes.Add((tiroir, groupe));
            return groupe;
        }

        VisualElement Lien(VisualElement groupe, string texte, Action action, Func<bool> ouvert)
        {
            var lien = Elements.Conteneur("navigation-sous-menu");
            lien.Add(Elements.Texte("sm navigation-lien", texte));
            lien.AddManipulator(new Clic(() => { action(); MarquerLesLiens(); }));
            groupe.Add(lien);
            liens.Add((lien, ouvert));
            return lien;
        }

        void MarquerLesLiens()
        {
            foreach (var (lien, ouvert) in liens) Elements.Marquer(lien, "actif", ouvert());
        }

        public void Rafraichir(EtatJeu etat)
        {
            foreach (var groupe in groupes)
            {
                Elements.Montrer(groupe.Groupe, dock.EstMontre(groupe.Tiroir));
                Elements.Marquer(groupe.Groupe, "actif", dock.Actif == groupe.Tiroir);
            }
            Elements.Montrer(versLesSavoirs, PhrasesDeLaBoucle.SavoirsVisibles(etat));
            Elements.Montrer(versLeCorail, PhrasesDeLaBoucle.CorailVisible(etat));
            Elements.Montrer(versLeRoyaume, PhrasesDuRoyaume.Visible(etat));
            MarquerLesLiens();
            var nouveaux = dock.SuccesNouveaux;
            Elements.Montrer(pastille, nouveaux > 0);
            if (nouveaux > 0) Elements.Poser(pastille, nouveaux.ToString(CultureInfo.InvariantCulture));
        }
    }
}
