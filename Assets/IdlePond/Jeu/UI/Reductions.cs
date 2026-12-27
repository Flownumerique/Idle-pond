using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// L'effet réel d'un rang de plus d'une amélioration de lieu (ticket #32) : ce que les tribus
    /// captent, ou ce que coûte le geste, avant et après, tout le reste compris. L'après
    /// passe par le réducteur même de l'achat (`AcheterUnBonus`) sur une copie de l'état, comme
    /// les aperçus (`Apercus`) : l'écran ne recopie aucune règle et ne touche pas la partie.
    /// </summary>
    public static class Reductions
    {
        /// `Espece` : pour Améliorer, l'espèce dont on montre le coût (la moins chère à améliorer
        /// dans la portée) ; null pour Creuser. `Avant`/`Apres` : le coût du geste. Au maximum, ou
        /// fermé, `Apres` vaut `Avant`.
        public sealed record Reduction(Bonus Bonus, bool Ouvert, bool AuMaximum, int Rang, Decimal Cout,
            Decimal Avant, Decimal Apres, Espece Espece = null);

        /// <summary>
        /// L'effet réel d'un rang de plus d'un bonus (ticket #32, arbitrage du 2026-12-09) : ce
        /// que coûte le geste qu'il touche, avant et après. Creuser : la prochaine descente, si
        /// elle se fait dans son lieu ; Améliorer et Accueillir : la tribu la moins chère dans sa
        /// portée ; Grandir : le prochain niveau du héros ; un bonus de captation : ce que les
        /// tribus captent par seconde. Null quand le bonus ne touche aucun geste chiffrable là,
        /// maintenant (un confort, une portée sans tribu, rien qui capte encore).
        /// </summary>
        public static Reduction De(EtatJeu etat, Bonus bonus)
        {
            switch (bonus.Terme)
            {
                case TermeDeFormule.CoutCreuser:
                {
                    if (Economie.ToutEstCreuse(etat)) return null;
                    var cible = etat.Cycle.PaliersOuverts;
                    if (bonus.Assise != null && bonus.Assise != Assises.DuPalier(cible).Id) return null;
                    return Comparer(etat, bonus, e => Economie.CoutDeDescente(e, cible), null);
                }
                case TermeDeFormule.CoutNiveau:
                {
                    var espece = LaMoinsChere(etat, bonus.Assise);
                    return espece == null ? null
                        : Comparer(etat, bonus, e => Economie.CoutDeNiveau(e, espece, NiveauDe(e, espece)), espece);
                }
                case TermeDeFormule.CoutDeblocage:
                {
                    var espece = LaMoinsChereAAccueillir(etat, bonus.Assise);
                    return espece == null ? null
                        : Comparer(etat, bonus, e => Economie.CoutDeDeblocage(e, espece), espece);
                }
                case TermeDeFormule.CoutCroissance:
                    return Comparer(etat, bonus, e => Economie.CoutDeCroissance(e, e.Cycle.NiveauDuHeros), null);
                case TermeDeFormule.MultiplicateurDeLieu:
                    if (!Economie.ProductionTotaleParSeconde(etat).Gt(Decimal.Zero)) return null;
                    return Comparer(etat, bonus, Economie.ProductionTotaleParSeconde, null);
                default:
                    return null;
            }
        }

        static Reduction Comparer(EtatJeu etat, Bonus bonus, System.Func<EtatJeu, Decimal> coutDuGeste, Espece espece)
        {
            var ouvert = Economie.BonusOuvert(etat, bonus);
            var auMax = Economie.BonusAuMaximum(etat, bonus);
            var rang = Economie.RangDeBonus(etat, bonus.Id);
            var cout = Economie.CoutDeBonus(etat, bonus);
            var avant = coutDuGeste(etat);
            var apres = avant;
            if (ouvert && !auMax)
            {
                var achete = Reducteur.AcheterUnBonus(Apercus.Paye(etat, cout), bonus.Id);
                apres = coutDuGeste(achete);
            }
            return new Reduction(bonus, ouvert, auMax, rang, cout, avant, apres, espece);
        }

        static int NiveauDe(EtatJeu etat, Espece espece) =>
            etat.Cycle.Especes.TryGetValue(espece.Id, out var e) ? e.Niveau : 0;

        /// La tribu atteinte, pas encore accueillie, la moins chère à accueillir dans la portée.
        static Espece LaMoinsChereAAccueillir(EtatJeu etat, string assise)
        {
            Espece choisie = null;
            Decimal meilleur = default;
            foreach (var espece in Especes.Toutes)
            {
                if (assise != null && espece.Assise != assise) continue;
                if (espece.Palier >= etat.Cycle.PaliersOuverts) continue;
                if (etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) && vivante.Debloquee) continue;
                var cout = Economie.CoutDeDeblocage(etat, espece);
                if (choisie != null && !cout.Lt(meilleur)) continue;
                choisie = espece;
                meilleur = cout;
            }
            return choisie;
        }

        static Espece LaMoinsChere(EtatJeu etat, string assise)
        {
            Espece choisie = null;
            Decimal meilleur = default;
            foreach (var espece in Especes.Toutes)
            {
                if (assise != null && espece.Assise != assise) continue;
                if (!etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) || !vivante.Debloquee) continue;
                var cout = Economie.CoutDeNiveau(etat, espece, vivante.Niveau);
                if (choisie != null && !cout.Lt(meilleur)) continue;
                choisie = espece;
                meilleur = cout;
            }
            return choisie;
        }
    }
}
