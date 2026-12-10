using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu
{
    /// Ce qu'un rappel annonce (#138).
    public enum GenreDeRappel { ExpeditionRentree, MarePleine }

    /// <summary>
    /// Un rappel à programmer : dans combien de secondes, le texte, et s'il s'agit d'une
    /// estimation (la mare pleine dépend du crédit d'absence) ou d'un instant exact (le retour
    /// d'une expédition, fixé au départ).
    /// </summary>
    public sealed record Rappel(GenreDeRappel Genre, double DansSecondes, string Texte, bool Estime);

    /// <summary>
    /// IdlePond — les rappels hors du jeu (#138, décision Q29 du 2026-12-09). PUR : à partir de
    /// l'état au moment où le joueur s'en va, la liste de ce qui mériterait une notification,
    /// et quand. La programmation elle-même attend les builds natifs (#139) ; rien ici n'en
    /// envoie, et rien ne se programme tant que le joueur ne les a pas activés.
    ///
    /// Règles de la décision : un événement réel, ou une estimation dite comme telle ; jamais
    /// de reproche, jamais de récompense perdue ; pas de rappel pour ce qui arrive dans les
    /// cinq minutes (le joueur est encore là) ni au-delà de l'horizon (trente jours).
    /// </summary>
    public static class Rappels
    {
        public const double DELAI_MIN_S = 5 * 60;
        public const double HORIZON_S = 30 * 24 * 3600.0;

        public static IReadOnlyList<Rappel> Prevoir(EtatJeu etat)
        {
            var rappels = new List<Rappel>();
            var expedition = etat.Cycle.Expedition;
            if (expedition != null && Utile(expedition.SecondesRestantes))
                rappels.Add(new Rappel(GenreDeRappel.ExpeditionRentree, expedition.SecondesRestantes, E.RAPPEL_EXPEDITION, false));
            var pleine = AttenteDeLaMarePleine(etat);
            if (pleine != null && Utile(pleine.Value))
                rappels.Add(new Rappel(GenreDeRappel.MarePleine, pleine.Value, E.RAPPEL_MARE_PLEINE, true));
            rappels.Sort((a, b) => a.DansSecondes.CompareTo(b.DansSecondes));
            return rappels;
        }

        static bool Utile(double secondes) => secondes >= DELAI_MIN_S && secondes <= HORIZON_S;

        /// <summary>
        /// Le temps avant que le mana atteigne la contenance, si rien n'est acheté : d'abord le
        /// quotient direct, puis vérifié et affiné sur le noyau (`Reducteur.Tick`), qui sait ce
        /// que le quotient ignore. Null si la mare n'y arrive pas dans l'horizon, ou ne produit rien.
        /// </summary>
        public static double? AttenteDeLaMarePleine(EtatJeu etat)
        {
            var contenance = Economie.Contenance(etat);
            if (etat.Cycle.ManaCourant.Gte(contenance)) return null;
            var production = Economie.ProductionTotaleParSeconde(etat);
            if (!production.Gt(0)) return null;
            bool Atteint(double t) => Reducteur.Tick(etat, t).Cycle.ManaCourant.Gte(contenance);
            var direct = contenance.Sub(etat.Cycle.ManaCourant).Div(production).ToNumber();
            if (double.IsNaN(direct) || direct > HORIZON_S) return null;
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
