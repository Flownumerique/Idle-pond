using System;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Où en est le refuge, du point de vue de l'écran (spec du premier refuge permanent, 7.3) :
    /// rien tant que la proposition n'est pas connue (aucun indice, #71), proposé, puis réalisé.
    /// Ne dépend QUE de l'état permanent — jamais d'une tribu, d'un rang ou d'un bonus de la vie.
    /// </summary>
    public enum EtatDuRefuge { Inconnu, Propose, Realise }

    /// <summary>
    /// La fiche du refuge (2026-12-09, #74), posée dans la carte de la Noue du tiroir Explorer :
    /// ce que les égarés montrent (une phrase de narrateur, D13), l'effet en clair, le prix, et
    /// « Aménager » avec sa raison d'attente (ticket #56). Réalisé, elle rappelle ce que le
    /// refuge tient, sans bouton. Aucune règle ici : le noyau décide (`Reducteur.Amenager`), et
    /// un second appui ne paie rien.
    ///
    /// Rien sur la mare (#71) : ni badge, ni compteur, ni entrée de dock.
    /// </summary>
    public sealed class FicheDuRefuge
    {
        public readonly VisualElement Racine;
        readonly Label geste;
        readonly Label effet;
        readonly Label uneFois;
        readonly Label tient;
        readonly BoutonDAchat bouton;

        public FicheDuRefuge(Action<string> surAmenager)
        {
            Racine = Elements.Conteneur("fiche-du-refuge", "fiche-du-refuge");
            Racine.Add(Elements.Texte("titre base", E.REFUGE_NOM));
            geste = Elements.Texte("doux sm", E.REFUGE_GESTE);
            effet = Elements.Texte("sm", E.REFUGE_EFFET);
            uneFois = Elements.Texte("doux xs", E.REFUGE_UNE_FOIS);
            tient = Elements.Texte("sm", E.REFUGE_TIENT, "refuge-tient");
            Racine.Add(geste);
            Racine.Add(effet);
            Racine.Add(uneFois);
            bouton = new BoutonDAchat("bouton-amenager", E.AMENAGER, () => surAmenager?.Invoke(Amenagements.REFUGE));
            bouton.Racine.name = "bouton-amenager";
            Racine.Add(bouton.Racine);
            Racine.Add(tient);
            Elements.Montrer(Racine, false);
        }

        public static EtatDuRefuge Lire(EtatJeu etat) =>
            Refuges.EstRealise(etat, Amenagements.REFUGE) ? EtatDuRefuge.Realise
            : Refuges.EstDecouvert(etat, Amenagements.REFUGE) ? EtatDuRefuge.Propose
            : EtatDuRefuge.Inconnu;

        /// <summary>
        /// L'état du bouton : le site fermé dans cette vie est une condition (rouvrir la Noue),
        /// sinon le mana. Le réducteur tranche, l'écran ne recopie pas sa règle : s'il accepte,
        /// le bouton est allumé.
        /// </summary>
        public static Disponibilite DisponibiliteDuBouton(EtatJeu etat)
        {
            var refuge = Amenagements.ParId(Amenagements.REFUGE);
            var prix = Refuges.Prix(refuge);
            var d = Refuges.SiteOuvert(etat, refuge) ? Disponibilites.EnMana(etat, prix) : Disponibilites.SousCondition(prix, E.REFUGE_CONDITION);
            if (!ReferenceEquals(Reducteur.Amenager(etat, Amenagements.REFUGE), etat)) d = d with { Cause = CauseDeBlocage.Aucune };
            else if (d.Payable) d = Disponibilites.SousCondition(prix, E.REFUGE_CONDITION);
            return d;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var lu = Lire(etat);
            Elements.Montrer(Racine, lu != EtatDuRefuge.Inconnu);
            if (lu == EtatDuRefuge.Inconnu) return;
            var propose = lu == EtatDuRefuge.Propose;
            Elements.Montrer(geste, propose);
            Elements.Montrer(effet, propose);
            Elements.Montrer(uneFois, propose);
            Elements.Montrer(bouton.Racine, propose);
            Elements.Montrer(tient, !propose);
            if (!propose)
            {
                Elements.Montrer(bouton.Raison, false);
                return;
            }
            var d = DisponibiliteDuBouton(etat);
            Elements.Poser(bouton.Cout, Format.Cout(d.Prix));
            bouton.Expliquer(d);
        }
    }

    /// <summary>
    /// Le premier retour à La Noue (2026-12-09, #77, D7) : la première fois que le joueur ramène
    /// la caméra sur la berge après s'être réveillé au refuge, les vairons s'engagent sous les
    /// racines et descendent vers lui. Une seule fois : la scène est consignée dès qu'elle
    /// commence, dans l'état permanent, et ne se rejoue ni au rechargement ni après un import.
    ///
    /// Une annonce ; les vairons quittent la berge en file et descendent vers l'arche
    /// (`Scene.Cortege`, posés le long du chemin en mouvement réduit) ; la caméra les suit
    /// d'elle-même jusqu'au refuge si le joueur est resté sur la berge. Rien ne bloque : quitter
    /// la berge interrompt la caméra, pas les vairons.
    /// </summary>
    public sealed class PremierRetourALaNoue
    {
        /// La berge : le premier creux, sous la surface de la Noue.
        public const int BERGE = 0;

        /// Le temps de lire l'annonce avant que la caméra ne suive les vairons vers le refuge.
        public const long DELAI_AVANT_LA_DESCENTE_MS = 2500;

        readonly VisualElement planificateur;
        readonly Func<Scene.SceneDeLaMare> scene;
        readonly Action<string> consigner;
        bool lancee;

        /// `planificateur` : un élément du panneau, pour le délai (`schedule`, jamais `Time`).
        public PremierRetourALaNoue(VisualElement planificateur, Func<Scene.SceneDeLaMare> scene, Action<string> consigner)
        {
            this.planificateur = planificateur;
            this.scene = scene;
            this.consigner = consigner;
        }

        /// <summary>
        /// La scène peut se jouer : le refuge réalisé, au moins une renaissance depuis (on s'y est
        /// réveillé), et elle n'a pas déjà été jouée.
        /// </summary>
        public static bool Eligible(EtatJeu etat)
        {
            if (etat.Permanent.ScenesJouees.Contains(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE)) return false;
            if (!etat.Permanent.Amenagements.TryGetValue(Amenagements.REFUGE, out var entree)) return false;
            return entree.RealiseAuCycle.HasValue && etat.Permanent.NombreDeRenaissances > entree.RealiseAuCycle.Value;
        }

        /// <summary>
        /// Elle commence quand le joueur regarde la berge : une bande observée n'est jamais le suivi
        /// automatique de l'alevin (null), c'est la caméra qu'il a amenée — remonter, la carte, la
        /// vue d'ensemble.
        /// </summary>
        public static bool Commence(EtatJeu etat, int? bandeObservee) => bandeObservee == BERGE && Eligible(etat);

        public void Rafraichir(EtatJeu etat)
        {
            if (lancee) return;
            var s = scene?.Invoke();
            if (s == null || s.VueDEnsemble || !Commence(etat, s.BandeObservee)) return;
            lancee = true;
            s.LancerLeCortege();
            var refuge = Amenagements.ParId(Amenagements.REFUGE);
            if (planificateur?.panel == null)
            {
                consigner?.Invoke(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE);
                return;
            }
            // Consignée au tour suivant, hors de la mise à jour de l'écran en cours.
            planificateur.schedule.Execute(() => consigner?.Invoke(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE));
            planificateur.schedule.Execute(() =>
            {
                var ici = scene?.Invoke();
                if (ici != null && !ici.VueDEnsemble && ici.BandeObservee == BERGE) ici.Observer(refuge.Creux);
            }).StartingIn(DELAI_AVANT_LA_DESCENTE_MS);
        }
    }
}
