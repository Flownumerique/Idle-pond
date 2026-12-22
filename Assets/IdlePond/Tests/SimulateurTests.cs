using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Simulateur;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// Critère d'acceptation du jalon v0.1 :
    /// « le simulateur tourne 15 cycles sans jouer, et le test d'équivalence de pas
    /// passe. »
    ///
    /// Le simulateur n'a pas de moteur à lui : il appelle le même `Tick` que le jeu
    /// avec un `dt` plus grand. Ce test vérifie donc deux choses à la fois — que
    /// quinze cycles s'enchaînent, et que les invariants du Tier 0 tiennent sur
    /// toute la durée, pas seulement à l'arrivée.
    /// </summary>
    public class SimulateurTests
    {
        /// Recopiée de `AmeliorationsDeRenaissanceTests` : pas encore de module d'aides de test partagé.
        static EtatJeu Amelioree(EtatJeu etat, IReadOnlyDictionary<string, int> rangs)
        {
            var ameliorations = new Dictionary<string, int>(etat.Permanent.AmeliorationsDeRenaissance);
            foreach (var kv in rangs) ameliorations[kv.Key] = kv.Value;
            return etat with { Permanent = etat.Permanent with { AmeliorationsDeRenaissance = ameliorations } };
        }

        /// <summary>
        /// Un état où les TROIS achats sont ouverts en même temps, choisi pour que
        /// chaque approximation connue échoue : densités inégales par palier, donc
        /// ouvrir un palier change la densité du séjour (0,78 → 0,91) et un gain de
        /// creusement en `prod × (m_p − 1)` est faux ; une espèce déjà drapée, donc le
        /// drapeau suivant vaut `0,03 / 1,03` et non `0,03` ; une espèce à 99, non
        /// drapée, pour que ce drapeau soit en jeu ; et une espèce ouverte non
        /// débloquée, sans quoi la branche « débloquer » n'est jamais prise.
        ///
        /// `baseEtat` par défaut `EtatDeTravail.Creer()`, mais accepte tout état déjà
        /// préparé (par exemple amélioré) : seule la forme (paliers ouverts, espèces)
        /// compte ici.
        /// </summary>
        static (EtatJeu Etat, Espece ACent, Espece ADebloquer) EtatAuxTroisAchats(EtatJeu baseEtat = null)
        {
            baseEtat ??= EtatDeTravail.Creer();
            var ouvertes = Especes.Toutes.Where(e => e.Palier < baseEtat.Cycle.PaliersOuverts).ToList();
            Assert.That(ouvertes.Count, Is.GreaterThanOrEqualTo(3));
            var aCent = ouvertes[1];
            var aDebloquer = ouvertes[2];
            Assert.That(baseEtat.Permanent.EspecesAyantAtteintCent, Has.No.Member(aCent.Id));
            // Le drapeau déjà posé vient d'`EtatDeTravail`. S'il disparaissait de cette
            // fixture partagée, `MultiplicateurDesDrapeaux` retomberait à 1 et le terme
            // `0,03 / m` cesserait d'être discriminé, sans qu'aucun test ne le dise.
            Assert.That(baseEtat.Permanent.EspecesAyantAtteintCent.Count, Is.GreaterThan(0));
            var especes = new Dictionary<string, EtatEspece>();
            foreach (var kv in baseEtat.Cycle.Especes)
                if (kv.Key != aDebloquer.Id) especes[kv.Key] = kv.Value;
            especes[aCent.Id] = new EtatEspece(true, 99);
            var etat = baseEtat with { Cycle = baseEtat.Cycle with { Especes = especes } };
            Assert.That(
                Densite.DuSejour(etat with { Cycle = etat.Cycle with { PaliersOuverts = etat.Cycle.PaliersOuverts + 1 } }),
                Is.GreaterThan(Densite.DuSejour(etat)));
            return (etat, aCent, aDebloquer);
        }

        /* ─── describe('simulateur') ────────────────────────────────────────────── */

        [Test, Description("par défaut, le simulateur ne part jamais en expédition")]
        public void Par_defaut_le_simulateur_ne_part_jamais()
        {
            // Les reliques d'exploit tombent d'elles-mêmes en jeu simulé : seules celles
            // d'expédition prouvent un départ. La parité (parties.json) fait le reste.
            var resultat = Simuler(3);
            Assert.That(resultat.Etat.Permanent.ReliquesTrouvees
                .Where(id => Reliques.ParId(id).Source == SourceDeRelique.Expedition), Is.Empty);
        }

        [Test, Description("avec la politique d'expédition, il rapporte des reliques")]
        public void Avec_la_politique_il_rapporte_des_reliques()
        {
            var resultat = Simuler(6, POLITIQUE_PAR_DEFAUT with { PartirEnExpedition = true });
            Assert.That(resultat.Etat.Permanent.ReliquesTrouvees
                .Where(id => Reliques.ParId(id).Source == SourceDeRelique.Expedition), Is.Not.Empty);
        }

        [Test, Description("une partie sans UI atteint la renaissance 2 en headless")]
        public void Une_partie_sans_UI_atteint_la_renaissance_2_en_headless()
        {
            // Critère d'acceptation du §6 de l'amendement v1.1. Il porte sur le monde
            // LIVRÉ — la Noue et ses six paliers —, pas sur les 62 que le simulateur
            // mesure : c'est le jeu qu'un joueur touche qui doit boucler.
            var partie = Simuler(2, null, 1, null, Assises.PALIERS_LIVRES);
            Assert.That(partie.CycleNonConvergent, Is.Null);
            Assert.That(partie.Etat.Permanent.NombreDeRenaissances, Is.EqualTo(2));
            Assert.That(partie.Etat.Permanent.ContenanceMana.Gt(Constantes.CONTENANCE_INITIALE), Is.True);
            Assert.That(partie.Etat.Permanent.Densites[0], Is.GreaterThan(0));
        }

        [Test, Description("enchaîne 14 cycles sans jouer")]
        public void Enchaine_14_cycles_sans_jouer()
        {
            var resultat = Simuler(Constantes.NOMBRE_DE_RENAISSANCES_VISE);
            Assert.That(resultat.CycleNonConvergent, Is.Null, "un cycle n’a pas convergé");
            Assert.That(resultat.CyclesAcheves, Is.EqualTo(Constantes.NOMBRE_DE_RENAISSANCES_VISE));
            Assert.That(resultat.Releve.Cycles.Count, Is.EqualTo(Constantes.NOMBRE_DE_RENAISSANCES_VISE));
            foreach (var cycle in resultat.Releve.Cycles)
            {
                Assert.That(cycle.DureeEcouleeSecondes, Is.GreaterThan(0));
                Assert.That(cycle.PaliersOuverts, Is.GreaterThan(0));
            }
        }

        [Test, Description("sépare le temps ACTIF du temps ÉCOULÉ")]
        public void Separe_le_temps_ACTIF_du_temps_ECOULE()
        {
            // §11 : « durée de cycle, active et calendaire », et « intervalle réel
            // entre deux sessions | distingue temps actif et temps calendaire ».
            // Les confondre fait lire les ~600 h calendaires du §5.4 comme si c'étaient
            // les ~38 h actives — l'erreur exacte que les jalons v0.1 et v0.2 ont
            // rapportée deux fois.
            //
            // Un relevé tient le joueur devant l'écran le temps d'un pas. En achat
            // continu les relevés se touchent : il est là tout du long, et l'actif
            // ÉGALE l'écoulé — c'est le joueur optimal du finding 2. Relâché, il n'est
            // là qu'un pas par relevé : l'actif vaut exactement `pas / intervalle` de
            // l'écoulé. Un compteur qui recopierait l'autre tomberait sur la seconde
            // assertion ; un compteur resté à zéro, sur la première.
            var continu = Simuler(3);
            Assert.That(continu.SecondesActives, Is.GreaterThan(0));
            Assert.That(continu.SecondesActives / continu.SecondesEcoulees, Is.EqualTo(1).Within(0.5e-9));

            var releves = POLITIQUE_PAR_DEFAUT with { SecondesEntreReleves = 4 * 3600 };
            var relache = Simuler(3, releves);
            Assert.That(relache.SecondesActives / relache.SecondesEcoulees,
                Is.EqualTo(releves.Pas / releves.SecondesEntreReleves).Within(0.5e-9));
        }

        [Test, Description("l’intervalle entre deux relevés est le seul réglage de temps calendaire")]
        public void L_intervalle_entre_deux_releves_est_le_seul_reglage_de_temps_calendaire()
        {
            // §5.4 : « aucun réglage de paramètre ne produira de croissance de cycle en
            // temps actif — seules les politiques ». Le vérifier plutôt que d'y croire :
            // quadrupler l'absence doit gonfler le calendaire, et ne pas gonfler l'actif.
            // Depuis le 2026-11-27 l'absence fait avancer le séjour (dégressif) : elle n'est plus
            // du temps perdu, et le calendaire ne double plus.
            var court = Simuler(6, POLITIQUE_PAR_DEFAUT with { SecondesEntreReleves = 2 * 3600 });
            var longue = Simuler(6, POLITIQUE_PAR_DEFAUT with { SecondesEntreReleves = 8 * 3600 });
            Assert.That(longue.SecondesEcoulees, Is.GreaterThan(court.SecondesEcoulees * 1.3));
            // Et l'actif ne grossit pas : une absence plus longue fait avancer le séjour plus
            // longtemps, donc elle en économise, elle n'en coûte jamais.
            Assert.That(longue.SecondesActives, Is.LessThanOrEqualTo(court.SecondesActives));
        }

        [Ignore("capacité éteinte (2026-12-21) : plus de saturation")]
        [Test, Description("le joueur rentre dans l’œuf sur la saturation, pas sur un minuteur")]
        public void Le_joueur_rentre_dans_l_oeuf_sur_la_saturation_pas_sur_un_minuteur()
        {
            // La seule vraie décision du §6.4, rendue réelle par l'acquis saturant du
            // §2.B : à chaque renaissance, l'acquis doit avoir fait son travail.
            var renaissances = 0;
            Simuler(4, null, 1, etat =>
            {
                if (etat.Permanent.NombreDeRenaissances == renaissances) return;
                renaissances = etat.Permanent.NombreDeRenaissances;
                // Juste après la renaissance l'acquis est remis à zéro ; ce qui compte
                // est que la contenance ait bien été multipliée par un acquis saturé.
                Assert.That(etat.Cycle.AcquisDeSejour, Is.EqualTo(0));
            });
            var partie = Simuler(4);
            var attendu = Math.Pow(1 + Constantes.ACQUIS_MAX * POLITIQUE_PAR_DEFAUT.FractionDeSaturationPourRenaitre, 4);
            Assert.That(partie.Etat.Permanent.ContenanceMana.Div(Constantes.CONTENANCE_INITIALE).ToNumber(), Is.GreaterThan(attendu));
        }

        [Test, Description("la densité ne redescend jamais (Tier 0)")]
        public void La_densite_ne_redescend_jamais_Tier_0()
        {
            // La comparaison est faite à la main et `Assert` n'est appelé qu'à
            // l'arrivée : l'observateur passe des dizaines de milliers de fois sur 62
            // paliers, et une assertion par palier coûtait du temps de harnais, pas de
            // mesure. La discrimination est la même, la première violation est retenue
            // avec son palier et ses deux valeurs.
            IReadOnlyList<double> precedentes = null;
            string faute = null;
            void Verifier(EtatJeu etat)
            {
                var densites = etat.Permanent.Densites;
                if (precedentes != null && faute == null)
                {
                    for (var palier = 0; palier < densites.Count; palier += 1)
                    {
                        if (densites[palier] < precedentes[palier])
                        {
                            faute = $"densité du palier {palier} : {precedentes[palier].ToString("R", CultureInfo.InvariantCulture)} → {densites[palier].ToString("R", CultureInfo.InvariantCulture)}";
                            break;
                        }
                    }
                }
                precedentes = densites;
            }
            Simuler(Constantes.NOMBRE_DE_RENAISSANCES_VISE, null, 1, Verifier);
            Assert.That(faute, Is.Null, "la densité a reculé");
            Assert.That(precedentes, Is.Not.Null);
            Assert.That(precedentes.Any(d => d > 0), Is.True);
        }

        [Test, Description("les acquis permanents ne se reperdent jamais")]
        public void Les_acquis_permanents_ne_se_reperdent_jamais()
        {
            var renaissances = 0;
            double contenance = 0;
            var rangs = 0;
            double compteurs = 0;
            Simuler(Constantes.NOMBRE_DE_RENAISSANCES_VISE, null, 1, etat =>
            {
                // Un être surévolué conserve ses acquis à vie.
                Assert.That(etat.Permanent.NombreDeRenaissances, Is.GreaterThanOrEqualTo(renaissances));
                Assert.That(etat.Permanent.ContenanceMana.ToNumber(), Is.GreaterThanOrEqualTo(contenance));
                // Le Souffle est une monnaie : il se dépense (2026-12-22, sans capacité, l'épargne d'une
                // vie paie parfois plus que le gain de la suivante). Ce qu'il achète, lui, reste.
                Assert.That(etat.Permanent.Souffle.ToNumber(), Is.GreaterThanOrEqualTo(0));
                var rangsActuels = 0;
                foreach (var rang in etat.Permanent.AmeliorationsDeRenaissance.Values) rangsActuels += rang;
                Assert.That(rangsActuels, Is.GreaterThanOrEqualTo(rangs), "une amélioration de Souffle a reculé");
                rangs = rangsActuels;
                var somme = etat.Permanent.CompteursTechnique.Values.Sum();
                Assert.That(somme, Is.GreaterThanOrEqualTo(compteurs), "un compteur de technique a reculé : on ne désapprend pas");
                renaissances = etat.Permanent.NombreDeRenaissances;
                contenance = etat.Permanent.ContenanceMana.ToNumber();
                compteurs = somme;
            });
            Assert.That(renaissances, Is.EqualTo(Constantes.NOMBRE_DE_RENAISSANCES_VISE));
        }

        [Test, Description("la renaissance emporte le peuplement et la géométrie, et rien d’autre")]
        public void La_renaissance_emporte_le_peuplement_et_la_geometrie_et_rien_d_autre()
        {
            var resultat = Simuler(2);
            Assert.That(resultat.Etat.Cycle.PaliersOuverts, Is.EqualTo(1));
            Assert.That(resultat.Etat.Cycle.Especes.Keys, Is.Empty);
            Assert.That(resultat.Etat.Permanent.ProfondeurMaxAtteinte, Is.GreaterThan(1));
            // Le mana courant expire vers l'ambiant. Il n'est pas détruit : aucun
            // système d'IdlePond ne se comporte comme un puits.
            Assert.That(resultat.Etat.Permanent.ManaAmbiant.Gt(0), Is.True);
        }

        [Test, Description("la progression descend réellement d’un cycle à l’autre")]
        public void La_progression_descend_reellement_d_un_cycle_a_l_autre()
        {
            var resultat = Simuler(Constantes.NOMBRE_DE_RENAISSANCES_VISE);
            var premier = resultat.Releve.Cycles[0];
            var dernier = resultat.Releve.Cycles[resultat.Releve.Cycles.Count - 1];
            Assert.That(dernier.PaliersOuverts, Is.GreaterThan(premier.PaliersOuverts));
        }

        /* ─── describe('le simulateur tourne sur le noyau v1.0') ────────────────── */

        sealed class Suivi
        {
            public double Duree;
            public double DernierPalier;
            public int Paliers;
            public double ProdAuBlocage;
            public double ProdFin;
        }

        [Test, Description("quinze renaissances, et le temps actif est distinct du temps écoulé")]
        public void Quinze_renaissances_et_le_temps_actif_est_distinct_du_temps_ecoule()
        {
            var r = Simuler(15, POLITIQUE_PAR_DEFAUT, 1);
            Assert.That(r.Cycles.Count, Is.EqualTo(15));
            Assert.That(r.SecondesActives, Is.GreaterThan(0));
            Assert.That(r.SecondesEcoulees, Is.GreaterThanOrEqualTo(r.SecondesActives));
        }

        [Test, Description("le premier cycle dure environ trois heures")]
        public void Le_premier_cycle_dure_environ_trois_heures()
        {
            var r = Simuler(15, POLITIQUE_PAR_DEFAUT, 1);
            var h = r.Cycles[0].DureeEcouleeSecondes / 3600;
            Assert.That(h, Is.GreaterThan(1));
            Assert.That(h, Is.LessThan(8));
        }

        [Test, Description("la politique optimale et la politique relâchée diffèrent (finding 2)")]
        public void La_politique_optimale_et_la_politique_relachee_different_finding_2()
        {
            // Le seuil tenait un ×2 sur une absence de 4 h tant qu'un cycle durait
            // 2,62 h : l'absence dépassait le cycle, et chaque cycle payait un
            // intervalle entier. Sous la courbe v1.2 le cycle passe à 8,9 h dès le
            // quinzième, donc une absence de 4 h y tient DEDANS et coûte relativement
            // moins. Mesuré sur 13 cycles, graine 1 — optimale 67,9 h ; relâchée à
            // 4 h 104,0 h (×1,532), à 8 h 184,0 h (×2,711), à 24 h 504,0 h (×7,425).
            //
            // Le contenu du finding 2 n'est pas le ×2, c'est que l'intervalle de relevé
            // est le SEUL réglage qui gonfle le temps calendaire, et qu'il le gonfle
            // d'autant plus qu'il est long. Le test dit maintenant cela, et le dit sur
            // deux points au lieu d'un : un compteur qui ignorerait l'intervalle rend
            // les trois valeurs égales et tombe sur les deux assertions.
            //
            // 2026-11-15 : absent, le séjour ne bouge plus. Le joueur relâché ne se fait à
            // l'eau que pendant ses relevés (un pas chacun) : l'intervalle gonfle le calendrier
            // bien plus qu'avant, et une vie entière à un relevé par jour ne converge plus dans
            // le garde-fou. Le test tient donc sur deux vies et des intervalles courts.
            //
            // 2026-11-27 : absent, le séjour avance, de moins en moins vite. L'absence rend un
            // peu de ce qu'elle coûte : quatre fois plus d'absence coûte encore davantage, mais
            // plus le double.
            var optimale = Simuler(2, POLITIQUE_PAR_DEFAUT, 1);
            ResultatDeSimulation Relache(double heures) =>
                Simuler(2, POLITIQUE_PAR_DEFAUT with { SecondesEntreReleves = heures * 3600 }, 1);
            var a1 = Relache(1);
            var a4 = Relache(4);
            Assert.That(a1.CyclesAcheves, Is.EqualTo(2));
            Assert.That(a4.CyclesAcheves, Is.EqualTo(2));
            Assert.That(a1.SecondesEcoulees, Is.GreaterThan(optimale.SecondesEcoulees * 1.3), "une absence d’une heure coûte du temps calendaire");
            Assert.That(a4.SecondesEcoulees, Is.GreaterThan(a1.SecondesEcoulees * 1.1), "et quatre fois plus d’absence en coûte davantage");
        }

        [Test, Description("le gain de chaque achat est la production qu’il ajoute réellement")]
        public void Le_gain_de_chaque_achat_est_la_production_qu_il_ajoute_reellement()
        {
            // L'outil qui mesure doit le moins pouvoir mentir : à la tâche 9, une liste
            // de multiplicateurs recopiée à la main dans le simulateur a oublié la
            // densité et biaisé toute mesure, en silence. Ici le gain analytique est
            // confronté au noyau lui-même — la production APRÈS l'achat, moins la
            // production avant —, pour les quatre achats.
            //
            // Un second passage, amélioré, referme la même mesure côté Tâche B2 : le
            // simulateur doit lire l'assiette AMÉLIORÉE (`DebitAmeliore` × multiplicateur
            // d'amélioration), pas la seule assiette de base — sans quoi ses décisions
            // d'achat sous-estimeraient toute espèce améliorée.
            var passages = new[]
            {
                (Etiquette: "sans amélioration", Base: EtatDeTravail.Creer()),
                (Etiquette: "avec amélioration",
                    Base: Amelioree(EtatDeTravail.Creer(), new Dictionary<string, int> { ["amelioration-globale"] = 2, ["amelioration-vairon"] = 1 })),
            };
            foreach (var (etiquette, baseEtat) in passages)
            {
                var (etat, aCent, _) = EtatAuxTroisAchats(baseEtat);

                EtatJeu AppliquerAchat(Achat achat)
                {
                    if (achat.Type == TypeDAchat.Creuser) return Reducteur.Creuser(etat);
                    if (achat.Type == TypeDAchat.Grandir) return Reducteur.Grandir(etat);
                    if (achat.Type == TypeDAchat.Debloquer) return Reducteur.Debloquer(etat, achat.Espece.Id);
                    return Reducteur.Ameliorer(etat, achat.Espece.Id);
                }

                var avant = Economie.ProductionTotaleParSeconde(etat);
                var achats = AchatsDisponibles(etat);
                Assert.That(achats.Select(a => a.Type).Distinct(),
                    Is.EquivalentTo(new[] { TypeDAchat.Creuser, TypeDAchat.Grandir, TypeDAchat.Debloquer, TypeDAchat.Niveau }), etiquette);
                Assert.That(achats.Any(a => a.Type == TypeDAchat.Niveau && a.Espece.Id == aCent.Id), Is.True, etiquette);
                foreach (var achat in achats)
                {
                    var apres = AppliquerAchat(achat);
                    Assert.That(apres, Is.Not.SameAs(etat), $"{etiquette} : {achat.Type} n’a pas été payé");
                    var reel = Economie.ProductionTotaleParSeconde(apres).Sub(avant);
                    var libelle = achat.Type == TypeDAchat.Creuser || achat.Type == TypeDAchat.Grandir
                        ? achat.Type.ToString()
                        : $"{achat.Type} {achat.Espece.Id}";
                    Assert.That(achat.Gain.Div(reel).ToNumber(), Is.EqualTo(1).Within(0.5e-9), $"{etiquette} : {libelle}");
                }
            }
        }

        [Test, Description("le joueur optimal fait grandir le héros, à peu près une fois par palier")]
        public void Le_joueur_optimal_fait_grandir_le_heros_a_peu_pres_une_fois_par_palier()
        {
            // Spec [D3] : le coût suit g comme le palier, donc le rapport coût/gain des
            // deux achats reste comparable tout le long. On ne demande pas l'égalité —
            // le gain d'un palier vaut (m_p − 1), celui d'un niveau vaut b — mais un
            // héros laissé au niveau 1 signifierait que l'achat n'est jamais rentable,
            // et le rebudget de D serait faux.
            //
            // Le niveau du héros se reperd à chaque renaissance, mais `PaliersOuverts`
            // croît cycle après cycle (10 → 15 → 19 sur trois cycles, mesuré) : le pic
            // de `niveauMax` sur plusieurs cycles est donc atteint dans le DERNIER
            // cycle simulé, jamais dans le premier. Comparer contre le premier
            // sous-estimait la référence et rendait le test infaisable — corrigé,
            // task A5, sur ruling du contrôleur.
            var niveauMax = 0;
            var resultat = Simuler(3, null, 1, etat => { niveauMax = Math.Max(niveauMax, etat.Cycle.NiveauDuHeros); });
            var paliersDuDernierCycle = resultat.Cycles[resultat.Cycles.Count - 1].PaliersOuverts;
            Assert.That(niveauMax, Is.GreaterThanOrEqualTo(paliersDuDernierCycle / 2));
            Assert.That(niveauMax, Is.LessThanOrEqualTo(paliersDuDernierCycle + 2));
        }

        [Test, Description("la saturation ne gèle pas la partie (amendement v1.3)")]
        public void La_saturation_ne_gele_pas_la_partie_amendement_v1_3()
        {
            // LE test de genre : IdlePond est un idle incremental, pas un minuteur.
            //
            // Avec un plafond de contenance gelé jusqu'à la renaissance, une partie
            // mesurée donnait ceci — le dernier palier d'un cycle s'ouvrait à la
            // PREMIÈRE MINUTE, puis 99 % du cycle ne voyait plus ni palier, ni espèce,
            // ni même de production (×1,1 sur 8,9 h au cycle 15). Le joueur regardait
            // un minuteur : le palier suivant coûtait plus que ce qu'il pouvait
            // PORTER, et rien dans la vie courante ne pouvait plus changer cela.
            //
            // Deux quantités le disent, et ce sont les deux que le plafond continu
            // rétablit. Mesuré sur les six premiers cycles, graine 1 :
            //
            //   part du cycle au dernier palier ouvert : 0,166 · 0,411 · 0,225 · 0,629 ·
            //     0,304 · 0,184   (plafond gelé : 0,12 puis 0,005 à 0,01)
            //   production gagnée après le premier blocage : ×36 · ×203 · ×449 · ×170 ·
            //     ×254 · ×131      (plafond gelé : ×8,4 · ×20 · ×7 · ×9 · ×1,1)
            //
            // Les bornes sont posées sous le pire cycle mesuré, pas sur la moyenne :
            // un seul cycle gelé est un cycle où le joueur n'a rien à faire.
            var cycles = new Dictionary<int, Suivi>();
            Simuler(6, null, 1, etat =>
            {
                var index = etat.Permanent.NombreDeRenaissances;
                if (!cycles.TryGetValue(index, out var suivi))
                {
                    suivi = new Suivi { Paliers = etat.Cycle.PaliersOuverts };
                    cycles[index] = suivi;
                }
                if (etat.Cycle.PaliersOuverts > suivi.Paliers)
                {
                    suivi.Paliers = etat.Cycle.PaliersOuverts;
                    suivi.DernierPalier = etat.Cycle.DureeSecondes;
                }
                suivi.Duree = Math.Max(suivi.Duree, etat.Cycle.DureeSecondes);
                var production = Economie.ProductionTotaleParSeconde(etat).ToNumber();
                if (suivi.ProdAuBlocage == 0 && Economie.EstBloque(etat)) suivi.ProdAuBlocage = production;
                suivi.ProdFin = production;
            });

            Assert.That(cycles.Count, Is.GreaterThanOrEqualTo(6));
            foreach (var kv in cycles)
            {
                var index = kv.Key;
                var suivi = kv.Value;
                if (index >= 6) continue;
                var part = suivi.DernierPalier / suivi.Duree;
                Assert.That(part, Is.GreaterThan(0.1),
                    $"cycle {index + 1} : le dernier palier s’ouvre à {(part * 100).ToString("F1", CultureInfo.InvariantCulture)} % du cycle");
                var gagnee = suivi.ProdFin / suivi.ProdAuBlocage;
                Assert.That(gagnee, Is.GreaterThan(25),
                    $"cycle {index + 1} : la production ne gagne que ×{gagnee.ToString("F1", CultureInfo.InvariantCulture)} après le blocage");
            }
        }

        [Ignore("capacité éteinte (2026-12-21) : le séjour ne fait plus la forme")]
        [Test, Description("la croissance du séjour est le bouton de la FORME de la courbe")]
        public void La_croissance_du_sejour_est_le_bouton_de_la_FORME_de_la_courbe()
        {
            // La contrepartie mesurable de l'amendement v1.2, et ce qui donne à la
            // tâche 13 une bissection qui a prise : à `τ` constant, tous les cycles
            // durent `τ₀ ln 20` et le rapport `dernier / premier` vaut 1 quoi qu'on
            // règle ailleurs — c'est ce que la tâche 12 a mesuré sur 45 cycles.
            double Rapport(double croissance)
            {
                var r = Simuler(6, null, 1, null, null, new Reglage(croissance));
                var durees = r.Cycles.Select(c => c.DureeEcouleeSecondes).ToList();
                Assert.That(durees.Count, Is.EqualTo(6));
                return durees[durees.Count - 1] / durees[0];
            }
            Assert.That(Rapport(1), Is.EqualTo(1).Within(0.5e-3), "à croissance 1, la courbe est plate — la loi d’avant");
            Assert.That(Rapport(1.05), Is.GreaterThan(2), "à croissance 1,05, les cycles s’allongent");
        }

        [Test, Description("le budget retire les achats hors de portée, et rien d’autre")]
        public void Le_budget_retire_les_achats_hors_de_portee_et_rien_d_autre()
        {
            // Le chemin chaud passe un budget pour ne pas calculer le gain de ce qu'il
            // ne peut pas payer — une décision d'achat évalue toutes les espèces
            // ouvertes et n'en paie qu'une. C'est une optimisation, donc une occasion
            // de diverger en silence de la liste complète : la famille de défaut qui a
            // mordu la tâche 9. Ce test attache l'une à l'autre.
            var (etat, _, _) = EtatAuxTroisAchats();
            string Libelle(Achat achat) => achat.Type == TypeDAchat.Creuser || achat.Type == TypeDAchat.Grandir
                ? achat.Type.ToString()
                : $"{achat.Type} {achat.Espece.Id}";
            var complets = AchatsDisponibles(etat);
            Assert.That(complets.Select(a => a.Type).Distinct(),
                Is.EquivalentTo(new[] { TypeDAchat.Creuser, TypeDAchat.Grandir, TypeDAchat.Debloquer, TypeDAchat.Niveau }));

            // Chaque coût de la liste sert à son tour de budget : toutes les coupes
            // sont éprouvées, et chacune sur sa propre valeur — un budget qui vaut
            // exactement un coût doit PAYER cet achat, jamais le retirer.
            foreach (var coupe in complets)
            {
                var attendus = complets.Where(achat => !achat.Cout.Gt(coupe.Cout)).ToList();
                Assert.That(attendus.Select(Libelle), Has.Member(Libelle(coupe)));
                var restreints = AchatsDisponibles(etat, coupe.Cout);
                Assert.That(restreints.Select(Libelle), Is.EqualTo(attendus.Select(Libelle)), $"budget du {Libelle(coupe)}");
                for (var rang = 0; rang < restreints.Count; rang += 1)
                {
                    Assert.That(restreints[rang].Cout.Eq(attendus[rang].Cout), Is.True, $"coût de {Libelle(restreints[rang])}");
                    Assert.That(restreints[rang].Gain.Eq(attendus[rang].Gain), Is.True, $"gain de {Libelle(restreints[rang])}");
                }
            }

            // Un budget que rien ne paie rend une liste vide — et n'a pas eu besoin de
            // la production totale pour le dire.
            Assert.That(AchatsDisponibles(etat, new Decimal(0)), Is.Empty);
        }

        [Test, Description("un cycle qui dépasse le garde-fou est déclaré non convergent, et la simulation s’arrête")]
        public void Un_cycle_qui_depasse_le_garde_fou_est_declare_non_convergent_et_la_simulation_s_arrete()
        {
            // La bissection de θ (tâche 13) passera par des réglages où un cycle ne
            // converge pas : sans garde-fou, le calibrage boucle.
            var r = Simuler(3, POLITIQUE_PAR_DEFAUT with { DureeMaxParCycleSecondes = 3600 });
            Assert.That(r.CycleNonConvergent, Is.EqualTo(0));
            Assert.That(r.CyclesAcheves, Is.EqualTo(0));
            Assert.That(r.Etat.Permanent.NombreDeRenaissances, Is.EqualTo(0));
        }

        [Test, Description("le Souffle est dépensé en améliorations après la renaissance, et la partie converge toujours")]
        public void Le_Souffle_est_depense_en_ameliorations_apres_la_renaissance_et_la_partie_converge_toujours()
        {
            // Spec [D6] : l'échelle de Souffle (~5 au cycle 1, ~1 600 au cycle 2) doit
            // rendre la première amélioration payable dès la première renaissance,
            // sans que tout le registre soit acheté avant le cycle 5.
            var resultat = Simuler(5, null, 1);
            Assert.That(resultat.CycleNonConvergent, Is.Null);
            var rangs = resultat.Etat.Permanent.AmeliorationsDeRenaissance.Values.ToList();
            Assert.That(rangs.Count, Is.GreaterThan(0));
            var total = rangs.Sum();
            Assert.That(total, Is.GreaterThanOrEqualTo(2));
            // Le plan visait <40 comme approximation de « pas tout le registre acheté
            // avant le cycle 5 », mais n'avait pas mesuré la composition sur 5 cycles
            // complets : le Souffle croît de façon exponentielle d'un cycle à l'autre
            // (~5 au cycle 1, ~1600 au cycle 2, bien plus ensuite), et aucune valeur
            // raisonnable de RATIO_COUT_D_AMELIORATION ne peut contenir ça sans casser
            // l'accessibilité de la première amélioration au cycle 1 (mesuré : 4→12 ne
            // fait passer le total que de 684 à 357 — ruling du contrôleur, tâche B4).
            // 1000 garde une marge large sur le total mesuré à la graine (684) tout en
            // attrapant une vraie régression (boucle infinie, double achat...).
            Assert.That(total, Is.LessThan(1000));
            // Il reste moins de Souffle qu'il n'en faut pour l'amélioration la moins
            // chère : la politique dépense, elle ne thésaurise pas. L'amélioration de séjour
            // est hors du compte : la politique historique ne l'achète pas (parité) ; celle du
            // toucher non plus : le simulateur ne touche jamais.
            var moinsChere = AmeliorationsDeRenaissance.Toutes
                .Where(b => b.Portee != PorteeDAmelioration.Sejour && b.Portee != PorteeDAmelioration.Toucher && b.Portee != PorteeDAmelioration.Reliques)
                .Select(b => Economie.CoutDAmelioration(resultat.Etat, b)).Aggregate((a, b) => a.Lt(b) ? a : b);
            Assert.That(Economie.RangDAmelioration(resultat.Etat, AmeliorationsDeRenaissance.SEJOUR_ID), Is.EqualTo(0));
            Assert.That(resultat.Etat.Permanent.Souffle.Lt(moinsChere), Is.True);
        }

        /* ─── le toucher dans le simulateur (roadmap, chantier 2) ────────────────── */

        [Test, Description("en touchant, le gain d'un achat compte aussi ce qu'il ajoute au toucher")]
        public void En_touchant_le_gain_d_un_achat_compte_ce_qu_il_ajoute_au_toucher()
        {
            // Le même contrôle que le gain sans toucher, sur le rendement d'une seconde
            // devant l'écran : la production, plus ce que rapportent les touchers de cette
            // seconde. Creuser, Grandir et le drapeau des cent changent la valeur d'un toucher.
            const double PAR_SECONDE = 2;
            var (etat, _, _) = EtatAuxTroisAchats();
            Decimal Rendement(EtatJeu e) =>
                Economie.ProductionTotaleParSeconde(e).Add(Economie.ValeurDuToucher(e).Mul(PAR_SECONDE));
            EtatJeu AppliquerAchat(Achat achat)
            {
                if (achat.Type == TypeDAchat.Creuser) return Reducteur.Creuser(etat);
                if (achat.Type == TypeDAchat.Grandir) return Reducteur.Grandir(etat);
                if (achat.Type == TypeDAchat.Debloquer) return Reducteur.Debloquer(etat, achat.Espece.Id);
                return Reducteur.Ameliorer(etat, achat.Espece.Id);
            }

            var avant = Rendement(etat);
            var achats = AchatsDisponibles(etat, toucherParSeconde: PAR_SECONDE);
            Assert.That(achats.Count, Is.EqualTo(AchatsDisponibles(etat).Count));
            foreach (var achat in achats)
            {
                var reel = Rendement(AppliquerAchat(achat)).Sub(avant);
                Assert.That(achat.Gain.Div(reel).ToNumber(), Is.EqualTo(1).Within(0.5e-9), $"{achat.Type} {achat.Espece?.Id}");
            }
            var grandir = achats.Single(a => a.Type == TypeDAchat.Grandir);
            Assert.That(grandir.Gain.Gt(AchatsDisponibles(etat).Single(a => a.Type == TypeDAchat.Grandir).Gain), Is.True,
                "le toucher est bien compté");
        }

        [Test, Description("le simulateur ne touche que devant l'écran, à la cadence de la politique")]
        public void Le_simulateur_touche_devant_l_ecran_a_la_cadence_de_la_politique()
        {
            foreach (var releves in new[] { 0.0, 600.0 })
            {
                var r = Simuler(1, POLITIQUE_PAR_DEFAUT with { SecondesEntreReleves = releves, ToucherParSeconde = 1.5 }, 1);
                Assert.That(r.Touchers, Is.EqualTo((long)Math.Round(r.SecondesActives * 1.5)), $"relevés toutes les {releves} s");
                Assert.That(r.ManaTouche.Gt(0), Is.True);
            }
            var sans = Simuler(1, POLITIQUE_PAR_DEFAUT, 1);
            Assert.That(sans.Touchers, Is.EqualTo(0));
            Assert.That(sans.ManaTouche.Eq(0), Is.True);
        }

        [Ignore("capacité éteinte (2026-12-21) : plus de blocage avant le fond")]
        [Test, Description("toucher avance le premier blocage de la première vie")]
        public void Toucher_avance_le_premier_blocage()
        {
            // Pas la durée de la vie : le joueur ne rentre qu'acquis saturé, et l'acquis monte
            // avec le temps, pas avec le mana (mesuré le 2026-11-14 : 11 280 s sans toucher,
            // 11 460 s à dix par seconde). Ce que le toucher change, c'est la descente d'avant
            // le blocage — 30 min sans toucher, 10 min à dix par seconde (`MesureDuToucherTests`).
            double PremierBlocage(double cadence)
            {
                double? bloque = null;
                Simuler(1, POLITIQUE_PAR_DEFAUT with { ToucherParSeconde = cadence, DureeMaxParCycleSecondes = 3600 }, 1, etat =>
                {
                    if (bloque == null && Economie.EstBloque(etat)) bloque = etat.Cycle.DureeSecondes;
                });
                Assert.That(bloque, Is.Not.Null, $"bloqué dans l'heure à {cadence} /s");
                return bloque.Value;
            }
            Assert.That(PremierBlocage(Constantes.TOUCHERS_PAR_SECONDE_AU_PLUS), Is.LessThan(PremierBlocage(0) * 0.75));
        }

        [Test, Description("qui touche s'arrête au dernier rang de l'amélioration du toucher, sans buter sur le refus du noyau")]
        public void Qui_touche_s_arrete_au_dernier_rang_du_toucher()
        {
            var etat = Reducteur.EtatInitial(1);
            etat = etat with { Permanent = etat.Permanent with { Souffle = Decimal.Parse("1e30") } };
            var apres = AcheterAuMieuxEnTouchant(etat);
            Assert.That(Economie.RangDAmelioration(apres, AmeliorationsDeRenaissance.TOUCHER_ID),
                Is.EqualTo(Constantes.RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER));
        }

        [Test, Description("toucher hâte le séjour : à deux touchers par seconde, la première vie raccourcit nettement")]
        public void Toucher_raccourcit_la_premiere_vie()
        {
            // Spec du 2026-11-14 : 0,25 s de séjour par toucher, donc ×1,5 à deux par seconde —
            // une vie d'environ deux tiers (moins de 80 %). Capacité éteinte (2026-12-22) : le
            // séjour ne fait plus la vie ; le mana du toucher la raccourcit encore.
            var sans = Simuler(1, POLITIQUE_PAR_DEFAUT, 1).Cycles[0].DureeEcouleeSecondes;
            var avec = Simuler(1, POLITIQUE_PAR_DEFAUT with { ToucherParSeconde = 2 }, 1).Cycles[0].DureeEcouleeSecondes;
            Assert.That(avec, Is.LessThan(sans * (Constantes.CONTENANCE_ACTIVE ? 0.8 : 1)));
        }

        [Test, Description("la cadence de toucher est bornée : ni négative, ni au-delà de ce que le jeu accepte")]
        public void La_cadence_de_toucher_est_bornee()
        {
            Assert.Throws<InvalidOperationException>(() => Simuler(1, POLITIQUE_PAR_DEFAUT with { ToucherParSeconde = -1 }));
            Assert.Throws<InvalidOperationException>(() =>
                Simuler(1, POLITIQUE_PAR_DEFAUT with { ToucherParSeconde = Constantes.TOUCHERS_PAR_SECONDE_AU_PLUS + 1 }));
        }

        [Test, Description("qui touche achète aussi l'amélioration du toucher")]
        public void Qui_touche_achete_aussi_l_amelioration_du_toucher()
        {
            var etat = Reducteur.EtatInitial(1);
            etat = etat with { Permanent = etat.Permanent with { Souffle = new Decimal(1000) } };
            Assert.That(Economie.RangDAmelioration(AcheterAuMieux(etat), AmeliorationsDeRenaissance.TOUCHER_ID), Is.EqualTo(0));
            var apres = AcheterAuMieuxEnTouchant(etat);
            Assert.That(Economie.RangDAmelioration(apres, AmeliorationsDeRenaissance.TOUCHER_ID), Is.GreaterThan(0));
            Assert.That(Economie.RangDAmelioration(apres, AmeliorationsDeRenaissance.SEJOUR_ID), Is.EqualTo(0));
            var moinsChere = AmeliorationsDeRenaissance.Toutes
                .Where(b => b.Portee != PorteeDAmelioration.Sejour && b.Portee != PorteeDAmelioration.Reliques)
                .Select(b => Economie.CoutDAmelioration(apres, b)).Aggregate((a, b) => a.Lt(b) ? a : b);
            Assert.That(apres.Permanent.Souffle.Lt(moinsChere), Is.True);
        }

        [Test, Description("une présence joue comme la simulation : mêmes relevés, même renaissance, même durée de vie")]
        public void Une_presence_joue_comme_la_simulation()
        {
            var reference = Simuler(1, POLITIQUE_PAR_DEFAUT, 7).Cycles[0].DureeEcouleeSecondes;
            var etat = Reducteur.EtatInitial(7);
            for (var garde = 0; etat.Permanent.NombreDeRenaissances == 0 && garde < 10_000; garde += 1)
                etat = JouerUnePresence(etat, POLITIQUE_PAR_DEFAUT, 600);
            Assert.That(etat.Permanent.NombreDeRenaissances, Is.EqualTo(1));
            Assert.That(etat.Telemetrie.Cycles[0].DureeEcouleeSecondes, Is.EqualTo(reference));
        }
    }
}
