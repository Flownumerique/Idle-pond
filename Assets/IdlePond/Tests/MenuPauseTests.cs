using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le menu pause et ses réglages (2026-12-01) : les nouveaux réglages font l'aller-retour
    /// et ont leurs défauts, l'économie d'énergie règle la cadence, Échap recule dans le bon
    /// ordre, et seuls les grands moments font vibrer.
    /// </summary>
    public class MenuPauseTests
    {
        /* ─── Les réglages ──────────────────────────────────────────────────────────── */

        [Test, Description("les nouveaux réglages ont leurs défauts")]
        public void Les_nouveaux_reglages_ont_leurs_defauts()
        {
            var d = Reglages.ParDefaut;
            Assert.That(d.Vibrations, Is.True);
            Assert.That(d.EcranAllume, Is.False, "la veille de l'écran reste au système tant qu'on n'a pas choisi");
            Assert.That(d.Raccourcis, Is.True);
            Assert.That(d.ConfirmerLaRenaissance, Is.True, "c'était le comportement d'avant");
            Assert.That(d.EconomieDEnergie, Is.False);
        }

        [Test, Description("les nouveaux réglages font l'aller-retour du fichier")]
        public void Les_nouveaux_reglages_font_l_aller_retour()
        {
            var r = Reglages.ParDefaut with
            {
                Vibrations = false, EcranAllume = true, Raccourcis = false, ConfirmerLaRenaissance = false, EconomieDEnergie = true,
                Indications = false, ObjectifReplie = true, ObjectifAffiche = true,
            };
            var relu = Reglages.Deserialiser(Reglages.Serialiser(r), out var lisible);
            Assert.That(lisible, Is.True);
            Assert.That(relu, Is.EqualTo(r));
        }

        [Test, Description("un fichier d'avant le menu pause garde ses réglages et prend les défauts des nouveaux")]
        public void Un_fichier_d_avant_garde_ses_reglages()
        {
            var relu = Reglages.Deserialiser("{\"version\":1,\"muet\":true,\"notation\":\"Ingenieur\"}", out var lisible);
            Assert.That(lisible, Is.True);
            Assert.That(relu.Muet, Is.True);
            Assert.That(relu.Notation, Is.EqualTo(Notation.Ingenieur));
            Assert.That(relu.Vibrations, Is.True);
            Assert.That(relu.ConfirmerLaRenaissance, Is.True);
            Assert.That(relu.EconomieDEnergie, Is.False);
            Assert.That(relu.Indications, Is.True, "les indications sont là par défaut");
            Assert.That(relu.ObjectifReplie, Is.False, "l'objectif est déplié par défaut");
            Assert.That(relu.ObjectifAffiche, Is.False, "l'objectif est masqué par défaut, même sur un fichier ancien");
            Assert.That(Reglages.ParDefaut.ObjectifAffiche, Is.False);
        }

        /* ─── L'énergie ─────────────────────────────────────────────────────────────── */

        [TestCase(LimiteDImages.Trente, 30)]
        [TestCase(LimiteDImages.Soixante, 60)]
        [TestCase(LimiteDImages.Illimitee, -1)]
        public void Sans_economie_la_cadence_est_celle_du_reglage(LimiteDImages limite, int attendue)
        {
            var r = Reglages.ParDefaut with { Images = limite };
            Assert.That(Energie.ImagesVisees(r, mobile: false, auRepos: false), Is.EqualTo(attendue));
            Assert.That(Energie.ImagesVisees(r, mobile: false, auRepos: true), Is.EqualTo(attendue), "sans économie, le repos ne change rien");
        }

        [Test, Description("sans choix, 30 images sur mobile et 60 sur PC")]
        public void Sans_choix_la_cadence_depend_du_support()
        {
            Assert.That(Energie.ImagesVisees(Reglages.ParDefaut, mobile: true, auRepos: false), Is.EqualTo(30));
            Assert.That(Energie.ImagesVisees(Reglages.ParDefaut, mobile: false, auRepos: false), Is.EqualTo(60));
        }

        [TestCase(LimiteDImages.Trente, false, 30)]
        [TestCase(LimiteDImages.Soixante, false, 30)]
        [TestCase(LimiteDImages.Illimitee, false, 30)]
        [TestCase(LimiteDImages.Trente, true, 15)]
        [TestCase(LimiteDImages.Illimitee, true, 15)]
        public void En_economie_30_au_plus_et_15_au_repos(LimiteDImages limite, bool auRepos, int attendue)
        {
            var r = Reglages.ParDefaut with { Images = limite, EconomieDEnergie = true };
            Assert.That(Energie.ImagesVisees(r, mobile: true, auRepos: auRepos), Is.EqualTo(attendue));
        }

        [Test, Description("le repos vient après vingt secondes sans geste, et part au premier")]
        public void Le_repos_vient_sans_geste_et_part_au_premier()
        {
            var energie = new Energie();
            Assert.That(energie.AuRepos, Is.False);
            for (var i = 0; i < 19; i++) energie.Avancer(1, geste: false);
            Assert.That(energie.AuRepos, Is.False);
            energie.Avancer(1, geste: false);
            Assert.That(energie.AuRepos, Is.True);
            energie.Avancer(0.016, geste: true);
            Assert.That(energie.AuRepos, Is.False);
            energie.Avancer(double.NaN, geste: false);
            Assert.That(energie.AuRepos, Is.False, "un temps illisible ne compte pas");
        }

        /* ─── Échap et les raccourcis ───────────────────────────────────────────────── */

        [Test, Description("Échap recule d'un cran : le tiroir, puis la pause ; sinon il l'ouvre")]
        public void Echap_recule_d_un_cran()
        {
            Assert.That(Raccourcis.Echap(false, false, false, false), Is.EqualTo(Recul.OuvrirLaPause));
            Assert.That(Raccourcis.Echap(false, true, false, false), Is.EqualTo(Recul.FermerLaPause));
            Assert.That(Raccourcis.Echap(false, false, true, false), Is.EqualTo(Recul.FermerLeTiroir));
            // Revue #66 : dans une page d'un tiroir, Échap remonte d'abord d'une page.
            Assert.That(Raccourcis.Echap(false, false, true, false, sousPage: true), Is.EqualTo(Recul.RemonterDansLeTiroir));
            Assert.That(Raccourcis.Echap(false, false, true, true, sousPage: true), Is.EqualTo(Recul.RemonterDansLeTiroir));
            Assert.That(Raccourcis.Echap(false, false, false, false, sousPage: true), Is.EqualTo(Recul.OuvrirLaPause));
            Assert.That(Raccourcis.Echap(false, true, true, true), Is.EqualTo(Recul.RevenirALaPause));
            Assert.That(Raccourcis.Echap(true, false, false, false), Is.EqualTo(Recul.Rien), "l'accueil n'a pas d'avant");
            Assert.That(Raccourcis.Echap(true, false, true, false), Is.EqualTo(Recul.FermerLeTiroir), "les réglages ouverts sur l'accueil se ferment");
        }

        [Test, Description("les touches ne jouent que dans la mare, et seulement si le joueur le veut")]
        public void Les_touches_ne_jouent_que_dans_la_mare()
        {
            var r = Reglages.ParDefaut;
            Assert.That(Raccourcis.Permis(r, false, false), Is.True);
            Assert.That(Raccourcis.Permis(r, true, false), Is.False);
            Assert.That(Raccourcis.Permis(r, false, true), Is.False);
            Assert.That(Raccourcis.Permis(r with { Raccourcis = false }, false, false), Is.False);
        }

        [Test, Description("Entrée continue depuis l'accueil, pas sous les réglages ni dans la mare")]
        public void Entree_continue_depuis_l_accueil()
        {
            var r = Reglages.ParDefaut;
            Assert.That(Raccourcis.ContinuerPermis(r, accueilOuvert: true, tiroirOuvert: false), Is.True);
            Assert.That(Raccourcis.ContinuerPermis(r, accueilOuvert: true, tiroirOuvert: true), Is.False);
            Assert.That(Raccourcis.ContinuerPermis(r, accueilOuvert: false, tiroirOuvert: false), Is.False);
            Assert.That(Raccourcis.ContinuerPermis(r with { Raccourcis = false }, true, false), Is.False);
        }

        [Test, Description("chaque geste a une touche, et deux gestes n'en partagent pas")]
        public void Chaque_geste_a_sa_touche()
        {
            Assert.That(Raccourcis.Tous.Select(t => t.Geste), Is.EquivalentTo(System.Enum.GetValues(typeof(Geste))));
            Assert.That(Raccourcis.Tous.Select(t => t.Touche), Is.Unique);
            Assert.That(Raccourcis.Tous.All(t => !string.IsNullOrEmpty(t.Libelle)), Is.True);
        }

        /* ─── Les vibrations ────────────────────────────────────────────────────────── */

        [Test, Description("seuls les grands moments vibrent ; un palier ordinaire non")]
        public void Seuls_les_grands_moments_vibrent()
        {
            var percee = Enumerable.Range(1, Constantes.NOMBRE_DE_PALIERS - 1).First(Economie.EstUnePercee);
            Assert.That(Vibrations.DureeMs(new EvenementDeJeu(GenreDEvenement.CreuxOuvert, null, percee)), Is.EqualTo(Vibrations.PERCEE_MS));
            Assert.That(Vibrations.DureeMs(new EvenementDeJeu(GenreDEvenement.CreuxOuvert, null, percee - 1)), Is.EqualTo(0));
            Assert.That(Vibrations.DureeMs(new EvenementDeJeu(GenreDEvenement.SuccesObtenu, "x")), Is.EqualTo(0));
            Assert.That(Vibrations.DureeMs(new EvenementDeJeu(GenreDEvenement.Renaissance)), Is.EqualTo(Vibrations.RENAISSANCE_MS));
        }

        [Test, Description("un lot vibre une fois, de sa durée la plus longue")]
        public void Un_lot_vibre_de_sa_duree_la_plus_longue()
        {
            var lot = new[]
            {
                new EvenementDeJeu(GenreDEvenement.SeuilFranchi, "a"),
                new EvenementDeJeu(GenreDEvenement.EspeceConvaincue, "b"),
                new EvenementDeJeu(GenreDEvenement.CransMontes, "a", 3),
            };
            Assert.That(Vibrations.DuLot(lot), Is.EqualTo(Vibrations.RALLIEMENT_MS));
            Assert.That(Vibrations.DuLot(new EvenementDeJeu[0]), Is.EqualTo(0));
        }
    }
}
