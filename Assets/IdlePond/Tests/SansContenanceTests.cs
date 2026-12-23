using System.IO;
using IdlePond.Jeu;
using IdlePond.Noyau;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// La capacité de mana éteinte (décision de l'auteur du 2026-12-21 : « la mécanique est
    /// nulle ») : plus de plafond, plus rien ne se perd dans l'eau ; une vie n'est plus bloquée
    /// que quand tout est creusé. Le code reste derrière `Constantes.CONTENANCE_ACTIVE`.
    /// </summary>
    public class SansContenanceTests
    {
        static EtatJeu Partie(string nom)
        {
            var chemin = Path.Combine(UnityEngine.Application.dataPath, "..", "outils", "recette", "parties", nom + ".txt");
            return Persistance.Importer(File.ReadAllText(chemin).Trim(), new HorlogeFigee(1_700_000_000_000L)).Etat;
        }

        [Test]
        public void L_interrupteur_est_eteint() => Assert.That(Constantes.CONTENANCE_ACTIVE, Is.False);

        [Test]
        public void Sans_capacite_le_mana_ne_plafonne_pas()
        {
            // Au Gour, la capacité arrêtait le mana au bout d'un quart d'heure.
            var etat = Partie("vie1-gour");
            etat = Reducteur.Tick(etat, 1);
            var debit = Economie.ProductionTotaleParSeconde(etat).ToNumber();
            var depart = etat.Cycle.ManaCourant.ToNumber();
            var ambiant = etat.Permanent.ManaAmbiant;
            for (var s = 0; s < 7200; s++) etat = Reducteur.Tick(etat, 1);
            Assert.That(etat.Cycle.ManaCourant.ToNumber(), Is.EqualTo(depart + debit * 7200).Within(1e-6).Percent, "tout le débit reste");
            Assert.That(etat.Permanent.ManaAmbiant, Is.EqualTo(ambiant), "rien ne se perd dans l'eau");
        }

        [Test]
        public void Bloque_seulement_quand_tout_est_creuse()
        {
            var etat = Partie("vie1-prete-a-renaitre");
            Assert.That(Economie.ToutEstCreuse(etat), Is.False);
            Assert.That(Economie.EstBloque(etat), Is.False, "le prochain creux est cher, pas hors de portée");
            Assert.That(Economie.EstBloque(Partie("fond")), Is.True, "tout est creusé");
        }

        /* ─── Le rééquilibrage (spec §3.6, option A du 2026-12-22) ───────────────────────────*/

        static EtatJeu AvecDensite(double densite, params string[] noeuds)
        {
            var etat = Reducteur.EtatInitial(1);
            var densites = new double[Constantes.NOMBRE_DE_PALIERS];
            for (var i = 0; i < densites.Length; i++) densites[i] = densite;
            return etat with { Permanent = etat.Permanent with { Densites = densites, NoeudsTechnique = noeuds } };
        }

        [Test]
        public void Creuser_retient_l_instant_du_dernier_creux()
        {
            var etat = Partie("vie1-gour");
            etat = etat with { Cycle = etat.Cycle with { ManaCourant = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts).Mul(2), DureeSecondes = 1234 } };
            var creuse = Reducteur.Creuser(etat);
            Assert.That(creuse.Cycle.PaliersOuverts, Is.EqualTo(etat.Cycle.PaliersOuverts + 1));
            Assert.That(creuse.Cycle.DureeAuDernierCreux, Is.EqualTo(1234));
            var relu = Persistance.Deserialiser(Persistance.Serialiser(creuse), Reducteur.EtatInitial(1));
            Assert.That(relu.Cycle.DureeAuDernierCreux, Is.EqualTo(1234), "la sauvegarde le garde");
        }

        static EtatJeu Pietinant(double vie, double auDernierCreux)
        {
            var etat = Partie("vie1-prete-a-renaitre");
            // Un vrai mur en mana, quel que soit l'état de la partie de recette : rien en réserve, et
            // les tribus ramenées au niveau 1 — le prochain creux demande des heures de débit.
            var especes = System.Linq.Enumerable.ToDictionary(etat.Cycle.Especes, p => p.Key, p => p.Value with { Niveau = 1 });
            var mur = etat with { Cycle = etat.Cycle with { DureeSecondes = vie, DureeAuDernierCreux = auDernierCreux, ManaCourant = Decimal.Zero, Especes = especes } };
            var attente = Economie.CoutDeDescente(mur, mur.Cycle.PaliersOuverts).Div(Economie.ProductionTotaleParSeconde(mur)).ToNumber();
            Assume.That(attente, Is.GreaterThan(Constantes.PIETINEMENT_AVANT_DE_RENAITRE_SECONDES), "la fixture est un mur");
            return mur;
        }

        [Test, Description("#56 sans capacité (2026-12-23) : au mur, une longue attente nomme l'œuf ; Creuser ne dit que lui")]
        public void Au_mur_une_longue_attente_nomme_l_oeuf()
        {
            var mur = Pietinant(4000, 1000);
            Assume.That(Renaissance.PreteARenaitre(mur), Is.True);
            var d = IdlePond.Jeu.UI.Disponibilites.EnMana(mur, Economie.CoutDeDescente(mur, mur.Cycle.PaliersOuverts));
            Assert.That(d.Cause, Is.EqualTo(IdlePond.Jeu.UI.CauseDeBlocage.ManqueDeMana));
            Assert.That(d.RenaitreOuvert, Is.True);
            Assert.That(IdlePond.Jeu.UI.Format.RaisonDeBlocage(d), Does.EndWith(IdlePond.Noyau.Donnees.Textes.Ecran.RAISON_OU_RENAITRE));
            Assert.That(IdlePond.Jeu.UI.Format.RenaitreSeul(d), Is.EqualTo(IdlePond.Noyau.Donnees.Textes.Ecran.RAISON_RENAITRE_SEULE));
        }

        [Test, Description("une attente courte, ou une partie qui ne piétine pas, ne parle pas de l'œuf")]
        public void Une_attente_courte_ne_nomme_pas_l_oeuf()
        {
            var mur = Pietinant(4000, 1000);
            var proche = mur.Cycle.ManaCourant.Add(Economie.ProductionTotaleParSeconde(mur).Mul(60));
            var court = IdlePond.Jeu.UI.Disponibilites.EnMana(mur, proche);
            Assert.That(court.RenaitreOuvert, Is.False, "une minute d'attente");
            Assert.That(IdlePond.Jeu.UI.Format.RenaitreSeul(court), Is.Null);
            var enRoute = Pietinant(4000, 3500);
            Assert.That(IdlePond.Jeu.UI.Disponibilites.EnMana(enRoute, Economie.CoutDeDescente(enRoute, enRoute.Cycle.PaliersOuverts)).RenaitreOuvert, Is.False, "le dernier creux date de 8 min");
        }

        [Test, Description("sans capacité, aucun prix n'est « trop cher pour cette vie »")]
        public void Aucun_prix_n_est_trop_cher_pour_une_vie()
        {
            var mur = Pietinant(4000, 1000);
            var d = IdlePond.Jeu.UI.Disponibilites.EnMana(mur, Decimal.Parse("1e300"));
            Assert.That(d.Cause, Is.Not.EqualTo(IdlePond.Jeu.UI.CauseDeBlocage.Contenance));
        }

        [Test]
        public void Prete_a_renaitre_quand_on_pietine_au_mur()
        {
            Assume.That(Renaissance.GainDeSoufflePrevu(Pietinant(4000, 1000)).Gt(0), Is.True);
            Assert.That(Renaissance.PreteARenaitre(Pietinant(4000, 1000)), Is.True, "50 min sur le palier, après 17 min pour l'atteindre");
            Assert.That(Renaissance.PreteARenaitre(Pietinant(4000, 3500)), Is.False, "le dernier creux date de 8 min");
            Assert.That(Renaissance.PreteARenaitre(Pietinant(9000, 5000)), Is.True, "67 min sur le palier, plus de 30 % des 83 min mises");
            Assert.That(Renaissance.PreteARenaitre(Pietinant(9000, 7500)), Is.False, "25 min : moins de 30 % des 125 min mises");
            Assert.That(Renaissance.PreteARenaitre(Pietinant(2000, 0)), Is.False, "moins de 45 min de vie");
        }

        [Test]
        public void Le_jeu_le_signale_par_l_objectif_et_la_troupe()
        {
            var pret = Pietinant(4000, 1000);
            var pas = Pietinant(4000, 3500);
            Assert.That(IdlePond.Jeu.UI.Objectifs.Choisir(pret, false).Genre, Is.EqualTo(IdlePond.Jeu.UI.GenreDObjectif.Renaissance));
            Assert.That(IdlePond.Jeu.UI.Objectifs.Choisir(pas, false).Genre, Is.Not.EqualTo(IdlePond.Jeu.UI.GenreDObjectif.Renaissance));
            Assert.That(IdlePond.Jeu.Scene.Tribus.Lire(pret).LochesAgitees, Is.True);
            Assert.That(IdlePond.Jeu.Scene.Tribus.Lire(pas).LochesAgitees, Is.False);
        }

        static EtatJeu Avant(string nom)
        {
            var chemin = Path.Combine(UnityEngine.Application.dataPath, "IdlePond", "Tests", "SauvegardesDAvant", nom + "-v3.txt");
            return Persistance.Importer(File.ReadAllText(chemin).Trim(), new HorlogeFigee(1_700_000_000_000L)).Etat;
        }

        [Test]
        public void Une_sauvegarde_d_avant_garde_une_production_finie()
        {
            // Revue finale (C1) : les densités d'avant valaient pic^0,6 (jusqu'à 1e132) ; lues comme
            // des paliers, la production tombait à 0. La migration v3 → v4 les ramène à la profondeur.
            foreach (var nom in new[] { "fond", "aven-echos" })
            {
                var etat = Avant(nom);
                var debit = Economie.ProductionTotaleParSeconde(etat).ToNumber();
                Assert.That(double.IsInfinity(debit) || double.IsNaN(debit), Is.False, nom);
                Assert.That(debit, Is.GreaterThan(0), nom);
                Assert.That(Densite.DuSejour(etat), Is.LessThanOrEqualTo(Constantes.NOMBRE_DE_PALIERS), nom + " : la densité est une profondeur");
                Assert.That(Densite.DuSejour(etat), Is.EqualTo(etat.Permanent.ProfondeurMaxAtteinte), nom);
            }
        }

        [Test]
        public void Pas_pret_quand_le_creux_est_payable()
        {
            // Revue finale (I1) : après une absence, le mana paie le creux ; l'attente vient d'un prix.
            var etat = Pietinant(9000, 1000);
            Assert.That(Renaissance.PreteARenaitre(etat), Is.True, "au mur");
            var payable = etat with { Cycle = etat.Cycle with { ManaCourant = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts).Mul(2) } };
            Assert.That(Renaissance.PreteARenaitre(payable), Is.False);
        }

        [Test]
        public void Pas_pret_quand_le_creux_est_proche_au_debit_courant()
        {
            var etat = Pietinant(9000, 1000);
            var cout = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts);
            var debit = Economie.ProductionTotaleParSeconde(etat);
            // Il manque cinq minutes de débit : pas un mur.
            var presque = etat with { Cycle = etat.Cycle with { ManaCourant = cout.Sub(debit.Mul(300)) } };
            Assert.That(Renaissance.PreteARenaitre(presque), Is.False);
        }

        [Test]
        public void L_objectif_de_la_pierre_suit_le_prix_de_l_offrande()
        {
            var fond = Partie("fond");
            var prix = Pierre.Prix(fond);
            var moitie = fond with { Cycle = fond.Cycle with { ManaCourant = prix.Mul(0.5) } };
            var objectif = IdlePond.Jeu.UI.Objectifs.Choisir(moitie, false);
            Assert.That(objectif.Genre, Is.EqualTo(IdlePond.Jeu.UI.GenreDObjectif.Pierre));
            Assert.That(objectif.Part, Is.EqualTo(0.5).Within(1e-6));
            Assert.That(objectif.Prix?.ToNumber(), Is.EqualTo(prix.ToNumber()).Within(1e-9).Percent);
            Assert.That(objectif.Texte, Does.Not.Contain("Remplir la mare"));
        }

        [Test]
        public void Sans_Souffle_a_gagner_on_n_est_pas_pret()
        {
            var vide = Renaissance.Renaitre(Partie("vie1-prete-a-renaitre"));
            vide = vide with { Cycle = vide.Cycle with { DureeSecondes = 9000, DureeAuDernierCreux = 0 } };
            Assert.That(Renaissance.PreteARenaitre(vide), Is.False);
        }

        [Test]
        public void Le_joueur_simule_suit_la_meme_regle_au_mur()
        {
            // Au mur (rien en réserve, creux loin), le joueur simulé et le signal du jeu s'accordent ;
            // ils ne diffèrent que quand le creux est proche, que seul le jeu regarde.
            foreach (var (vie, creux) in new[] { (4000.0, 1000.0), (4000.0, 3500.0), (9000.0, 5000.0), (2000.0, 0.0) })
                Assert.That(IdlePond.Simulateur.Simulateur.DoitRenaitre(Pietinant(vie, creux), IdlePond.Simulateur.Simulateur.POLITIQUE_PAR_DEFAUT),
                    Is.EqualTo(Renaissance.PreteARenaitre(Pietinant(vie, creux))), $"{vie} / {creux}");
        }

        [Test]
        public void Le_creux_monte_de_4_5_par_palier()
        {
            Assert.That(Economie.CoutBaseDuPalier(5).Div(Economie.CoutBaseDuPalier(4)).ToNumber(), Is.EqualTo(2.4).Within(1e-9), "la Noue garde g");
            Assert.That(Economie.CoutBaseDuPalier(6).ToNumber(), Is.EqualTo(60 * System.Math.Pow(4.5, 5)).Within(1e-9).Percent, "le Gour reprend la courbe à 4,5");
            Assert.That(Economie.CoutBaseDuPalier(11).Div(Economie.CoutBaseDuPalier(10)).ToNumber(), Is.EqualTo(4.5).Within(1e-9));
            Assert.That(Economie.CoutBaseDuPalier(1).ToNumber(), Is.EqualTo(60).Within(1e-9));
        }

        [Test]
        public void L_heritage_vaut_les_paliers_ouverts_au_plus_haut()
        {
            Assert.That(Densite.LaisseeParLeCycle(30), Is.EqualTo(30));
            var etat = Reducteur.EtatInitial(1);
            var apres30 = Densite.AppliquerGain(etat, 30);
            Assert.That(apres30[0], Is.EqualTo(30));
            Assert.That(apres30[29], Is.EqualTo(30));
            Assert.That(apres30[30], Is.EqualTo(0), "un palier jamais ouvert ne garde rien");
            var etat30 = etat with { Permanent = etat.Permanent with { Densites = apres30 } };
            Assert.That(Densite.AppliquerGain(etat30, 20)[0], Is.EqualTo(30), "une vie plus courte ne fait rien perdre");
        }

        [Test]
        public void Le_multiplicateur_d_heritage_vaut_1_4_au_dela_de_onze_paliers()
        {
            Assert.That(Densite.Multiplicateur(AvecDensite(0)), Is.EqualTo(1));
            Assert.That(Densite.Multiplicateur(AvecDensite(11)), Is.EqualTo(1), "la marge : onze paliers sans rien");
            Assert.That(Densite.Multiplicateur(AvecDensite(20)), Is.EqualTo(System.Math.Pow(1.4, 9)).Within(1e-9).Percent);
            Assert.That(Economie.MultiplicateursGlobaux(AvecDensite(20)).ToNumber(), Is.EqualTo(System.Math.Pow(1.4, 9)).Within(1e-9).Percent);
        }

        [Test]
        public void Une_technique_d_heritage_vaut_un_palier_de_plus()
        {
            var sans = Densite.Multiplicateur(AvecDensite(20));
            Assert.That(Densite.Multiplicateur(AvecDensite(20, "renaissance-heure")), Is.EqualTo(sans * 1.4).Within(1e-9).Percent);
            Assert.That(Densite.Multiplicateur(AvecDensite(20, "renaissance-heure", "renaissance-lire-l-eau", "renaissance-ce-qui-reste")),
                Is.EqualTo(sans * 1.4 * 1.4).Within(1e-9).Percent);
        }
    }
}
