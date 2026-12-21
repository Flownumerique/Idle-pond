using IdlePond.Jeu.Scene;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le rendu pixel (spec DA §2) : un facteur entier, une texture qui tient dans #scene, et
    /// une caméra qui garde visible la bande du héros.
    public class CadrageTests
    {
        [TestCase(390, 844)]
        [TestCase(320, 160)]
        [TestCase(844, 160)]
        [TestCase(1920, 130)]
        public void Le_zoom_libre_garde_le_corps_et_sa_bande_dans_un_volet_bas(int largeur, int hauteur)
        {
            var d = Cadrage.DimensionsLibres(largeur, hauteur, 4, true);
            Assert.That(d.Largeur, Is.GreaterThanOrEqualTo(Cadrage.LARGEUR_DU_HEROS_DE_PRES));
            Assert.That(d.Hauteur, Is.GreaterThanOrEqualTo(Cadrage.HAUTEUR_DU_HEROS_DE_PRES));
            Assert.That(d.Largeur * d.Facteur, Is.LessThanOrEqualTo(largeur));
            Assert.That(d.Hauteur * d.Facteur, Is.LessThanOrEqualTo(hauteur));
        }

        [Test, Description("k est l'entier le plus proche de largeur / 360, et la texture tient dans le cadre")]
        public void Le_facteur_est_entier_et_la_texture_tient()
        {
            Assert.That(Cadrage.Dimensions(1080, 768), Is.EqualTo(new DimensionsDuRendu(3, 360, 256)));
            Assert.That(Cadrage.Dimensions(1600, 430), Is.EqualTo(new DimensionsDuRendu(4, 400, 107)));
            Assert.That(Cadrage.Dimensions(360, 170), Is.EqualTo(new DimensionsDuRendu(1, 360, 170)));
            // Ticket #34 : en portrait, on se rapproche (144 px de large au moins).
            Assert.That(Cadrage.Dimensions(1440, 3120), Is.EqualTo(new DimensionsDuRendu(10, 144, 312, true)), "un téléphone de 1440 px de large");
        }

        [Test, Description("navigation du 2026-12-08 : la vue du héros est toujours plus près que celle du lieu")]
        public void La_vue_du_heros_est_plus_pres_que_le_lieu()
        {
            Assert.That(Cadrage.DimensionsDuHeros(1080, 768), Is.EqualTo(new DimensionsDuRendu(8, 135, 96, true, true)));
            Assert.That(Cadrage.DimensionsDuHeros(1440, 3120), Is.EqualTo(new DimensionsDuRendu(12, 120, 260, true, true)));
            foreach (var (l, h) in new[] { (1080, 768), (1440, 3120), (1920, 1080), (360, 170), (100, 50) })
                Assert.That(Cadrage.DimensionsDuHeros(l, h).Facteur, Is.GreaterThan(Cadrage.Dimensions(l, h).Facteur), $"{l}×{h}");
            Assert.That(Cadrage.DimensionsDuHeros(0, 300), Is.Null);
        }

        [Test, Description("la vue du héros garde sa bande — le fond — entière, dès la première profondeur, et ignore la visite")]
        public void La_vue_du_heros_garde_sa_bande()
        {
            var d = Cadrage.DimensionsDuHeros(1080, 768);
            var seule = Cadrage.Cadrer(d, 1, 2);
            Assert.That(seule.Haut, Is.EqualTo(0), "pas plus haut que la surface");
            Assert.That(seule.Gauche, Is.EqualTo(Gabarits.X_DU_HEROS - d.Largeur / 2), "centrée sur l'alevin");
            var profonde = Cadrage.Cadrer(d, 3, 4);
            var hautDuFond = -2 * Gabarits.HAUTEUR_DE_BANDE;
            Assert.That(profonde.Haut, Is.GreaterThanOrEqualTo(hautDuFond));
            Assert.That(profonde.Bas, Is.LessThanOrEqualTo(hautDuFond - Gabarits.HAUTEUR_DE_BANDE), "la bande du fond tient");
            Assert.That(Cadrage.CadrerSur(d, 0, 3, 4), Is.EqualTo(profonde), "la visite d'une autre bande n'y joue pas");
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

        [Test, Description("ticket #28 : visiter une bande ouverte la centre, sans sortir de l'eau ni passer le fond")]
        public void Visiter_une_bande_la_centre_dans_les_bornes()
        {
            var portrait = new DimensionsDuRendu(3, 360, 256);
            // Sans visite, le cadrage du fond.
            Assert.That(Cadrage.CadrerSur(portrait, null, 6, 6), Is.EqualTo(Cadrage.Cadrer(portrait, 6, 6)));
            // La bande 3 au milieu du cadre : (256 - 84) / 2 = 86 px au-dessus d'elle.
            Assert.That(Cadrage.CadrerSur(portrait, 3, 6, 6).Haut, Is.EqualTo(-3 * 84 + 86));
            // La première ne remonte pas au-dessus de la surface.
            Assert.That(Cadrage.CadrerSur(portrait, 0, 6, 6).Haut, Is.EqualTo(0));
            // Le fond (ou plus bas) : pas plus bas que le cadrage du fond.
            Assert.That(Cadrage.CadrerSur(portrait, 5, 6, 6), Is.EqualTo(Cadrage.Cadrer(portrait, 6, 6)));
            Assert.That(Cadrage.CadrerSur(portrait, 40, 6, 6), Is.EqualTo(Cadrage.Cadrer(portrait, 6, 6)));
            Assert.That(Cadrage.CadrerSur(portrait, -3, 6, 6).Haut, Is.EqualTo(0));
        }

        [Test, Description("ticket #29 : la vue d'ensemble prend le plus grand k entier où toutes les bandes ouvertes tiennent")]
        public void La_vue_d_ensemble_fait_tenir_toutes_les_bandes()
        {
            // 6 bandes + la rive : 546 px ; 768 px de haut n'en tiennent qu'à k = 1.
            Assert.That(Cadrage.DimensionsDEnsemble(1080, 768, 6), Is.EqualTo(new DimensionsDuRendu(1, 1080, 768)));
            // Un téléphone haut : k = 3, et toute l'eau creusée tient.
            var haut = Cadrage.DimensionsDEnsemble(1080, 2400, 6);
            Assert.That(haut, Is.EqualTo(new DimensionsDuRendu(3, 360, 800)));
            Assert.That(haut.Hauteur, Is.GreaterThanOrEqualTo(6 * Gabarits.HAUTEUR_DE_BANDE));
            Assert.That(Cadrage.DimensionsDEnsemble(0, 100, 3), Is.Null);
        }

        [Test, Description("ticket #29 : la molette passe d'un cadrage au voisin, l'ensemble demandant deux profondeurs")]
        public void La_molette_passe_au_cadrage_voisin()
        {
            Assert.That(Cadrage.ApresLaMolette(ModeDeCadrage.Lieu, -1f, true), Is.EqualTo(ModeDeCadrage.Heros));
            Assert.That(Cadrage.ApresLaMolette(ModeDeCadrage.Ensemble, -1f, true), Is.EqualTo(ModeDeCadrage.Lieu));
            Assert.That(Cadrage.ApresLaMolette(ModeDeCadrage.Heros, 1f, true), Is.EqualTo(ModeDeCadrage.Lieu));
            Assert.That(Cadrage.ApresLaMolette(ModeDeCadrage.Lieu, 1f, true), Is.EqualTo(ModeDeCadrage.Ensemble));
            Assert.That(Cadrage.ApresLaMolette(ModeDeCadrage.Lieu, 1f, false), Is.EqualTo(ModeDeCadrage.Lieu), "une seule profondeur : pas d'ensemble");
            Assert.That(Cadrage.ApresLaMolette(ModeDeCadrage.Heros, 0f, true), Is.EqualTo(ModeDeCadrage.Heros));
        }

        [Test, Description("ticket #29 : un point du cadre dit la bande ouverte qu'il montre, ou rien")]
        public void Un_point_dit_sa_bande()
        {
            var champ = new ChampDeCamera(0, -166, 360, 256);
            Assert.That(Cadrage.BandeAuPoint(champ, 0, 6), Is.EqualTo(1));
            Assert.That(Cadrage.BandeAuPoint(champ, 100, 6), Is.EqualTo(3));
            Assert.That(Cadrage.BandeAuPoint(champ, 100, 3), Is.Null, "sous l'eau creusée : la roche");
            Assert.That(Cadrage.BandeAuPoint(champ, 256, 6), Is.Null, "hors du cadre");
            Assert.That(Cadrage.BandeAuPoint(champ, -1, 6), Is.Null);
            Assert.That(Cadrage.BandeAuPoint(new ChampDeCamera(0, 20, 360, 256), 5, 6), Is.Null, "au-dessus de la surface");
            Assert.That(Cadrage.BandeAuPoint(new ChampDeCamera(0, 0, 360, 256), 10, 6), Is.EqualTo(0));
        }

        [Test, Description("#74 : un point du cadre dit le pixel de la scène qu'il montre, ou rien")]
        public void Un_point_dit_son_pixel()
        {
            var champ = new ChampDeCamera(40, -166, 360, 256);
            Assert.That(Cadrage.PixelAuPoint(champ, 0, 0), Is.EqualTo(new Pixel(40, -166)));
            Assert.That(Cadrage.PixelAuPoint(champ, 10, 100), Is.EqualTo(new Pixel(50, -266)));
            Assert.That(Cadrage.PixelAuPoint(champ, 360, 0), Is.Null, "hors du cadre");
            Assert.That(Cadrage.PixelAuPoint(champ, 0, 256), Is.Null);
            Assert.That(Cadrage.PixelAuPoint(champ, -1, 3), Is.Null);
        }
    }
}
