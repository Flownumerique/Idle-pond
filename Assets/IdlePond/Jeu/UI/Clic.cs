using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Un `Clickable` qu'on atteint aussi au clavier (#135, décision Q27 du 2026-12-09) :
    /// posé sur un élément, il le rend focalisable (Tab, Maj+Tab) et l'active par Entrée ou
    /// Espace, comme un clic. Le focus se voit par la classe `:focus` du .uss. Un élément
    /// éteint (`SetEnabled(false)`) ne reçoit ni focus ni touche : il ne s'active pas plus
    /// qu'au doigt.
    ///
    /// Tous les boutons faits maison passent par lui : remplacer `new Clickable(action)` par
    /// `new Clic(action)` suffit, sans rien changer d'autre.
    /// </summary>
    public sealed class Clic : Clickable
    {
        readonly Action action;

        public Clic(Action action) : base(action) => this.action = action;

        protected override void RegisterCallbacksOnTarget()
        {
            base.RegisterCallbacksOnTarget();
            target.focusable = true;
            target.tabIndex = 0;
            target.RegisterCallback<KeyDownEvent>(SurTouche);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            base.UnregisterCallbacksFromTarget();
            target.UnregisterCallback<KeyDownEvent>(SurTouche);
        }

        void SurTouche(KeyDownEvent evt)
        {
            if (!ClavierDuVolet.EstActivation(evt.keyCode)) return;
            if (!target.enabledInHierarchy) return;
            evt.StopPropagation();
            action?.Invoke();
        }
    }
}
