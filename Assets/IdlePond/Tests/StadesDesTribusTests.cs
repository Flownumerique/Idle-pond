using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Les stades visuels des tribus (option D, 16 décembre 2026) : la règle provisoire par niveau.
    public sealed class StadesDesTribusTests
    {
        [Test, Description("une tribu ralliée commence Sauvage et franchit un stade à chaque seuil")]
        public void Le_stade_suit_les_seuils_de_niveau()
        {
            Assert.That(StadesDesTribus.StadeDe(0), Is.EqualTo(StadesDesTribus.SAUVAGE));
            Assert.That(StadesDesTribus.StadeDe(1), Is.EqualTo(StadesDesTribus.SAUVAGE));
            Assert.That(StadesDesTribus.StadeDe(9), Is.EqualTo(StadesDesTribus.SAUVAGE));
            Assert.That(StadesDesTribus.StadeDe(10), Is.EqualTo(StadesDesTribus.EVEILLE));
            Assert.That(StadesDesTribus.StadeDe(24), Is.EqualTo(StadesDesTribus.EVEILLE));
            Assert.That(StadesDesTribus.StadeDe(25), Is.EqualTo(StadesDesTribus.ORGANISE));
            Assert.That(StadesDesTribus.StadeDe(50), Is.EqualTo(StadesDesTribus.CIVILISE));
            Assert.That(StadesDesTribus.StadeDe(270), Is.EqualTo(StadesDesTribus.CIVILISE), "pas de cinquième stade");
        }

        [Test, Description("les seuils provisoires sont des jalons du noyau : le dessin change quand le rendement double")]
        public void Les_seuils_sont_des_jalons_du_noyau()
        {
            var jalons = Constantes.SEUILS_DE_JALON.Select(j => j.Seuil).ToList();
            Assert.That(StadesDesTribus.SEUILS_DE_NIVEAU, Is.Ordered.Ascending);
            Assert.That(StadesDesTribus.SEUILS_DE_NIVEAU.All(jalons.Contains), Is.True);
            Assert.That(StadesDesTribus.SEUILS_DE_NIVEAU.Count, Is.EqualTo(StadesDesTribus.NOMBRE_DE_STADES - 1));
        }

        [Test, Description("une tribu sans planche de stades retenue reste dessinée au stade I")]
        public void Une_tribu_sans_stades_dessines_reste_sauvage()
        {
            Assert.That(StadesDesTribus.StadeDessine("vairon", 60), Is.EqualTo(StadesDesTribus.CIVILISE));
            Assert.That(StadesDesTribus.StadeDessine("archer", 60), Is.EqualTo(StadesDesTribus.SAUVAGE));
            Assert.That(StadesDesTribus.StadeDessine("salamandre", 60), Is.EqualTo(StadesDesTribus.SAUVAGE));
        }

        [Test, Description("les tribus dessinées existent, sans doublon")]
        public void Les_tribus_dessinees_existent()
        {
            var ids = Especes.Toutes.Select(e => e.Id).ToList();
            Assert.That(StadesDesTribus.TRIBUS_DESSINEES, Is.Unique);
            Assert.That(StadesDesTribus.TRIBUS_DESSINEES.All(ids.Contains), Is.True);
        }

        [Test, Description("la carte annonce le changement de dessin au seuil qui l'apporte, et seulement là")]
        public void Le_seuil_qui_change_le_stade_le_dit()
        {
            Assert.That(StadesDesTribus.ChangementAuSeuil("vairon", 3, 10), Is.EqualTo("s’éveille"));
            Assert.That(StadesDesTribus.ChangementAuSeuil("vairon", 12, 25), Is.EqualTo("s’organise"));
            Assert.That(StadesDesTribus.ChangementAuSeuil("vairon", 30, 50), Is.EqualTo("se civilise"));
            Assert.That(StadesDesTribus.ChangementAuSeuil("vairon", 60, 100), Is.Null, "après le IV, plus de stade");
            Assert.That(StadesDesTribus.ChangementAuSeuil("vairon", 3, 25), Is.Null, "pas le prochain seuil de stade");
            Assert.That(StadesDesTribus.ChangementAuSeuil("archer", 3, 10), Is.Null, "pas de promesse sans dessin");
            var ligne = string.Format(Textes.Ecran.SEUIL_ET_STADE, string.Format(Textes.Ecran.PROCHAIN_SEUIL, "2", 10), "s’éveille");
            Assert.That(ligne, Is.EqualTo("Production ×2 au niveau 10, et la tribu s’éveille"));
        }

        [Test]
        public void Chaque_stade_a_son_nom()
        {
            Assert.That(Enumerable.Range(0, StadesDesTribus.NOMBRE_DE_STADES).Select(StadesDesTribus.Nom),
                Is.EqualTo(new[] { "I · Sauvage", "II · Éveillé", "III · Organisé", "IV · Civilisé" }));
        }

        [Test, Description("la mue suit les seuils de stade des tribus dessinées")]
        public void La_mue_vient_aux_seuils_de_stade()
        {
            Assert.That(StadesDesTribus.EstUnSeuilDeStade("vairon", 10), Is.True);
            Assert.That(StadesDesTribus.EstUnSeuilDeStade("vairon", 50), Is.True);
            Assert.That(StadesDesTribus.EstUnSeuilDeStade("vairon", 100), Is.False, "un jalon sans stade");
            Assert.That(StadesDesTribus.EstUnSeuilDeStade("salamandre", 10), Is.False, "pas de mue sans dessin");
        }

        [Test, Description("la lueur passe du représentant au dernier, chacun à son tour, et s'éteint à la fin")]
        public void La_lueur_parcourt_la_troupe()
        {
            Assert.That(StadesDesTribus.LueurDeLaMue(0, 5, 0), Is.Zero);
            Assert.That(StadesDesTribus.LueurDeLaMue(0, 5, 1), Is.Zero);
            Assert.That(StadesDesTribus.LueurDeLaMue(0, 5, StadesDesTribus.PART_DE_LUEUR / 2), Is.EqualTo(1).Within(1e-9), "le représentant d'abord");
            Assert.That(StadesDesTribus.LueurDeLaMue(4, 5, StadesDesTribus.PART_DE_LUEUR / 2), Is.Zero, "le dernier attend");
            Assert.That(StadesDesTribus.LueurDeLaMue(4, 5, 1 - StadesDesTribus.PART_DE_LUEUR / 2), Is.EqualTo(1).Within(1e-9), "le dernier à la fin");
            Assert.That(StadesDesTribus.LueurDeLaMue(0, 1, 0.2), Is.EqualTo(1).Within(1e-9), "seul, il s'éclaire au milieu de sa part");
            for (var t = 0.0; t <= 1; t += 0.05)
                for (var rang = 0; rang < 6; rang++)
                    Assert.That(StadesDesTribus.LueurDeLaMue(rang, 6, t), Is.InRange(0.0, 1.0));
        }

        [Test, Description("dans la boucle des reliques, le niveau n'ouvre que le stade II ; le III et le IV se paient en savoir et restent")]
        public void Dans_la_boucle_le_III_et_le_IV_se_paient()
        {
            var avant = Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = false });
            Assert.That(StadesDesTribus.StadeDessine(avant, "vairon", 60), Is.EqualTo(StadesDesTribus.CIVILISE), "le jeu livré ne change pas");
            var e = Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true });
            Assert.That(StadesDesTribus.StadeDessine(e, "vairon", 9), Is.EqualTo(StadesDesTribus.SAUVAGE));
            Assert.That(StadesDesTribus.StadeDessine(e, "vairon", 60), Is.EqualTo(StadesDesTribus.EVEILLE));
            Assert.That(StadesDesTribus.EstUnSeuilDeStade(e, "vairon", 10), Is.True);
            Assert.That(StadesDesTribus.EstUnSeuilDeStade(e, "vairon", 25), Is.False);
            var trois = BoucleDesReliques.Avec(e, BoucleDesReliques.Acquis(e) with { Savoirs = new[] { "savoir-stade-3-vairon" } });
            Assert.That(StadesDesTribus.StadeDessine(trois, "vairon", 1), Is.EqualTo(StadesDesTribus.ORGANISE));
            Assert.That(StadesDesTribus.EstUnSeuilDeStade(trois, "vairon", 10), Is.False);
            var evenement = IdlePond.Jeu.Evenements.Entre(e, trois).Single();
            Assert.That(evenement, Is.EqualTo(new IdlePond.Jeu.EvenementDeJeu(IdlePond.Jeu.GenreDEvenement.TribuEvoluee, "vairon", 3)));
        }
    }
}
