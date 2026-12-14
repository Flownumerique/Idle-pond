using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// La scène en pixel art, en PlayMode (spec DA §7). On force la taille du cadre plutôt
    /// que de dépendre de la fenêtre du batch ; le dessin lui-même se relit sur les captures.
    /// </summary>
    public class ScenePixelTests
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

        /// La Noue seule, ouverte jusqu'au fond : depuis le Gour (2026-10-07), les paliers
        /// livrés vont plus bas que ce que ces tests regardent.
        internal static readonly int PALIERS_DE_LA_NOUE = Assises.Toutes[0].NombreDePaliers;

        internal static EtatJeu EtatDeLaNoue(int niveauDuHeros, bool trouble)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes)
            {
                ["vairon"] = new EtatEspece(true, 40),
                ["loche"] = new EtatEspece(true, 12),
            };
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = PALIERS_DE_LA_NOUE, NiveauDuHeros = niveauDuHeros, Especes = especes },
                Permanent = e.Permanent with { Couches = new[] { "noue" } },
            };
            return e with { Cycle = e.Cycle with { ManaCourant = Economie.Contenance(e).Mul(trouble ? 0.95 : 0.1) } };
        }

        internal static IEnumerator ChargerLaMare(System.Action<SceneDeLaMare> recevoir)
        {
            var chargement = SceneManager.LoadSceneAsync("Mare");
            while (!chargement.isDone) yield return null;
            SceneDeLaMare scene = null;
            for (var i = 0; i < 60 && scene == null; i++)
            {
                yield return null;
                scene = Object.FindAnyObjectByType<SceneDeLaMare>();
            }
            Assert.That(scene, Is.Not.Null, "Mare n'a pas de SceneDeLaMare");
            recevoir(scene);
        }

        [UnityTest]
        public IEnumerator La_scene_rend_dans_une_texture_a_facteur_entier()
        {
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1080, 768);
            yield return null;
            yield return null;
            Assert.That(scene.Rendu.Dimensions, Is.EqualTo(new DimensionsDuRendu(3, 360, 256)));
            Assert.That(scene.Rendu.Camera.targetTexture, Is.SameAs(scene.Rendu.Texture));
            // Sans carte graphique (-nographics), aucune texture ne se crée : les dimensions
            // et la caméra se vérifient quand même, la texture seulement avec un affichage.
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            Assert.That(scene.Rendu.Texture.width, Is.EqualTo(360));
            Assert.That(scene.Rendu.Texture.height, Is.EqualTo(256));
            Assert.That(scene.Rendu.Texture.filterMode, Is.EqualTo(FilterMode.Point));
        }

        [UnityTest]
        public IEnumerator La_texture_suit_la_taille_et_l_ancienne_est_liberee()
        {
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1080, 768);
            yield return null;
            var premiere = scene.Rendu.Texture;
            scene.ImposerLaTaille(1600, 430);
            yield return null;
            yield return null;
            Assert.That(scene.Rendu.Dimensions, Is.EqualTo(new DimensionsDuRendu(4, 400, 107)));
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            Assert.That(premiere == null, Is.True, "l'ancienne texture n'a pas été détruite");
        }

        [UnityTest]
        public IEnumerator Le_decor_pose_une_bande_par_palier_ouvert()
        {
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            partie.Remplacer(EtatDeLaNoue(1, false));
            yield return null;
            yield return null;
            var decor = scene.transform.Find("Decor");
            Assert.That(decor, Is.Not.Null);
            int Compter(string prefixe)
            {
                var n = 0;
                foreach (Transform enfant in decor) if (enfant.name.StartsWith(prefixe)) n++;
                return n;
            }
            // Le puits (2026-11-25) : une eau, des parois et une corniche par palier ; un seul sol, au fond.
            Assert.That(Compter("Eau "), Is.EqualTo(PALIERS_DE_LA_NOUE));
            Assert.That(Compter("Parois "), Is.EqualTo(PALIERS_DE_LA_NOUE));
            Assert.That(Compter("Corniche "), Is.EqualTo(PALIERS_DE_LA_NOUE));
            Assert.That(Compter("Sol du fond"), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Une_nappe_de_lumiere_eclaire_la_noue_et_s_allume_dans_le_champ()
        {
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1080, 768);
            partie.Remplacer(EtatDeLaNoue(1, false));
            yield return null;
            yield return null;
            Assert.That(scene.Eclairage.Ambiante.lightType, Is.EqualTo(Light2D.LightType.Global));
            // Le budget de lumières (2026-11-26) : toute la Noue est une seule nappe, une seule lumière.
            Assert.That(scene.Eclairage.Nappes.Count, Is.EqualTo(1));
            Assert.That(scene.Eclairage.PaliersDesNappes[0], Is.EqualTo((0, PALIERS_DE_LA_NOUE - 1)));
            // Portrait : 256 px de haut, six bandes de 84 et la rive de roche dessous (42 px) →
            // les bandes 3 à 5 sont visibles ; la nappe qui les porte est allumée.
            Assert.That(scene.Eclairage.Nappes[0].enabled, Is.True);
            scene.Eclairage.Activer(PALIERS_DE_LA_NOUE, PALIERS_DE_LA_NOUE + 2);
            Assert.That(scene.Eclairage.Nappes[0].enabled, Is.False, "une nappe hors du champ s'éteint");
            scene.Eclairage.Activer(3, 5);
            Assert.That(scene.Eclairage.ForceAuHautDu(5), Is.LessThan(scene.Eclairage.ForceAuHautDu(3)), "la lumière baisse en descendant");
        }

        [UnityTest]
        public IEnumerator Chaque_espece_nage_avec_l_effectif_de_son_niveau()
        {
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            partie.Remplacer(EtatDeLaNoue(1, false));
            yield return null;
            yield return null;
            // vairon niveau 40 → 1 + ⌊log₂ 40⌋ = 6 ; loche niveau 12 → 4 ; plus un représentant
            // par tribu, en tête de sa troupe.
            Assert.That(scene.Nageurs.Nombre, Is.EqualTo(12));
        }

        [UnityTest]
        public IEnumerator Le_voile_monte_quand_l_eau_se_trouble()
        {
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            scene.ImposerLaTaille(1080, 768);
            partie.Remplacer(EtatDeLaNoue(1, false));
            yield return new WaitForSeconds(0.2f);
            Assert.That(scene.Voile.Opacite, Is.EqualTo(0f));
            partie.Remplacer(EtatDeLaNoue(1, true));
            yield return new WaitForSeconds(1.2f);
            Assert.That(scene.Voile.Opacite, Is.EqualTo(Voile.OPACITE).Within(1e-4));
        }

        [UnityTest]
        public IEnumerator Une_partie_chargee_n_a_pas_mue()
        {
            partie.Remplacer(EtatDeLaNoue(16, false));
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            yield return null;
            yield return null;
            Assert.That(scene.Heros.StadeAffiche, Is.EqualTo(2));
            Assert.That(scene.Heros.MuesJouees, Is.EqualTo(0));
            Assert.That(scene.Heros.NombreDeMarques, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Le_heros_mue_en_grandissant_jamais_en_renaissant()
        {
            partie.Remplacer(EtatDeLaNoue(3, false));
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            yield return null;
            yield return null;
            partie.Remplacer(EtatDeLaNoue(4, false));
            yield return null;
            yield return null;
            Assert.That(scene.Heros.MuesJouees, Is.EqualTo(1), "le passage au niveau 4 est une mue");
            Assert.That(scene.Heros.StadeAffiche, Is.EqualTo(1));
            partie.Remplacer(EtatDeLaNoue(1, false));
            yield return null;
            yield return null;
            Assert.That(scene.Heros.MuesJouees, Is.EqualTo(1), "redevenir petit n'est pas une mue");
            Assert.That(scene.Heros.StadeAffiche, Is.EqualTo(0));
            Assert.That(scene.Heros.NombreDeMarques, Is.EqualTo(1), "la marque survit");
        }

        [UnityTest]
        public IEnumerator Son_eveil_suit_ses_renaissances()
        {
            var e = EtatDeLaNoue(16, false);
            partie.Remplacer(e);
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            yield return null;
            yield return null;
            Assert.That(scene.Heros.Eveil, Is.EqualTo(0), "sans renaissance, il est ordinaire");
            Assert.That(scene.Heros.NombreDeCalquesDEveil, Is.EqualTo(0));
            partie.Remplacer(e with { Permanent = e.Permanent with { NombreDeRenaissances = 3 } });
            yield return null;
            yield return null;
            Assert.That(scene.Heros.Eveil, Is.EqualTo(2));
            Assert.That(scene.Heros.NombreDeCalquesDEveil, Is.EqualTo(2), "les runes et le voile");
            Assert.That(scene.Heros.NombreDEtoiles, Is.EqualTo(0));
            partie.Remplacer(e with { Permanent = e.Permanent with { NombreDeRenaissances = 10 } });
            yield return null;
            yield return null;
            Assert.That(scene.Heros.Eveil, Is.EqualTo(4));
            Assert.That(scene.Heros.NombreDeCalquesDEveil, Is.EqualTo(4), "runes, voile, anneau, aura");
            Assert.That(scene.Heros.NombreDEtoiles, Is.EqualTo(7));
        }

        [UnityTest]
        public IEnumerator Il_sort_de_son_oeuf_a_la_renaissance_jamais_au_chargement()
        {
            var e = EtatDeLaNoue(16, false);
            partie.Remplacer(e with { Permanent = e.Permanent with { NombreDeRenaissances = 2 } });
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            yield return null;
            yield return null;
            Assert.That(scene.Heros.RenouveauxJoues, Is.EqualTo(0), "une partie chargée ne renaît pas");
            Assert.That(scene.Heros.EnRenouveau, Is.False);
            var renee = EtatDeLaNoue(1, false);
            partie.Remplacer(renee with { Permanent = renee.Permanent with { NombreDeRenaissances = 3 } });
            yield return null;
            yield return null;
            Assert.That(scene.Heros.RenouveauxJoues, Is.EqualTo(1), "il ressort de son œuf");
            Assert.That(scene.Heros.EnRenouveau, Is.True);
            Assert.That(scene.Heros.MuesJouees, Is.EqualTo(0), "et pas une mue");
            Assert.That(scene.Heros.SousLArche, Is.False, "sans refuge, à sa place");
            yield return new WaitForSeconds((float)SortieDeLOeuf.Duree(false) + 0.3f);
            Assert.That(scene.Heros.EnRenouveau, Is.False, "puis l'alevin paraît");
        }

        [UnityTest, Description("#140 : un toucher passe la sortie de l'œuf")]
        public IEnumerator Un_toucher_passe_la_sortie_de_l_oeuf()
        {
            var e = EtatDeLaNoue(16, false);
            partie.Remplacer(e with { Permanent = e.Permanent with { NombreDeRenaissances = 2 } });
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            yield return null;
            var renee = EtatDeLaNoue(1, false);
            partie.Remplacer(renee with { Permanent = renee.Permanent with { NombreDeRenaissances = 3 } });
            yield return null;
            yield return null;
            Assert.That(scene.Heros.EnRenouveau, Is.True);
            scene.Heros.Sursauter(Time.timeAsDouble);
            yield return null;
            yield return null;
            Assert.That(scene.Heros.EnRenouveau, Is.False, "passée : l'alevin est là");
        }

        [UnityTest]
        public IEnumerator Un_nageur_hors_champ_n_est_pas_anime()
        {
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            // Portrait : six bandes ne tiennent pas, la première sort du cadre ; les nageurs
            // vivent dans les bandes 0 et 3, la seconde reste visible.
            scene.ImposerLaTaille(1080, 768);
            partie.Remplacer(EtatDeLaNoue(1, false));
            yield return null;
            yield return null;
            var (premiere, derniere) = Cadrage.BandesVisibles(scene.Rendu.Champ, PALIERS_DE_LA_NOUE);
            Assert.That(premiere, Is.GreaterThan(0), "la bande du haut doit être hors champ");
            int cache = -1, visible = -1;
            for (var i = 0; i < scene.Nageurs.Nombre; i++)
            {
                var b = scene.Nageurs.BandeDe(i);
                if (b < premiere && cache < 0) cache = i;
                if (b >= premiere && b <= derniere && visible < 0) visible = i;
            }
            Assert.That(cache, Is.GreaterThanOrEqualTo(0), "un nageur hors champ");
            Assert.That(visible, Is.GreaterThanOrEqualTo(0), "un nageur dans le champ");
            var avantCache = scene.Nageurs.PositionDe(cache);
            var avantVisible = scene.Nageurs.PositionDe(visible);
            yield return new WaitForSeconds(1.5f);
            Assert.That(scene.Nageurs.PositionDe(cache), Is.EqualTo(avantCache), "hors champ : immobile");
            Assert.That(scene.Nageurs.PositionDe(visible), Is.Not.EqualTo(avantVisible), "dans le champ : il nage");
        }

        [UnityTest]
        public IEnumerator L_eclair_de_la_mue_s_eteint_apres_son_flash()
        {
            partie.Remplacer(EtatDeLaNoue(3, false));
            SceneDeLaMare scene = null;
            yield return ChargerLaMare(s => scene = s);
            yield return null;
            partie.Remplacer(EtatDeLaNoue(4, false));
            yield return null;
            yield return null;
            Assert.That(scene.Heros.EclairAllume, Is.True, "l'éclair brille pendant la mue");
            yield return new WaitForSeconds(0.7f);
            Assert.That(scene.Heros.EclairAllume, Is.False, "puis la lumière est éteinte");
        }
    }
}
