using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using static IdlePond.Noyau.BoucleDesReliques;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — garder ou briser, dans l'œuf, et nourrir le corail (étape 2, 2026-12-27).
    ///
    /// Une relique gardée s'éveille ; une relique brisée donne des fragments. Un savoir met une relique
    /// de côté dans la glace, un autre en fond une dans une autre. Aucun choix n'est interdit : un choix
    /// impossible est ignoré, et la relique suit la règle commune.
    /// </summary>
    public static class Oeuf
    {
        /// Combien de reliques passent dans la vie suivante, éveillées.
        public static int ReliquesGardables(EtatJeu etat) =>
            1 + RegistreDuCorail.Tous.Count(n => n.Effet == EffetDeCorail.UneGardeDePlus && Acquis(etat).Corail.Contains(n.Id)) + Eaux.GardesDePlus(etat);

        /// Ce que donne la relique si on la brise maintenant.
        public static int FragmentsDe(EtatJeu etat, string relique)
        {
            var fragments = RegistreDesFouilles.DeLaRelique(relique)?.Fragments ?? Constantes.FRAGMENTS_D_UNE_RELIQUE_DE_VOYAGE;
            return Eaux.AvecLEauRouge(etat, Acquis(etat).Brisees.Contains(relique) ? fragments : fragments * Constantes.PRIME_DE_PREMIERE_BRISURE);
        }

        /// La force qu'aura la relique à la prochaine vie, si on la garde.
        public static double ForceGardee(EtatJeu etat, string relique) =>
            Force(relique, Eveil(Avec(etat, UnEveilDePlus(Acquis(etat), relique)), relique));

        static BouclePermanente UnEveilDePlus(BouclePermanente acquis, string relique)
        {
            acquis.Eveils.TryGetValue(relique, out var eveil);
            return acquis with { Eveils = Pose(acquis.Eveils, relique, Math.Min(Constantes.EVEILS_AU_PLUS, eveil + 1)) };
        }

        /// Les plus fortes, éveil compris ; à force égale, la plus longue à refouiller. Déjà cochées dans l'œuf.
        public static IReadOnlyList<string> GardeProposee(EtatJeu etat) => etat.Cycle.Reliques
            .OrderByDescending(r => ForceGardee(etat, r)).ThenByDescending(r => RegistreDesFouilles.DeLaRelique(r)?.Travail ?? 0)
            .ThenBy(r => r, StringComparer.Ordinal).Take(ReliquesGardables(etat)).ToList();

        public static bool PeutMettreDansLaGlace(EtatJeu etat, string relique) =>
            Sait(etat, RegleDeSavoir.MettreDansLaGlace) && Tient(etat, relique);

        public static bool PeutFondre(EtatJeu etat, string fondue, string forge) =>
            Sait(etat, RegleDeSavoir.Fondre) && fondue != forge && Tient(etat, fondue) && Tient(etat, forge) && ForceDeBase(forge) > 1
            && (!Acquis(etat).Fondues.TryGetValue(forge, out var n) || n < Constantes.FONTES_AU_PLUS);

        /// Le choix tel qu'il sera appliqué : chaque relique tenue a une seule issue.
        public static ChoixDansLOeuf Retenu(EtatJeu etat, ChoixDansLOeuf choix)
        {
            var gardees = (choix?.Gardees ?? GardeProposee(etat)).Where(r => Tient(etat, r)).Distinct().Take(ReliquesGardables(etat)).ToList();
            var glace = choix?.DansLaGlace != null && !gardees.Contains(choix.DansLaGlace) && PeutMettreDansLaGlace(etat, choix.DansLaGlace) ? choix.DansLaGlace : null;
            var fond = choix?.Fondue != null && choix.Fondue != glace && !gardees.Contains(choix.Fondue) && gardees.Contains(choix.Forge) && PeutFondre(etat, choix.Fondue, choix.Forge);
            return new ChoixDansLOeuf(gardees, glace, fond ? choix.Fondue : null, fond ? choix.Forge : null);
        }

        /// Les reliques que ce choix brise, et ce qu'elles donnent.
        public static IReadOnlyList<string> Brisees(EtatJeu etat, ChoixDansLOeuf choix)
        {
            var retenu = Retenu(etat, choix);
            return etat.Cycle.Reliques.Where(r => !retenu.Gardees.Contains(r) && r != retenu.DansLaGlace && r != retenu.Fondue).ToList();
        }

        /// <summary>
        /// Ce que la renaissance fait de la boucle. Rend l'acquis d'après, la vie d'après et les reliques
        /// qu'elle tient en naissant. Une relique dans la glace n'agit pas pendant une vie, puis revient
        /// sans prendre de place.
        /// </summary>
        public static (BouclePermanente Acquis, BoucleDeVie Vie, IReadOnlyList<string> Reliques) Traverser(EtatJeu etat, ChoixDansLOeuf choix)
        {
            var retenu = Retenu(etat, choix);
            var acquis = Acquis(etat);
            var vie = DeLaVie(etat);
            foreach (var r in Brisees(etat, choix))
                acquis = Perdre(acquis, r) with { Fragments = acquis.Fragments + FragmentsDe(etat, r), Brisees = Avec(acquis.Brisees, r) };
            if (retenu.Fondue != null)
            {
                acquis = Perdre(acquis, retenu.Fondue);
                acquis.Fondues.TryGetValue(retenu.Forge, out var n);
                acquis = acquis with { Fondues = Pose(acquis.Fondues, retenu.Forge, n + 1) };
            }
            foreach (var r in retenu.Gardees) acquis = UnEveilDePlus(acquis, r);

            var reliques = acquis.DansLaGlace == null ? retenu.Gardees : Avec(retenu.Gardees, acquis.DansLaGlace);
            acquis = Eaux.Tenir(etat, acquis with { DansLaGlace = retenu.DansLaGlace }, retenu.Gardees);

            var moitie = Joue(etat, RegleDeRelique.RepriseAMoitieGardee);
            var suite = BoucleDeVie.VIDE with
            {
                SecondVoyage = vie.SecondVoyage,
                Reprises = moitie
                    ? vie.Reprises.ToDictionary(p => p.Key, p => p.Value * Constantes.REPRISE_GARDEE)
                    : BoucleDeVie.VIDE.Reprises,
                Travaux = Habitude(etat, CE_QUI_RESTE)
                    ? RegistreDesFouilles.Toutes.Where(c => Fouilles.Connue(etat, c)).OrderBy(c => c.Id, StringComparer.Ordinal).ToDictionary(c => c.Id, _ => 1)
                    : BoucleDeVie.VIDE.Travaux,
            };
            return (acquis, suite, reliques);
        }

        /// Une relique qui ne passe pas la vie perd tout ce qu'elle avait gagné.
        public static BouclePermanente Perdre(BouclePermanente acquis, string relique) =>
            acquis with { Eveils = Sans(acquis.Eveils, relique), Fondues = Sans(acquis.Fondues, relique) };

        /* ─── Le corail ──────────────────────────────────────────────────────── */

        public static NoeudDeCorail NoeudSuivant(EtatJeu etat) => RegistreDuCorail.Tous.FirstOrDefault(n => !Acquis(etat).Corail.Contains(n.Id));

        public static bool PeutNourrir(EtatJeu etat, NoeudDeCorail noeud) =>
            Active(etat) && noeud != null && noeud.Id == NoeudSuivant(etat)?.Id && Acquis(etat).Fragments >= noeud.Prix;

        public static EtatJeu Nourrir(EtatJeu etat, string id)
        {
            var noeud = RegistreDuCorail.ParId(id);
            if (!PeutNourrir(etat, noeud)) return etat;
            var acquis = Acquis(etat);
            return Avec(etat, acquis with { Fragments = acquis.Fragments - noeud.Prix, Corail = acquis.Corail.Append(id).ToList() });
        }
    }
}
