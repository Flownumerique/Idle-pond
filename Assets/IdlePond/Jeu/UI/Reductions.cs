using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Ce qui rend un geste de la mare moins cher, prêt à comparer (ticket #32) : pour Creuser,
    /// le bonus du lieu où l'on creuse (Vase meuble à la Noue) et la technique qui vaut partout
    /// (Pelle de nacre) ; pour Améliorer, Geste sûr et ses pareils.
    ///
    /// Chaque ligne dit sa portée, son niveau, son prix, et l'effet RÉEL : le coût du geste
    /// avant et après un rang de plus, toutes les autres réductions actives comprises. L'après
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

        /// Les réductions du coût de creuser qui jouent sur la prochaine descente : la technique,
        /// et le bonus du lieu où elle creuse. Vide quand tout est creusé.
        public static IReadOnlyList<Reduction> PourCreuser(EtatJeu etat)
        {
            var resultat = new List<Reduction>();
            if (Economie.ToutEstCreuse(etat)) return resultat;
            var cible = etat.Cycle.PaliersOuverts;
            var lieu = Assises.DuPalier(cible).Id;
            foreach (var bonus in RegistreDesBonus.Tous)
            {
                if (bonus.Terme != TermeDeFormule.CoutCreuser) continue;
                if (bonus.Assise != null && bonus.Assise != lieu) continue;
                resultat.Add(Comparer(etat, bonus, e => Economie.CoutDeDescente(e, cible), null));
            }
            return resultat;
        }

        /// Les réductions du coût d'un niveau, chacune montrée sur l'espèce accueillie la moins
        /// chère à améliorer dans sa portée. Vide tant qu'aucune espèce n'est accueillie.
        public static IReadOnlyList<Reduction> PourAmeliorer(EtatJeu etat)
        {
            var resultat = new List<Reduction>();
            foreach (var bonus in RegistreDesBonus.Tous)
            {
                if (bonus.Terme != TermeDeFormule.CoutNiveau) continue;
                var espece = LaMoinsChere(etat, bonus.Assise);
                if (espece == null) continue;
                resultat.Add(Comparer(etat, bonus, e => Economie.CoutDeNiveau(e, espece, NiveauDe(e, espece)), espece));
            }
            return resultat;
        }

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

        /// Une réduction qu'on peut acheter là, maintenant : ouverte, pas au maximum, payable.
        public static bool UneAchetable(IEnumerable<Reduction> reductions, EtatJeu etat) =>
            reductions.Any(r => r.Ouvert && !r.AuMaximum && etat.Cycle.ManaCourant.Gte(r.Cout));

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
