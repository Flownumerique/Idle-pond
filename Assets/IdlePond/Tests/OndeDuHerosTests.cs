using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// #59, cinquième passe : l'onde du toucher dit ce que le héros a acquis — sa taille, sa
    /// dernière marque, son éveil —, sans rien rapporter de plus.
    /// </summary>
    public class OndeDuHerosTests
    {
        static readonly Pixel ICI = new Pixel(200, -100);

        static double Etendue(Gerbe g, double t) =>
            Gerbes.Points(g, g.Debut + t).Max(p => System.Math.Abs(p.X - ICI.X));

        [Test]
        public void Nue_elle_reste_l_onde_d_avant()
        {
            var avant = new Gerbe(GenreDeGerbe.Onde, ICI, 10);
            var nue = new Gerbe(GenreDeGerbe.Onde, ICI, 10, OndeDuHeros.NUE);
            Assert.That(Gerbes.Points(nue, 10.2), Is.EqualTo(Gerbes.Points(avant, 10.2)));
            Assert.That(Gerbes.CouleursDe(nue), Is.EqualTo(Gerbes.CouleursDe(GenreDeGerbe.Onde)));
        }

        [Test]
        public void Plus_grand_son_anneau_part_plus_large()
        {
            var petit = new Gerbe(GenreDeGerbe.Onde, ICI, 10, new OndeDuHeros(0, null, 0));
            var grand = new Gerbe(GenreDeGerbe.Onde, ICI, 10, new OndeDuHeros(3, null, 0));
            Assert.That(Etendue(grand, 0.05), Is.GreaterThan(Etendue(petit, 0.05)));
            Assert.That(Etendue(grand, 0.3), Is.GreaterThan(Etendue(petit, 0.3)));
        }

        [Test]
        public void Marque_il_prend_la_couleur_de_sa_derniere_marque()
        {
            var heros = new VueDuHeros(1, 0, new[] { "noue", "gour" });
            var onde = OndeDuHeros.De(heros);
            Assert.That(onde.Marque, Is.EqualTo(RegistreDArt.MarqueDe("gour").Couleurs[0]));
            var gerbe = new Gerbe(GenreDeGerbe.Onde, ICI, 10, onde);
            var couleurs = Gerbes.CouleursDe(gerbe);
            Assert.That(couleurs, Does.Contain(onde.Marque.Value));
            Assert.That(Gerbes.Points(gerbe, 10.05).Select(p => couleurs[p.Couleur]), Does.Contain(onde.Marque.Value), "l'anneau la porte");
            Assert.That(OndeDuHeros.De(new VueDuHeros(1, 0, new string[0])).Marque, Is.Null, "sans marque, l'eau claire seule");
        }

        [Test]
        public void Eveille_un_point_de_lumiere_par_degre_qui_monte()
        {
            var heros = new VueDuHeros(1, 0, new string[0], Renaissances: 6);
            var onde = OndeDuHeros.De(heros);
            Assert.That(onde.Eveil, Is.EqualTo(3));
            var gerbe = new Gerbe(GenreDeGerbe.Onde, ICI, 10, onde);
            var couleurs = Gerbes.CouleursDe(gerbe);
            var debut = Gerbes.Points(gerbe, 10.05);
            Assert.That(debut.Count, Is.EqualTo(Gerbes.NombreDe(GenreDeGerbe.Onde) + 3));
            var lumieres = debut.Where(p => couleurs[p.Couleur] == Gerbes.LUMIERE_D_EVEIL).ToList();
            Assert.That(lumieres, Has.Count.EqualTo(3), "l'anneau ne prend pas la lumière d'éveil");
            var plusTard = Gerbes.Points(gerbe, 10.3).Where(p => couleurs[p.Couleur] == Gerbes.LUMIERE_D_EVEIL).ToList();
            Assert.That(plusTard.Average(p => p.Y), Is.GreaterThan(lumieres.Average(p => p.Y)), "ils montent");
            Assert.That(Gerbes.Points(gerbe, 10 + Gerbes.DureeDe(GenreDeGerbe.Onde)), Is.Empty, "puis tout s'éteint");
        }

        [Test, Description("#63 : Prendre plus fort élargit l'onde aux rangs 1, 4, 7, 10, un second cercle dès 4, deux étincelles par palier")]
        public void Prendre_plus_fort_elargit_l_onde()
        {
            var e = Reducteur.EtatInitial(1);
            VueDuCorps CorpsAuRang(int rang) => CorpsDeLAlevin.De(e with
            {
                Permanent = e.Permanent with
                {
                    AmeliorationsDeRenaissance = new Dictionary<string, int> { [AmeliorationsDeRenaissance.TOUCHER_ID] = rang },
                },
            });
            Assert.That(new[] { 0, 1, 3, 4, 7, 10 }.Select(r => CorpsAuRang(r).Force), Is.EqualTo(new[] { 0, 1, 1, 2, 3, 4 }));
            Assert.That(CorpsAuRang(4).Clef, Is.Not.EqualTo(CorpsAuRang(1).Clef), "la scène relit l'onde après l'achat");

            var faible = new Gerbe(GenreDeGerbe.Onde, ICI, 10, new OndeDuHeros(0, null, 0, 1));
            var fort = new Gerbe(GenreDeGerbe.Onde, ICI, 10, new OndeDuHeros(0, null, 0, 2));
            Assert.That(Etendue(fort, 0.05), Is.GreaterThan(Etendue(faible, 0.05)));
            var n = Gerbes.NombreDe(GenreDeGerbe.Onde);
            Assert.That(Gerbes.Points(faible, 10.05), Has.Count.EqualTo(n + 2), "palier 1 : l'anneau et deux étincelles");
            Assert.That(Gerbes.Points(fort, 10.05), Has.Count.EqualTo(n + n + 4), "palier 2 : un second cercle et quatre étincelles");
            var couleurs = Gerbes.CouleursDe(fort);
            Assert.That(Gerbes.Points(fort, 10.05).Count(p => couleurs[p.Couleur] == Gerbes.ETINCELLE_DE_FORCE), Is.EqualTo(4));
            Assert.That(Gerbes.Points(fort, 10 + Gerbes.DureeDe(GenreDeGerbe.Onde)), Is.Empty);
        }

        [Test]
        public void En_mouvement_reduit_ni_lumiere_qui_monte()
        {
            var heros = new VueDuHeros(1, 2, new[] { "aven" }, Renaissances: 10);
            var reduite = OndeDuHeros.De(heros, mouvementReduit: true);
            Assert.That(reduite.Eveil, Is.EqualTo(0));
            Assert.That(reduite.Stade, Is.EqualTo(2));
            Assert.That(reduite.Marque, Is.Not.Null);
        }
    }
}
