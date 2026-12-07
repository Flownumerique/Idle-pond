using System.Collections;
using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// Le menu des réglages dans la vraie Mare (spec du 2026-10-08) : il s'ouvre, et ce
    /// qu'on y change se voit sur la racine et sur le panneau. Les réglages sont modifiés
    /// par le magasin, comme le menu le fait : on vérifie l'effet, pas le doigt.
    /// </summary>
    public class ReglagesJouablesTests
    {
        UIDocument document;
        RacineDeLInterface interfaceDeLaMare;
        VisualElement racine;
        MagasinDeReglages magasin;

        [UnitySetUp]
        public IEnumerator Charger()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            ServicesDePartie.Installer(new Partie(new HorlogeFigee(1_700_000_000_000L)));
            var chargement = SceneManager.LoadSceneAsync("Mare");
            while (!chargement.isDone) yield return null;
            racine = null;
            for (var i = 0; i < 120 && racine == null; i++)
            {
                yield return null;
                document = Object.FindAnyObjectByType<UIDocument>();
                racine = document != null ? document.rootVisualElement?.Q<VisualElement>("racine") : null;
            }
            Assert.That(racine, Is.Not.Null, "l'interface ne s'est jamais branchée");
            interfaceDeLaMare = document.GetComponent<RacineDeLInterface>();
            magasin = Boucle.ObtenirOuCreerLesReglages();
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        [UnityTest]
        public IEnumerator La_roue_est_dans_la_barre_et_le_tiroir_des_reglages_s_ouvre()
        {
            Assert.That(racine.Q<VisualElement>("roue-reglages"), Is.Not.Null);
            interfaceDeLaMare.Ouvrir(Tiroir.Reglages);
            yield return null;
            Assert.That(interfaceDeLaMare.TiroirOuvert, Is.EqualTo(Tiroir.Reglages));
            Assert.That(racine.Q<VisualElement>("tiroir-reglages").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            foreach (var nom in new[] { "onglet-son", "onglet-affichage", "onglet-jeu", "onglet-accessibilite", "reinitialiser" })
                Assert.That(racine.Q<VisualElement>(nom), Is.Not.Null, nom);
        }

        [UnityTest]
        public IEnumerator Forcer_un_format_pose_sa_classe_et_elle_seule()
        {
            foreach (var format in new[] { FormatDAffichage.Telephone, FormatDAffichage.Tablette, FormatDAffichage.Pc })
            {
                magasin.Modifier(r => r with { Affichage = format });
                yield return null;
                var posees = Adaptation.CLASSES_DE_FORMAT.Where(racine.ClassListContains).ToList();
                Assert.That(posees, Is.EqualTo(new[] { Adaptation.ClasseDu(format) }), format.ToString());
            }
        }

        [UnityTest]
        public IEnumerator L_accessibilite_pose_ses_classes()
        {
            magasin.Modifier(r => r with { MouvementReduit = true, ContrasteRenforce = true });
            yield return null;
            Assert.That(racine.ClassListContains("mouvement-reduit"), Is.True);
            Assert.That(racine.ClassListContains("contraste"), Is.True);
            magasin.Modifier(r => r with { MouvementReduit = false, ContrasteRenforce = false });
            yield return null;
            Assert.That(racine.ClassListContains("mouvement-reduit"), Is.False);
            Assert.That(racine.ClassListContains("contraste"), Is.False);
        }

        [UnityTest]
        public IEnumerator La_taille_change_l_echelle_du_panneau_qui_est_remise_a_l_arret()
        {
            // La résolution courante est déjà celle du format reconnu (PC en batch) : la base
            // est celle que le débranchement rend à l'asset.
            magasin.Modifier(r => r with { Affichage = FormatDAffichage.Telephone, TailleDInterface = 1.25 });
            yield return null;
            var agrandie = document.panelSettings.referenceResolution;
            interfaceDeLaMare.enabled = false;
            var rendue = document.panelSettings.referenceResolution;
            Assert.That(rendue, Is.EqualTo(new Vector2Int(1080, 1920)), "l'asset ne doit pas garder l'échelle du joueur");
            Assert.That(agrandie.x, Is.EqualTo(Mathf.RoundToInt(rendue.x / 1.25f)));
        }

        [UnityTest]
        public IEnumerator La_notation_reecrit_le_mana_tout_de_suite()
        {
            var partie = ServicesDePartie.Partie;
            partie.Remplacer(partie.Etat with
            {
                Cycle = partie.Etat.Cycle with { ManaCourant = new Decimal(1.5e6) },
                Permanent = partie.Etat.Permanent with { ContenanceMana = new Decimal(1e9) },
            });
            magasin.Modifier(r => r with { Notation = Notation.Scientifique });
            Assert.That(racine.Q<Label>("mana-valeur").text, Does.Contain("e+6"));
            magasin.Modifier(r => r with { Notation = Notation.Suffixes });
            Assert.That(racine.Q<Label>("mana-valeur").text, Does.Contain("M"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Masquer_les_annonces_oublie_celles_qui_attendaient()
        {
            // Le premier pas de la boucle ouvre « La première heure » : on l'attend, sans quoi
            // le chapitre arrive APRÈS le masquage, selon la vitesse des images (2026-12-07).
            for (var i = 0; i < 120 && ServicesDePartie.Partie.AAnnoncer.Count == 0; i++) yield return null;
            Assert.That(ServicesDePartie.Partie.AAnnoncer, Is.Not.Empty, "une annonce attend");
            magasin.Modifier(r => r with { AnnoncesAffichees = false });
            yield return null;
            Assert.That(ServicesDePartie.Partie.AAnnoncer, Is.Empty);
            Assert.That(racine.Q<VisualElement>("annonces").childCount, Is.EqualTo(0));
        }
    
        IEnumerator OuvrirLOngletJeu()
        {
            interfaceDeLaMare.Ouvrir(Tiroir.Reglages);
            // Le tiroir glisse en 0,26 s : on touche une fois qu'il est arrivé.
            yield return new WaitForSeconds(0.5f);
            yield return Doigt.Toucher(racine.Q<VisualElement>("onglet-jeu"));
        }

        void DonnerDuMana()
        {
            var partie = ServicesDePartie.Partie;
            partie.Remplacer(partie.Etat with
            {
                Cycle = partie.Etat.Cycle with { ManaCourant = new Decimal(5e5) },
                Permanent = partie.Etat.Permanent with { ContenanceMana = new Decimal(1e9) },
            });
        }

        [UnityTest]
        public IEnumerator Envoyer_le_releve_l_ecrit_a_cote_de_la_partie_hors_navigateur()
        {
            yield return OuvrirLOngletJeu();
            var bouton = racine.Q<VisualElement>("envoyer-le-releve");
            Assert.That(bouton, Is.Not.Null, "le bouton est dans l'onglet Jeu");
            // Il est en bas de l'onglet : le doigt touche à l'écran, on y fait d'abord défiler.
            bouton.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(bouton);
            yield return null;
            yield return null;

            yield return Doigt.Toucher(bouton);
            yield return null;
            var issue = racine.Q<Label>("issue-du-releve");
            Assert.That(issue.text, Does.StartWith("Écrit dans "));
            var releves = Directory.GetFiles(Boucle.DossierDeSauvegarde(), "idlepond-releve-*.json");
            Assert.That(releves, Is.Not.Empty, "le relevé est dans le dossier redirigé");
            var paquet = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(releves[0]));
            Assert.That((int)paquet["version"], Is.EqualTo(1));
            Assert.That(((Newtonsoft.Json.Linq.JArray)paquet["journal"]).Count, Is.GreaterThan(0), "la session de la Mare est dans le journal");
            foreach (var releve in releves) File.Delete(releve);
        }

        [UnityTest]
        public IEnumerator Effacer_demande_deux_touchers_puis_rend_une_partie_neuve_et_une_copie()
        {
            DonnerDuMana();
            yield return OuvrirLOngletJeu();
            var bouton = racine.Q<VisualElement>("reinitialiser");

            yield return Doigt.Toucher(bouton);
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.ManaCourant.ToNumber(), Is.GreaterThanOrEqualTo(5e5), "un seul toucher ne fait rien");

            yield return Doigt.Toucher(bouton);
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.ManaCourant.ToNumber(), Is.LessThan(1e3), "deux touchers effacent");
            Assert.That(interfaceDeLaMare.TiroirOuvert, Is.EqualTo(Tiroir.Aucun));
            var copies = Directory.GetFiles(Boucle.DossierDeSauvegarde(), "idlepond.avant-reinitialisation-*.json");
            Assert.That(copies, Is.Not.Empty, "la copie est dans le dossier redirigé");
            foreach (var copie in copies) File.Delete(copie);
        }

        [UnityTest]
        public IEnumerator Une_confirmation_armee_ne_survit_pas_a_un_autre_tiroir()
        {
            DonnerDuMana();
            yield return OuvrirLOngletJeu();
            yield return Doigt.Toucher(racine.Q<VisualElement>("reinitialiser"));

            interfaceDeLaMare.Ouvrir(Tiroir.Toi);
            yield return null;
            interfaceDeLaMare.Ouvrir(Tiroir.Reglages);
            yield return new WaitForSeconds(0.5f);
            yield return Doigt.Toucher(racine.Q<VisualElement>("reinitialiser"));
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.ManaCourant.ToNumber(), Is.GreaterThanOrEqualTo(5e5));
        }
    }
}
