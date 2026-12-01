using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — le récit dans l'état (2026-12-01, BACKEND lot 3, décision D4 : les chapitres
    /// tombent sur des moments de jeu, pas un par renaissance).
    ///
    /// Relu en fin de pas comme les succès (`RegleDesSucces.EstAtteint`, le même lecteur de
    /// seuils) : un balayage d'un registre figé, jamais une file d'événements. Les chapitres
    /// ouverts entrent dans l'état permanent, dans l'ordre du registre — l'ordre ne dépend
    /// pas de la taille du pas —, avec la voix figée au moment où ils s'ouvrent (§14.5).
    ///
    /// Aucun effet sur l'économie : c'est ce qui permet de les laisser hors des références de
    /// parité.
    /// </summary>
    public static class Recit
    {
        public static bool EstOuvert(EtatJeu etat, string id) => etat.Permanent.Chapitres.ContainsKey(id);

        /// Ouvre les chapitres dont le seuil vient d'être atteint ; rend le MÊME état si aucun.
        public static EtatJeu Verifier(EtatJeu etat)
        {
            HashSet<string> nouveaux = null;
            foreach (var chapitre in Chapitres.Tous)
            {
                if (EstOuvert(etat, chapitre.Id)) continue;
                if (!RegleDesSucces.EstAtteint(etat, chapitre.Declencheur)) continue;
                (nouveaux ??= new HashSet<string>()).Add(chapitre.Id);
            }
            if (nouveaux == null) return etat;

            var entree = new EntreeDeSucces(etat.Permanent.NombreDeRenaissances, Voix.PalierDe(etat));
            var table = new Dictionary<string, EntreeDeSucces>();
            foreach (var chapitre in Chapitres.Tous)
            {
                if (etat.Permanent.Chapitres.TryGetValue(chapitre.Id, out var deja)) table[chapitre.Id] = deja;
                else if (nouveaux.Contains(chapitre.Id)) table[chapitre.Id] = entree;
            }
            return etat with { Permanent = etat.Permanent with { Chapitres = table } };
        }

        /// Les chapitres ouverts, dans l'ordre du récit.
        public static IReadOnlyList<Chapitre> Ouverts(EtatJeu etat) =>
            Chapitres.Tous.Where(c => EstOuvert(etat, c.Id)).ToList();
    }
}
