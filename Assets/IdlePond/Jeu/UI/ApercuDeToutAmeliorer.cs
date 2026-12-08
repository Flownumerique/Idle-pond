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
    /// Une tribu jamais approchée n'est pas nommée : l'aperçu ne révèle rien.
    /// </summary>
    public static class ApercuDeToutAmeliorer
    {
        public sealed record Entree(AmeliorationDeRenaissance Amelioration, string Nom, int Avant, int Apres);

        public sealed record Lecture(IReadOnlyList<Entree> Entrees, Decimal Depense, Decimal Restant)
        {
            public bool Vide => Entrees.Count == 0;

            /// Ce qui doit être encore vrai au moment de confirmer : les mêmes rangs, le même prix.
            public string Signature =>
                string.Join(";", Entrees.Select(e => e.Amelioration.Id + ":" + e.Avant + ">" + e.Apres)) + "|" + Depense;
        }

        public static Lecture Lire(EtatJeu etat)
        {
            var apres = Reducteur.AcheterToutesLesAmeliorations(etat);
            var entrees = new List<Entree>();
            foreach (var (_, membres) in AmeliorationsDeRenaissance.Groupes())
                foreach (var amelioration in membres)
                {
                    var avant = Economie.RangDAmelioration(etat, amelioration.Id);
                    var rang = Economie.RangDAmelioration(apres, amelioration.Id);
                    if (rang > avant) entrees.Add(new Entree(amelioration, Nom(etat, amelioration), avant, rang));
                }
            return new Lecture(entrees, etat.Permanent.Souffle.Sub(apres.Permanent.Souffle), apres.Permanent.Souffle);
        }

        /// Une tribu se nomme si on l'atteint dans cette vie ou si une vie passée y est allée.
        public static bool Nommable(EtatJeu etat, Espece espece) =>
            espece.Palier < etat.Cycle.PaliersOuverts || Automatismes.EstConnue(etat, espece);

        static string Nom(EtatJeu etat, AmeliorationDeRenaissance amelioration)
        {
            if (amelioration.Portee != PorteeDAmelioration.Ciblee) return AmeliorationsDeRenaissance.NomDe(amelioration);
            var espece = Especes.Toutes.FirstOrDefault(e => e.Id == amelioration.Espece);
            return espece != null && Nommable(etat, espece)
                ? AmeliorationsDeRenaissance.NomDe(amelioration)
                : E.APERCU_TOUT_TRIBU_A_VENIR;
        }
    }
}
