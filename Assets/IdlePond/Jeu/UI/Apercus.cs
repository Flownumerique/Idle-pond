using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Ce qu'un achat ferait, avant de payer (ticket #19, 2026-12-07) : le prix, ce qu'il manque,
    /// le cran ou le creux atteint, et le débit total avant et après.
    ///
    /// L'écran ne recopie aucune règle : l'aperçu passe par le réducteur même de l'achat
    /// (`Creuser`, `Ameliorer`, `AmeliorerJusquAuSeuil`, `Debloquer`), appliqué à une copie de
    /// l'état. Quand le mana manque, la copie reçoit juste le prix : l'après se lit quand même.
    /// L'état du joueur n'est jamais touché.
    ///
    /// Le débit montré est le total (celui de la barre), toujours lisible : celui d'une espèce
    /// reste « en pente » tant que le héros ne sait pas compter les siens.
    /// </summary>
    public static class Apercus
    {
        /// `Avant` et `Apres` : les crans de l'espèce, ou, pour une descente, le creux qui s'ouvre
        /// (`Apres`, en brasses par `Format.Profondeur`). `Manque` vaut zéro si c'est payable.
        /// `ProductionAvant` et `ProductionApres` (ticket #31) : ce que produit l'espèce seule, avant
        /// et après l'achat ; null pour une descente.
        public sealed record Apercu(Decimal Cout, Decimal Manque, Decimal DebitAvant, Decimal DebitApres, int Avant, int Apres,
            Decimal? ProductionAvant = null, Decimal? ProductionApres = null);

        /// La prochaine descente ; null s'il n'y a plus rien à creuser ou si creuser ne ferait rien
        /// même payé (la percée attend ses tribus).
        public static Apercu DeLaDescente(EtatJeu etat)
        {
            if (Economie.ToutEstCreuse(etat)) return null;
            var cible = etat.Cycle.PaliersOuverts;
            var cout = Economie.CoutDeDescente(etat, cible);
            var paye = Paye(etat, cout);
            var apres = Reducteur.Creuser(paye);
            if (ReferenceEquals(apres, paye)) return null;
            return new Apercu(cout, Manque(etat, cout), Economie.ProductionTotaleParSeconde(etat),
                Economie.ProductionTotaleParSeconde(apres), cible - 1, cible);
        }

        /// Le prochain achat d'une espèce atteinte : la convaincre, un cran, ou le lot jusqu'au
        /// seuil (`parLot`). Un lot dont aucun cran n'est payable se lit comme un cran : c'est ce
        /// que le bouton montre alors. Null si l'achat ne ferait rien même payé.
        public static Apercu DeLEspece(EtatJeu etat, Espece espece, bool parLot)
        {
            var debitAvant = Economie.ProductionTotaleParSeconde(etat);
            var convaincue = etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) && vivante.Debloquee;
            if (!convaincue)
            {
                var prix = Economie.CoutDeDeblocage(etat, espece);
                var payee = Paye(etat, prix);
                var convaincu = Reducteur.Debloquer(payee, espece.Id);
                if (ReferenceEquals(convaincu, payee)) return null;
                return new Apercu(prix, Manque(etat, prix), debitAvant, Economie.ProductionTotaleParSeconde(convaincu), 0, 1,
                    Economie.ProductionDeLEspece(etat, espece), Economie.ProductionDeLEspece(convaincu, espece));
            }

            if (parLot)
            {
                var (crans, _) = Economie.LotDeNiveaux(etat, espece);
                if (crans > 0)
                {
                    // Le prix : ce que le réducteur débite vraiment, cran après cran.
                    var lot = Reducteur.AmeliorerJusquAuSeuil(etat, espece.Id);
                    return new Apercu(etat.Cycle.ManaCourant.Sub(lot.Cycle.ManaCourant), Decimal.Zero, debitAvant, Economie.ProductionTotaleParSeconde(lot),
                        vivante.Niveau, lot.Cycle.Especes[espece.Id].Niveau,
                        Economie.ProductionDeLEspece(etat, espece), Economie.ProductionDeLEspece(lot, espece));
                }
            }

            var cout = Economie.CoutDeNiveau(etat, espece, vivante.Niveau);
            var paye = Paye(etat, cout);
            var monte = Reducteur.Ameliorer(paye, espece.Id);
            if (ReferenceEquals(monte, paye)) return null;
            return new Apercu(cout, Manque(etat, cout), debitAvant, Economie.ProductionTotaleParSeconde(monte),
                vivante.Niveau, monte.Cycle.Especes[espece.Id].Niveau,
                Economie.ProductionDeLEspece(etat, espece), Economie.ProductionDeLEspece(monte, espece));
        }

        internal static EtatJeu Paye(EtatJeu etat, Decimal cout) =>
            etat.Cycle.ManaCourant.Gte(cout) ? etat : etat with { Cycle = etat.Cycle with { ManaCourant = cout } };

        static Decimal Manque(EtatJeu etat, Decimal cout) =>
            etat.Cycle.ManaCourant.Gte(cout) ? Decimal.Zero : cout.Sub(etat.Cycle.ManaCourant);
    }
}
