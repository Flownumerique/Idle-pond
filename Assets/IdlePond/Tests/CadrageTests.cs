using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le rendu pixel (spec DA §2) : un facteur entier, une texture qui tient dans #scene, et
    /// une caméra qui garde visible la bande du héros.
    public class CadrageTests
    {
        [Test, Description("k est l'entier le plus proche de largeur / 360, et la texture tient dans le cadre")]
        public void Le_facteur_est_entier_et_la_texture_tient()
        {
            Assert.That(Cadrage.Dimensions(1080, 768), Is.EqualTo(new DimensionsDuRendu(3, 360, 256)));
            Assert.That(Cadrage.Dimensions(1600, 430), Is.EqualTo(new DimensionsDuRendu(4, 400, 107)));
            Assert.That(Cadrage.Dimensions(360, 170), Is.EqualTo(new DimensionsDuRendu(1, 360, 170)));
            // Ticket #34 : en portrait, on se rapproche (144 px de large au moins).
            Assert.That(Cadrage.Dimensions(1440, 3120), Is.EqualTo(new DimensionsDuRendu(10, 144, 312, true)), "un téléphone de 1440 px de large");
        }

        [Test, Description("un cadre étroit garde k = 1 ; un cadre vide ne rend rien, sans erreur")]
        public void Un_cadre_etroit_ou_vide()
        {
            Assert.That(Cadrage.Dimensions(100, 50), Is.EqualTo(new DimensionsDuRendu(1, 100, 50)));
            Assert.That(Cadrage.Dimensions(0, 300), Is.Null);
            Assert.That(Cadrage.Dimensions(300, 0), Is.Null);
            Assert.That(Cadrage.Dimensions(-4, -4), Is.Null);
        }

        [Test, Description("tout tient : la coupe s'accroche en haut ; sinon le bas de la coupe reste en bas du cadre")]
        public void La_camera_garde_la_bande_du_heros()
        {
            var portrait = new DimensionsDuRendu(3, 360, 256);
            Assert.That(Cadrage.Cadrer(portrait, 2), Is.EqualTo(new ChampDeCamera(0, 0, 360, 256)));
            var six = Cadrage.Cadrer(portrait, 6);
            Assert.That(six, Is.EqualTo(new ChampDeCamera(0, 256 - 504, 360, 256)));
            Assert.That(six.Bas, Is.EqualTo(-504));
            // Un cadre plus étroit que la largeur visée reste centré sur elle.
            Assert.That(Cadrage.Cadrer(new DimensionsDuRendu(5, 216, 153), 1).Gauche, Is.EqualTo(72));
        }

        [Test, Description("la roche sous l'eau : la coupe part de la surface tant que l'eau creusée tient dans le cadre")]
        public void La_roche_remplit_le_dessous_sans_cacher_l_eau_creusee()
        {
            var portrait = new DimensionsDuRendu(3, 360, 256);
            // Une bande d'eau, cinq de roche : 504 px, plus que le cadre ; l'eau tient, on part du haut.
            Assert.That(Cadrage.Cadrer(portrait, 1, 6), Is.EqualTo(new ChampDeCamera(0, 0, 360, 256)));
            // Quatre bandes d'eau (336 px) ne tiennent plus : sous le bas de l'eau creusée, une
            // rive de roche d'une demi-bande, pour voir ce qui vient.
            Assert.That(Cadrage.Cadrer(portrait, 4, 6), Is.EqualTo(new ChampDeCamera(0, 256 - 336 - Cadrage.RIVE_DE_ROCHE, 360, 256)));
            // Sans roche, le cadrage d'avant.
            Assert.That(Cadrage.Cadrer(portrait, 6, 6), Is.EqualTo(Cadrage.Cadrer(portrait, 6)));
        }

        [Test, Description("voir venir (2026-11-25) : la Noue au complet laisse voir la roche du Gour, sans couper la bande du héros")]
        public void La_rive_montre_le_lieu_suivant_sans_couper_le_heros()
        {
            Assert.That(Cadrage.RIVE_DE_ROCHE, Is.EqualTo(Gabarits.HAUTEUR_DE_BANDE / 2));
            var portrait = new DimensionsDuRendu(3, 360, 256);
            // Six bandes d'eau, la septième de roche (le premier palier du Gour) : sa moitié haute se voit.
            var champ = Cadrage.Cadrer(portrait, 6, 7);
            Assert.That(champ.Bas, Is.EqualTo(-6 * Gabarits.HAUTEUR_DE_BANDE - Cadrage.RIVE_DE_ROCHE));
            // Moins de roche dessinée que la rive : on n'en montre pas plus qu'il n'y en a.
            Assert.That(Cadrage.Cadrer(portrait, 4, 4).Bas, Is.EqualTo(-4 * Gabarits.HAUTEUR_DE_BANDE));
            // Un cadre trop bas pour la bande du héros ET la rive : la bande du héros d'abord.
            var bas = new DimensionsDuRendu(3, 360, 100);
            Assert.That(Cadrage.Cadrer(bas, 6, 7).Bas, Is.EqualTo(-6 * Gabarits.HAUTEUR_DE_BANDE - (100 - Gabarits.HAUTEUR_DE_BANDE)));
            // L'eau tient tout juste, la rive ne tient plus : la coupe reste accrochée en haut.
            var juste = new DimensionsDuRendu(3, 360, 2 * Gabarits.HAUTEUR_DE_BANDE);
            Assert.That(Cadrage.Cadrer(juste, 2, 3).Haut, Is.EqualTo(0));
        }

        [Test, Description("les bandes visibles : celles que le champ touche, et aucune s'il n'y en a pas")]
        public void Les_bandes_visibles()
        {
            var portrait = new DimensionsDuRendu(3, 360, 256);
            Assert.That(Cadrage.BandesVisibles(Cadrage.Cadrer(portrait, 6), 6), Is.EqualTo((2, 5)));
            Assert.That(Cadrage.BandesVisibles(Cadrage.Cadrer(portrait, 2), 2), Is.EqualTo((0, 1)));
            Assert.That(Cadrage.BandesVisibles(Cadrage.Cadrer(portrait, 0), 0), Is.EqualTo((0, -1)));
        }

        [Test, Description("ticket #34 : vu de près en portrait, l'alevin au centre, l'eau et le bord à creuser à l'écran")]
        public void En_portrait_on_voit_de_pres_l_eau_et_le_bord_a_creuser()
        {
            var pres = Cadrage.Dimensions(1080, 1700);
            Assert.That(pres.Rapproche, Is.True);
            Assert.That(pres.Largeur, Is.GreaterThanOrEqualTo(Cadrage.LARGEUR_RAPPROCHEE));
            Assert.That(pres.Facteur, Is.GreaterThan(3), "plus près qu'à la largeur visée");
            Assert.That(Cadrage.Dimensions(1700, 1080).Rapproche, Is.False, "le paysage ne change pas");

            // À la surface : le haut de la coupe à la surface, l'eau et la rive dedans.
            var surface = Cadrage.Cadrer(pres, 1, 6);
            Assert.That(surface.Haut, Is.EqualTo(0));
            Assert.That(surface.Bas, Is.LessThanOrEqualTo(-Gabarits.HAUTEUR_DE_BANDE - Cadrage.RIVE_DE_ROCHE));
            var heros = Gabarits.X_DU_HEROS;
            Assert.That(surface.Gauche < heros && heros < surface.Gauche + surface.Largeur, Is.True, "l'alevin est dans le champ");
            Assert.That(surface.Gauche, Is.GreaterThanOrEqualTo(Gabarits.GAUCHE_DU_DECOR));
            Assert.That(surface.Gauche + surface.Largeur, Is.LessThanOrEqualTo(Gabarits.GAUCHE_DU_DECOR + Gabarits.LARGEUR_DU_DECOR));

            // Plus bas : le bas de l'eau et la rive restent à l'écran, la bande de l'alevin aussi.
            var profond = Cadrage.Cadrer(pres, 4, 6);
            Assert.That(profond.Bas, Is.EqualTo(-4 * Gabarits.HAUTEUR_DE_BANDE - Cadrage.RIVE_DE_ROCHE));
            Assert.That(profond.Haut, Is.GreaterThanOrEqualTo(-3 * Gabarits.HAUTEUR_DE_BANDE), "sa bande entière");
        }
    }
}
