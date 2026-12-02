using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu
{
    /// <summary>
    /// Ce qui a bougé pendant une absence (2026-12-01) : le rapport détaillé que promet le
    /// dernier nœud d'Entretien, « Ce qui s'est passé pendant » (noyau v1.0, §7.3 : « à ton
    /// retour, tu sais tout ce qui a bougé »). Avant lui, la carte de retour dit ce qu'on a
    /// gagné ; avec lui, elle dit aussi ce que le peuple a fait seul — les verbes de l'arbre qui
    /// tournent hors ligne (« Le peuple continue »).
    ///
    /// Pur, et lu sur les deux états seulement, comme le reste du rapport : rien n'est compté
    /// pendant le pas, rien ne s'invente. Les listes suivent l'ordre des registres.
    /// </summary>
    public sealed record MouvementsDeLAbsence(
        int CreuxOuverts,
        IReadOnlyList<string> TribusRalliees,
        IReadOnlyList<(string Espece, int Crans)> Crans,
        int CroissancesDuHeros,
        IReadOnlyList<(string Bonus, int Rangs)> Bonus,
        IReadOnlyList<string> NoeudsAppris)
    {
        public bool Vide => CreuxOuverts == 0 && TribusRalliees.Count == 0 && Crans.Count == 0
                            && CroissancesDuHeros == 0 && Bonus.Count == 0 && NoeudsAppris.Count == 0;

        /// <summary>
        /// Ce qui sépare `apres` d'`avant`. Une renaissance entre les deux (impossible hors ligne
        /// aujourd'hui) rendrait des écarts sans sens : on ne compte alors que les appris appris.
        /// </summary>
        public static MouvementsDeLAbsence Entre(EtatJeu avant, EtatJeu apres)
        {
            var appris = apres.Permanent.NoeudsTechnique.Where(n => !avant.Permanent.NoeudsTechnique.Contains(n)).ToList();
            if (apres.Permanent.NombreDeRenaissances != avant.Permanent.NombreDeRenaissances)
                return new MouvementsDeLAbsence(0, new string[0], new (string, int)[0], 0, new (string, int)[0], appris);

            var ralliees = new List<string>();
            var crans = new List<(string, int)>();
            foreach (var espece in Especes.Toutes)
            {
                var a = Lire(avant, espece.Id);
                var b = Lire(apres, espece.Id);
                if (!a.Debloquee && b.Debloquee) ralliees.Add(espece.Id);
                if (b.Niveau > a.Niveau) crans.Add((espece.Id, b.Niveau - a.Niveau));
            }
            var bonus = new List<(string, int)>();
            foreach (var b in RegistreDesBonus.Tous)
            {
                var ecart = Rang(apres, b.Id) - Rang(avant, b.Id);
                if (ecart > 0) bonus.Add((b.Id, ecart));
            }
            return new MouvementsDeLAbsence(
                System.Math.Max(0, apres.Cycle.PaliersOuverts - avant.Cycle.PaliersOuverts),
                ralliees,
                crans,
                System.Math.Max(0, apres.Cycle.NiveauDuHeros - avant.Cycle.NiveauDuHeros),
                bonus,
                appris);
        }

        static EtatEspece Lire(EtatJeu etat, string id) =>
            etat.Cycle.Especes.TryGetValue(id, out var e) ? e : new EtatEspece(false, 0);

        static int Rang(EtatJeu etat, string id) => etat.Cycle.Bonus.TryGetValue(id, out var r) ? r : 0;
    }
}
