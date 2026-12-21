using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// Les images laissent passer les événements du ScrollView. Seul un toucher confirmé
    /// dans l'image choisit une destination, sans capturer le pointeur.
    public sealed class ToucherUneCarte
    {
        readonly SelectionSurUneCarte selection = new SelectionSurUneCarte(GestesSurLaMare.SEUIL);
        readonly VisualElement cible;
        VisualElement surface;

        public ToucherUneCarte(VisualElement cible, Action<Vector2> surChoix)
        {
            this.cible = cible;
            cible.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || !e.isPrimary || !cible.enabledInHierarchy) { Annuler(); return; }
                selection.Appuyer(e.pointerId, e.position.x, e.position.y);
            });
            cible.RegisterCallback<PointerMoveEvent>(e => selection.Deplacer(e.pointerId, e.position.x, e.position.y));
            cible.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button != 0 || !selection.Relacher(e.pointerId, e.position.x, e.position.y)
                    || !cible.enabledInHierarchy || !cible.worldBound.Contains(e.position)) return;
                surChoix?.Invoke(cible.WorldToLocal(e.position));
                e.StopPropagation();
            });
            cible.RegisterCallback<PointerCancelEvent>(_ => Annuler());
            cible.RegisterCallback<PointerLeaveEvent>(_ => Annuler());
            cible.RegisterCallback<PointerCaptureOutEvent>(_ => Annuler());
            cible.RegisterCallback<WheelEvent>(_ => Annuler());
            cible.RegisterCallback<GeometryChangedEvent>(_ => Annuler());
            cible.RegisterCallback<AttachToPanelEvent>(_ => Brancher());
            cible.RegisterCallback<DetachFromPanelEvent>(_ => { Debrancher(); Annuler(); });
            Brancher();
        }

        bool DansLaCarte(IEventHandler element) => element == cible || (element is VisualElement e && cible.Contains(e));

        void AppuyerAilleurs(PointerDownEvent e)
        {
            // Un second doigt peut commencer hors de l'image sans faire sortir le premier.
            if (!DansLaCarte(e.target)) Annuler();
        }

        void RelacherAilleurs(PointerUpEvent e)
        {
            // Si le ScrollView a capturé le doigt, son Up n'atteint plus l'image.
            // Terminer cette séquence sans choisir, et laisser le défilement recevoir l'événement.
            if (!DansLaCarte(e.target)) selection.Relacher(e.pointerId, e.position.x, e.position.y);
        }

        void Brancher()
        {
            var panneau = cible.panel?.visualTree;
            if (surface == panneau) return;
            Debrancher();
            surface = panneau;
            surface?.RegisterCallback<PointerDownEvent>(AppuyerAilleurs, TrickleDown.TrickleDown);
            surface?.RegisterCallback<PointerUpEvent>(RelacherAilleurs, TrickleDown.TrickleDown);
        }

        void Debrancher()
        {
            surface?.UnregisterCallback<PointerDownEvent>(AppuyerAilleurs, TrickleDown.TrickleDown);
            surface?.UnregisterCallback<PointerUpEvent>(RelacherAilleurs, TrickleDown.TrickleDown);
            surface = null;
        }

        public void Annuler() => selection.Annuler();
    }
}
