using System;
using System.Collections.Generic;
using System.Linq;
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

    /// Un rappel tel qu'il est confié au système : à un instant absolu (millisecondes Unix).
    public sealed record RappelProgramme(GenreDeRappel Genre, long InstantMs, string Texte, bool Estime);

    /// Ce que la couche native doit faire pour que les rappels programmés suivent l'état.
    public sealed record ReconciliationDesRappels(IReadOnlyList<RappelProgramme> Annuler, IReadOnlyList<RappelProgramme> Programmer);

    /// <summary>
    /// IdlePond — les rappels hors du jeu (#138, décision Q29 du 2026-12-09). PUR : à partir de
    /// l'état au moment où le joueur s'en va, la liste de ce qui mériterait une notification,
    /// et quand. La programmation elle-même attend les builds natifs (#139) ; rien ici n'en
    /// envoie, et rien ne se programme tant que le joueur ne les a pas activés.
    ///
    /// Règles de la décision : un événement réel, ou une estimation dite comme telle ; jamais
    /// de reproche, jamais de récompense perdue ; pas de rappel pour ce qui arrive dans les
    /// cinq minutes (le joueur est encore là) ni au-delà de l'horizon (trente jours).
    ///
    /// Précisions du 2026-12-10 : désactivés par défaut, l'autorisation du système n'est demandée
    /// qu'après un geste explicite du joueur ; deux rappels seulement. Un rappel ne fait que
    /// prévenir : il ne crédite rien — le retour d'une expédition reste compté par la partie
    /// (`Reducteur`), une seule fois. Après une renaissance, un import, une expédition lancée ou
    /// rappelée, ou tout achat, la couche native recalcule (`Prevoir`) et applique
    /// `Reconcilier` : ce qui n'a plus lieu d'être est annulé, ce qui a bougé est reprogrammé.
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

        /// Les rappels voulus, à des instants absolus.
        public static IReadOnlyList<RappelProgramme> Programmer(EtatJeu etat, long maintenantMs)
        {
            var liste = new List<RappelProgramme>();
            foreach (var r in Prevoir(etat))
                liste.Add(new RappelProgramme(r.Genre, maintenantMs + (long)Math.Round(r.DansSecondes * 1000), r.Texte, r.Estime));
            return liste;
        }

        /// Un instant qui bouge de moins que cela ne justifie pas de reprogrammer.
        public const long TOLERANCE_MS = 60_000;

        /// <summary>
        /// Entre ce qui est programmé et ce qui est voulu : annuler ce qui n'est plus voulu (ou a
        /// bougé au-delà de la tolérance, ou changé de texte), programmer ce qui manque. Un genre
        /// n'a jamais qu'un rappel.
        /// </summary>
        public static ReconciliationDesRappels Reconcilier(IReadOnlyList<RappelProgramme> programmes, IReadOnlyList<RappelProgramme> voulus)
        {
            var annuler = new List<RappelProgramme>();
            var programmer = new List<RappelProgramme>();
            foreach (var p in programmes)
            {
                var v = voulus.FirstOrDefault(x => x.Genre == p.Genre);
                if (v == null || Math.Abs(v.InstantMs - p.InstantMs) > TOLERANCE_MS || v.Texte != p.Texte) annuler.Add(p);
            }
            foreach (var v in voulus)
            {
                var p = programmes.FirstOrDefault(x => x.Genre == v.Genre);
                if (p == null || annuler.Contains(p)) programmer.Add(v);
            }
            return new ReconciliationDesRappels(annuler, programmer);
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
