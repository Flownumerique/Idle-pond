using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// #77 : le cortège du premier retour à La Noue, de la berge à l'arche du refuge.
    public class CortegeTests
    {
        [Test, Description("le chemin part de la berge et finit au seuil de l'arche, en descendant")]
        public void Le_chemin_va_de_la_berge_a_l_arche()
        {
            var (x0, y0) = Cortege.Point(0);
            var (x1, y1) = Cortege.Point(1);
            Assert.That((x0, y0), Is.EqualTo(((double)Cortege.Depart.X, (double)Cortege.Depart.Y)));
            Assert.That((x1, y1), Is.EqualTo(((double)Cortege.Arrivee.X, (double)Cortege.Arrivee.Y)));
            var precedent = y0;
            for (var i = 1; i <= 20; i++)
            {
                var (_, y) = Cortege.Point(i / 20.0);
                Assert.That(y, Is.LessThanOrEqualTo(precedent + 1e-9), "il ne remonte jamais");
                precedent = y;
            }
        }

        [Test, Description("le représentant ouvre la marche ; chacun disparaît sous l'arche ; puis plus rien")]
        public void La_file_descend_puis_passe_sous_l_arche()
        {
            var c = new Cortege(10, false);
            var tete = c.Position(0, 12);
            var suivant = c.Position(1, 12);
            Assert.That(tete, Is.Not.Null);
            Assert.That(suivant, Is.Not.Null);
            Assert.That(tete.Value.Milieu.Y, Is.LessThan(suivant.Value.Milieu.Y), "la tête est plus bas que celui qui la suit");
            Assert.That(c.Position(0, 10 + Cortege.DUREE_DU_TRAJET_S + 0.01), Is.Null, "passé sous l'arche");
            Assert.That(c.Position(Cortege.DANS_LA_FILE - 1, 10 + Cortege.DUREE_DU_TRAJET_S + 0.01), Is.Not.Null, "le dernier est encore en route");
            Assert.That(c.EstFini(c.Fin), Is.True);
            Assert.That(c.Position(Cortege.DANS_LA_FILE, 12), Is.Null, "hors de la file");
            Assert.That(c.Position(0, 9), Is.EqualTo(c.Position(0, 10)), "avant le départ, on attend sur la berge");
        }

        [Test, Description("mouvement réduit : la file est posée le long du chemin, immobile, puis s'efface")]
        public void En_mouvement_reduit_la_file_est_posee_le_long_du_chemin()
        {
            var c = new Cortege(10, true);
            for (var rang = 0; rang < Cortege.DANS_LA_FILE; rang++)
            {
                Assert.That(c.Position(rang, 11), Is.EqualTo(c.Position(rang, 16)), "personne ne bouge");
                if (rang > 0) Assert.That(c.Position(rang, 11).Value.Milieu.Y, Is.GreaterThan(c.Position(rang - 1, 11).Value.Milieu.Y), "la tête près de l'arche, la queue vers la berge");
            }
            Assert.That(c.Fin, Is.EqualTo(10 + Cortege.DUREE_IMMOBILE_S));
            Assert.That(c.Position(0, c.Fin), Is.Null);
        }
    }
}
