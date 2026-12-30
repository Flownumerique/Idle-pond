using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — la boucle des reliques (étape 2, 2026-12-27) : ce que tout le noyau lui demande.
    ///
    /// Fouiller (`Fouilles`), voyager pour apprendre (`Voyages`), garder ou briser (`Oeuf`), et ce que
    /// tout cela fait à la mare et aux percées (ici). Tout dépend de `Reglage.BoucleDesReliques` :
    /// faux, le jeu suit les règles d'avant, au bit près.
    /// </summary>
    public static class BoucleDesReliques
    {
        public static bool Active(EtatJeu etat) => etat.Reglage != null && etat.Reglage.BoucleDesReliques;

        /// Jamais null : vide pour une partie qui n'y est pas entrée.
        public static BouclePermanente Acquis(EtatJeu etat) => etat.Permanent.Boucle ?? BouclePermanente.VIDE;
        public static BoucleDeVie DeLaVie(EtatJeu etat) => etat.Cycle.Boucle ?? BoucleDeVie.VIDE;

        public static EtatJeu Avec(EtatJeu etat, BouclePermanente acquis) => etat with { Permanent = etat.Permanent with { Boucle = acquis } };
        public static EtatJeu Avec(EtatJeu etat, BoucleDeVie vie) => etat with { Cycle = etat.Cycle with { Boucle = vie } };

        /// Une table avec une valeur changée, dans l'ordre des clés : deux parties qui ont fait les mêmes
        /// choses dans un autre ordre se sérialisent pareil.
        public static IReadOnlyDictionary<string, T> Pose<T>(IReadOnlyDictionary<string, T> table, string cle, T valeur)
        {
            var suite = new Dictionary<string, T>();
            foreach (var k in table.Keys.Append(cle).Distinct().OrderBy(k => k, StringComparer.Ordinal)) suite[k] = k == cle ? valeur : table[k];
            return suite;
        }

        public static IReadOnlyDictionary<string, T> Sans<T>(IReadOnlyDictionary<string, T> table, string cle) =>
            table.ContainsKey(cle) ? table.Where(p => p.Key != cle).ToDictionary(p => p.Key, p => p.Value) : table;

        public static IReadOnlyList<string> Avec(IReadOnlyList<string> liste, string id) => liste.Contains(id) ? liste : liste.Append(id).ToList();
        public static IReadOnlyList<string> Sans(IReadOnlyList<string> liste, string id) => liste.Contains(id) ? liste.Where(x => x != id).ToList() : liste;

        /* ─── Ce que le joueur a ─────────────────────────────────────────────── */

        public static bool Tient(EtatJeu etat, string relique) => etat.Cycle.Reliques.Contains(relique);

        /// La relique qui porte cette règle est tenue, dans cette vie.
        public static bool Joue(EtatJeu etat, RegleDeRelique regle) =>
            Active(etat) && Tient(etat, RegistreDesFouilles.ReliqueDe(regle));

        public static bool Sait(EtatJeu etat, RegleDeSavoir regle) =>
            Active(etat) && Acquis(etat).Savoirs.Contains(RegistreDesSavoirs.De(regle).Id);

        /// Les trois nœuds de l'arbre qui relevaient le bonus de profondeur ont ici un autre effet.
        public const string RENTRER_A_L_HEURE = "renaissance-heure", CE_QUI_RESTE = "renaissance-ce-qui-reste", COQUILLE_EPAISSE = "renaissance-coquille";
        public static bool Habitude(EtatJeu etat, string noeud) => Active(etat) && etat.Permanent.NoeudsTechnique.Contains(noeud);

        /* ─── Ce que cela fait à la mare ─────────────────────────────────────── */

        /// Combien d'éveils porte une relique : ses vies gardées, bornées, et ce qu'on y a fondu.
        public static int Eveil(EtatJeu etat, string relique)
        {
            var acquis = Acquis(etat);
            acquis.Eveils.TryGetValue(relique, out var vies);
            acquis.Fondues.TryGetValue(relique, out var fondues);
            return Math.Min(vies, CorailNourri.EveilsAuPlus(acquis)) + Math.Min(fondues, CorailNourri.FontesAuPlus(acquis));
        }

        /// Ce que fait la relique sans éveil : 1 pour une relique de règle.
        public static double ForceDeBase(string relique) =>
            RegistreDesFouilles.DeLaRelique(relique)?.Force
            ?? (Reliques.ParId(relique)?.Source == SourceDeRelique.Voyage ? Constantes.FORCE_D_UNE_RELIQUE_DE_VOYAGE : 1);

        /// Ce que ferait la relique avec tant d'éveils. Une relique de règle ne gagne rien à s'éveiller.
        public static double Force(string relique, int eveils, double parEveil = Constantes.EVEIL_PAR_VIE)
        {
            var force = ForceDeBase(relique);
            return force <= 1 ? 1 : force * (1 + parEveil * eveils);
        }

        public static double Force(EtatJeu etat, string relique) =>
            Force(relique, Eveil(etat, relique), Constantes.EVEIL_PAR_VIE + CorailNourri.Somme(etat, EffetDeCorail.EveilPlusFort));

        /// Ce que les reliques tenues font à toute la mare. 1 hors de la boucle.
        public static double ForceDesReliques(EtatJeu etat)
        {
            if (!Active(etat)) return 1;
            var force = 1.0;
            foreach (var id in etat.Cycle.Reliques) force *= Force(etat, id);
            var paires = CorailNourri.Porte(etat, EffetDeCorail.Paires);
            var trios = CorailNourri.Porte(etat, EffetDeCorail.Trios);
            if (paires || trios)
                foreach (var lieu in etat.Cycle.Reliques.Select(id => Reliques.ParId(id)?.Assise).Where(l => l != null).GroupBy(l => l))
                {
                    if (paires && lieu.Count() >= 2) force *= Constantes.FORCE_D_UNE_PAIRE;
                    if (trios && lieu.Count() >= 3) force *= Constantes.FORCE_D_UN_TRIO;
                }
            return force;
        }

        /* ─── L'évolution des tribus (2026-12-29) ────────────────────────────── */

        public static bool A(EtatJeu etat, Savoir savoir) => savoir != null && Active(etat) && Acquis(etat).Savoirs.Contains(savoir.Id);

        /// Le stade payé en savoir : 3, 4, ou 0. Il reste d'une vie à l'autre, quel que soit le niveau.
        public static int StadeAchete(EtatJeu etat, string tribu) =>
            A(etat, RegistreDesSavoirs.DuStade(tribu, 4)) ? 4 : A(etat, RegistreDesSavoirs.DuStade(tribu, 3)) ? 3 : 0;

        /// Ce que gagne la tribu elle-même.
        public static double ForceDuStade(EtatJeu etat, Espece espece) => StadeAchete(etat, espece.Id) >= 3 ? ForceDuStadeIII(etat) : 1;
        public static double ForceDuStadeIII(EtatJeu etat) => Constantes.FORCE_DU_STADE_III + CorailNourri.Somme(etat, EffetDeCorail.StadeTroisPlusFort);

        public static int TribusAuStadeIV(EtatJeu etat) =>
            Active(etat) ? Acquis(etat).Savoirs.Count(id => RegistreDesSavoirs.ParId(id)?.Stade == 4) : 0;

        /// Ce que les tribus au stade IV font à toute la mare.
        public static double ForceDuSavoir(EtatJeu etat) => Math.Pow(Constantes.FORCE_DU_STADE_IV, TribusAuStadeIV(etat));

        /* ─── Les percées ────────────────────────────────────────────────────── */

        /// Le lieu où mène la percée qui se présente ; null si le prochain creux n'en est pas une, ou si
        /// ce lieu a déjà été atteint : une percée faite une fois ne demande plus rien.
        static Assise PerceeNeuve(EtatJeu etat)
        {
            var cible = etat.Cycle.PaliersOuverts;
            if (!Active(etat) || !Economie.EstUnePercee(cible) || etat.Permanent.ProfondeurMaxAtteinte > cible) return null;
            return Assises.DuPalier(cible);
        }

        /// <summary>
        /// Le lieu dont la percée qui se présente demande des cavités ; null si elle n'en demande pas. Le
        /// lieu d'avant, sauf pour l'Aven : il renvoie à la Noue (2026-12-28). Devant ce premier mur, le
        /// Gour donne presque tout le mana ; le faire taire arrêtait pour toujours un joueur prudent.
        /// </summary>
        public static Assise LieuAFouiller(EtatJeu etat)
        {
            var vers = PerceeNeuve(etat);
            if (vers == null || vers.Rang < 3) return null;
            return Assises.Toutes.First(a => a.Rang == (vers.Rang == 3 ? 1 : vers.Rang - 1));
        }

        /// Combien de ses cavités manquent encore pour percer.
        public static int CavitesManquantes(EtatJeu etat)
        {
            var avant = LieuAFouiller(etat);
            if (avant == null) return 0;
            return Math.Max(0, Constantes.CAVITES_POUR_PERCER - RegistreDesFouilles.DuLieu(avant.Id).Count(c => Fouilles.Connue(etat, c)));
        }

        /// Le savoir qui manque encore pour percer ; null si rien ne manque.
        public static Savoir SavoirManquant(EtatJeu etat)
        {
            var vers = PerceeNeuve(etat);
            var savoir = vers == null ? null : RegistreDesSavoirs.QuiOuvre(vers.Id);
            return savoir == null || Acquis(etat).Savoirs.Contains(savoir.Id) ? null : savoir;
        }

        public static bool RocheOuverte(EtatJeu etat) => CavitesManquantes(etat) == 0 && SavoirManquant(etat) == null;

        /* ─── Entrer dans la boucle ──────────────────────────────────────────── */

        /// <summary>
        /// Une partie d'avant la boucle y entre, une seule fois (`Permanent.Boucle` null). Rien de ce
        /// qu'elle a trouvé ne se perd : ses reliques sont des cavités connues, les savoirs des lieux
        /// qu'elle a dépassés lui viennent, l'amélioration des reliques est rendue en Souffle, et un voyage
        /// en cours garde son mana et rapportera du savoir.
        /// </summary>
        public static EtatJeu Entrer(EtatJeu etat)
        {
            if (!Active(etat) || etat.Permanent.Boucle != null) return etat;
            var profondeur = Math.Max(etat.Permanent.ProfondeurMaxAtteinte, etat.Cycle.PaliersOuverts);
            var depasses = Assises.Toutes.Where(a => a.IndexPremierPalier + a.NombreDePaliers <= profondeur).Select(a => a.Id).ToList();
            var atteints = Assises.Toutes.Where(a => a.IndexPremierPalier < profondeur).Select(a => a.Id).ToList();
            // Les zones et les expéditions des lieux atteints, et tout ce qui s'apprenait dans les lieux dépassés.
            var savoirs = RegistreDesSavoirs.Tous.Where(s => atteints.Contains(s.OuvreVers ?? s.MeneVers) || depasses.Contains(s.Lieu)).Select(s => s.Id).ToList();

            var souffle = etat.Permanent.Souffle;
            var ameliorations = etat.Permanent.AmeliorationsDeRenaissance;
            if (ameliorations.TryGetValue(AmeliorationsDeRenaissance.RELIQUES_ID, out var rangs))
            {
                for (var i = 0; i < rangs; i++)
                    souffle = souffle.Add(new Decimal(Constantes.SOUFFLE_COUT_D_AMELIORATION_DES_RELIQUES * Math.Pow(Constantes.RATIO_COUT_D_AMELIORATION_DES_RELIQUES, i)));
                ameliorations = Sans(ameliorations, AmeliorationsDeRenaissance.RELIQUES_ID);
            }

            var voyage = etat.Cycle.Expedition;
            if (voyage != null && voyage.But == ButDeVoyage.Mana)
            {
                var lieu = Assises.ParId(voyage.Assise);
                voyage = voyage with
                {
                    But = ButDeVoyage.Apprendre, Vie = etat.Permanent.NombreDeRenaissances,
                    SecondesRestantes = Math.Min(voyage.SecondesRestantes, Voyages.DureeDeBase(lieu)),
                };
            }

            return etat with
            {
                Cycle = etat.Cycle with { Expedition = voyage, Boucle = etat.Cycle.Boucle ?? BoucleDeVie.VIDE },
                Permanent = etat.Permanent with
                {
                    Souffle = souffle, AmeliorationsDeRenaissance = ameliorations,
                    Boucle = BouclePermanente.VIDE with { Savoirs = savoirs },
                },
            };
        }
    }
}
