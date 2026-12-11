using System;
using System.Collections;
using System.IO;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Les captures de l'INTERFACE par format (spec du 2026-10-08) : téléphone, tablette en
    /// portrait et en paysage, PC — la mare, le tiroir des espèces et celui des réglages.
    /// Le panneau est rendu dans une texture de la taille voulue (la capture d'écran rend une
    /// image vide en batch) : la scène dessinée n'y est pas, seulement l'interface.
    /// Lancées par `outils/unity.sh captures`, ignorées ailleurs.
    /// </summary>
    public class CapturesDeControleDesReglages
    {
        static readonly (string Nom, FormatDAffichage Format, int Largeur, int Hauteur)[] CADRES =
        {
            ("telephone", FormatDAffichage.Telephone, 1080, 2340),
            ("telephone-paysage", FormatDAffichage.Telephone, 2340, 1080),
            ("tablette-portrait", FormatDAffichage.Tablette, 1640, 2360),
            ("tablette-paysage", FormatDAffichage.Tablette, 2360, 1640),
            ("pc", FormatDAffichage.Pc, 1920, 1080),
        };

        static readonly (string Nom, Tiroir Tiroir)[] VUES =
        {
            ("mare", Tiroir.Aucun), ("toi", Tiroir.Toi), ("especes", Tiroir.Especes), ("reglages", Tiroir.Reglages),
            ("bibliotheque", Tiroir.Journal), ("debloquer", Tiroir.Debloquer),
        };

        [UnityTest]
        public IEnumerator Ecrire_les_captures_des_formats()
        {
            if (Environment.GetEnvironmentVariable("IDLEPOND_CAPTURES") != "1") Assert.Ignore("captures : outils/unity.sh captures");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("captures : il faut un affichage (pas -nographics)");

            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            // Horloge figée : la fenêtre des dix touchers par seconde ne glisse que si on l'avance.
            var horloge = new HorlogeFigee(1_700_000_000_000L);
            var partie = new Partie(horloge);
            ServicesDePartie.Installer(partie);
            ServicesDePartie.DemanderLAccueil(premiereFois: false);
            var chargement = SceneManager.LoadSceneAsync("Mare");
            while (!chargement.isDone) yield return null;
            UIDocument document = null;
            for (var i = 0; i < 120 && document?.rootVisualElement?.Q<VisualElement>("racine") == null; i++)
            {
                yield return null;
                document = Object.FindAnyObjectByType<UIDocument>();
            }
            Assert.That(document, Is.Not.Null);
            var interfaceDeLaMare = document.GetComponent<RacineDeLInterface>();
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            var panneau = document.panelSettings;

            var dossier = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "captures"));
            Directory.CreateDirectory(dossier);
            var effacement = panneau.clearColor;
            var couleur = panneau.colorClearValue;
            panneau.clearColor = true;
            panneau.colorClearValue = new Color(0.04f, 0.09f, 0.09f, 1f);
            try
            {
                // D'abord l'accueil, dans chaque format ; puis on entre dans la mare.
                foreach (var cadre in CADRES)
                {
                    var rt = new RenderTexture(cadre.Largeur, cadre.Hauteur, 24, RenderTextureFormat.ARGB32);
                    panneau.targetTexture = rt;
                    magasin.Modifier(r => r with { Affichage = cadre.Format });
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{cadre.Nom}-accueil.png"));
                    panneau.targetTexture = null;
                    Object.Destroy(rt);
                }
                var entre = false;
                foreach (var cadre in CADRES)
                {
                    var rt = new RenderTexture(cadre.Largeur, cadre.Hauteur, 24, RenderTextureFormat.ARGB32);
                    panneau.targetTexture = rt;
                    magasin.Modifier(r => r with { Affichage = cadre.Format });
                    if (!entre)
                    {
                        // On entre dans la mare panneau posé sur sa texture : détaché, le doigt
                        // ne trouvait pas « Continuer », et l'accueil restait sur toutes les vues.
                        yield return new WaitForSeconds(0.6f);
                        yield return Doigt.Toucher(document.rootVisualElement.Q<VisualElement>("accueil-principal"));
                        yield return new WaitForSeconds(0.6f);
                        entre = true;
                    }
                    foreach (var vue in VUES)
                    {
                        // Ticket #39 : la Bibliothèque se montre par son sommaire.
                        if (vue.Tiroir == Tiroir.Journal) interfaceDeLaMare.OuvrirLaBibliotheque(RayonDeLaBibliotheque.Sommaire);
                        // Revue #66 : les réglages se montrent par leur sommaire.
                        else if (vue.Tiroir == Tiroir.Reglages) interfaceDeLaMare.OuvrirLesReglages(CategorieDeReglages.Sommaire);
                        else interfaceDeLaMare.Ouvrir(vue.Tiroir);
                        yield return new WaitForSeconds(0.6f);
                        Ecrire(rt, Path.Combine(dossier, $"ui-{cadre.Nom}-{vue.Nom}.png"));
                        if (vue.Tiroir == Tiroir.Aucun) yield return CapturerUnToucher(document, horloge, rt, Path.Combine(dossier, $"ui-{cadre.Nom}-toucher.png"));
                    }
                    // Revue #66 : deux pages de réglages, les plus denses.
                    foreach (var (categorie, nom) in new[] { (CategorieDeReglages.Accessibilite, "reglages-accessibilite"), (CategorieDeReglages.Sauvegarde, "reglages-sauvegarde") })
                    {
                        interfaceDeLaMare.OuvrirLesReglages(categorie);
                        yield return new WaitForSeconds(0.6f);
                        Ecrire(rt, Path.Combine(dossier, $"ui-{cadre.Nom}-{nom}.png"));
                    }
                    // Navigation du 2026-12-08 (#26) : le volet compact et étendu, et replié au PC.
                    interfaceDeLaMare.Ouvrir(Tiroir.Especes);
                    foreach (var (hauteur, nom) in new[] { (HauteurDuVolet.Compact, "volet-compact"), (HauteurDuVolet.Etendu, "volet-etendu") })
                    {
                        interfaceDeLaMare.ChoisirLaHauteur(hauteur);
                        yield return new WaitForSeconds(0.6f);
                        Ecrire(rt, Path.Combine(dossier, $"ui-{cadre.Nom}-{nom}.png"));
                    }
                    if (cadre.Format == FormatDAffichage.Pc)
                    {
                        interfaceDeLaMare.ReplierLeVolet(true);
                        yield return new WaitForSeconds(0.6f);
                        Ecrire(rt, Path.Combine(dossier, $"ui-{cadre.Nom}-volet-replie.png"));
                    }
                    interfaceDeLaMare.ChoisirLaHauteur(HauteurDuVolet.Intermediaire);
                    // Navigation du 2026-12-08 (#46) : le cadrage de près, tiroir fermé.
                    interfaceDeLaMare.Ouvrir(Tiroir.Aucun);
                    var scene = Object.FindAnyObjectByType<IdlePond.Jeu.Scene.SceneDeLaMare>();
                    scene?.Choisir(IdlePond.Jeu.Scene.ModeDeCadrage.Heros);
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{cadre.Nom}-de-pres.png"));
                    scene?.Choisir(IdlePond.Jeu.Scene.ModeDeCadrage.Lieu);
                    interfaceDeLaMare.Ouvrir(Tiroir.Aucun);
                    panneau.targetTexture = null;
                    Object.Destroy(rt);
                }

                // « Lire l'eau » appris, un pic de production : la pastille dit ce que rentrer vaudrait.
                {
                    var rt = new RenderTexture(CADRES[0].Largeur, CADRES[0].Hauteur, 24, RenderTextureFormat.ARGB32);
                    panneau.targetTexture = rt;
                    magasin.Modifier(r => r with { Affichage = CADRES[0].Format });
                    interfaceDeLaMare.Ouvrir(Tiroir.Aucun);
                    // Mare pleine, trois touchers : chacun dit ce qu'il fait porter de plus (2026-11-14).
                    // La mare est remplie juste avant chaque toucher : la boucle tourne en temps réel.
                    partie.Remplacer(partie.Etat with
                    {
                        Cycle = partie.Etat.Cycle with { AcquisDeSejour = 0 },
                    });
                    yield return new WaitForSeconds(0.6f);
                    horloge.AvancerMs(2000);
                    var couche = document.rootVisualElement.Q<VisualElement>("toucher");
                    var bord = couche.worldBound;
                    foreach (var (x, y) in new[] { (0.3f, 0.3f), (0.6f, 0.4f), (0.45f, 0.55f) })
                    {
                        partie.Remplacer(partie.Etat with
                        {
                            Cycle = partie.Etat.Cycle with { ManaCourant = IdlePond.Noyau.Economie.Contenance(partie.Etat) },
                        });
                        yield return Doigt.ToucherEn(couche, new Vector2(bord.x + bord.width * x, bord.y + bord.height * y));
                    }
                    yield return new WaitForSeconds(0.15f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-toucher-plein.png"));

                    var etat = partie.Etat;
                    partie.Remplacer(etat with
                    {
                        Cycle = etat.Cycle with { ProductionPicParSeconde = IdlePond.Noyau.Decimal.Parse("1e6") },
                        Permanent = etat.Permanent with { NoeudsTechnique = new[] { "renaissance-lire-l-eau" } },
                    });
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-lire-l-eau.png"));

                    // « Compter les siens » : une espèce convaincue, sa part en pente, puis son débit.
                    partie.Convaincre(IdlePond.Noyau.Donnees.Especes.Toutes[0].Id);
                    interfaceDeLaMare.Ouvrir(Tiroir.Especes);
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-pente.png"));
                    partie.Remplacer(partie.Etat with
                    {
                        Permanent = partie.Etat.Permanent with { NoeudsTechnique = new[] { "renaissance-lire-l-eau", "entretien-compte" } },
                    });
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-compte.png"));

                    // « La file » : deux creux demandés d'avance, sans de quoi les payer.
                    interfaceDeLaMare.Ouvrir(Tiroir.Aucun);
                    partie.Remplacer(partie.Etat with
                    {
                        Cycle = partie.Etat.Cycle with { ManaCourant = IdlePond.Noyau.Decimal.Zero, CreuxDemandes = 2 },
                        Permanent = partie.Etat.Permanent with { NoeudsTechnique = new[] { "creusement-file" } },
                    });
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-file.png"));

                    // Le retour (2026-11-27) : trois heures loin, puis dix — le séjour rapporté et
                    // la jauge de ses tranches, pleine ou non, et la ligne du plafond. La file est
                    // vidée d'abord : ses creux, creusés pendant l'absence, s'annonceraient par-dessus.
                    partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { CreuxDemandes = 0 } });
                    foreach (var heures in new[] { 3, 10 })
                    {
                        horloge.AvancerMs(heures * 3_600_000L);
                        partie.Reprendre();
                        yield return new WaitForSeconds(0.6f);
                        Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-retour-{heures}h.png"));
                        yield return Doigt.Toucher(document.rootVisualElement.Q<VisualElement>("retour-reprendre"));
                    }

                    // La percée (2026-11-25) : la Noue creusée jusqu'au fond, la loche pas encore
                    // ralliée — « Rallie d'abord la loche » ; puis ralliée — « Percer vers le Gour ».
                    var auBord = ScenePixelTests.EtatDeLaNoue(16, false);
                    var sansLaLoche = new System.Collections.Generic.Dictionary<string, IdlePond.Noyau.EtatEspece>(auBord.Cycle.Especes)
                    {
                        ["loche"] = new IdlePond.Noyau.EtatEspece(false, 0),
                    };
                    partie.Remplacer(auBord with
                    {
                        Cycle = auBord.Cycle with { Especes = sansLaLoche, CreuxDemandes = 0, ManaCourant = IdlePond.Noyau.Economie.Contenance(auBord) },
                    });
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-percee-fermee.png"));
                    partie.Remplacer(auBord with
                    {
                        Cycle = auBord.Cycle with { CreuxDemandes = 0, ManaCourant = IdlePond.Noyau.Economie.Contenance(auBord) },
                    });
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-percee-ouverte.png"));

                    // #30 : Mare → Améliorations de la Noue, l'aperçu de ce que chaque achat change
                    // dans le lieu ; deux rangs de vase : le prochain ouvre le premier élargissement.
                    var bonusDeLaNoue = new System.Collections.Generic.Dictionary<string, int> { [IdlePond.Jeu.Scene.NoueElargie.VASE] = 2 };
                    partie.Remplacer(auBord with
                    {
                        Cycle = auBord.Cycle with { Bonus = bonusDeLaNoue, CreuxDemandes = 0, ManaCourant = IdlePond.Noyau.Economie.Contenance(auBord) },
                    });
                    interfaceDeLaMare.OuvrirLesAmeliorations(IdlePond.Jeu.Scene.NoueElargie.LIEU);
                    yield return new WaitForSeconds(0.6f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-ameliorations-noue.png"));
                    interfaceDeLaMare.Ouvrir(Tiroir.Aucun);

                    // Les expéditions (2026-11-27) : la fiche du chabot, où partir et ce qu'il peut
                    // rapporter (une relique tenue, l'autre en silhouette) ; puis le chabot en voyage.
                    var auGour = ExpeditionsJouablesTests.EtatAuGour();
                    partie.Remplacer(auGour with
                    {
                        Cycle = auGour.Cycle with { Reliques = new[] { "relique-noue-2" }, ManaCourant = IdlePond.Noyau.Economie.Contenance(auGour) },
                    });
                    interfaceDeLaMare.Ouvrir(Tiroir.Especes);
                    yield return new WaitForSeconds(0.6f);
                    var ficheDuChabot = document.rootVisualElement.Q<VisualElement>("expedition-chabot");
                    ficheDuChabot.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(ficheDuChabot);
                    yield return new WaitForSeconds(0.3f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-expedition.png"));
                    partie.PartirEnExpedition("chabot", IdlePond.Noyau.Donnees.Assises.Toutes[1].Id);
                    yield return new WaitForSeconds(0.6f);
                    ficheDuChabot.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(ficheDuChabot);
                    yield return new WaitForSeconds(0.3f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-en-voyage.png"));

                    // La bibliothèque : trois reliques trouvées, les autres en silhouette.
                    partie.Remplacer(auGour with
                    {
                        Cycle = auGour.Cycle with { Reliques = new[] { "relique-noue-1", "relique-noue-2", "relique-gour-2" } },
                        Permanent = auGour.Permanent with
                        {
                            ReliquesTrouvees = new[] { "relique-noue-1", "relique-noue-2", "relique-gour-2" },
                            AmeliorationsDeRenaissance = new System.Collections.Generic.Dictionary<string, int>
                            {
                                [IdlePond.Noyau.Donnees.AmeliorationsDeRenaissance.RELIQUES_ID] = 2,
                            },
                        },
                    });
                    interfaceDeLaMare.OuvrirLaBibliotheque(RayonDeLaBibliotheque.Reliques);
                    yield return new WaitForSeconds(0.6f);
                    var premiereRelique = document.rootVisualElement.Q<VisualElement>("niche-relique-noue-2");
                    premiereRelique.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(premiereRelique);
                    yield return new WaitForSeconds(0.3f);
                    yield return Doigt.Toucher(premiereRelique);
                    yield return new WaitForSeconds(0.3f);
                    var ficheDeLaVitrine = document.rootVisualElement.Q<VisualElement>("vitrine-fiche");
                    ficheDeLaVitrine.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(ficheDeLaVitrine);
                    yield return new WaitForSeconds(0.3f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-reliques.png"));

                    // L'œuf : deux reliques à emporter sur trois, une cochée.
                    interfaceDeLaMare.Ouvrir(Tiroir.Oeuf);
                    yield return new WaitForSeconds(0.6f);
                    var caseDeRelique = document.rootVisualElement.Q<VisualElement>("garder-relique-gour-2");
                    caseDeRelique.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(caseDeRelique);
                    yield return new WaitForSeconds(0.3f);
                    yield return Doigt.Toucher(caseDeRelique);
                    yield return new WaitForSeconds(0.3f);
                    Ecrire(rt, Path.Combine(dossier, $"ui-{CADRES[0].Nom}-garde-des-reliques.png"));

                    panneau.targetTexture = null;
                    Object.Destroy(rt);
                }
            }
            finally
            {
                panneau.targetTexture = null;
                panneau.clearColor = effacement;
                panneau.colorClearValue = couleur;
                ServicesDePartie.Oublier();
            }
        }

        /// Trois touchers sur la mare, capturés en plein vol (spec du toucher, §2).
        static IEnumerator CapturerUnToucher(UIDocument document, HorlogeFigee horloge, RenderTexture rt, string chemin)
        {
            horloge.AvancerMs(2000);
            var couche = document.rootVisualElement.Q<VisualElement>("toucher");
            var cadre = couche.worldBound;
            foreach (var (x, y) in new[] { (0.3f, 0.3f), (0.6f, 0.4f), (0.45f, 0.55f) })
                yield return Doigt.ToucherEn(couche, new Vector2(cadre.x + cadre.width * x, cadre.y + cadre.height * y));
            yield return new WaitForSeconds(0.15f);
            Ecrire(rt, chemin);
            yield return new WaitForSeconds(0.8f);
        }

        static void Ecrire(RenderTexture rt, string chemin)
        {
            var precedente = RenderTexture.active;
            RenderTexture.active = rt;
            var lue = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            lue.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            lue.Apply();
            RenderTexture.active = precedente;
            File.WriteAllBytes(chemin, lue.EncodeToPNG());
            Object.Destroy(lue);
        }
    }
}
