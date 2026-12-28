using System;
using IdlePond.Noyau;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu.UI
{
    /// Pourquoi un achat n'est pas possible maintenant (ticket #56). `Aucune` : il l'est.
    public enum CauseDeBlocage
    {
        Aucune,
        /// Le mana manque, et l'attente y mène.
        ManqueDeMana,
        /// Le mana manque, et rien ne produit : attendre ne suffit pas.
        ProductionNulle,
        /// Plus cher que ce que la mare peut contenir dans cette vie, même en attendant.
        Contenance,
        /// Le Souffle manque : il se gagne en rentrant dans l'œuf, pas en attendant.
        ManqueDeSouffle,
        /// Une condition (tribus à rallier, maîtrise, creux ouverts) : `Condition` la dit.
        Condition,
        Maximum,
    }

    /// <summary>
    /// L'état commun d'un achat (ticket #56) : son prix, ce qui manque, la part réunie, et,
    /// quand il est bloqué, pourquoi. Pour le mana, l'attente estimée vient du réducteur même
    /// de la partie (`Reducteur.Tick`) rejoué sur une COPIE de l'état — production, contenance
    /// qui monte avec l'acquis de séjour, plafond — sans autre achat entre-temps. Aucune formule
    /// nouvelle, aucune dépense, aucun compte à rebours inventé : au-delà de l'horizon, ou quand
    /// attendre ne mène à rien, on le dit.
    /// </summary>
    /// `RenaitreOuvert` (2026-12-23, sans capacité) : le mana manque, l'attente est longue, et la
    /// partie piétine au mur (`Renaissance.PreteARenaitre`) — rentrer dans l'œuf est l'autre
    /// geste réel. Dit, jamais prescrit : la ligne de cause l'ajoute, rien d'autre ne change.
    public sealed record Disponibilite(CauseDeBlocage Cause, Decimal Prix, Decimal Manque, double Part,
        double? AttenteSecondes = null, string Condition = null, bool RenaitreOuvert = false)
    {
        public bool Payable => Cause == CauseDeBlocage.Aucune;
    }

    public static class Disponibilites
    {
        /// Au-delà, l'attente n'est plus estimée : « très longue ».
        public const double HORIZON_S = 30 * 24 * 3600.0;

        /// Un achat en mana : payable, ou ce qui l'en empêche, et l'attente estimée.
        public static Disponibilite EnMana(EtatJeu etat, Decimal prix)
        {
            var mana = etat.Cycle.ManaCourant;
            var part = Progression.Part(mana, prix);
            if (mana.Gte(prix))
            {
                // Payable… si la mare peut le porter (un prix au-dessus de la contenance ne se paie pas).
                return !Constantes.CONTENANCE_ACTIVE || prix.Lte(Economie.Contenance(etat))
                    ? new Disponibilite(CauseDeBlocage.Aucune, prix, Decimal.Zero, 1)
                    : new Disponibilite(CauseDeBlocage.Contenance, prix, Decimal.Zero, part);
            }
            var manque = prix.Sub(mana);
            if (Constantes.CONTENANCE_ACTIVE && prix.Gt(ContenanceAtteignable(etat)))
                return new Disponibilite(CauseDeBlocage.Contenance, prix, manque, part);
            if (!Royaume.ManaParSeconde(etat).Gt(0))
                return new Disponibilite(CauseDeBlocage.ProductionNulle, prix, manque, part);
            var attente = AttenteEnMana(etat, prix);
            return new Disponibilite(CauseDeBlocage.ManqueDeMana, prix, manque, part, attente,
                RenaitreOuvert: RenaitreOuvert(etat, attente));
        }

        /// <summary>
        /// Sans capacité, rien n'est « trop cher pour cette vie » : tout s'attend. Mais une attente
        /// plus longue que le piétinement qui fait dire « prêt à renaître », quand la partie en est
        /// là, mérite de nommer l'autre geste — le même seuil que l'objectif et la troupe.
        /// </summary>
        static bool RenaitreOuvert(EtatJeu etat, double? attente) =>
            !Constantes.CONTENANCE_ACTIVE
            && (attente == null || attente.Value > Constantes.PIETINEMENT_AVANT_DE_RENAITRE_SECONDES)
            && IdlePond.Noyau.Renaissance.PreteARenaitre(etat);

        /// <summary>
        /// Dédier à la pierre : un achat en mana au prix de l'offrande (`Pierre.Prix`, 2026-12-22,
        /// sans capacité). Hors de portée (pierre non atteinte) : pas d'estimation. Avec la
        /// capacité, la condition était la mare pleine à la contenance du moment (#56).
        /// </summary>
        public static Disponibilite PourDedier(EtatJeu etat)
        {
            if (Royaume.AuTravail(etat)) return PhrasesDuRoyaume.PourDedier(etat);
            var prix = Pierre.Prix(etat);
            if (!Pierre.Atteinte(etat)) return SousCondition(prix, null);
            return EnMana(etat, prix);
        }

        /// Un achat en Souffle : il ne s'attend pas, il se gagne en rentrant dans l'œuf.
        public static Disponibilite EnSouffle(EtatJeu etat, Decimal prix)
        {
            var souffle = etat.Permanent.Souffle;
            var part = Progression.Part(souffle, prix);
            return souffle.Gte(prix)
                ? new Disponibilite(CauseDeBlocage.Aucune, prix, Decimal.Zero, 1)
                : new Disponibilite(CauseDeBlocage.ManqueDeSouffle, prix, prix.Sub(souffle), part);
        }

        public static Disponibilite SousCondition(Decimal prix, string condition) =>
            new Disponibilite(CauseDeBlocage.Condition, prix, Decimal.Zero, 0, null, condition);

        public static Disponibilite AuMaximum() =>
            new Disponibilite(CauseDeBlocage.Maximum, Decimal.Zero, Decimal.Zero, 1);

        /// Ce que la contenance peut devenir dans cette vie : l'acquis de séjour monte vers son
        /// maximum avec le temps passé ; rien d'autre ne la change sans achat.
        public static Decimal ContenanceAtteignable(EtatJeu etat)
        {
            var maintenant = Economie.Contenance(etat);
            var auMieux = Economie.Contenance(etat with { Cycle = etat.Cycle with { AcquisDeSejour = Math.Max(etat.Cycle.AcquisDeSejour, Constantes.ACQUIS_MAX) } });
            return Decimal.Max(maintenant, auMieux);
        }

        /// <summary>
        /// Combien de secondes avant que le mana atteigne `prix` en laissant faire la partie :
        /// null si c'est au-delà de l'horizon ou impossible. D'abord le temps à débit constant
        /// (exact tant que le plafond ne mord pas), vérifié par un pas du réducteur ; sinon une
        /// recherche par dichotomie sur la durée du pas, toujours par le réducteur.
        /// </summary>
        public static double? AttenteEnMana(EtatJeu etat, Decimal prix)
        {
            if (etat.Cycle.ManaCourant.Gte(prix)) return 0;
            return Attente(etat, e => e.Cycle.ManaCourant.Gte(prix), prix);
        }

        /// Le temps avant que `condition` tienne en laissant faire la partie (le réducteur sur une
        /// copie) ; `cible` donne la première estimation à débit constant. Null au-delà de l'horizon.
        static double? Attente(EtatJeu etat, Func<EtatJeu, bool> condition, Decimal cible)
        {
            if (condition(etat)) return 0;
            var production = Royaume.ManaParSeconde(etat);
            if (!production.Gt(0)) return null;
            bool Atteint(double t) => condition(Reducteur.Tick(etat, t));
            var prix = cible;

            var direct = prix.Sub(etat.Cycle.ManaCourant).Div(production).ToNumber();
            if (double.IsNaN(direct) || direct > HORIZON_S) return null;
            // Une marge d'un millième : l'arrondi du produit ne doit pas faire rater l'égalité.
            var essai = Math.Max(direct * 1.001, direct + 1e-3);
            if (Atteint(essai)) return direct;
            if (!Atteint(HORIZON_S)) return null;
            double bas = essai, haut = HORIZON_S;
            for (var i = 0; i < 48 && haut - bas > Math.Max(0.5, bas * 1e-4); i++)
            {
                var milieu = (bas + haut) / 2;
                if (Atteint(milieu)) haut = milieu; else bas = milieu;
            }
            return haut;
        }
    }
}
