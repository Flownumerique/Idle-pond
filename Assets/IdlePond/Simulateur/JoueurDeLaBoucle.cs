using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Simulateur
{
    /// Une vie de la partie simulée. `Creux` : jusqu'où elle est descendue. `Nouveautes` : creux jamais atteints, reliques, savoirs, corail.
    public sealed record VieDeLaBoucle(double Secondes, int Creux, int Record, int Nouveautes, int Reliques, int Fragments);

    public sealed record PartieDeLaBoucle(EtatJeu Etat, IReadOnlyList<VieDeLaBoucle> Vies, bool AuFond, IReadOnlyDictionary<string, double> LieuxAtteints, IReadOnlyDictionary<string, (double Rencontre, double? Accueil)> Eaux, double? HeureDuCorail = null)
    {
        public double Heures => Etat.TempsJeuSecondes / 3600;
        public int ViesVides => Vies.Count(v => v.Nouveautes == 0);
    }

    /// `ArretAuCreux` : la partie s'arrête dès qu'il l'atteint (une partie d'essai). Ce que la mesure fait varier. `ViesOuIlBrise` : il ne garde rien pendant ces premières vies.
    public sealed record JoueurDeLaBoucle(
        double PartPourLesTravaux = 0.3, double PartPerdueEnFouillant = 0.15, double PartPerdueAuMur = 1, int ViesOuIlBrise = 0,
        bool Voyage = true, bool NourritLeCorail = true, double HeuresMax = 60, int ViesMax = int.MaxValue,
        int ArretAuCreux = int.MaxValue, double CedeALEauBasse = 0.5, VoieDuSavoir Voie = VoieDuSavoir.Tribus, bool AideLesEaux = true,
        VoieDuCorail Corail = VoieDuCorail.MoinsCher, BrancheDeCorail? BrancheDAbord = null);

    /// Ce que le joueur nourrit d'abord : le moins cher, les nœuds avant les noyaux, ou les noyaux jusqu'à trois fois plus chers.
    public enum VoieDuCorail { MoinsCher, Noeuds, Noyaux }

    /// Ce que le joueur achète d'abord en savoir ; la zone qui le bloque passe toujours avant.
    public enum VoieDuSavoir { Tribus, CeQuiRapporte, Hasard, Ameliorations }

    /// <summary>
    /// IdlePond — un joueur attentif dans la boucle des reliques (étape 2, 2026-12-27), sur le vrai noyau.
    /// Il fouille d'abord ce qui n'a jamais été trouvé, accepte de faire taire un lieu important quand il
    /// piétine, garde toujours une tribu en voyage, apprend et nourrit le corail dès qu'il peut, et suit
    /// la garde proposée. Pour la MESURE, pas pour le jeu.
    /// </summary>
    public static class PartieSimulee
    {
        public static PartieDeLaBoucle Jouer(JoueurDeLaBoucle joueur, EtatJeu depart = null)
        {
            var politique = Simulateur.POLITIQUE_PAR_DEFAUT with { PartDuManaPourUnBonus = 0.5 };
            var e = depart ?? Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true });
            var vies = new List<VieDeLaBoucle>();
            var atteints = new Dictionary<string, double>();
            var parti = e.TempsJeuSecondes;
            var debut = parti;
            var avant = Compte(e);
            var cagnotte = Decimal.Zero;
            var eaux = new Dictionary<string, (double Rencontre, double? Accueil)>();
            double? corail = null;
            while (true)
            {
                e = Representants.Ceder(Simulateur.DepenserSelonLaPolitique(ApprendreEtNourrir(e, joueur), politique), joueur.CedeALEauBasse);
                if (joueur.AideLesEaux) e = Repondre(e);
                foreach (var eau in Eaux.Toutes.Where(x => Eaux.Rencontree(e, x)))
                {
                    if (!eaux.ContainsKey(eau)) eaux[eau] = (e.TempsJeuSecondes / 3600, null);
                    if (eaux[eau].Accueil == null && Eaux.Accueillie(e, eau)) eaux[eau] = (eaux[eau].Rencontre, e.TempsJeuSecondes / 3600);
                }
                if (CorailNourri.Entier(e)) corail ??= e.TempsJeuSecondes / 3600;
                foreach (var a in Assises.Toutes)
                    if (a.IndexPremierPalier < e.Cycle.PaliersOuverts && !atteints.ContainsKey(a.Id)) atteints[a.Id] = e.TempsJeuSecondes / 3600;
                // D'abord les lieux neufs, puis les fouilles, puis les autres voyages : sinon l'un empêche toujours l'autre.
                if (joueur.Voyage) e = Envoyer(e, seulementLesNeufs: true);
                e = Fouiller(e, joueur);
                if (joueur.Voyage) e = Envoyer(e, seulementLesNeufs: false);

                var fini = Economie.ToutEstCreuse(e) || e.Cycle.PaliersOuverts >= joueur.ArretAuCreux;
                var trop = e.TempsJeuSecondes - parti > joueur.HeuresMax * 3600 || vies.Count >= joueur.ViesMax;
                // Après une vie sans rien de neuf, il reste jusqu'à trouver quelque chose, quatre heures au plus : renaître plus tôt rejouerait la même.
                var bientot = BoucleDesReliques.DeLaVie(e).Fouilles.Any(f => Fouilles.SecondesRestantes(e, f) < 900)
                    || (vies.Count > 0 && vies[^1].Nouveautes == 0 && Compte(e) == avant && e.Cycle.DureeSecondes < 14400);
                if (fini || trop || (!bientot && Simulateur.DoitRenaitre(e, politique)))
                {
                    var brise = !fini && !trop && vies.Count < joueur.ViesOuIlBrise;
                    if (!fini && !trop && joueur.AideLesEaux) e = DonnerALEauRouge(e);
                    var apres = fini || trop ? e : Renaissance.Renaitre(e, brise ? new ChoixDansLOeuf(new string[0]) : Choisir(e));
                    if (!fini && !trop) apres = ApprendreEtNourrir(Simulateur.AcheterAuMieux(apres), joueur);
                    vies.Add(new VieDeLaBoucle(e.TempsJeuSecondes - debut, e.Cycle.PaliersOuverts, e.Permanent.ProfondeurMaxAtteinte, Compte(apres) - avant,
                        e.Cycle.Reliques.Count, BoucleDesReliques.Acquis(apres).Fragments));
                    if (fini || trop) return new PartieDeLaBoucle(e, vies, fini, atteints, eaux, corail);
                    e = apres; debut = e.TempsJeuSecondes; avant = Compte(e); cagnotte = Decimal.Zero;
                    continue;
                }

                e = Reducteur.Tick(e, politique.Pas);
                // Il met de côté pour le prochain rang des cavités qu'il fouille.
                var visees = Visees(e, joueur).Where(c => Fouilles.Rangs(e, c) < Constantes.RANGS_DE_TRAVAUX).OrderBy(c => Fouilles.PrixDuRang(e, c).ToNumber()).ToList();
                if (visees.Count == 0) continue;
                var part = Decimal.Min(Economie.ProductionTotaleParSeconde(e).Mul(politique.Pas * joueur.PartPourLesTravaux), e.Cycle.ManaCourant);
                e = AvecMana(e, e.Cycle.ManaCourant.Sub(part));
                cagnotte = cagnotte.Add(part);
                while (visees.Where(c => Fouilles.Rangs(e, c) < Constantes.RANGS_DE_TRAVAUX).OrderBy(c => Fouilles.PrixDuRang(e, c).ToNumber()).FirstOrDefault() is CaviteAFouiller c
                    && cagnotte.Gte(Fouilles.PrixDuRang(e, c)))
                {
                    var prix = Fouilles.PrixDuRang(e, c);
                    var paye = Fouilles.Travailler(AvecMana(e, e.Cycle.ManaCourant.Add(prix)), c.Id);
                    if (Fouilles.Rangs(paye, c) == Fouilles.Rangs(e, c)) break;
                    e = paye; cagnotte = cagnotte.Sub(prix);
                }
            }
        }

        static EtatJeu AvecMana(EtatJeu e, Decimal mana) => e with { Cycle = e.Cycle with { ManaCourant = mana } };

        /// Tout ce qui est neuf pour toujours.
        static int Compte(EtatJeu e) => e.Permanent.ProfondeurMaxAtteinte + e.Permanent.ReliquesTrouvees.Count
            + BoucleDesReliques.Acquis(e).Savoirs.Count + BoucleDesReliques.Acquis(e).Corail.Count + CorailNourri.NiveauxDeNoyaux(e);

        static EtatJeu ApprendreEtNourrir(EtatJeu e, JoueurDeLaBoucle joueur)
        {
            while (Viser(e, joueur.Voie) is Savoir vise && Voyages.PeutApprendre(e, vise)) e = Voyages.Apprendre(e, vise.Id);
            while (joueur.NourritLeCorail && Vise(e, joueur) is NoeudDeCorail n && CorailNourri.PeutNourrir(e, n)) e = CorailNourri.Nourrir(e, n.Id);
            return e;
        }

        /// Le prochain nœud du corail. Comme pour le savoir, il attend d'avoir assez.
        static NoeudDeCorail Vise(EtatJeu e, JoueurDeLaBoucle joueur) => RegistreDuCorail.Tous.Where(n => CorailNourri.EstOffert(e, n))
            .OrderBy(n => joueur.BrancheDAbord is BrancheDeCorail b && n.Branche != b ? 1 : 0)
            .ThenBy(n => joueur.Corail == VoieDuCorail.Noeuds && n.SansFin ? 1 : 0)
            .ThenBy(n => CorailNourri.Prix(e, n) / (joueur.Corail == VoieDuCorail.Noyaux && n.SansFin ? 3.0 : 1)).FirstOrDefault();

        /// Le prochain achat en savoir. Il attend d'en avoir assez plutôt que de prendre autre chose.
        static Savoir Viser(EtatJeu e, VoieDuSavoir voie)
        {
            var offerts = RegistreDesSavoirs.Tous.Where(s => Voyages.EstOffert(e, s)).ToList();
            if (offerts.Count == 0) return null;
            var mur = BoucleDesReliques.SavoirManquant(e);
            if (mur != null && offerts.Contains(mur)) return mur;
            // Un mélange fixe : la mesure doit se refaire à l'identique.
            if (voie == VoieDuSavoir.Hasard) return offerts.OrderBy(s => (s.Id.Length * 7919 + s.Id.Sum(c => c) * 104729) % 1000).First();
            if (voie == VoieDuSavoir.CeQuiRapporte)
            {
                // Une zone, un chemin ou une règle ne se chiffre pas : une valeur fixe, au jugé. Un stade III ouvre aussi le IV.
                double Valeur(Savoir s) => s.OuvreVers != null ? 0.01 : s.MeneVers != null ? 0.05 : s.Tribu == null ? 0.03
                    : (Economie.ProductionTotaleParSeconde(BoucleDesReliques.Avec(e, BoucleDesReliques.Acquis(e) with { Savoirs = BoucleDesReliques.Acquis(e).Savoirs.Append(s.Id).ToList() })).Log10()
                        - Economie.ProductionTotaleParSeconde(e).Log10() + (s.Stade == 3 ? 0.04 : 0)) / s.Prix;
                return offerts.OrderByDescending(Valeur).ThenBy(s => s.Prix).First();
            }
            int Rang(Savoir s) => s.Tribu != null ? voie == VoieDuSavoir.Tribus ? 0 : 3 : s.MeneVers != null ? 1 : s.OuvreVers != null ? 2 : voie == VoieDuSavoir.Tribus ? 3 : 0;
            return offerts.OrderBy(Rang).ThenBy(s => s.Prix).ThenByDescending(s => Assises.ParId(s.Lieu).Rang).First();
        }

        /// Promettre la plus forte, montrer quand il peut, faire porter sa meilleure tribu.
        static EtatJeu Repondre(EtatJeu e)
        {
            e = Eaux.Montrer(e);
            if (Eaux.Attend(e, Eaux.PRISE) && Eaux.Promise(e) == null && Oeuf.GardeProposee(e).FirstOrDefault() is string relique) e = Eaux.Promettre(e, relique);
            // Une heure après la naissance : ses tribus sont revenues.
            return Eaux.Accueillie(e, Eaux.PRISE) && e.Cycle.DureeSecondes > 3600
                ? Eaux.Porter(e, Especes.Toutes.OrderByDescending(t => Economie.ProductionDeLEspece(e, t).Log10()).First().Id) : e;
        }

        /// Juste avant de rentrer, il donne ce qu'il allait briser, la plus faible d'abord.
        static EtatJeu DonnerALEauRouge(EtatJeu e)
        {
            var choix = Choisir(e);
            foreach (var r in Oeuf.Brisees(e, choix).OrderBy(r => BoucleDesReliques.Force(e, r))) e = Eaux.Sacrifier(e, r);
            return e;
        }

        /// Il garde les plus fortes, met la suivante dans la glace et fond la plus faible dans une relique bien éveillée.
        static ChoixDansLOeuf Choisir(EtatJeu e)
        {
            var gardees = Oeuf.GardeProposee(e);
            // Une promesse se tient, même quand une autre serait plus forte.
            if (Eaux.Promise(e) is string promise && !gardees.Contains(promise) && BoucleDesReliques.Tient(e, promise))
                gardees = gardees.Take(gardees.Count - 1).Append(promise).ToList();
            var reste = e.Cycle.Reliques.Where(r => !gardees.Contains(r)).OrderByDescending(r => BoucleDesReliques.Force(e, r)).ToList();
            var glace = reste.FirstOrDefault(r => BoucleDesReliques.ForceDeBase(r) > 1 && Oeuf.PeutMettreDansLaGlace(e, r));
            var fondue = reste.LastOrDefault(r => r != glace);
            var forge = gardees.FirstOrDefault(r => fondue != null && BoucleDesReliques.Eveil(e, r) >= CorailNourri.EveilsAuPlus(BoucleDesReliques.Acquis(e)) && Oeuf.PeutFondre(e, fondue, r));
            return new ChoixDansLOeuf(gardees, glace, forge == null ? null : fondue, forge);
        }

        /// Cette cavité neuve est de celles que la roche attend : la carte le dit, il la fouille d'abord.
        static bool Perce(EtatJeu e, CaviteAFouiller c) => BoucleDesReliques.CavitesManquantes(e) > 0
            && c.Lieu == BoucleDesReliques.LieuAFouiller(e).Id && !Fouilles.Connue(e, c);

        /// Les cavités qu'il fouille ou voudrait fouiller, une par lieu.
        static IReadOnlyList<CaviteAFouiller> Visees(EtatJeu e, JoueurDeLaBoucle joueur)
        {
            var enCours = BoucleDesReliques.DeLaVie(e).Fouilles.Select(f => RegistreDesFouilles.ParId(f.Cavite)).ToList();
            if (Fouilles.FouillesMenees(e) >= Fouilles.FouillesPermises(e) && !CorailNourri.Porte(e, EffetDeCorail.ReprisesSeules)) return enCours;
            var libres = Fouilles.FouillesPermises(e) - Fouilles.FouillesMenees(e);
            var seules = CorailNourri.Porte(e, EffetDeCorail.ReprisesSeules);
            var limite = e.Cycle.DureeSecondes - e.Cycle.DureeAuDernierCreux > 600
                ? Math.Max(joueur.PartPerdueEnFouillant, joueur.PartPerdueAuMur) : joueur.PartPerdueEnFouillant;
            foreach (var c in RegistreDesFouilles.Toutes.Where(c => Fouilles.AFouiller(e, c))
                         .OrderBy(c => Perce(e, c) ? -1 : Fouilles.SeRecreuse(e, c) ? 2 : Fouilles.Connue(e, c) ? 0 : 1).ThenBy(c => Fouilles.Travail(e, c) - Fouilles.Avancee(e, c)))
            {
                if (enCours.Any(x => x.Lieu == c.Lieu)) continue;
                // Un lieu dont on sait le chemin et où aucune tribu n'est allée se visite avant de se fouiller : son savoir fait descendre.
                if (joueur.Voyage && Expeditions.Debloquees(e) && Voyages.CheminConnu(e, Assises.ParId(c.Lieu)) && !e.Permanent.ReliquesTrouvees.Contains(Reliques.DuVoyage(c.Lieu).Id)) continue;
                var gratuite = seules && Fouilles.Connue(e, c) && !Fouilles.SeRecreuse(e, c);
                if (!gratuite && libres <= 0) continue;
                if (!Especes.DeLAssise(c.Lieu).Any(t => e.Cycle.Especes.TryGetValue(t.Id, out var v) && v.Debloquee)) continue;
                var seule = BoucleDesReliques.Sait(e, RegleDeSavoir.UneSeuleTribuFouille);
                if (!seule && !CorailNourri.Porte(e, EffetDeCorail.ManaPendantLaFouille) && Fouilles.PartDuLieu(e, c.Lieu) > limite) continue;
                enCours.Add(c); if (!gratuite) libres--;
            }
            return enCours;
        }

        static EtatJeu Fouiller(EtatJeu e, JoueurDeLaBoucle joueur)
        {
            foreach (var c in Visees(e, joueur))
            {
                if (Fouilles.EnCours(e, c.Id) != null) continue;
                var limite = e.Cycle.DureeSecondes - e.Cycle.DureeAuDernierCreux > 600 ? Math.Max(joueur.PartPerdueEnFouillant, joueur.PartPerdueAuMur) : joueur.PartPerdueEnFouillant;
                // Trop cher de faire taire le lieu : sa tribu la moins productive fouille seule.
                var tribu = Fouilles.PartDuLieu(e, c.Lieu) > limite && BoucleDesReliques.Sait(e, RegleDeSavoir.UneSeuleTribuFouille)
                    ? Especes.DeLAssise(c.Lieu).Where(t => e.Cycle.Especes.TryGetValue(t.Id, out var v) && v.Debloquee)
                        .OrderBy(t => Economie.ProductionDeLEspece(e, t).ToNumber()).First().Id
                    : null;
                e = Fouilles.Commencer(e, c.Id, tribu);
            }
            return e;
        }

        /// Une relique de lieu jamais rapportée, sinon du savoir au plus profond, sinon une relique à reprendre.
        static EtatJeu Envoyer(EtatJeu e, bool seulementLesNeufs)
        {
            // L'eau d'orage attend : il laisse passer le calme.
            if (Eaux.Attend(e, Eaux.ORAGE) && !Eaux.OrageEnCours(e)) return e;
            var toutSu = Voyages.ToutSu(e);
            for (var garde = 0; garde < 2; garde++)
            {
                (Espece Espece, Assise Lieu, ButDeVoyage But, bool Traverse, double Valeur, Decimal Perte)? choix = null;
                foreach (var espece in Especes.Toutes)
                    foreach (var lieu in Expeditions.LieuxCompatibles(e, espece))
                        foreach (var but in new[] { ButDeVoyage.Apprendre, ButDeVoyage.Relique })
                            foreach (var traverse in new[] { false, true })
                            {
                                if (Voyages.Raison(e, espece, lieu, but, traverse) != Voyages.Refus.Aucun) continue;
                                var neuve = but == ButDeVoyage.Apprendre && Voyages.ReliqueDuVoyage(e, lieu, but) != null;
                                if (seulementLesNeufs && !neuve) continue;
                                var valeur = (neuve ? 1000 : 0) + (but == ButDeVoyage.Apprendre
                                    ? (toutSu ? 0 : Voyages.SavoirDuVoyage(lieu, traverse) / Voyages.Duree(e, lieu, traverse)) : toutSu ? 1 : 0);
                                if (valeur <= 0) continue;
                                var perte = Economie.ProductionDeLEspece(e, espece);
                                if (choix == null || valeur > choix.Value.Valeur || (valeur == choix.Value.Valeur && perte.Lt(choix.Value.Perte)))
                                    choix = (espece, lieu, but, traverse, valeur, perte);
                            }
                if (choix == null) return e;
                e = Voyages.Partir(e, choix.Value.Espece.Id, choix.Value.Lieu.Id, choix.Value.But, choix.Value.Traverse);
            }
            return e;
        }
    }
}
