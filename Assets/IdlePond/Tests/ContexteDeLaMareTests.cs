using System;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    public class ContexteDeLaMareTests
    {
        static EtatJeu Avec(int bandes, int vie = 0)
        {
            var etat = Reducteur.EtatInitial(1);
            return etat with
            {
                Cycle = etat.Cycle with { PaliersOuverts = bandes },
                Permanent = etat.Permanent with { NombreDeRenaissances = vie },
            };
        }

        [Test]
        public void Le_lieu_observe_est_le_defaut_meme_si_le_fond_est_ailleurs()
        {
            var etat = Avec(10);
            var c = new ContexteDeLaMare();
            c.Ouvrir(etat, 1);
            Assert.That(c.Lieu, Is.EqualTo("noue"));
            c.Fermer();
            c.Ouvrir(etat, null);
            Assert.That(c.Lieu, Is.EqualTo("gour"));
        }

        [Test]
        public void Consulter_un_autre_territoire_ne_suit_plus_les_changements_de_regard()
        {
            var etat = Avec(10);
            var c = new ContexteDeLaMare();
            c.Ouvrir(etat, 0);
            Assert.That(c.Selectionner(etat, "gour"), Is.True);
            var revision = c.Revision;
            Assert.That(c.Revalider(etat, 2), Is.False);
            Assert.That(c.Lieu, Is.EqualTo("gour"));
            Assert.That(c.Revision, Is.EqualTo(revision));
        }

        [Test]
        public void Seuls_les_territoires_ouverts_sont_selectionnables()
        {
            var etat = Avec(6);
            var c = new ContexteDeLaMare();
            c.Ouvrir(etat, 0);
            c.ChangerPage(PageDeLaMare.Ameliorations);
            c.Garder(0, 420);
            var revision = c.Revision;
            Assert.That(ContexteDeLaMare.Accessibles(etat).Select(a => a.Id), Is.EqualTo(new[] { "noue" }));
            foreach (var id in new[] { "gour", "saumure", "inexistant", null })
                Assert.That(c.Selectionner(etat, id), Is.False);
            Assert.That(c.Lieu, Is.EqualTo("noue"));
            Assert.That(c.Page, Is.EqualTo(PageDeLaMare.Ameliorations));
            Assert.That(c.Position.Y, Is.EqualTo(420));
            Assert.That(c.Revision, Is.EqualTo(revision));
        }

        [Test]
        public void Onglet_et_defilement_sont_memorises_par_territoire_et_par_page()
        {
            var etat = Avec(10);
            var c = new ContexteDeLaMare();
            c.Ouvrir(etat, 0);
            c.Garder(0, 180);
            c.ChangerPage(PageDeLaMare.Ameliorations);
            c.Garder(0, 420);
            c.Selectionner(etat, "gour");
            Assert.That(c.Page, Is.EqualTo(PageDeLaMare.Tribus));
            c.Garder(0, 90);
            c.Selectionner(etat, "noue");
            Assert.That(c.Page, Is.EqualTo(PageDeLaMare.Ameliorations));
            Assert.That(c.Position.Y, Is.EqualTo(420));
            c.ChangerPage(PageDeLaMare.Tribus);
            Assert.That(c.Position.Y, Is.EqualTo(180));
            c.Selectionner(etat, "gour");
            Assert.That(c.Position.Y, Is.EqualTo(90));
        }

        [Test]
        public void Fermer_et_rouvrir_sur_le_territoire_observe_retrouve_son_contexte()
        {
            var etat = Avec(10);
            var c = new ContexteDeLaMare();
            c.Ouvrir(etat, 0, "gour", PageDeLaMare.Ameliorations);
            c.Garder(0, 240);
            c.Fermer();
            c.Ouvrir(etat, 0);
            Assert.That(c.Lieu, Is.EqualTo("noue"));
            c.Fermer();
            c.Ouvrir(etat, 7);
            Assert.That(c.Lieu, Is.EqualTo("gour"));
            Assert.That(c.Page, Is.EqualTo(PageDeLaMare.Ameliorations));
            Assert.That(c.Position.Y, Is.EqualTo(240));
        }

        [Test]
        public void Renaissance_et_import_revalident_la_selection_et_les_positions()
        {
            var c = new ContexteDeLaMare();
            c.Ouvrir(Avec(10), 8);
            c.Garder(0, 500);
            var revision = c.Revision;
            Assert.That(c.Revalider(Avec(1, 1), 8), Is.True);
            Assert.That(c.Lieu, Is.EqualTo("noue"));
            Assert.That(c.Position.Y, Is.EqualTo(0));
            Assert.That(c.Revision, Is.GreaterThan(revision));
            c.Ouvrir(Avec(10, 1), 8);
            Assert.That(c.Page, Is.EqualTo(PageDeLaMare.Tribus));
            Assert.That(c.Position.Y, Is.EqualTo(0));
        }

        [Test]
        public void Une_nouvelle_vie_au_refuge_reinitialise_la_position_meme_si_le_lieu_reste_accessible()
        {
            var c = new ContexteDeLaMare();
            c.Ouvrir(Avec(6), 0);
            c.ChangerPage(PageDeLaMare.Ameliorations);
            c.Garder(0, 380);
            c.Revalider(Avec(6, 1), 0);
            Assert.That(c.Lieu, Is.EqualTo("noue"));
            Assert.That(c.Page, Is.EqualTo(PageDeLaMare.Ameliorations));
            Assert.That(c.Position.Y, Is.EqualTo(0));
        }

        [Test]
        public void Les_commandes_suivent_l_onglet_et_l_acces_au_lieu()
        {
            // Une seule liste (2026-12-21) : tout lieu atteint s'achète, quel que soit le lieu choisi.
            var etat = Avec(10);
            var noue = Especes.Toutes.First(e => e.Assise == "noue");
            var gour = Especes.Toutes.First(e => e.Assise == "gour");
            var bonusNoue = RegistreDesBonus.DuLieu("noue").First();
            var bonusGour = RegistreDesBonus.DuLieu("gour").First();
            var c = new ContexteDeLaMare();
            c.Ouvrir(etat, 0);
            Assert.That(c.PeutViserTribu(etat, noue.Id), Is.True);
            Assert.That(c.PeutViserTribu(etat, gour.Id), Is.True);
            Assert.That(c.PeutViserTribu(Avec(1), gour.Id), Is.False, "une tribu pas atteinte ne s'achète pas");
            c.ChangerPage(PageDeLaMare.Ameliorations);
            Assert.That(c.PeutViserTribu(etat, gour.Id), Is.False);
            Assert.That(c.PeutViserBonus(etat, bonusNoue.Id), Is.True);
            Assert.That(c.PeutViserBonus(etat, bonusGour.Id), Is.True);
            Assert.That(c.PeutViserBonus(Avec(1, 1), bonusGour.Id), Is.False);
            c.Fermer();
            Assert.That(c.PeutViserBonus(etat, bonusGour.Id), Is.False);
        }

        [Test]
        public void Les_valeurs_non_finies_ne_cassent_pas_le_defilement()
        {
            var c = new ContexteDeLaMare();
            c.Ouvrir(Avec(1), null);
            c.Garder(double.NaN, double.PositiveInfinity);
            Assert.That(c.Position, Is.EqualTo(new PositionDeListe()));
            c.Garder(-10, -20);
            Assert.That(c.Position, Is.EqualTo(new PositionDeListe()));
        }
    }
}
