using System;
using System.Globalization;
using IdlePond.Noyau;
using UnityEngine;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Toucher la mare — spec du 2026-10-11, §2. Une couche sur toute la mare, au-dessus de la
    /// scène et sous tout le reste : on touche l'eau entière, sauf ses boutons. Tiroir ouvert,
    /// le voile est au-dessus d'elle et garde son rôle (toucher referme, ne récolte pas).
    ///
    /// Le gain s'envole d'au-dessus du point touché : `+gain` en couleur mana, qui monte d'environ 52 px
    /// et s'efface en 0,7 s (le .uss porte le mouvement ; mouvement réduit, il s'efface sans
    /// monter). Six libellés réutilisés à tour de rôle : aucune allocation par toucher. Mare
    /// pleine, il dit ce que le toucher a fait porter de plus (`+N à porter`, 2026-11-14) ;
    /// toucher sans effet, ou ignoré par la cadence : pas de chiffre.
    ///
    /// Ticket #18 (2026-12-07) : le chiffre a un contour sombre (lisible sur l'eau claire, le
    /// poisson doré et le fond), une onde brève part du point touché, et une rafale se dit en un
    /// seul chiffre qui grandit (`RafaleDeTouchers`), au montant exact.
    /// </summary>
    public sealed class CoucheDuToucher
    {
        public const int LIBELLES = 6;
        const long DUREE_MS = 700;
        const long DUREE_ONDE_MS = 450;
        /// Le chiffre monte jusqu'à 124 px au-dessus de son point (Mare.uss), plus sa hauteur.
        const float HAUTEUR_DE_L_ENVOL_PX = 160f;
        const float MARGE_X_PX = 60f;

        readonly VisualElement couche;

        readonly Label[] envols = new Label[LIBELLES];
        readonly IVisualElementScheduledItem[] fins = new IVisualElementScheduledItem[LIBELLES];
        readonly VisualElement[] ondes = new VisualElement[LIBELLES];
        readonly IVisualElementScheduledItem[] finsDOnde = new IVisualElementScheduledItem[LIBELLES];
        readonly RafaleDeTouchers rafale = new RafaleDeTouchers();
        int prochain;
        int prochaineOnde;
        /// Le libellé de la rafale en cours : un toucher qui la rejoint le réécrit.
        int envolDeLaRafale = -1;

        /// Ticket #29 : dans la vue d'ensemble, toucher choisit une bande au lieu de récolter.
        /// L'intercepteur reçoit le point (monde du panneau) et dit s'il a pris le toucher.
        public CoucheDuToucher(VisualElement racine, Func<GainDuToucher> toucher, Func<Vector2, bool> intercepter = null, Func<Scene.SceneDeLaMare> scene = null)
        {
            couche = racine;
            racine.pickingMode = PickingMode.Position;
            for (var i = 0; i < LIBELLES; i++)
            {
                var envol = Elements.Texte("chiffre mana xl envol");
                envol.pickingMode = PickingMode.Ignore;
                Elements.Montrer(envol, false);
                racine.Add(envol);
                envols[i] = envol;
                var onde = Elements.Conteneur("onde");
                onde.pickingMode = PickingMode.Ignore;
                Elements.Montrer(onde, false);
                racine.Add(onde);
                ondes[i] = onde;
            }
            _ = new GestesSurLaMare(racine, (position, horodatage) =>
            {
                if (intercepter != null && intercepter(position)) return;
                var gain = toucher();
                var texte = TexteDeLEnvol(gain);
                if (texte == null) return;
                Vector2 point = racine.WorldToLocal(position);
                Onduler(point);
                var rejoint = rafale.Ajouter(gain, horodatage, point) && envolDeLaRafale >= 0;
                var total = TexteDeLEnvol(rafale.Total) ?? texte;
                if (rejoint) Relancer(envolDeLaRafale, total);
                else envolDeLaRafale = Envoler(total, point);
            }, scene);
        }

        /// <summary>
        /// Ce que dit l'envol d'un toucher, ou null. Mare pleine, ce qui compte est la place que
        /// le toucher a faite, pas le peu de mana qui l'a remplie : c'est elle qu'on dit. Sinon
        /// le mana. Un montant qui s'écrirait zéro (« 0,0 », acquis presque saturé) ne s'envole pas.
        /// </summary>
        public static string TexteDeLEnvol(GainDuToucher gain)
        {
            var montant = gain.Plein ? gain.APorter : gain.Mana;
            if (!montant.Gt(0)) return null;
            var ecrit = Format.Montant(montant);
            if (double.TryParse(ecrit, NumberStyles.Float, Format.Chiffres, out var lu) && lu == 0) return null;
            return Format.Remplir(gain.Plein ? E.GAIN_A_PORTER : E.GAIN_DU_TOUCHER, ecrit);
        }

        int Envoler(string texte, Vector2 point)
        {
            var i = prochain;
            prochain = (prochain + 1) % LIBELLES;
            // Le chiffre part au-dessus du doigt et monte encore : près du haut ou d'un bord de
            // la mare, il sortirait de la couche, qui le coupe. On le garde dedans.
            var taille = couche.contentRect.size;
            var x = taille.x > 2 * MARGE_X_PX ? Mathf.Clamp(point.x, MARGE_X_PX, taille.x - MARGE_X_PX) : point.x;
            var y = Mathf.Max(point.y, HAUTEUR_DE_L_ENVOL_PX);
            envols[i].style.left = x;
            envols[i].style.top = y;
            Relancer(i, texte);
            return i;
        }

        /// Pose le texte et rejoue l'envol depuis le départ : une rafale qui grandit repart d'en bas.
        void Relancer(int i, string texte)
        {
            var envol = envols[i];
            fins[i]?.Pause();
            envol.RemoveFromClassList("envol-parti");
            Elements.Poser(envol, texte);
            Elements.Montrer(envol, true);
            envol.BringToFront();
            // Une image plus tard : posée dans le même temps que l'affichage, la classe
            // n'enclencherait aucune transition, et le chiffre sauterait à sa fin.
            envol.schedule.Execute(() => envol.AddToClassList("envol-parti")).StartingIn(16);
            fins[i] = envol.schedule.Execute(() =>
            {
                Elements.Montrer(envol, false);
                envol.RemoveFromClassList("envol-parti");
                // Le chiffre de la rafale s'est effacé : le prochain toucher en ouvre une autre.
                if (envolDeLaRafale == i)
                {
                    envolDeLaRafale = -1;
                    rafale.Clore();
                }
            }).StartingIn(DUREE_MS + 16);
        }

        /// Une onde brève part du point touché (le .uss porte le mouvement ; mouvement réduit,
        /// pas d'onde). Une par toucher, même en rafale : c'est le doigt qu'elle suit.
        void Onduler(Vector2 point)
        {
            var i = prochaineOnde;
            prochaineOnde = (prochaineOnde + 1) % LIBELLES;
            var onde = ondes[i];
            finsDOnde[i]?.Pause();
            onde.RemoveFromClassList("onde-partie");
            onde.style.left = point.x;
            onde.style.top = point.y;
            Elements.Montrer(onde, true);
            onde.schedule.Execute(() => onde.AddToClassList("onde-partie")).StartingIn(16);
            finsDOnde[i] = onde.schedule.Execute(() =>
            {
                Elements.Montrer(onde, false);
                onde.RemoveFromClassList("onde-partie");
            }).StartingIn(DUREE_ONDE_MS + 16);
        }
    }
}
