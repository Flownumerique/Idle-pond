using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ce que le jeu fait entendre (spec du 2026-11-29) : quel effet pour quel événement, la
    /// hauteur du toucher, et le plafond qui empêche une rafale de crépiter.
    /// </summary>
    public class SonsTests
    {
        static Effet? De(GenreDEvenement genre, double valeur = 0, string sujet = null) =>
            Sons.EffetDe(new EvenementDeJeu(genre, sujet, valeur));

        [Test, Description("chaque événement sonore a son effet, les autres se taisent")]
        public void Les_correspondances()
        {
            Assert.That(De(GenreDEvenement.CreuxOuvert, 2), Is.EqualTo(Effet.Roche));
            Assert.That(De(GenreDEvenement.CreuxOuvert, 6), Is.EqualTo(Effet.Percee), "le premier palier du Gour");
            Assert.That(De(GenreDEvenement.SeuilFranchi, 10, "vairon"), Is.EqualTo(Effet.Seuil));
            Assert.That(De(GenreDEvenement.EspeceConvaincue, 0, "vairon"), Is.EqualTo(Effet.Ralliement));
            Assert.That(De(GenreDEvenement.EauTroublee), Is.EqualTo(Effet.Trouble));
            Assert.That(De(GenreDEvenement.Renaissance, 1), Is.EqualTo(Effet.Renaissance));
            Assert.That(De(GenreDEvenement.SuccesObtenu, 0, "x"), Is.Null);
            Assert.That(De(GenreDEvenement.BonusAchete, 1, "x"), Is.Null);
        }

        [Test, Description("#136 : les achats sonnent « achat », les découvertes « important », jamais en double ni en automatique")]
        public void Les_sons_d_interface_des_evenements()
        {
            Effet? I(GenreDEvenement g, double v = 0, string s = null, bool auto = false) =>
                Sons.EffetDInterface(new EvenementDeJeu(g, s, v, auto));
            Assert.That(I(GenreDEvenement.CransMontes, 3, "vairon"), Is.EqualTo(Effet.Achat));
            Assert.That(I(GenreDEvenement.BonusAchete, 1, "x"), Is.EqualTo(Effet.Achat));
            Assert.That(I(GenreDEvenement.AmeliorationAchetee, 1, "x"), Is.EqualTo(Effet.Achat));
            Assert.That(I(GenreDEvenement.TechniqueApprise, 0, "x"), Is.EqualTo(Effet.Important));
            Assert.That(I(GenreDEvenement.AmenagementRealise, 0, "x"), Is.EqualTo(Effet.Important));
            Assert.That(I(GenreDEvenement.CransMontes, 3, "vairon", auto: true), Is.Null, "la main sûre ne cliquette pas");
            foreach (GenreDEvenement g in System.Enum.GetValues(typeof(GenreDEvenement)))
            {
                var e = new EvenementDeJeu(g, "vairon", 10);
                if (Sons.EffetDe(e) != null) Assert.That(Sons.EffetDInterface(e), Is.Null, g + " a déjà son son de jeu");
                var dInterface = Sons.EffetDInterface(e);
                if (dInterface != null) Assert.That(Sons.EstDInterface(dInterface.Value), Is.True, g.ToString());
            }
        }

        [Test, Description("#136 : ouvrir, fermer, passer d'un tiroir à l'autre")]
        public void Les_sons_des_tiroirs()
        {
            Assert.That(Sons.EffetDuTiroir(false, true, false), Is.EqualTo(Effet.Ouverture));
            Assert.That(Sons.EffetDuTiroir(true, false, false), Is.EqualTo(Effet.Fermeture));
            Assert.That(Sons.EffetDuTiroir(true, true, false), Is.EqualTo(Effet.Selection));
            Assert.That(Sons.EffetDuTiroir(true, true, true), Is.Null);
            Assert.That(Sons.EffetDuTiroir(false, false, true), Is.Null);
        }

        [Test, Description("#136 : une rafale d'achats baisse jusqu'au plancher, une pause rend le volume")]
        public void Une_rafale_d_interface_ne_fatigue_pas()
        {
            var r = new RafaleDInterface();
            Assert.That(r.Volume(0.0), Is.EqualTo(1f));
            Assert.That(r.Volume(0.01), Is.EqualTo(0f), "trop rapproché : rien");
            var volumes = Enumerable.Range(1, 12).Select(i => r.Volume(i * 0.2)).ToList();
            for (var i = 1; i < volumes.Count; i++) Assert.That(volumes[i], Is.LessThanOrEqualTo(volumes[i - 1]));
            Assert.That(volumes.Last(), Is.EqualTo(RafaleDInterface.PLANCHER).Within(1e-6));
            Assert.That(r.Volume(10.0), Is.EqualTo(1f), "après une pause, le volume entier");
        }

        [Test, Description("le nom d'un effet est celui de son fichier")]
        public void Les_noms()
        {
            Assert.That(Sons.Nom(Effet.Toucher), Is.EqualTo("toucher"));
            Assert.That(Sons.Nom(Effet.Percee), Is.EqualTo("percee"));
            Assert.That(Sons.AmbianceDe("gour"), Is.EqualTo("ambiance-gour"));
            foreach (Effet e in System.Enum.GetValues(typeof(Effet)))
                Assert.That(IdlePond.Editeur.SonsProvisoires.NOMS, Does.Contain(Sons.Nom(e)));
        }

        [Test, Description("le toucher varie de ± 2 demi-tons, toujours pareil pour un même rang")]
        public void La_hauteur_du_toucher()
        {
            var hauteurs = Enumerable.Range(0, 100).Select(Sons.HauteurDuToucher).ToList();
            foreach (var h in hauteurs) Assert.That(h, Is.InRange(0.8908f, 1.1225f));
            Assert.That(hauteurs.Distinct().Count(), Is.GreaterThan(10));
            Assert.That(Sons.HauteurDuToucher(7), Is.EqualTo(Sons.HauteurDuToucher(7)));
        }

        [Test, Description("trente creux d'un coup : un seul son de roche")]
        public void Une_rafale_ne_joue_qu_une_fois()
        {
            var l = new Limiteur();
            Assert.That(Enumerable.Range(0, 30).Count(_ => l.Autoriser(Effet.Roche, 5.0)), Is.EqualTo(1));
        }

        [Test, Description("deux effets différents au même instant jouent tous deux")]
        public void Deux_effets_differents_ne_se_genent_pas()
        {
            var l = new Limiteur();
            Assert.That(l.Autoriser(Effet.Roche, 1.0), Is.True);
            Assert.That(l.Autoriser(Effet.Seuil, 1.0), Is.True);
        }

        [Test, Description("le même effet rejoue passé l'écart")]
        public void Le_meme_effet_rejoue_passe_l_ecart()
        {
            var l = new Limiteur();
            Assert.That(l.Autoriser(Effet.Roche, 0.0), Is.True);
            Assert.That(l.Autoriser(Effet.Roche, 0.05), Is.False);
            Assert.That(l.Autoriser(Effet.Roche, 0.1), Is.True);
        }

        [Test, Description("une voix libre d'abord : un toucher ne coupe pas une cloche qui sonne")]
        public void Une_voix_libre_d_abord()
        {
            Assert.That(Sons.VoixAPrendre(new[] { true, false, true, true }, new[] { 0, 1, 2, 3 }), Is.EqualTo(1));
        }

        [Test, Description("toutes occupées : la plus ancienne")]
        public void Toutes_occupees_la_plus_ancienne()
        {
            Assert.That(Sons.VoixAPrendre(new[] { true, true, true, true }, new[] { 2, 0, 3, 1 }), Is.EqualTo(2));
        }

        [Test, Description("le nouveau lieu prend l'ambiance la plus discrète")]
        public void Le_nouveau_lieu_prend_la_plus_discrete()
        {
            Assert.That(Sons.LaPlusDiscrete(0.6f, 0f), Is.EqualTo(1));
            Assert.That(Sons.LaPlusDiscrete(0.1f, 0.5f), Is.EqualTo(0));
        }
    }
}
