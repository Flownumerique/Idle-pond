using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// #141, validé le 2026-12-14 : une tribu partie en expédition n'est plus dans la mare. Son
    /// creux reste le sien, vide ; elle ne réagit à rien ; son départ et son retour se voient une
    /// fois ; la relique ne se montre que si elle a vraiment été trouvée.
    /// </summary>
    public class TribuEnVoyageTests
    {
        static string Gour => Assises.Toutes[1].Id;
        static EtatJeu AQuai() => EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer());
        static EtatJeu EnVoyage() => Reducteur.PartirEnExpedition(AQuai(), "epinoche", Gour);

        [Test]
        public void Le_depart_et_le_retour_sont_des_evenements()
        {
            var quai = AQuai();
            var partie = EnVoyage();
            Assert.That(partie.Cycle.Expedition, Is.Not.Null);
            var depart = Evenements.Entre(quai, partie);
            Assert.That(depart.Any(e => e.Genre == GenreDEvenement.ExpeditionPartie && e.Sujet == "epinoche"), Is.True);

            var revenue = partie with { Cycle = partie.Cycle with { Expedition = null } };
            var retour = Evenements.Entre(partie, revenue).Single(e => e.Genre == GenreDEvenement.ExpeditionRevenue);
            Assert.That(retour.Sujet, Is.EqualTo("epinoche"));
            Assert.That(retour.Valeur, Is.EqualTo(0), "sans relique");

            var relique = Reliques.DuLieu(Gour).First().Id;
            var avecRelique = revenue with { Cycle = revenue.Cycle with { Reliques = revenue.Cycle.Reliques.Append(relique).ToList() } };
            Assert.That(Evenements.Entre(partie, avecRelique).Single(e => e.Genre == GenreDEvenement.ExpeditionRevenue).Valeur, Is.EqualTo(1));

            Assert.That(Evenements.Entre(partie, partie with { TempsJeuSecondes = partie.TempsJeuSecondes }).Any(
                e => e.Genre == GenreDEvenement.ExpeditionPartie || e.Genre == GenreDEvenement.ExpeditionRevenue), Is.False,
                "un voyage qui continue ne se rejoue pas");
        }

        [Test]
        public void La_vue_garde_le_creux_mais_le_dit_vide()
        {
            var quai = VueDeScene.Depuis(AQuai());
            var voyage = VueDeScene.Depuis(EnVoyage());
            var creux = voyage.Paliers.Single(p => p.Espece?.Id == "epinoche");
            Assert.That(creux.EnVoyage, Is.True);
            Assert.That(voyage.Paliers.Where(p => p.Espece != null && p.Espece.Id != "epinoche").All(p => !p.EnVoyage), Is.True);
            Assert.That(quai.Paliers.All(p => !p.EnVoyage), Is.True);
            Assert.That(voyage.Clef, Is.Not.EqualTo(quai.Clef), "la scène se redessine au départ");
        }

        [Test]
        public void Le_depart_et_le_retour_se_jouent_une_fois_sauf_en_mouvement_reduit()
        {
            var reactions = new ReactionsDesTribus();
            reactions.Recevoir(new[] { new EvenementDeJeu(GenreDEvenement.ExpeditionPartie, "epinoche") }, 10, new string[0]);
            Assert.That(reactions.DepartDe("epinoche", 10.5), Is.Not.Null);
            Assert.That(reactions.DepartDe("epinoche", 10 + Tribus.DUREE_DU_DEPART), Is.Null);
            reactions.Recevoir(new[] { new EvenementDeJeu(GenreDEvenement.ExpeditionRevenue, "epinoche") }, 20, new string[0]);
            Assert.That(reactions.RetourDe("epinoche", 20.5), Is.Not.Null);
            Assert.That(reactions.RetourDe("vairon", 20.5), Is.Null);

            var reduites = new ReactionsDesTribus { MouvementReduit = () => true };
            reduites.Recevoir(new[]
            {
                new EvenementDeJeu(GenreDEvenement.ExpeditionPartie, "epinoche"),
                new EvenementDeJeu(GenreDEvenement.ExpeditionRevenue, "loche"),
            }, 10, new string[0]);
            Assert.That(reduites.EnCours, Is.Empty);
        }

        [Test, Description("absente, elle ne fait pas d'éclat ni de fil : seules les présentes réagissent")]
        public void Absente_elle_ne_reagit_a_rien()
        {
            var reactions = new ReactionsDesTribus();
            reactions.Recevoir(new[]
            {
                new EvenementDeJeu(GenreDEvenement.SeuilFranchi, Tribus.VAIRON, 25),
                new EvenementDeJeu(GenreDEvenement.EspeceConvaincue, Tribus.LOCHE, 1),
            }, 10, new[] { Tribus.VAIRON, Tribus.LOCHE });
            Assert.That(reactions.EnCours.Any(r => r.Genre == GenreDeReaction.FilDeMana || r.Genre == GenreDeReaction.Mirage), Is.False,
                "lamproie et ombre absentes : ni fil, ni mirage");
        }

        [Test]
        public void La_troupe_part_en_accelerant_et_revient_groupee()
        {
            Assert.That(Tribus.DecalageDeDepart(0, 50), Is.EqualTo(0));
            Assert.That(Tribus.DecalageDeDepart(1, 50), Is.EqualTo(-50));
            Assert.That(Tribus.DecalageDeDepart(0.5, 50), Is.GreaterThan(-25), "lente au début");
            Assert.That(Tribus.AvancementDansLaTroupe(0, 3), Is.EqualTo(0));
            Assert.That(Tribus.AvancementDansLaTroupe(1, 3), Is.EqualTo(1));
            Assert.That(Tribus.AvancementDansLaTroupe(1, 40), Is.EqualTo(1), "même le dernier arrive");
            Assert.That(Tribus.AvancementDansLaTroupe(0.4, 4), Is.LessThan(Tribus.AvancementDansLaTroupe(0.4, 0)), "les suivants après le premier");
        }

        [Test]
        public void Le_retour_scintille_une_fois_la_troupe_en_place_et_la_relique_seulement_trouvee()
        {
            var sans = new EvenementDeJeu(GenreDEvenement.ExpeditionRevenue, "epinoche", 0);
            var avec = new EvenementDeJeu(GenreDEvenement.ExpeditionRevenue, "epinoche", 1);
            var etincelles = Gerbes.De(sans, 10, 8, null);
            Assert.That(etincelles.Genre, Is.EqualTo(GenreDeGerbe.RetourDExpedition));
            Assert.That(etincelles.Debut, Is.GreaterThan(10), "après l'arrivée du banc");
            Assert.That(Gerbes.DeLaRelique(sans, 10), Is.Null, "pas de relique inventée");
            var relique = Gerbes.DeLaRelique(avec, 10);
            Assert.That(relique.Genre, Is.EqualTo(GenreDeGerbe.Relique));
            Assert.That(relique.Origine, Is.EqualTo(etincelles.Origine));
            // La breloque est entière au début, avec son éclat.
            var debut = Gerbes.Points(relique, relique.Debut + 0.01);
            Assert.That(debut.Count, Is.EqualTo(Gerbes.FORME_DE_LA_BRELOQUE.Length + 4));

            Assert.That(Gerbes.De(sans, 10, 8, null, mouvementReduit: true).Genre, Is.EqualTo(GenreDeGerbe.RetourFixe));
            var fixe = Gerbes.DeLaRelique(avec, 10, mouvementReduit: true);
            Assert.That(fixe.Genre, Is.EqualTo(GenreDeGerbe.ReliqueFixe));
            Assert.That(Gerbes.Points(fixe, 10.1), Is.EqualTo(Gerbes.Points(fixe, 1.0 + 10.1 - 1.0)));
            Assert.That(Gerbes.Points(fixe, 10.1).Select(p => p.Y).Distinct().Count(), Is.GreaterThan(1), "une forme, pas un point");
        }
    }
}
