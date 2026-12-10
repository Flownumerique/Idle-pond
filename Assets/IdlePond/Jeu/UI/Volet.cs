using System;
using System.Collections.Generic;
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
    /// bande d'eau. Ce qui est choisi tient le temps de la session, tiroir par tiroir (rien
    /// n'est sauvegardé) : changer de tiroir, d'orientation ou de format le garde.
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

        /// <summary>
        /// La hauteur d'ouverture de chaque tiroir (UI-UX-V2-NAVIGATION §2) : Héros, Tribus,
        /// Explorer et Carnet s'ouvrent à l'intermédiaire (gestion courante, liste qui défile) ;
        /// L'œuf, étendu, pour préparer. Le choix du joueur, tiroir par tiroir, prime ensuite.
        /// </summary>
        public static HauteurDuVolet HauteurParDefaut(Tiroir tiroir) =>
            tiroir == Tiroir.Oeuf ? HauteurDuVolet.Etendu : HauteurDuVolet.Intermediaire;

        /// <summary>
        /// Épingler (PC) : le volet reste dans la disposition. Les fermetures voulues (la croix,
        /// son onglet du dock, Échap) le ferment toujours ; une interruption — le Menu, une vue
        /// réduite — le range le temps qu'elle dure, et il revient ensuite, au même tiroir.
        /// </summary>
        public static bool RevientApresInterruption(bool epingle, Tiroir tiroir) =>
            epingle && tiroir != Tiroir.Aucun && tiroir != Tiroir.Reglages;

        /* — La mémoire de la session — */

        static readonly Dictionary<Tiroir, HauteurDuVolet> choisies = new Dictionary<Tiroir, HauteurDuVolet>();

        /// La hauteur de ce tiroir : celle choisie pendant la session, sinon celle d'ouverture.
        public static HauteurDuVolet HauteurDe(Tiroir tiroir) =>
            choisies.TryGetValue(tiroir, out var h) ? h : HauteurParDefaut(tiroir);

        /// Retenir le choix du joueur pour ce tiroir, le temps de la session.
        public static void Retenir(Tiroir tiroir, HauteurDuVolet hauteur) => choisies[tiroir] = hauteur;

        /// <summary>
        /// #135 (décision Q27 du 2026-12-09) : au PC, le volet de gestion est une colonne à
        /// part entière, pas un tiroir de téléphone agrandi : il s'épingle de lui-même, tant que
        /// le joueur n'a pas choisi autrement pendant la session.
        /// </summary>
        public const bool EPINGLE_PAR_DEFAUT_AU_PC = true;

        /// Le choix du joueur pendant la session ; null tant qu'il n'a rien choisi.
        public static bool? EpingleChoisi { get; set; }

        /// Épinglé par choix explicite (hors PC, rien ne s'épingle par défaut).
        public static bool Epingle
        {
            get => EpingleChoisi ?? false;
            set => EpingleChoisi = value;
        }

        /// Épinglé au PC : le choix du joueur, sinon `EPINGLE_PAR_DEFAUT_AU_PC`.
        public static bool EpingleAuPc => EpingleChoisi ?? EPINGLE_PAR_DEFAUT_AU_PC;

        public static bool Replie { get; set; }

        /// Pour les tests : la session repart des valeurs d'origine.
        public static void Oublier()
        {
            choisies.Clear();
            EpingleChoisi = null;
            Replie = false;
        }
    }

    /// <summary>
    /// Le clavier sur les commandes de la tête du volet (#26) : un élément qui prend le focus
    /// (Tab) et s'active par Entrée ou Espace, comme un bouton. L'événement s'arrête là : Espace
    /// ne creuse pas, Entrée ne continue rien.
    /// </summary>
    public static class ClavierDuVolet
    {
        public static bool EstActivation(KeyCode touche) =>
            touche == KeyCode.Return || touche == KeyCode.KeypadEnter || touche == KeyCode.Space;

        public static void Activer(VisualElement element, Action action)
        {
            element.focusable = true;
            element.tabIndex = 0;
            element.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (!EstActivation(evt.keyCode)) return;
                evt.StopPropagation();
                action();
            });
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
