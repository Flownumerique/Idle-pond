using System;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// L'étiquette posée sur la mare, en haut à gauche : le nom du lieu et jusqu'où l'on a
    /// creusé. Jamais « palier » (§3) : une profondeur en brasses.
    /// </summary>
    public sealed class Lieu
    {
        readonly Label nom;
        readonly Label profondeur;
        readonly Label heros;
        readonly Func<Scene.SceneDeLaMare> scene;

        /// `scene` : celle qu'on regarde (tickets #28, #55). Le HUD dit le lieu OBSERVÉ, pas le
        /// plus bas atteint : remonté voir la surface, on lit « à fleur d'eau ».
        public Lieu(VisualElement racine, Func<Scene.SceneDeLaMare> scene = null)
        {
            this.scene = scene;
            nom = Elements.Texte("titre base", "", "lieu-nom");
            profondeur = Elements.Texte("doux sm lieu-profondeur", "", "lieu-profondeur");
            racine.Add(nom);
            racine.Add(profondeur);
            heros = Elements.Texte("doux sm lieu-heros", "", "lieu-heros");
            racine.Add(heros);
        }

        /// La profondeur que l'étiquette décrit : celle qu'on observe, bornée aux creux
        /// ouverts ; à défaut, le fond.
        public static int ProfondeurLue(EtatJeu etat, int? observee)
        {
            var fond = Math.Max(0, etat.Cycle.PaliersOuverts - 1);
            return observee.HasValue ? Math.Max(0, Math.Min(fond, observee.Value)) : fond;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var lue = ProfondeurLue(etat, scene?.Invoke()?.BandeObservee);
            Elements.Poser(nom, Format.NomDeLAssiseCapitale(Assises.DuPalier(lue).Id));
            Elements.Poser(profondeur, Format.Profondeur(lue));
            var s = scene?.Invoke();
            var bande = s != null ? s.BandeDuHeros : Math.Max(0, etat.Cycle.PaliersOuverts - 1);
            Elements.Poser(heros, Format.Remplir(E.LOCALISATION_HEROS,
                Format.NomDeLAssiseCapitale(Assises.DuPalier(bande).Id), Format.Profondeur(bande)));
        }
    }

    /// <summary>
    /// La pierre (2026-12-02, spec « la fin ») : quand tout est creusé, « Dédier à la pierre »
    /// prend la place de « Creuser plus bas ». Il montre le prix de l'offrande et s'allume quand
    /// on peut le payer (2026-12-22). En dessous, le compte des offrandes, qui ne redescend jamais.
    /// </summary>
    public sealed class OffrandeALaPierre
    {
        readonly VisualElement racine;
        readonly BoutonDAchat bouton;
        readonly Label compte;

        public OffrandeALaPierre(VisualElement racine, Action surOffrande)
        {
            this.racine = racine;
            bouton = new BoutonDAchat("bouton-dedier", E.DEDIER, surOffrande);
            bouton.Racine.name = "bouton-dedier";
            racine.Add(bouton.Racine);
            compte = Elements.Texte("doux sm pierre-compte");
            racine.Add(compte);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var atteinte = Pierre.Atteinte(etat);
            Elements.Montrer(racine, atteinte);
            if (!atteinte) return;
            // Sans capacité (2026-12-22) : l'offrande a un prix, montré comme les autres achats ;
            // ticket #56 : elle dit ce qui manque et l'attente estimée.
            Elements.Poser(bouton.Cout, Format.Cout(Pierre.Prix(etat)));
            bouton.Expliquer(Disponibilites.PourDedier(etat));
            // Le royaume (phase 4) : tout mana s'ajoute à la réserve ; on montre où elle en est.
            if (Royaume.AuTravail(etat))
            {
                var acheve = Royaume.Acheve(etat);
                Elements.Montrer(bouton.Racine, !acheve);
                Elements.Poser(bouton.Cout, Format.Cout(Royaume.ResteADedier(etat)));
                Elements.Montrer(compte, true);
                Elements.Poser(compte, acheve ? TextesDuRoyaume.Ecran.ACHEVE : PhrasesDuRoyaume.Seuil(etat) + ". " + PhrasesDuRoyaume.Reserve(etat));
                return;
            }
            Elements.Montrer(bouton.Racine, true);
            var offrandes = etat.Permanent.Offrandes;
            Elements.Montrer(compte, offrandes > 0);
            Elements.Poser(compte, Format.Offrandes(offrandes));
        }
    }

    /// <summary>
    /// Le bouton « Creuser plus bas », posé sur la mare au-dessus du dock : c'est le geste
    /// qui fait progresser, il se voit sans ouvrir de tiroir. Il suit la règle des achats —
    /// éteint quand on ne peut pas payer, jamais caché pour ça — et ne disparaît que quand
    /// il n'y a plus de roche à ouvrir.
    ///
    /// Ticket #71 (retour de jeu du 2026-12-09) : la mare reste épurée autour du bouton. Rien
    /// au-dessus (ni aperçu de la descente, ni autre achat) ; sous lui, ni le manque ni
    /// l'attente : le fond qui se remplit et l'état éteint disent qu'il faut attendre, la barre
    /// dit le solde et le débit. Seule une impasse (la mare ne peut pas contenir le prix) se
    /// dit encore. Ce qui rend Creuser moins cher s’achète dans Mare → Améliorations (ticket #32).
    /// </summary>
    public sealed class Creusement
    {
        readonly VisualElement racine;
        readonly BoutonDAchat bouton;

        /// Deux touchers plus rapprochés que ceci ne font qu'une descente (ticket #22) : un double
        /// toucher ne dépense qu'une fois. Au-delà, chaque toucher compte — « La file » en a besoin.
        public const double ECART_ENTRE_DEUX_DESCENTES_S = 0.6;
        /// Le délai court par le planificateur d'UI Toolkit, pas par `Time` (l'interface ne lit
        /// aucune horloge). Détaché d'un panneau, rien ne le planifierait : il ne bloque pas.
        bool enRepos;

        public Creusement(VisualElement racine, Action surCreusement)
        {
            this.racine = racine;
            var creuser = surCreusement;
            surCreusement = () =>
            {
                if (enRepos) return;
                if (racine.panel != null)
                {
                    enRepos = true;
                    racine.schedule.Execute(() => enRepos = false).StartingIn((long)(ECART_ENTRE_DEUX_DESCENTES_S * 1000));
                }
                creuser?.Invoke();
            };
            bouton = new BoutonDAchat("bouton-creuser", E.CREUSER, surCreusement) { TaireLeManque = true };
            racine.Add(bouton.Racine);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var toutEstCreuse = Economie.ToutEstCreuse(etat);
            Elements.Montrer(racine, !toutEstCreuse);
            if (toutEstCreuse) return;
            var cout = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts);
            Elements.Poser(bouton.Cout, Format.Cout(cout));
            // La percée (2026-11-25) : le bouton dit vers quel lieu on perce, ou quelles tribus
            // il faut encore rallier pour qu'elles suivent.
            var cible = etat.Cycle.PaliersOuverts;
            var manquent = Economie.TribusARallierPourPercer(etat);
            // Ticket #56 : la cause, sous le bouton. Le libellé dit déjà les tribus à rallier.
            // Allumé quand le geste fait quelque chose : creuser, ou, avec « La file », demander
            // le creux d'avance. Le réducteur tranche, l'écran ne recopie pas sa règle.
            var disponibilite = manquent.Count > 0 ? Disponibilites.SousCondition(cout, null)
                // La boucle des reliques : la roche demande des cavités, ou un savoir.
                : PhrasesDeLaBoucle.Mur(etat) is string mur ? Disponibilites.SousCondition(cout, mur)
                : Disponibilites.EnMana(etat, cout);
            if (!ReferenceEquals(Reducteur.DemanderUnCreux(etat), etat)) disponibilite = disponibilite with { Cause = CauseDeBlocage.Aucune };
            bouton.Expliquer(disponibilite);
            var demandes = etat.Cycle.CreuxDemandes;
            string libelle;
            if (manquent.Count > 0)
                libelle = Format.Remplir(E.RALLIER_POUR_PERCER, string.Join(E.ET, manquent.Select(e => Format.NomDeLEspece(e.Id))));
            else if (Economie.EstUnePercee(cible))
                libelle = Format.Remplir(E.PERCER_VERS, Format.NomDeLAssise(Assises.DuPalier(cible).Id));
            else
                libelle = demandes > 0 ? Format.Remplir(E.CREUSER_EN_ATTENTE, demandes) : E.CREUSER;
            Elements.Poser(bouton.Libelle, libelle);
        }
    }
}
