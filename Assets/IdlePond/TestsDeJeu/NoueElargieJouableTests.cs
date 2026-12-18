using System.Collections;
using System.Collections.Generic;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// La Noue élargie dans la scène (#30) : le décor suit les améliorations locales, le cadrage
    /// « le lieu » se parcourt jusqu'aux bords réels et pas plus loin, la renaissance ramène la
    /// Noue naturelle.
    /// </summary>
    public class NoueElargieJouableTests
    {
        Partie partie;

        [SetUp]
        public void Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        internal static EtatJeu Epanouie()
        {
            var e = ScenePixelTests.EtatDeLaNoue(16, false);
            var bonus = new Dictionary<string, int>
            {
                [NoueElargie.VASE] = 5, [NoueElargie.HERBIER] = 5, [NoueElargie.RACINES] = 3, [NoueElargie.EAU_CALME] = 5,
            };
            return e with { Cycle = e.Cycle with { Bonus = bonus } };
        }

        [UnityTest]
        public IEnumerator Le_lieu_se_parcourt_jusqu_aux_bords_reels()
        {
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1600, 430);
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(16, false));
            yield return null;
            yield return null;
            var naturel = scene.Rendu.Champ;
            Assert.That(scene.Decor.Extension, Is.EqualTo(0));
            Assert.That(scene.PeutExplorer(-1), Is.False, "une Noue naturelle ne se parcourt pas");

            partie.Remplacer(Epanouie());
            yield return null;
            yield return null;
            Assert.That(scene.Decor.Extension, Is.EqualTo(NoueElargie.EXTENSION_MAX));
            Assert.That(scene.Rendu.Champ, Is.EqualTo(naturel), "élargir ne bouge pas la caméra : mêmes repères");
            Assert.That(scene.PeutExplorer(-1), Is.True);

            for (var i = 0; i < 30; i++) scene.Explorer(-1);
            yield return null;
            Assert.That(scene.Rendu.Champ.Gauche, Is.EqualTo(NoueElargie.Bords(NoueElargie.EXTENSION_MAX).Gauche), "jusqu'au bord gauche réel");
            Assert.That(scene.PeutExplorer(-1), Is.False, "et pas plus loin");
            for (var i = 0; i < 30; i++) scene.Explorer(+1);
            yield return null;
            Assert.That(scene.Rendu.Champ.Gauche + scene.Rendu.Champ.Largeur, Is.EqualTo(NoueElargie.DROITE_DU_DECOR));
            Assert.That(scene.PeutExplorer(+1), Is.False);

            // La renaissance : les améliorations locales retombent, la Noue redevient naturelle.
            partie.Remplacer(Renaissance.Renaitre(partie.Etat));
            yield return null;
            yield return null;
            Assert.That(scene.Decor.Extension, Is.EqualTo(0));
            Assert.That(scene.PeutExplorer(+1) || scene.PeutExplorer(-1), Is.False);
        }

        /// Spec du refuge §6.5 et §6.6 : en portrait, l'arche entre dans le cadrage « le lieu » du
        /// dernier creux, même dans la Noue naturelle de la vie qui se réveille au refuge.
        [UnityTest]
        public IEnumerator Le_refuge_se_rejoint_dans_la_noue_naturelle()
        {
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1080, 768);
            var naturelle = ScenePixelTests.EtatDeLaNoue(16, false);
            var avecRefuge = naturelle with
            {
                Permanent = naturelle.Permanent with
                {
                    NombreDeRenaissances = 1,
                    Amenagements = new Dictionary<string, EntreeDAmenagement> { [IdlePond.Noyau.Donnees.Amenagements.REFUGE] = new EntreeDAmenagement(0, 0) },
                },
            };
            partie.Remplacer(avecRefuge);
            scene.Choisir(ModeDeCadrage.Lieu);
            yield return null;
            yield return null;
            Assert.That(scene.Decor.Extension, Is.EqualTo(0), "la Noue est naturelle");
            Assert.That(scene.PeutExplorer(+1), Is.True, "le refuge se rejoint par la droite");

            for (var i = 0; i < 30; i++) scene.Explorer(+1);
            yield return null;
            var champ = scene.Rendu.Champ;
            var cavite = RegistreDArt.CAVITE_DU_REFUGE;
            Assert.That(champ.Gauche + champ.Largeur, Is.EqualTo(NoueElargie.DROITE_DU_DECOR), "jusqu'au bord droit réel");
            Assert.That(champ.Gauche, Is.LessThanOrEqualTo(cavite.X - cavite.DemiLargeur), "l'arche entière dans le champ");
            Assert.That(scene.PeutExplorer(+1), Is.False, "et pas plus loin");

            // Une autre bande de la Noue naturelle ne se parcourt toujours pas.
            scene.Observer(0);
            yield return null;
            Assert.That(scene.PeutExplorer(+1) || scene.PeutExplorer(-1), Is.False);
        }

        static EtatJeu AvecLeRefugeDecouvert()
        {
            var naturelle = ScenePixelTests.EtatDeLaNoue(16, false);
            return naturelle with
            {
                Permanent = naturelle.Permanent with
                {
                    NombreDeRenaissances = 1,
                    Amenagements = new Dictionary<string, EntreeDAmenagement> { [IdlePond.Noyau.Donnees.Amenagements.REFUGE] = new EntreeDAmenagement(0, 0) },
                },
            };
        }

        /// Arbitrage du 16 décembre, point 5 : tant que l'arche est hors champ, une lueur et de la
        /// Sève au bord droit ; la première découverte la montre d'elle-même, une fois ; la première
        /// visite voulue éteint l'indice pour de bon, et la sauvegarde s'en souvient.
        [UnityTest]
        public IEnumerator Un_indice_naturel_mene_au_refuge_puis_s_eteint_apres_la_visite()
        {
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1080, 2340); // un téléphone en portrait : le cadrage se rapproche
            partie.Remplacer(AvecLeRefugeDecouvert());
            scene.Choisir(ModeDeCadrage.Lieu);
            // La caméra suit d'abord l'éclosion sous l'arche ; l'indice vient après, la caméra au
            // cadrage du joueur : c'est le champ du tout début du mouvement.
            var attente = 0f;
            while (!scene.MouvementDeDecouverte && attente < 20f) { attente += Time.deltaTime; yield return null; }
            var depart = scene.Rendu.Champ;
            var decalageDuDepart = scene.DecalageDuLieu;
            var droiteAuDepart = depart.Gauche + depart.Largeur;
            Assert.That(droiteAuDepart, Is.LessThan(RegistreDArt.CAVITE_DU_REFUGE.X + RegistreDArt.CAVITE_DU_REFUGE.DemiLargeur), "l'arche est hors champ à l'arrivée");

            // La première découverte : la caméra va montrer l'arche d'elle-même.
            Assert.That(scene.MouvementDeDecouverte, Is.True, "un léger mouvement de caméra vers le refuge");
            Assert.That(partie.Etat.Permanent.ScenesJouees, Does.Contain(MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE));
            var gauche0 = scene.Rendu.Champ.Gauche;
            yield return new WaitForSeconds((float)(IndiceDuRefuge.ALLER_S + IndiceDuRefuge.TENIR_S / 2));
            Assert.That(scene.Rendu.Champ.Gauche, Is.GreaterThan(gauche0), "la caméra a glissé vers l'arche");
            Assert.That(scene.DecalageAutomatique, Is.GreaterThan(0));
            Assert.That(partie.Etat.Permanent.ScenesJouees, Does.Not.Contain(MisesEnScene.PREMIERE_VISITE_DU_REFUGE), "le mouvement automatique n'est pas une visite");
            yield return new WaitForSeconds((float)(IndiceDuRefuge.RETOUR_S + 0.6));
            Assert.That(scene.MouvementDeDecouverte, Is.False);
            Assert.That(scene.DecalageAutomatique, Is.EqualTo(0), "puis elle revient où le joueur l'avait laissée");
            Assert.That(scene.DecalageDuLieu, Is.EqualTo(decalageDuDepart), "sans toucher à son cadrage");
            // Navigation libre (#218) : la caméra suit le héros qui finit de rejoindre sa place ; le
            // vertical est à lui. Le mouvement de découverte, latéral, rend l'axe au pixel près.
            Assert.That(scene.Navigation.SuitLeHeros, Is.True, "le suivi du héros reprend");
            if (scene.Heros.XDeLaSortie == null) Assert.That(scene.Rendu.Champ.Gauche, Is.EqualTo(depart.Gauche), "au pixel près");
            Assert.That(partie.Etat.Permanent.ScenesJouees, Does.Not.Contain(MisesEnScene.PREMIERE_VISITE_DU_REFUGE));

            // L'indice : une lueur et de la Sève au bord droit.
            Assert.That(scene.IndiceAllume, Is.True);
            yield return null;
            Assert.That(scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.IndiceDuRefuge), Is.GreaterThan(0));
            Assert.That(scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.IndiceFixe), Is.EqualTo(0));

            // Le joueur glisse lui-même jusqu'à l'arche : visite consignée, indice éteint.
            for (var i = 0; i < 30; i++) scene.Explorer(+1);
            yield return null;
            yield return null;
            Assert.That(partie.Etat.Permanent.ScenesJouees, Does.Contain(MisesEnScene.PREMIERE_VISITE_DU_REFUGE));
            Assert.That(scene.IndiceAllume, Is.False);
            Assert.That(scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.IndiceDuRefuge), Is.EqualTo(0));

            // Revenu à gauche, l'indice ne revient pas ; rechargé non plus, ni le mouvement.
            scene.Recentrer();
            partie.Remplacer(Persistance.Deserialiser(Persistance.Serialiser(partie.Etat), AvecLeRefugeDecouvert()));
            yield return new WaitForSeconds(1.5f);
            Assert.That(partie.Etat.Permanent.ScenesJouees, Does.Contain(MisesEnScene.PREMIERE_VISITE_DU_REFUGE), "la sauvegarde s'en souvient");
            Assert.That(scene.IndiceAllume, Is.False);
            Assert.That(scene.MouvementDeDecouverte, Is.False);
            Assert.That(scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.IndiceDuRefuge) + scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.IndiceFixe), Is.EqualTo(0));
        }

        /// Mouvement réduit : la lueur reste, fixe ; la caméra ne bouge pas d'elle-même.
        [UnityTest]
        public IEnumerator En_mouvement_reduit_la_lueur_reste_fixe_et_la_camera_ne_bouge_pas()
        {
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            Boucle.ObtenirOuCreerLesReglages().Modifier(r => r with { MouvementReduit = true });
            scene.ImposerLaTaille(1080, 2340); // un téléphone en portrait : le cadrage se rapproche
            partie.Remplacer(AvecLeRefugeDecouvert());
            scene.Choisir(ModeDeCadrage.Lieu);
            yield return new WaitForSeconds((float)SortieDeLOeuf.Duree(false) + 2.5f);
            var depart = scene.Rendu.Champ;
            Assert.That(scene.MouvementDeDecouverte, Is.False);
            Assert.That(partie.Etat.Permanent.ScenesJouees, Does.Not.Contain(MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE), "rien de joué, rien de consigné");
            Assert.That(scene.IndiceAllume, Is.True);
            Assert.That(scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.IndiceFixe), Is.GreaterThan(0));
            Assert.That(scene.RetoursVisuels.EnCoursDe(GenreDeGerbe.IndiceDuRefuge), Is.EqualTo(0), "pas de grains qui bougent");
            yield return new WaitForSeconds(1.0f);
            Assert.That(scene.Rendu.Champ, Is.EqualTo(depart));
            Boucle.ObtenirOuCreerLesReglages().Modifier(r => r with { MouvementReduit = false });
        }
    }
}
