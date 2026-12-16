using IdlePond.Noyau;
using System;
using System.Collections;
using System.IO;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Les captures de contrôle (spec DA §7) : des PNG de la scène, en portrait et en paysage,
    /// héros aux stades 0 à 3, avec et sans voile, dans `Logs/captures/`. Une capture se relit,
    /// elle ne s'assertit pas. Lancées seulement par `outils/unity.sh captures`, qui fournit un
    /// affichage ; ignorées partout ailleurs.
    /// </summary>
    public class CapturesDeControle
    {
        static readonly (string Nom, int Largeur, int Hauteur)[] CADRES = { ("portrait", 1080, 768), ("paysage", 1600, 430) };
        static readonly int[] NIVEAUX = { 1, 4, 16, 256 };

        [UnityTest]
        public IEnumerator Ecrire_les_captures()
        {
            if (Environment.GetEnvironmentVariable("IDLEPOND_CAPTURES") != "1") Assert.Ignore("captures : outils/unity.sh captures");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("captures : il faut un affichage (pas -nographics)");

            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            var partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);

            var dossier = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "captures"));
            Directory.CreateDirectory(dossier);

            // Pas de capture d'écran ici : essayée (CaptureScreenshotAsTexture après
            // WaitForEndOfFrame, depuis une coroutine d'objet de jeu), elle rend une image vide
            // en batch. Le chemin réel de #scene (mesure, fond posé par l'interface) se
            // contrôle donc À LA MAIN, éditeur ouvert.

            foreach (var cadre in CADRES)
            {
                scene.ImposerLaTaille(cadre.Largeur, cadre.Hauteur);
                foreach (var niveau in NIVEAUX)
                    foreach (var trouble in new[] { false, true })
                    {
                        partie.Remplacer(ScenePixelTests.EtatDeLaNoue(niveau, trouble));
                        // Le voile monte en 0,9 s ; une mue dure moins d'une seconde.
                        yield return new WaitForSeconds(1.2f);
                        Ecrire(scene.Rendu, Path.Combine(dossier, $"{cadre.Nom}-niveau{niveau}{(trouble ? "-trouble" : "")}.png"));
                    }
            }

            // Une mue en cours : le niveau 3 s'installe, puis le 4 franchit le stade — l'éclair et
            // les écailles, 0,15 s après.
            scene.ImposerLaTaille(1080, 768);
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(3, false));
            yield return new WaitForSeconds(1.2f);
            partie.Remplacer(ScenePixelTests.EtatDeLaNoue(4, false));
            yield return new WaitForSeconds(0.15f);
            Ecrire(scene.Rendu, Path.Combine(dossier, "portrait-mue.png"));

            // La surface, deux paliers ouverts : la berge, les racines et les rayons, en haut de la section.
            scene.ImposerLaTaille(1080, 768);
            var surface = ScenePixelTests.EtatDeLaNoue(1, false);
            partie.Remplacer(surface with { Cycle = surface.Cycle with { PaliersOuverts = 2 } });
            yield return new WaitForSeconds(1.2f);
            Ecrire(scene.Rendu, Path.Combine(dossier, "portrait-surface.png"));

            // Le sol qui s'ouvre (le puits, 2026-11-25) : quatre paliers, puis un cinquième qu'on
            // creuse — sa roche recule, le sol descend avec elle.
            var avantDeCreuser = ScenePixelTests.EtatDeLaNoue(4, false);
            partie.Remplacer(avantDeCreuser with { Cycle = avantDeCreuser.Cycle with { PaliersOuverts = 4 } });
            yield return new WaitForSeconds(1.2f);
            partie.Remplacer(avantDeCreuser with { Cycle = avantDeCreuser.Cycle with { PaliersOuverts = 5 } });
            scene.Decor.Ouvrir(4, Time.timeAsDouble);
            yield return new WaitForSeconds(0.3f);
            Ecrire(scene.Rendu, Path.Combine(dossier, "portrait-sol-qui-s-ouvre.png"));
            yield return new WaitForSeconds(1.5f);
            Ecrire(scene.Rendu, Path.Combine(dossier, "portrait-sol-ouvert.png"));

            // L'éveil (bible v0.4) : au niveau 256, après 1, 3, 6 et 10 renaissances.
            foreach (var renaissances in new[] { 1, 3, 6, 10 })
            {
                var eveil = ScenePixelTests.EtatDeLaNoue(256, false);
                partie.Remplacer(eveil with { Permanent = eveil.Permanent with { NombreDeRenaissances = renaissances } });
                // Une renaissance de plus joue le renouveau : on attend que l'alevin soit sorti.
                yield return new WaitForSeconds((float)SortieDeLOeuf.Duree(false) + 0.5f);
                Ecrire(scene.Rendu, Path.Combine(dossier, $"portrait-eveil-{renaissances}.png"));
            }

            // Le renouveau (bible v0.4) : une renaissance de plus, l'œuf, l'œuf fendu, la larve.
            var avant = ScenePixelTests.EtatDeLaNoue(256, false);
            partie.Remplacer(avant with { Permanent = avant.Permanent with { NombreDeRenaissances = 2 } });
            yield return new WaitForSeconds(1.2f);
            var apres = ScenePixelTests.EtatDeLaNoue(1, false);
            partie.Remplacer(apres with { Permanent = apres.Permanent with { NombreDeRenaissances = 3 } });
            foreach (var (attente, nom) in new[] { (0.3f, "oeuf"), (1.1f, "fendu"), (0.6f, "larve"), (1.5f, "alevin") })
            {
                yield return new WaitForSeconds(attente);
                Ecrire(scene.Rendu, Path.Combine(dossier, $"portrait-renouveau-{nom}.png"));
            }

            // Les saisons (2026-11-18) : la surface, une fois par saison. La scène lit le mois de
            // l'appareil à l'activation ; ici on l'impose, puis on change d'état pour redessiner.
            var saisonOriginale = scene.FauneDAmbiance.Saison;
            var niveauDeSaison = 2;
            foreach (var (saison, nom) in new[] { (Saison.Aucune, "ete"), (Saison.Frai, "frai"), (Saison.Crue, "crue"), (Saison.Gel, "gel") })
            {
                scene.FauneDAmbiance.Saison = saison;
                var etat = ScenePixelTests.EtatDeLaNoue(niveauDeSaison++, false);
                partie.Remplacer(etat with { Cycle = etat.Cycle with { PaliersOuverts = 2 } });
                yield return new WaitForSeconds(2.5f);
                Ecrire(scene.Rendu, Path.Combine(dossier, $"portrait-saison-{nom}.png"));
            }
            scene.FauneDAmbiance.Saison = saisonOriginale;

            // Le passage d'un lieu à l'autre (2026-11-25) : la Noue au complet, la roche du Gour
            // dessous où sa magie suinte ; la percée qui jaillit par la brèche ; la jonction.
            // L'acquis de séjour relève la contenance : assez pour porter la percée (4,23 k,
            // plus que la mare d'essai ne tient à l'acquis nul).
            var auBord = ScenePixelTests.EtatDeLaNoue(16, false);
            for (var acquis = 1.0; acquis <= 64 && IdlePond.Noyau.Economie.EstBloque(auBord); acquis *= 2)
                auBord = auBord with { Cycle = auBord.Cycle with { AcquisDeSejour = acquis } };
            Assert.That(IdlePond.Noyau.Economie.EstBloque(auBord), Is.False, "aucun acquis d'essai ne porte la percée");
            partie.Remplacer(auBord with { Cycle = auBord.Cycle with { ManaCourant = IdlePond.Noyau.Economie.Contenance(auBord) } });
            yield return new WaitForSeconds(1.2f);
            Ecrire(scene.Rendu, Path.Combine(dossier, "portrait-voir-venir.png"));
            partie.Creuser();
            yield return new WaitForSeconds(0.35f);
            Ecrire(scene.Rendu, Path.Combine(dossier, "portrait-percee.png"));
            yield return new WaitForSeconds(3f);
            Ecrire(scene.Rendu, Path.Combine(dossier, "portrait-jonction.png"));

            // La Noue élargie (#30) : naturelle, développée, épanouie, à la même profondeur (les six
            // creux de la Noue), au même cadrage ; le lieu, le lieu parcouru jusqu'au bord gauche,
            // l'ensemble. Puis la troisième couche : la même Noue naturelle, le refuge réalisé.
            yield return CapturerLaNoueElargie(partie, scene, dossier);
            ServicesDePartie.Oublier();
        }

        static readonly (string Nom, int Vase, int Herbier, int Racines, int EauCalme)[] ASPECTS_DE_LA_NOUE =
        {
            ("naturel", 0, 0, 0, 0), ("developpe", 3, 3, 2, 2), ("epanoui", 5, 5, 3, 5),
        };

        static IEnumerator CapturerLaNoueElargie(Partie partie, SceneDeLaMare scene, string dossier)
        {
            foreach (var cadre in CADRES)
            {
                scene.ImposerLaTaille(cadre.Largeur, cadre.Hauteur);
                foreach (var aspect in ASPECTS_DE_LA_NOUE)
                {
                    var etat = ScenePixelTests.EtatDeLaNoue(16, false);
                    var bonus = new System.Collections.Generic.Dictionary<string, int>
                    {
                        [NoueElargie.VASE] = aspect.Vase, [NoueElargie.HERBIER] = aspect.Herbier,
                        [NoueElargie.RACINES] = aspect.Racines, [NoueElargie.EAU_CALME] = aspect.EauCalme,
                    };
                    partie.Remplacer(etat with { Cycle = etat.Cycle with { Bonus = bonus } });
                    scene.Choisir(ModeDeCadrage.Lieu);
                    scene.Recentrer();
                    yield return new WaitForSeconds(1.2f);
                    Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-{aspect.Nom}-{cadre.Nom}-lieu.png"));
                    if (scene.PeutExplorer(-1))
                    {
                        for (var i = 0; i < 20; i++) scene.Explorer(-1);
                        yield return new WaitForSeconds(0.3f);
                        Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-{aspect.Nom}-{cadre.Nom}-a-gauche.png"));
                        for (var i = 0; i < 20; i++) scene.Explorer(+1);
                        yield return new WaitForSeconds(0.3f);
                        Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-{aspect.Nom}-{cadre.Nom}-a-droite.png"));
                    }
                    scene.Choisir(ModeDeCadrage.Ensemble);
                    yield return new WaitForSeconds(0.3f);
                    Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-{aspect.Nom}-{cadre.Nom}-ensemble.png"));
                    scene.Choisir(ModeDeCadrage.Lieu);
                    scene.Recentrer();
                }
            }
            // N-4, le passage des loches (#190) : des états réels, lus par la vue dans le noyau.
            foreach (var cadre in CADRES)
            {
                scene.ImposerLaTaille(cadre.Largeur, cadre.Hauteur);
                foreach (var nom in new[] { "decouverte", "ouverte" })
                {
                    var etat = ScenePixelTests.EtatDeLaNoue(16, false);
                    etat = etat with { Permanent = etat.Permanent with { TribusAccueillies = new[] { "loche" } } };
                    if (nom == "ouverte")
                        etat = etat with { Cycle = etat.Cycle with { CavitesOuvertes = new[] { IdlePond.Noyau.Donnees.RegistreDesCavites.PASSAGE_DES_LOCHES } } };
                    partie.Remplacer(etat);
                    scene.Choisir(ModeDeCadrage.Ensemble);
                    yield return new WaitForSeconds(1.2f);
                    Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-n4-{nom}-{cadre.Nom}-ensemble.png"));
                }
                scene.Choisir(ModeDeCadrage.Lieu);
                scene.Recentrer();
            }
            // La troisième couche : la même Noue naturelle (la vie vient de recommencer), le refuge réalisé.
            foreach (var cadre in CADRES)
            {
                scene.ImposerLaTaille(cadre.Largeur, cadre.Hauteur);
                var etat = ScenePixelTests.EtatDeLaNoue(16, false);
                var amenagements = new System.Collections.Generic.Dictionary<string, IdlePond.Noyau.EntreeDAmenagement>
                {
                    [IdlePond.Noyau.Donnees.Amenagements.REFUGE] = new IdlePond.Noyau.EntreeDAmenagement(0, 0),
                };
                partie.Remplacer(etat with { Permanent = etat.Permanent with { Amenagements = amenagements } });
                scene.Choisir(ModeDeCadrage.Lieu);
                scene.Recentrer();
                yield return new WaitForSeconds(1.2f);
                Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-refuge-{cadre.Nom}-lieu.png"));
                scene.Choisir(ModeDeCadrage.Ensemble);
                yield return new WaitForSeconds(0.3f);
                Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-refuge-{cadre.Nom}-ensemble.png"));
            }
            // #77 : le cortège du premier retour, vu d'ensemble — en nage (trois instants), puis
            // posé le long du chemin en mouvement réduit.
            {
                var cadre = CADRES[0];
                scene.ImposerLaTaille(cadre.Largeur, cadre.Hauteur);
                scene.Choisir(ModeDeCadrage.Ensemble);
                scene.FileDuCortege.Lancer(new Cortege(Time.timeAsDouble, false));
                // Trois instants du trajet : 1 s, 3,5 s et 6 s après le départ.
                foreach (var (attente, nom) in new[] { (1.0f, "1s"), (2.5f, "3-5s"), (2.5f, "6s") })
                {
                    yield return new WaitForSeconds(attente);
                    Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-cortege-{cadre.Nom}-{nom}.png"));
                }
                scene.FileDuCortege.Lancer(new Cortege(Time.timeAsDouble, true));
                yield return new WaitForSeconds(0.3f);
                Ecrire(scene.Rendu, Path.Combine(dossier, $"noue-cortege-{cadre.Nom}-immobile.png"));
                scene.FileDuCortege.Arreter();
                scene.Choisir(ModeDeCadrage.Lieu);
            }
            yield return CapturerLeRefuge(partie, scene, dossier);
        }

        /// Le refuge vu de près (J3, recette DA : #74, #133, #140) : l'arche dans ses états réels,
        /// avec les égarés que chaque état appelle, cadrée au lieu puis vers la cavité ; puis la
        /// première éclosion sous l'arche tenue.
        static IEnumerator CapturerLeRefuge(Partie partie, SceneDeLaMare scene, string dossier)
        {
            var refuge = IdlePond.Noyau.Donnees.Amenagements.REFUGE;
            // `montre` : le mouvement de caméra de la découverte est déjà joué (sinon il fausserait les
            // cadrages de la planche) ; le laisser à faux pour voir l'indice naître.
            EtatJeu AvecLeRefuge(EtatJeu e, int decouvert, int? realise, int renaissances, bool montre = true) => e with
            {
                Permanent = e.Permanent with
                {
                    NombreDeRenaissances = renaissances,
                    ScenesJouees = montre ? new[] { IdlePond.Noyau.Donnees.MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE } : e.Permanent.ScenesJouees,
                    Amenagements = new System.Collections.Generic.Dictionary<string, IdlePond.Noyau.EntreeDAmenagement>
                    {
                        [refuge] = new IdlePond.Noyau.EntreeDAmenagement(decouvert, realise),
                    },
                },
            };
            // Lobé seul (la vie de la découverte), Lobé et Feuille (la vie suivante), tous (réalisé).
            // Le nombre de renaissances ne change pas d'un état à l'autre : sinon la scène joue
            // une éclosion au milieu de la capture.
            var etats = new (string Nom, int Decouvert, int? Realise)[]
            {
                ("lobe", 1, null), ("feuille", 0, null), ("tenu", 0, 0),
            };
            partie.Remplacer(AvecLeRefuge(ScenePixelTests.EtatDeLaNoue(16, false), 1, null, 1));
            yield return new WaitForSeconds((float)SortieDeLOeuf.Duree(false) + 0.5f);
            foreach (var cadre in CADRES)
            {
                scene.ImposerLaTaille(cadre.Largeur, cadre.Hauteur);
                foreach (var (nom, decouvert, realise) in etats)
                {
                    partie.Remplacer(AvecLeRefuge(ScenePixelTests.EtatDeLaNoue(16, false), decouvert, realise, 1));
                    scene.Choisir(ModeDeCadrage.Lieu);
                    scene.Recentrer();
                    yield return new WaitForSeconds(1.2f);
                    Ecrire(scene.Rendu, Path.Combine(dossier, $"refuge-{nom}-{cadre.Nom}-lieu.png"));
                    if (scene.PeutExplorer(+1))
                    {
                        for (var i = 0; i < 20; i++) scene.Explorer(+1);
                        yield return new WaitForSeconds(0.3f);
                        Ecrire(scene.Rendu, Path.Combine(dossier, $"refuge-{nom}-{cadre.Nom}-a-droite.png"));
                    }
                    // Deux instants de plus : les égarés bougent, la planche montre leur va-et-vient.
                    yield return new WaitForSeconds(3.5f);
                    Ecrire(scene.Rendu, Path.Combine(dossier, $"refuge-{nom}-{cadre.Nom}-a-droite-plus-tard.png"));
                }
                scene.Recentrer();
            }

            // L'indice du glissement (arbitrage du 16 décembre, point 5) : la première découverte, en
            // portrait. La caméra va montrer l'arche d'elle-même, puis revient ; la lueur et la
            // Sève restent au bord droit tant que le joueur n'y est pas allé.
            {
                // Un vrai portrait de téléphone : c'est là que l'arche est hors champ à l'arrivée.
                scene.ImposerLaTaille(1080, 2340);
                partie.Remplacer(AvecLeRefuge(ScenePixelTests.EtatDeLaNoue(16, false), 0, null, 1, montre: false));
                scene.Choisir(ModeDeCadrage.Lieu);
                scene.Recentrer();
                yield return new WaitForSeconds((float)(IndiceDuRefuge.ALLER_S + 0.1));
                Ecrire(scene.Rendu, Path.Combine(dossier, "refuge-indice-portrait-decouverte.png"));
                yield return new WaitForSeconds((float)(IndiceDuRefuge.TENIR_S + IndiceDuRefuge.RETOUR_S + 1.2));
                Ecrire(scene.Rendu, Path.Combine(dossier, "refuge-indice-portrait-lieu.png"));
            }

            // #140 : la première éclosion sous l'arche tenue — une renaissance de plus, l'œuf
            // posé sous l'arche, puis l'alevin qui nage à sa place pendant 2,5 s (la première au refuge). La caméra du lieu la suit.
            {
                var cadre = CADRES[0];
                scene.ImposerLaTaille(cadre.Largeur, cadre.Hauteur);
                scene.Choisir(ModeDeCadrage.Lieu);
                scene.Recentrer();
                partie.Remplacer(AvecLeRefuge(ScenePixelTests.EtatDeLaNoue(256, false), 0, 0, 0));
                yield return new WaitForSeconds(1.2f);
                partie.Remplacer(AvecLeRefuge(ScenePixelTests.EtatDeLaNoue(1, false), 0, 0, 1));
                foreach (var (attente, nom) in new[] { (0.3f, "oeuf"), (1.1f, "fendu"), (0.6f, "larve"), (1.5f, "alevin"), (1.3f, "mi-chemin"), (1.5f, "a-sa-place") })
                {
                    yield return new WaitForSeconds(attente);
                    Ecrire(scene.Rendu, Path.Combine(dossier, $"refuge-eclosion-{cadre.Nom}-{nom}.png"));
                }
            }
        }

        /// La texture, agrandie de k au plus proche voisin : la capture montre ce que voit le
        /// joueur, pixel pour pixel.
        static void Ecrire(RenduPixel rendu, string chemin)
        {
            var rt = rendu.Texture;
            var k = rendu.Dimensions.Facteur;
            var precedente = RenderTexture.active;
            RenderTexture.active = rt;
            var lue = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            lue.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            lue.Apply();
            RenderTexture.active = precedente;

            var grande = new Texture2D(rt.width * k, rt.height * k, TextureFormat.RGBA32, false);
            var source = lue.GetPixels32();
            var cible = new Color32[grande.width * grande.height];
            for (var y = 0; y < grande.height; y++)
                for (var x = 0; x < grande.width; x++)
                    cible[y * grande.width + x] = source[(y / k) * rt.width + x / k];
            grande.SetPixels32(cible);
            grande.Apply();
            File.WriteAllBytes(chemin, grande.EncodeToPNG());
            Object.Destroy(lue);
            Object.Destroy(grande);
        }
    }
}
