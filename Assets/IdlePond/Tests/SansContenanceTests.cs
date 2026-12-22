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
