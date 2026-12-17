using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// Un seul arbitre : toucher au relâchement, glisser libre ou pincement.
    /// Les événements des volets ne passent jamais par cette couche sœur.
    public sealed class GestesSurLaMare
    {
        public const float SEUIL = 8f;
        readonly VisualElement couche;
        readonly Action<Vector2, long> toucher;
        readonly Func<Scene.SceneDeLaMare> scene;
        readonly Dictionary<int, Vector2> doigts = new Dictionary<int, Vector2>();
        Vector2 depart;
        Vector2 precedent;
        bool deplace;
        float distance;

        public GestesSurLaMare(VisualElement couche, Action<Vector2, long> toucher, Func<Scene.SceneDeLaMare> scene)
        {
            this.couche = couche;
            this.toucher = toucher;
            this.scene = scene;
            couche.RegisterCallback<PointerDownEvent>(Appuyer);
            couche.RegisterCallback<PointerMoveEvent>(Bouger);
            couche.RegisterCallback<PointerUpEvent>(Relacher);
            couche.RegisterCallback<PointerCancelEvent>(e => Annuler(e.pointerId));
            couche.RegisterCallback<PointerCaptureOutEvent>(e => Annuler(e.pointerId));
            couche.RegisterCallback<DetachFromPanelEvent>(_ => doigts.Clear());
            couche.RegisterCallback<WheelEvent>(e =>
            {
                deplace = true;
                var s = scene?.Invoke();
                if (s == null) return;
                if (e.ctrlKey) s.ZoomerLaCamera(Math.Exp(-e.delta.y * 0.06));
                else s.DeplacerLaCamera(e.delta.x * 12, -e.delta.y * 12, false);
                e.StopPropagation();
                e.PreventDefault();
            });
        }

        void Appuyer(PointerDownEvent e)
        {
            if (e.button != 0 || !couche.enabledInHierarchy) return;
            Vector2 point = e.position;
            if (doigts.Count == 0) { depart = precedent = point; deplace = false; }
            doigts[e.pointerId] = point;
            if (doigts.Count > 1) { deplace = true; distance = Distance(); }
            couche.CapturePointer(e.pointerId);
            e.StopPropagation();
        }

        float Distance()
        {
            using (var points = doigts.Values.GetEnumerator())
            {
                if (!points.MoveNext()) return 0;
                var a = points.Current;
                return points.MoveNext() ? Vector2.Distance(a, points.Current) : 0;
            }
        }

        void Bouger(PointerMoveEvent e)
        {
            if (!doigts.ContainsKey(e.pointerId)) return;
            Vector2 point = e.position;
            doigts[e.pointerId] = point;
            if (doigts.Count > 1)
            {
                var actuelle = Distance();
                if (distance > 1 && actuelle > 1) scene?.Invoke()?.ZoomerLaCamera(actuelle / distance);
                distance = actuelle;
            }
            else
            {
                if (!deplace && Vector2.Distance(depart, point) >= SEUIL)
                {
                    deplace = true;
                    precedent = depart;
                }
                if (deplace) scene?.Invoke()?.GlisserLaCamera(point - precedent);
                precedent = point;
            }
            e.StopPropagation();
        }

        void Relacher(PointerUpEvent e)
        {
            if (!doigts.ContainsKey(e.pointerId)) return;
            // Certains appareils n'envoient pas de dernier PointerMove avant le relâchement.
            Vector2 point = e.position;
            if (doigts.Count == 1 && Vector2.Distance(depart, point) >= SEUIL && !deplace)
            {
                deplace = true;
                scene?.Invoke()?.GlisserLaCamera(point - depart);
            }
            else if (doigts.Count == 1 && deplace) scene?.Invoke()?.GlisserLaCamera(point - precedent);
            var clic = !deplace && doigts.Count == 1 && couche.worldBound.Contains(point);
            doigts.Remove(e.pointerId);
            precedent = point;
            foreach (var restant in doigts.Values) { precedent = restant; break; }
            couche.ReleasePointer(e.pointerId);
            if (clic) toucher?.Invoke(point, e.timestamp);
            e.StopPropagation();
        }

        void Annuler(int id)
        {
            if (doigts.Remove(id)) deplace = true;
        }
    }
}
