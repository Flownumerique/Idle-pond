using System.Collections.Generic;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using B = IdlePond.Noyau.Donnees.TextesDeLaBoucle.Ecran;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    public enum PageDeLOeuf { Rentrer, Souffle, Savoirs, Corail }

    /// <summary>
    /// L'œuf en deux pages (guide UI/UX V2, ticket #58) : préparer la renaissance (ce que
    /// rentrer rapporte quand c'est lisible, ce qu'on garde, les reliques, la confirmation)
    /// et dépenser le Souffle. Avant, les deux s'empilaient dans le même défilement, et l'on
    /// achetait en croyant rentrer, ou l'inverse.
    ///
    /// Un choix d'écran, pas d'état de jeu : il dure la séance. Les deux panneaux restent
    /// ceux d'avant (`Renaissance`, `AmeliorationsDeRenaissance`) ; seule leur visibilité change.
    /// </summary>
    public sealed class PagesDeLOeuf
    {
        readonly Dictionary<PageDeLOeuf, VisualElement> puces = new Dictionary<PageDeLOeuf, VisualElement>();
        readonly Dictionary<PageDeLOeuf, VisualElement> pages = new Dictionary<PageDeLOeuf, VisualElement>();

        public PageDeLOeuf Ouverte { get; private set; } = PageDeLOeuf.Rentrer;

        public PagesDeLOeuf(VisualElement tiroir, VisualElement rentrer, VisualElement souffle,
            VisualElement savoirs = null, VisualElement corail = null)
        {
            if (tiroir == null) return;
            var barre = Elements.Conteneur("filtres pages-de-l-oeuf", "pages-de-l-oeuf");
            Puce(barre, PageDeLOeuf.Rentrer, E.PAGE_DE_L_OEUF_RENTRER, "oeuf-rentrer");
            Puce(barre, PageDeLOeuf.Souffle, E.PAGE_DE_L_OEUF_SOUFFLE, "oeuf-souffle");
            // La boucle des reliques (2026-12-27) : ce qui reste pour toujours, à côté du Souffle.
            Puce(barre, PageDeLOeuf.Savoirs, B.PAGE_SAVOIRS, "oeuf-savoirs");
            Puce(barre, PageDeLOeuf.Corail, B.PAGE_CORAIL, "oeuf-corail");
            tiroir.Insert(0, barre);
            pages[PageDeLOeuf.Rentrer] = rentrer;
            pages[PageDeLOeuf.Souffle] = souffle;
            pages[PageDeLOeuf.Savoirs] = savoirs;
            pages[PageDeLOeuf.Corail] = corail;
            foreach (var page in new[] { PageDeLOeuf.Savoirs, PageDeLOeuf.Corail }) Elements.Montrer(puces[page], false);
            Ouvrir(Ouverte);
        }

        void Puce(VisualElement barre, PageDeLOeuf page, string libelle, string nom)
        {
            var puce = Elements.Conteneur("filtre", nom);
            puce.Add(Elements.Texte("sm", libelle));
            puce.AddManipulator(new Clic(() => Ouvrir(page)));
            barre.Add(puce);
            puces[page] = puce;
        }

        public static bool EstVisible(EtatJeu etat, PageDeLOeuf page) =>
            page == PageDeLOeuf.Savoirs ? PhrasesDeLaBoucle.SavoirsVisibles(etat)
            : page != PageDeLOeuf.Corail || PhrasesDeLaBoucle.CorailVisible(etat);

        /// Une page qui ne se montre plus (une autre partie chargée) rend la première.
        public void Rafraichir(EtatJeu etat)
        {
            foreach (var paire in puces) Elements.Montrer(paire.Value, EstVisible(etat, paire.Key));
            if (!EstVisible(etat, Ouverte)) Ouvrir(PageDeLOeuf.Rentrer);
        }

        public void Ouvrir(PageDeLOeuf page)
        {
            Ouverte = page;
            foreach (var paire in pages)
                if (paire.Value != null) Elements.Montrer(paire.Value, paire.Key == page);
            foreach (var paire in puces) Elements.Marquer(paire.Value, "actif", paire.Key == page);
        }
    }
}
