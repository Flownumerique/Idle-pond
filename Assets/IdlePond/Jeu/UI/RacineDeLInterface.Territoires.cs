using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    public sealed partial class RacineDeLInterface
    {
        readonly ContexteDeLaMare contexteMare = new ContexteDeLaMare();
        bool ouvertureMarePreparee;

        void ConstruireLesTerritoiresDeLaMare()
        {
            contexteMare.Revalider(partie.Etat, SceneDessinee()?.BandeObservee);
            pagesDeLaMare.SurChoix = ChangerLaPageDeLaMare;
        }

        void GarderLaPositionDeLaMare()
        {
            if (dock?.Actif != Tiroir.Especes || !contexteMare.Ouvert) return;
            contexteMare.Garder(defilement.scrollOffset.x, defilement.scrollOffset.y);
        }

        void RestaurerLaPositionDeLaMare()
        {
            if (dock?.Actif != Tiroir.Especes) return;
            var p = contexteMare.Position;
            var position = new Vector2((float)p.X, (float)p.Y);
            var revision = contexteMare.Revision;
            defilement.scrollOffset = position;
            defilement.schedule.Execute(() =>
            {
                if (dock.Actif == Tiroir.Especes && contexteMare.Revision == revision)
                    defilement.scrollOffset = position;
            });
        }

        void AppliquerLeContexteDeLaMare(bool restaurer = true)
        {
            if (partie == null || pagesDeLaMare == null) return;
            pagesDeLaMare.Ouvrir(contexteMare.Page);
            captation?.Fermer();
            mare?.Rafraichir(partie.Etat);
            ameliorationsDuLieu?.Rafraichir(partie.Etat);
            pagesDeLaMare.Rafraichir(partie.Etat);
            if (restaurer) RestaurerLaPositionDeLaMare();
        }

        void RafraichirLesTerritoiresDeLaMare(EtatJeu etat)
        {
            if (contexteMare.Revalider(etat, SceneDessinee()?.BandeObservee)) AppliquerLeContexteDeLaMare();
        }

        public void ChoisirLeTerritoireDeLaMare(string lieu)
        {
            if (partie == null || !ContexteDeLaMare.Accessible(partie.Etat, lieu)) return;
            GarderLaPositionDeLaMare();
            contexteMare.Selectionner(partie.Etat, lieu);
            AppliquerLeContexteDeLaMare();
        }

        void ChangerLaPageDeLaMare(PageDeLaMare page)
        {
            if (partie == null) return;
            GarderLaPositionDeLaMare();
            contexteMare.ChangerPage(page);
            AppliquerLeContexteDeLaMare();
        }

        public void OuvrirLaMare(PageDeLaMare? page = null, string lieu = null)
        {
            if (partie == null || dock == null || pagesDeLaMare == null) return;
            GarderLaPositionDeLaMare();
            if (dock.Actif == Tiroir.Especes)
            {
                if (lieu != null) contexteMare.Selectionner(partie.Etat, lieu);
                if (page.HasValue) contexteMare.ChangerPage(page.Value);
            }
            else
            {
                contexteMare.Ouvrir(partie.Etat, SceneDessinee()?.BandeObservee, lieu, page);
                ouvertureMarePreparee = true;
                dock.Choisir(Tiroir.Especes);
            }
            ameliorationsDuLieu?.Viser(lieu);
            AppliquerLeContexteDeLaMare();
            // Une seule liste (2026-12-21) : un lien vers un lieu amène ses améliorations en vue.
            var ancre = lieu != null && contexteMare.Page == PageDeLaMare.Ameliorations ? ameliorationsDuLieu?.Ancre(lieu) : null;
            if (ancre != null) defilement.schedule.Execute(() => defilement.ScrollTo(ancre));
        }

        void SurNavigationDeLaMare(Tiroir precedent, Tiroir actif)
        {
            if (precedent == Tiroir.Especes && actif != Tiroir.Especes)
            {
                // Le dock a déjà changé : garder directement la dernière liste affichée.
                contexteMare.Garder(defilement.scrollOffset.x, defilement.scrollOffset.y);
                contexteMare.Fermer();
            }
            if (actif != Tiroir.Especes || precedent == actif) return;
            if (!ouvertureMarePreparee)
            {
                contexteMare.Ouvrir(partie.Etat, SceneDessinee()?.BandeObservee);
                ameliorationsDuLieu?.Viser(null);
            }
            ouvertureMarePreparee = false;
            AppliquerLeContexteDeLaMare(false);
        }

        bool TribuAccessible(string id) => partie != null && dock?.Actif == Tiroir.Especes
            && contexteMare.PeutViserTribu(partie.Etat, id);

        bool BonusAccessible(string id) => partie != null && dock?.Actif == Tiroir.Especes
            && contexteMare.PeutViserBonus(partie.Etat, id);
    }
}
