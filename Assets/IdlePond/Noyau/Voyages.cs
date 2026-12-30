using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using static IdlePond.Noyau.BoucleDesReliques;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — les voyages de la boucle des reliques (étape 2, 2026-12-27), et le savoir qu'ils
    /// rapportent. Le but se choisit au départ, rien n'est tiré au sort. Un voyage passe la
    /// renaissance ; son mana, non : une vie neuve naîtrait riche.
    /// </summary>
    public static class Voyages
    {
        public static double DureeDeBase(Assise lieu) =>
            Constantes.DUREE_DU_PREMIER_VOYAGE_SECONDES * (1 + Constantes.DUREE_DE_VOYAGE_PAR_LIEU * (lieu.Rang - 1));

        public static double Duree(EtatJeu etat, Assise lieu, bool traverse = false) =>
            DureeDeBase(lieu) * (traverse ? Constantes.DUREE_D_UNE_TRAVERSEE : 1)
            * (Joue(etat, RegleDeRelique.VoyagesPlusCourts) ? Constantes.DUREE_AVEC_L_ECAILLE : 1)
            * (1 - CorailNourri.Somme(etat, EffetDeCorail.VoyagesPlusCourts)) / (1 + CorailNourri.Somme(etat, EffetDeCorail.VitesseDeVoyage));

        public static IReadOnlyList<EtatExpedition> EnCours(EtatJeu etat) =>
            new[] { etat.Cycle.Expedition, DeLaVie(etat).SecondVoyage }.Where(v => v != null).ToList();

        public static int VoyagesPermis(EtatJeu etat) => Sait(etat, RegleDeSavoir.DeuxVoyages) ? 2 : 1;

        /// Le lieu juste au-dessus, qu'une traversée visite aussi ; null pour la Noue.
        public static Assise AuDessus(Assise lieu) => Assises.Toutes.FirstOrDefault(a => a.Rang == lieu.Rang - 1);

        public static bool PeutTraverser(EtatJeu etat, Assise lieu) => Sait(etat, RegleDeSavoir.TraverserDeuxLieux) && AuDessus(lieu) != null;

        /// Le savoir que rapporte un voyage : le rang du lieu, et celui du lieu traversé.
        public static int SavoirDuVoyage(Assise lieu, bool traverse) => lieu.Rang + (traverse && AuDessus(lieu) != null ? lieu.Rang - 1 : 0);

        /// Avec ce que l'eau d'orage et le corail y ajoutent.
        public static int SavoirRapporte(EtatJeu etat, Assise lieu, bool traverse) => SavoirDuVoyage(lieu, traverse) + Eaux.SavoirDePlus(etat) + (int)CorailNourri.Somme(etat, EffetDeCorail.SavoirDePlus);

        /// La relique que ce voyage rapportera : celle du lieu la première fois, ou celle qu'on va reprendre.
        public static string ReliqueDuVoyage(EtatJeu etat, Assise lieu, ButDeVoyage but)
        {
            var relique = Reliques.DuVoyage(lieu.Id)?.Id;
            var libre = relique != null && !Tient(etat, relique) && Acquis(etat).DansLaGlace != relique;
            return libre && (but == ButDeVoyage.Relique || !etat.Permanent.ReliquesTrouvees.Contains(relique)) ? relique : null;
        }

        /// Reprendre une relique : seulement une relique déjà rapportée un jour, et qui n'est plus tenue.
        public static bool PeutReprendre(EtatJeu etat, Assise lieu) =>
            etat.Permanent.ReliquesTrouvees.Contains(Reliques.DuVoyage(lieu.Id)?.Id) && ReliqueDuVoyage(etat, lieu, ButDeVoyage.Relique) != null;

        /// À partir de l'Aven, une expédition vers un lieu s'achète une fois, en savoir.
        public static bool CheminConnu(EtatJeu etat, Assise lieu) => RegistreDesSavoirs.QuiMene(lieu.Id) is not Savoir chemin || A(etat, chemin);

        public enum Refus { Aucun, Impossible, DejaEnVoyage, MemeLieu, LieuFouille, SansChemin }

        public static Refus Raison(EtatJeu etat, Espece espece, Assise lieu, ButDeVoyage but, bool traverse)
        {
            if (!Active(etat) || !Expeditions.Debloquees(etat) || espece == null || lieu == null || but == ButDeVoyage.Mana) return Refus.Impossible;
            if (!etat.Cycle.Especes.TryGetValue(espece.Id, out var v) || !v.Debloquee || v.Niveau == 0) return Refus.Impossible;
            if (!Expeditions.LieuxCompatibles(etat, espece).Contains(lieu)) return Refus.Impossible;
            if (traverse && !PeutTraverser(etat, lieu)) return Refus.Impossible;
            if (but == ButDeVoyage.Relique && !PeutReprendre(etat, lieu)) return Refus.Impossible;
            if (!CheminConnu(etat, lieu)) return Refus.SansChemin;
            var enCours = EnCours(etat);
            if (enCours.Count >= VoyagesPermis(etat)) return Refus.DejaEnVoyage;
            var chezElles = enCours.Where(x => x.Vie == etat.Permanent.NombreDeRenaissances).Select(x => Especes.ParId(x.Espece).Assise);
            if (enCours.Any(x => x.Assise == lieu.Id) || chezElles.Contains(espece.Assise)) return Refus.MemeLieu;
            if (Fouilles.DuLieu(etat, espece.Assise) != null || Fouilles.DuLieu(etat, lieu.Id) != null
                || (traverse && Fouilles.DuLieu(etat, AuDessus(lieu).Id) != null)) return Refus.LieuFouille;
            return Refus.Aucun;
        }

        public static EtatJeu Partir(EtatJeu etat, string especeId, string assiseId, ButDeVoyage but = ButDeVoyage.Apprendre, bool traverse = false)
        {
            var espece = Especes.ParId(especeId);
            var lieu = Assises.ParId(assiseId);
            if (Raison(etat, espece, lieu, but, traverse) != Refus.Aucun) return etat;
            var duree = Duree(etat, lieu, traverse);
            var b = Economie.ProductionDeLEspece(etat, espece).Mul(duree);
            var r = Expeditions.RendementAuDepart(etat);
            var voyage = new EtatExpedition(especeId, assiseId, duree, b.Mul(r / 100.0), r, b, but, etat.Permanent.NombreDeRenaissances, traverse);
            return Eaux.Partie(etat.Cycle.Expedition == null
                ? etat with { Cycle = etat.Cycle with { Expedition = voyage } }
                : Avec(etat, DeLaVie(etat) with { SecondVoyage = voyage }));
        }

        /// Les voyages en cours avancent de `secondes`.
        public static EtatJeu Avancer(EtatJeu etat, double secondes)
        {
            if (etat.Cycle.Expedition is EtatExpedition premier)
                etat = etat with { Cycle = etat.Cycle with { Expedition = premier with { SecondesRestantes = Math.Max(0, premier.SecondesRestantes - secondes) } } };
            return DeLaVie(etat).SecondVoyage is EtatExpedition second
                ? Avec(etat, DeLaVie(etat) with { SecondVoyage = second with { SecondesRestantes = Math.Max(0, second.SecondesRestantes - secondes) } })
                : etat;
        }

        /// La tribu rentre. Appelé à l'instant exact de l'arrivée, par le pas du noyau seul.
        public static (EtatJeu Etat, RetourDExpedition Retour) Arriver(EtatJeu etat, bool second)
        {
            var voyage = second ? DeLaVie(etat).SecondVoyage : etat.Cycle.Expedition;
            if (voyage == null) return (etat, null);
            var lieu = Assises.ParId(voyage.Assise);
            var mana = voyage.Vie == etat.Permanent.NombreDeRenaissances ? voyage.ManaPromis : Decimal.Zero;
            var relique = ReliqueDuVoyage(etat, lieu, voyage.But);
            // Partie reprendre une relique : elle ne rapporte du savoir que si la relique est déjà là.
            var savoir = voyage.But == ButDeVoyage.Relique && relique != null ? 0 : SavoirRapporte(etat, lieu, voyage.Traverse);
            var premiere = relique != null && !etat.Permanent.ReliquesTrouvees.Contains(relique);

            var visites = Avec(Acquis(etat).LieuxVisites, lieu.Id);
            if (voyage.Traverse && AuDessus(lieu) != null) visites = Avec(visites, AuDessus(lieu).Id);
            etat = Avec(etat, Acquis(etat) with
            {
                Savoir = Acquis(etat).Savoir + savoir,
                Fragments = Acquis(etat).Fragments + CorailNourri.FragmentsDuVoyage(etat, lieu),
                LieuxVisites = Assises.Toutes.Select(a => a.Id).Where(visites.Contains).ToList(),
            });
            etat = second ? Avec(etat, DeLaVie(etat) with { SecondVoyage = null }) : etat with { Cycle = etat.Cycle with { Expedition = null } };
            var (_, prng) = Prng.Tirer(etat.Prng); // le rendement du prochain départ change
            etat = etat with
            {
                Prng = prng,
                Cycle = etat.Cycle with
                {
                    ManaCourant = etat.Cycle.ManaCourant.Add(mana),
                    Reliques = relique == null ? etat.Cycle.Reliques : Avec(etat.Cycle.Reliques, relique),
                },
                Permanent = relique == null ? etat.Permanent : etat.Permanent with { ReliquesTrouvees = Avec(etat.Permanent.ReliquesTrouvees, relique) },
            };
            // Après ce qu'elle rapporte : une relique qui rentre compte.
            etat = Eaux.Rencontrer(etat);
            return (etat, new RetourDExpedition(voyage.Espece, lieu.Id, mana, relique, mana, Decimal.Zero, premiere,
                voyage.RendementPourcent, savoir));
        }

        /* ─── Apprendre ──────────────────────────────────────────────────────── */

        /// Tout ce qui se paie en savoir est à lui.
        public static bool ToutSu(EtatJeu etat) => RegistreDesSavoirs.Tous.All(s => A(etat, s));

        /// Il se montre quand une tribu est allée dans son lieu, ou plus profond ; le stade IV, après le III.
        public static bool SeMontre(EtatJeu etat, Savoir savoir) =>
            Active(etat) && Acquis(etat).LieuxVisites.Any(l => Assises.ParId(l).Rang >= Assises.ParId(savoir.Lieu).Rang)
            && (savoir.Stade != 4 || StadeAchete(etat, savoir.Tribu) >= 3);

        /// Le niveau que la tribu doit avoir dans cette vie pour évoluer ; 0 pour les autres achats.
        public static int NiveauDemande(Savoir savoir) =>
            savoir.Tribu == null ? 0 : savoir.Stade == 3 ? Constantes.NIVEAU_DU_STADE_III : Constantes.NIVEAU_DU_STADE_IV;

        /// Tout y est, sauf peut-être le savoir.
        public static bool EstOffert(EtatJeu etat, Savoir savoir) =>
            savoir != null && !A(etat, savoir) && SeMontre(etat, savoir)
            && (savoir.Tribu == null || etat.Cycle.Especes.TryGetValue(savoir.Tribu, out var v) && v.Debloquee && v.Niveau >= NiveauDemande(savoir));

        public static bool PeutApprendre(EtatJeu etat, Savoir savoir) => EstOffert(etat, savoir) && Acquis(etat).Savoir >= savoir.Prix;

        public static EtatJeu Apprendre(EtatJeu etat, string id)
        {
            var savoir = RegistreDesSavoirs.ParId(id);
            if (!PeutApprendre(etat, savoir)) return etat;
            var acquis = Acquis(etat);
            return Avec(etat, acquis with { Savoir = acquis.Savoir - savoir.Prix, Savoirs = acquis.Savoirs.Append(id).ToList() });
        }
    }
}
