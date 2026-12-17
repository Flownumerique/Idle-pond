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
            Assert.That(StadesDesTribus.SEUILS_DE_NIVEAU, Has.Count.EqualTo(StadesDesTribus.NOMBRE_DE_STADES - 1));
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
    }
}
