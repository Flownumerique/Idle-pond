using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Revue Renaissance et Souffle : ce que « Tout améliorer » ferait, lu avant de le faire.
    /// C'est `Reducteur.AcheterToutesLesAmeliorations` sur l'état donné — même algorithme,
    /// même ordre, même départage — dont on compare l'avant et l'après ; rien n'est dépensé.
    ///
    /// Chaque ligne dit ses rangs avant → après, ce qu'elle coûte (la somme exacte des rangs
    /// payés, `CoutDAmelioration` rang par rang) et son effet, par les calculs du noyau ; le
    /// bilan dit la dépense totale, le Souffle restant et l'effet sur la mare.
    ///
    /// Décision auteur du 2026-12-09 : une tribu se nomme selon `VueDesTribus`. Une tribu
    /// aperçue reste anonyme (« une tribu aperçue de la Noue ») ; les tribus encore inconnues
    /// tiennent en une seule ligne, sans nom, sans rang, sans effet ni nombre — seulement le
    /// Souffle qu'elles prennent, pour que le total reste juste.
    /// </summary>
    public static class ApercuDeToutAmeliorer
    {
        /// Une ligne de l'aperçu. `Anonyme` : la ligne des tribus inconnues (Amelioration nulle).
        public sealed record Entree(AmeliorationDeRenaissance Amelioration, string Nom, int Avant, int Apres,
            Decimal Cout, string Effet, bool Anonyme = false);

        public sealed record Lecture(IReadOnlyList<Entree> Entrees, Decimal Depense, Decimal Restant,
            string EffetSurLaMare, string Signature)
        {
            public bool Vide => Entrees.Count == 0;
        }

        public static Lecture Lire(EtatJeu etat)
        {
            var apres = Reducteur.AcheterToutesLesAmeliorations(etat);
            var entrees = new List<Entree>();
            var signature = new List<string>();
            var coutDesInconnues = Decimal.Zero;
            var inconnues = false;
            foreach (var (_, membres) in AmeliorationsDeRenaissance.Groupes())
                foreach (var amelioration in membres)
                {
                    var avant = Economie.RangDAmelioration(etat, amelioration.Id);
                    var rang = Economie.RangDAmelioration(apres, amelioration.Id);
                    if (rang <= avant) continue;
                    signature.Add(amelioration.Id + ":" + avant + ">" + rang);
                    var cout = Cout(etat, amelioration, avant, rang);
                    var espece = amelioration.Portee == PorteeDAmelioration.Ciblee ? Especes.ParId(amelioration.Espece) : null;
                    if (espece != null && VueDesTribus.De(etat, espece) == VueDeTribu.Inconnue)
                    {
                        inconnues = true;
                        coutDesInconnues = coutDesInconnues.Add(cout);
                        continue;
                    }
                    var nom = espece == null ? AmeliorationsDeRenaissance.NomDe(amelioration)
                        : VueDesTribus.Nommable(VueDesTribus.De(etat, espece)) ? AmeliorationsDeRenaissance.NomDe(amelioration)
                        : VueDesTribus.Nom(etat, espece);
                    var effet = AmeliorationsDeRenaissance.EffetEntre(etat, AvecRang(etat, amelioration.Id, rang), amelioration);
                    entrees.Add(new Entree(amelioration, nom, avant, rang, cout, effet));
                }
            if (inconnues)
                entrees.Add(new Entree(null, E.APERCU_TOUT_TRIBUS_INCONNUES, 0, 0, coutDesInconnues, null, true));

            var debitAvant = Economie.ProductionTotaleParSeconde(etat);
            var debitApres = Economie.ProductionTotaleParSeconde(apres);
            var surLaMare = debitApres.Gt(debitAvant)
                ? Format.Remplir(E.APERCU_TOUT_EFFET_MARE, Format.Production(debitAvant), Format.Production(debitApres))
                : null;
            var depense = etat.Permanent.Souffle.Sub(apres.Permanent.Souffle);
            return new Lecture(entrees, depense, apres.Permanent.Souffle, surLaMare,
                string.Join(";", signature) + "|" + depense);
        }

        /// Le prix des rangs `de` (compris) à `a` (exclu), payés un à un, au prix du noyau.
        public static Decimal Cout(EtatJeu etat, AmeliorationDeRenaissance amelioration, int de, int a)
        {
            var total = Decimal.Zero;
            for (var r = de; r < a; r++) total = total.Add(Economie.CoutDAmelioration(AvecRang(etat, amelioration.Id, r), amelioration));
            return total;
        }

        /// Une copie de la partie où l'amélioration est au rang donné — rien d'autre ne change.
        public static EtatJeu AvecRang(EtatJeu etat, string id, int rang)
        {
            var rangs = new Dictionary<string, int>();
            if (etat.Permanent.AmeliorationsDeRenaissance != null)
                foreach (var paire in etat.Permanent.AmeliorationsDeRenaissance) rangs[paire.Key] = paire.Value;
            rangs[id] = rang;
            return etat with { Permanent = etat.Permanent with { AmeliorationsDeRenaissance = rangs } };
        }
    }
}
