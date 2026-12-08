using System.Linq;
using IdlePond.Noyau;

namespace IdlePond.Jeu.Scene
{
    /// Où en est le joueur des premiers gestes (ticket #21).
    public enum EtapeDuGuidage
    {
        /// Rien à montrer : une fois la première descente faite, ou après une renaissance.
        Aucune,
        /// Navigation du 2026-12-08 : avant le premier compagnon, l'eau ondule doucement autour
        /// de l'alevin — on découvre le héros et l'eau qu'on touche.
        Toucher,
        /// Le premier compagnon est là : ce qu'il apporte monte de lui, sans qu'on touche.
        Observer,
        /// Creuser est payable : des particules descendent vers le fond à ouvrir.
        Creuser,
    }

    /// <summary>
    /// IdlePond — le guidage des premiers gestes (ticket #21 ; Codex, actes I et II). Visuel,
    /// sans personnage, voix ni dialogue : l'alevin ressent une pente, il ignore d'où elle
    /// vient. L'eau qui réagit au toucher est une gerbe de chaque toucher (`GenreDeGerbe.Onde`).
    ///
    /// Pur, comme `Tribus` : l'étape se LIT dans l'état, sans mémoire à elle. Une partie
    /// reprise retrouve donc ses étapes acquises, et aucune ne donne quoi que ce soit : ce sont
    /// des gerbes, pour l'écran seul. Le réglage « Indications » les coupe.
    /// </summary>
    public static class Guidage
    {
        /// Une gerbe d'apport toutes les tant de secondes, tant qu'on observe.
        public const double ECART_DE_L_APPORT = 2.5;
        /// Une gerbe de pente toutes les tant de secondes, tant que creuser attend.
        public const double ECART_DE_LA_PENTE = 6.0;
        /// Une onde d'invitation toutes les tant de secondes, tant qu'aucun compagnon n'est venu.
        public const double ECART_DE_L_INVITATION = 4.0;

        public static EtapeDuGuidage Lire(EtatJeu etat)
        {
            if (etat == null || etat.Permanent.NombreDeRenaissances > 0 || etat.Cycle.PaliersOuverts > 1) return EtapeDuGuidage.Aucune;
            if (Economie.ToutEstCreuse(etat)) return EtapeDuGuidage.Aucune;
            if (etat.Cycle.ManaCourant.Gte(Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts))) return EtapeDuGuidage.Creuser;
            return PremierCompagnon(etat) != null ? EtapeDuGuidage.Observer : EtapeDuGuidage.Toucher;
        }

        /// L'objectif de la mare (#40) se tait pendant l'observation et la pente ; pendant
        /// l'invitation à toucher, il dit déjà vers quoi va le mana (le premier compagnon).
        public static bool TaitLObjectif(EtapeDuGuidage etape) =>
            etape == EtapeDuGuidage.Observer || etape == EtapeDuGuidage.Creuser;

        /// Le compagnon accueilli le moins profond, ou null.
        public static string PremierCompagnon(EtatJeu etat) =>
            IdlePond.Noyau.Donnees.Especes.Toutes
                .Where(e => etat.Cycle.Especes.TryGetValue(e.Id, out var v) && v.Debloquee)
                .OrderBy(e => e.Palier).Select(e => e.Id).FirstOrDefault();

        /// L'écart entre deux gerbes de l'étape ; 0 pour aucune.
        public static double EcartDe(EtapeDuGuidage etape) => etape switch
        {
            EtapeDuGuidage.Toucher => ECART_DE_L_INVITATION,
            EtapeDuGuidage.Observer => ECART_DE_L_APPORT,
            EtapeDuGuidage.Creuser => ECART_DE_LA_PENTE,
            _ => 0,
        };

        /// La gerbe de l'étape. `heros` : le milieu de l'alevin ; `compagnon` : le milieu du
        /// premier compagnon (son représentant), ou null. La pente part du milieu de la bande
        /// de l'alevin et glisse jusqu'à son fond, là où on creusera.
        public static Gerbe GerbeDe(EtapeDuGuidage etape, double instant, Pixel heros, Pixel compagnon, int bandesOuvertes)
        {
            switch (etape)
            {
                case EtapeDuGuidage.Toucher:
                    return heros != null ? new Gerbe(GenreDeGerbe.Onde, heros, instant) : null;
                case EtapeDuGuidage.Observer:
                    return compagnon != null ? new Gerbe(GenreDeGerbe.Apport, compagnon, instant) : null;
                case EtapeDuGuidage.Creuser:
                    var fond = -System.Math.Max(1, bandesOuvertes) * Gabarits.HAUTEUR_DE_BANDE;
                    var x = heros != null ? heros.X : Gabarits.LARGEUR_VISEE / 2;
                    return new Gerbe(GenreDeGerbe.Pente, new Pixel(x, fond + 46), instant);
                default:
                    return null;
            }
        }
    }
}
