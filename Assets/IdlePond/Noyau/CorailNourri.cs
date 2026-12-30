using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using static IdlePond.Noyau.BoucleDesReliques;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — nourrir le corail, et ce qu'il fait (2026-12-30). Tout se lit par effet : la somme de ce que portent les
    /// nœuds nourris, et les noyaux autant de fois que leur niveau. Le reste du noyau ne connaît aucun nœud par son nom.
    /// </summary>
    public static class CorailNourri
    {
        public static int Niveau(BouclePermanente acquis, NoeudDeCorail n) =>
            n.SansFin ? acquis.Noyaux != null && acquis.Noyaux.TryGetValue(n.Id, out var niveau) ? niveau : 0 : acquis.Corail.Contains(n.Id) ? 1 : 0;
        public static int Niveau(EtatJeu etat, NoeudDeCorail n) => Active(etat) ? Niveau(Acquis(etat), n) : 0;

        /// Ce que le corail porte pour cet effet ; 0 si rien, et hors de la boucle.
        public static double Somme(BouclePermanente acquis, EffetDeCorail effet)
        {
            if (acquis.Corail.Count == 0) return 0;
            var somme = 0.0;
            foreach (var n in RegistreDuCorail.ParEffet[(int)effet]) somme += n.Valeur * Niveau(acquis, n);
            return somme;
        }
        public static double Somme(EtatJeu etat, EffetDeCorail effet) => Active(etat) ? Somme(Acquis(etat), effet) : 0;
        public static bool Porte(EtatJeu etat, EffetDeCorail effet) => Somme(etat, effet) > 0;

        /* ─── Nourrir ────────────────────────────────────────────────────────── */

        /// Les voyages et le royaume n'ont leur branche qu'une fois découverts.
        public static bool BrancheOuverte(EtatJeu etat, BrancheDeCorail branche) => Active(etat)
            && (branche != BrancheDeCorail.Voyages || Acquis(etat).LieuxVisites.Count > 0)
            && (branche != BrancheDeCorail.Royaume || etat.Permanent.ProfondeurMaxAtteinte >= Constantes.NOMBRE_DE_PALIERS);

        /// Tout y est, sauf peut-être les fragments.
        public static bool EstOffert(EtatJeu etat, NoeudDeCorail n) =>
            n != null && BrancheOuverte(etat, n.Branche) && (n.SansFin || Niveau(etat, n) == 0) && (n.Apres == null || Acquis(etat).Corail.Contains(n.Apres));

        /// Un noyau coûte plus à chaque niveau.
        public static int Prix(EtatJeu etat, NoeudDeCorail n) =>
            !n.SansFin ? n.Prix : (int)Math.Min(int.MaxValue, Math.Ceiling(n.Prix * Math.Pow(Constantes.RATIO_D_UN_NOYAU, Niveau(etat, n)) - 1e-9));

        public static bool PeutNourrir(EtatJeu etat, NoeudDeCorail n) => EstOffert(etat, n) && Acquis(etat).Fragments >= Prix(etat, n);

        public static EtatJeu Nourrir(EtatJeu etat, string id)
        {
            var n = RegistreDuCorail.ParId(id);
            if (!PeutNourrir(etat, n)) return etat;
            var acquis = Acquis(etat);
            var paye = acquis with { Fragments = acquis.Fragments - Prix(etat, n) };
            return Avec(etat, n.SansFin
                ? paye with { Noyaux = Pose(acquis.Noyaux ?? new Dictionary<string, int>(), n.Id, Niveau(etat, n) + 1) }
                : paye with { Corail = acquis.Corail.Append(id).ToList() });
        }

        /// Tous les nœuds sont nourris ; restent les noyaux.
        public static bool Entier(EtatJeu etat) => RegistreDuCorail.Finis.All(n => Niveau(etat, n) > 0);

        /* ─── Ce qu'il fait, quand ce n'est pas une simple somme ─────────────── */

        public static int EveilsAuPlus(BouclePermanente acquis) => Constantes.EVEILS_AU_PLUS + (int)Somme(acquis, EffetDeCorail.EveilDePlus);
        public static int FontesAuPlus(BouclePermanente acquis) => Constantes.FONTES_AU_PLUS + (int)Somme(acquis, EffetDeCorail.FonteDePlus);

        /// Ce que les noyaux font à toute la mare.
        public static double ForceDesNoyaux(EtatJeu etat)
        {
            if (!Active(etat) || Acquis(etat).Noyaux == null) return 1;
            // Celui de la mare se compose ; celui des reliques s'ajoute, une fois par relique tenue.
            return Math.Pow(1 + RegistreDuCorail.ParId("corail-noyau-mare").Valeur, Niveau(etat, RegistreDuCorail.ParId("corail-noyau-mare")))
                * (1 + Somme(etat, EffetDeCorail.ManaParRelique) * etat.Cycle.Reliques.Count);
        }

        public static int NiveauxDeNoyaux(EtatJeu etat) => Acquis(etat).Noyaux?.Values.Sum() ?? 0;

        /// Ce qu'une expédition rapporte en fragments : le rang du lieu, une ou deux fois.
        public static int FragmentsDuVoyage(EtatJeu etat, Assise lieu) => (int)Somme(etat, EffetDeCorail.FragmentsDeVoyage) * lieu.Rang;

        /// Ce que gagne un peuple à sa tâche, autour de la pierre.
        public static double ForceDeLaTache(EtatJeu etat, Tache tache) => (1 + Somme(etat, EffetDeCorail.ForceDesPeuples)) * (1 + Somme(etat,
            tache == Tache.Batir ? EffetDeCorail.ForceDesBatisseurs : tache == Tache.Veiller ? EffetDeCorail.ForceDesVeilleurs
            : tache == Tache.Purifier ? EffetDeCorail.ForceDesPurificateurs : EffetDeCorail.ForceDesCapteurs));
    }
}
