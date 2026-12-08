using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// Les trois hauteurs du volet de gestion (navigation du 2026-12-08, ticket #26).
    public enum HauteurDuVolet { Compact, Intermediaire, Etendu }

    /// <summary>
    /// Le volet de gestion : trois hauteurs au téléphone en portrait (compact, intermédiaire,
    /// étendu), les mêmes en largeur en paysage ; au PC, il s'épingle et se replie en bande.
    /// Pur : la mise en page est dans `Mare.uss`, par les classes posées sur la racine.
    /// La mare reste visible et jouable à chaque hauteur : l'étendu lui laisse encore une
    /// bande d'eau. Ce qui est choisi tient le temps de la session (rien n'est sauvegardé) :
    /// changer de tiroir, d'orientation ou de format le garde.
    /// </summary>
    public static class Volet
    {
        public const string CLASSE_COMPACT = "volet-compact";
        public const string CLASSE_INTERMEDIAIRE = "volet-intermediaire";
        public const string CLASSE_ETENDU = "volet-etendu";
        public const string CLASSE_EPINGLE = "volet-epingle";
        public const string CLASSE_REPLIE = "volet-replie";

        public static readonly string[] CLASSES_DE_HAUTEUR = { CLASSE_COMPACT, CLASSE_INTERMEDIAIRE, CLASSE_ETENDU };

        /// La part de la mare que le volet couvre, à chaque hauteur — la même que le .uss.
        /// Valeurs de prototype, à régler sur appareil.
        public static float Part(HauteurDuVolet h)
        {
            switch (h)
            {
                case HauteurDuVolet.Compact: return 0.34f;
                case HauteurDuVolet.Etendu: return 0.80f;
                default: return 0.58f;
            }
        }

        public static string ClasseDe(HauteurDuVolet h) => CLASSES_DE_HAUTEUR[(int)h];

        public static HauteurDuVolet Plus(HauteurDuVolet h) => h == HauteurDuVolet.Etendu ? h : h + 1;
        public static HauteurDuVolet Moins(HauteurDuVolet h) => h == HauteurDuVolet.Compact ? h : h - 1;

        /// Un toucher sur la poignée, sans glisser : la hauteur suivante, puis on revient au compact.
        public static HauteurDuVolet Suivante(HauteurDuVolet h) =>
            h == HauteurDuVolet.Etendu ? HauteurDuVolet.Compact : h + 1;

        /// Lâcher la poignée : la hauteur dont la part est la plus proche de la part tirée.
        public static HauteurDuVolet LaPlusProche(float part)
        {
            var meilleure = HauteurDuVolet.Intermediaire;
            var ecart = float.MaxValue;
            foreach (HauteurDuVolet h in Enum.GetValues(typeof(HauteurDuVolet)))
            {
                var d = Math.Abs(Part(h) - part);
                if (d < ecart) { ecart = d; meilleure = h; }
            }
            return meilleure;
        }

        /// Épingler (PC) : le volet ne se referme plus en touchant à nouveau son onglet du dock ;
        /// seuls la croix et Échap — une fermeture voulue — le referment.
        public static bool SeFermeAuRetoucher(bool epingle) => !epingle;

        /* — La mémoire de la session — */

        public static HauteurDuVolet Hauteur { get; set; } = HauteurDuVolet.Intermediaire;
        public static bool Epingle { get; set; }
        public static bool Replie { get; set; }

        /// Pour les tests : la session repart des valeurs d'origine.
        public static void Oublier()
        {
            Hauteur = HauteurDuVolet.Intermediaire;
            Epingle = false;
            Replie = false;
        }
    }

    /// <summary>
    /// La poignée du volet : glisser choisit la hauteur la plus proche au lâcher, toucher sans
    /// glisser passe à la suivante. Elle se pose sur la tête du tiroir, mais ignore ce qui
    /// commence sur un bouton. En paysage, on tire de côté.
    /// </summary>
    public sealed class PoigneeDuVolet : PointerManipulator
    {
        /// En dessous, c'est un toucher et non un glissement (en points d'interface).
        public const float SEUIL_DU_GLISSEMENT = 16f;

        readonly Func<VisualElement> eau;
        readonly Func<bool> paysage;
        readonly Action<HauteurDuVolet> choisir;
        readonly Action toucher;
        int doigt = -1;
        Vector2 depart;

        /// `eau` : l'élément dont le volet couvre une part (la mare).
        public PoigneeDuVolet(Func<VisualElement> eau, Func<bool> paysage, Action<HauteurDuVolet> choisir, Action toucher)
        {
            this.eau = eau;
            this.paysage = paysage;
            this.choisir = choisir;
            this.toucher = toucher;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(SurAppui);
            target.RegisterCallback<PointerUpEvent>(SurLacher);
            target.RegisterCallback<PointerCancelEvent>(SurAnnuler);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(SurAppui);
            target.UnregisterCallback<PointerUpEvent>(SurLacher);
            target.UnregisterCallback<PointerCancelEvent>(SurAnnuler);
        }

        void SurAppui(PointerDownEvent evt)
        {
            if (doigt >= 0 || SurUnBouton(evt.target as VisualElement)) return;
            doigt = evt.pointerId;
            depart = evt.position;
            target.CapturePointer(doigt);
        }

        void SurLacher(PointerUpEvent evt)
        {
            if (evt.pointerId != doigt) return;
            target.ReleasePointer(doigt);
            doigt = -1;
            var delta = (Vector2)evt.position - depart;
            if (delta.magnitude < SEUIL_DU_GLISSEMENT)
            {
                toucher();
                return;
            }
            var mare = eau()?.worldBound ?? Rect.zero;
            if (mare.width <= 0 || mare.height <= 0) return;
            var part = paysage()
                ? (mare.xMax - evt.position.x) / mare.width
                : (mare.yMax - evt.position.y) / mare.height;
            choisir(Volet.LaPlusProche(part));
            evt.StopPropagation();
        }

        void SurAnnuler(PointerCancelEvent evt)
        {
            if (evt.pointerId != doigt) return;
            target.ReleasePointer(doigt);
            doigt = -1;
        }

        bool SurUnBouton(VisualElement element)
        {
            for (var e = element; e != null && e != target; e = e.parent)
                if (e.ClassListContains("volet-bouton") || e.ClassListContains("tiroir-fermer")) return true;
            return false;
        }
    }
}
