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
            foreach (var nom in new[] { "onglet-son", "onglet-affichage", "onglet-jeu", "onglet-accessibilite",
                         "onglet-sauvegarde", "onglet-a-propos", "reinitialiser" })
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
    
        /// Le tiroir ouvert sur le sommaire, puis la catégorie touchée au doigt.
        IEnumerator OuvrirLaCategorie(string entree)
        {
            interfaceDeLaMare.OuvrirLesReglages(CategorieDeReglages.Sommaire);
            // Le tiroir glisse en 0,26 s : on touche une fois qu'il est arrivé.
            yield return new WaitForSeconds(0.5f);
            yield return Doigt.Toucher(racine.Q<VisualElement>(entree));
        }

        bool Visible(string nom) => racine.Q<VisualElement>(nom).resolvedStyle.display == DisplayStyle.Flex;

        [UnityTest, Description("#66 : un sommaire de six catégories, une page, un retour")]
        public IEnumerator Le_sommaire_ouvre_une_categorie_et_le_retour_y_ramene()
        {
            yield return OuvrirLaCategorie("onglet-son");
            Assert.That(interfaceDeLaMare.CategorieDesReglages, Is.EqualTo(CategorieDeReglages.Son));
            Assert.That(Visible("reglages-sommaire"), Is.False);
            Assert.That(Visible("reglages-page-son"), Is.True);
            Assert.That(Visible("reglages-page-affichage"), Is.False);

            yield return Doigt.Toucher(racine.Q<VisualElement>("reglages-retour"));
            Assert.That(interfaceDeLaMare.CategorieDesReglages, Is.EqualTo(CategorieDeReglages.Sommaire));
            Assert.That(Visible("reglages-sommaire"), Is.True);
            Assert.That(Visible("reglages-page-son"), Is.False);
        }

        [UnityTest, Description("#66 : la catégorie ouverte l'est encore au retour du tiroir")]
        public IEnumerator La_categorie_se_retrouve_a_la_reouverture()
        {
            yield return OuvrirLaCategorie("onglet-accessibilite");
            interfaceDeLaMare.Ouvrir(Tiroir.Aucun);
            yield return new WaitForSeconds(0.4f);
            interfaceDeLaMare.Ouvrir(Tiroir.Reglages);
            yield return new WaitForSeconds(0.5f);
            Assert.That(interfaceDeLaMare.CategorieDesReglages, Is.EqualTo(CategorieDeReglages.Accessibilite));
            Assert.That(Visible("reglages-page-accessibilite"), Is.True);
        }

        [UnityTest, Description("#66 : la taille de l'interface n'a qu'une place, Accessibilité, avec son aperçu")]
        public IEnumerator La_taille_est_dans_l_accessibilite_avec_un_apercu()
        {
            yield return OuvrirLaCategorie("onglet-accessibilite");
            var page = racine.Q<VisualElement>("reglages-page-accessibilite");
            Assert.That(page.Q<VisualElement>("taille-interface"), Is.Not.Null);
            Assert.That(racine.Query<VisualElement>("taille-interface").ToList().Count, Is.EqualTo(1));
            Assert.That(page.Q<VisualElement>("apercu-accessibilite"), Is.Not.Null);
            Assert.That(racine.Q<Label>("apercu-accessibilite-chiffre").text, Does.Contain("1,25"));
        }

        [UnityTest, Description("#66 : l'aide courte se relit dans Expérience de jeu, sans rien rejouer")]
        public IEnumerator L_aide_courte_est_dans_l_experience_de_jeu()
        {
            var etatAvant = ServicesDePartie.Partie.Etat;
            yield return OuvrirLaCategorie("onglet-jeu");
            var aide = racine.Q<VisualElement>("reglages-page-jeu").Q<VisualElement>("aide-courte");
            Assert.That(aide, Is.Not.Null);
            Assert.That(aide.childCount, Is.EqualTo(4));
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(etatAvant.Cycle.PaliersOuverts));
        }

        IEnumerator ToucherApresDefilement(string nom)
        {
            var element = racine.Q<VisualElement>(nom);
            element.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(element);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(element);
        }

        [UnityTest, Description("#50/#66 : un code se lit d'abord, sans rien remplacer, et s'annule")]
        public IEnumerator Un_code_se_lit_avant_de_remplacer_la_partie()
        {
            DonnerDuMana();
            var code = ServicesDePartie.Partie.Exporter();
            var partie = ServicesDePartie.Partie;
            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { ManaCourant = new Decimal(42) } });
            yield return OuvrirLaCategorie("onglet-sauvegarde");

            racine.Q<TextField>("code-colle").value = code;
            yield return ToucherApresDefilement("lire-le-code");
            Assert.That(Visible("code-examen"), Is.True, "le contenu du code est montré");
            Assert.That(racine.Q<Label>("code-resume").text, Does.Contain("mana"));
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.ManaCourant.ToNumber(), Is.LessThan(100), "lire ne remplace rien");

            yield return ToucherApresDefilement("code-annuler");
            Assert.That(Visible("code-examen"), Is.False);
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.ManaCourant.ToNumber(), Is.LessThan(100), "annuler ne remplace rien");
        }

        [UnityTest, Description("#50/#66 : un code abîmé est refusé à la lecture, rien n'est proposé")]
        public IEnumerator Un_code_abime_est_refuse_a_la_lecture()
        {
            yield return OuvrirLaCategorie("onglet-sauvegarde");
            racine.Q<TextField>("code-colle").value = "pas un code";
            yield return ToucherApresDefilement("lire-le-code");
            Assert.That(Visible("code-refus"), Is.True);
            Assert.That(Visible("code-examen"), Is.False);
        }

        [UnityTest, Description("#66 : rétablir les réglages ne touche pas la partie")]
        public IEnumerator Retablir_les_reglages_ne_touche_pas_la_partie()
        {
            DonnerDuMana();
            magasin.Modifier(r => r with { ContrasteRenforce = true });
            interfaceDeLaMare.OuvrirLesReglages(CategorieDeReglages.Sommaire);
            yield return new WaitForSeconds(0.5f);
            var bouton = racine.Q<VisualElement>("retablir-reglages");
            bouton.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(bouton);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(bouton);
            yield return Doigt.Toucher(bouton);
            Assert.That(magasin.Courants.ContrasteRenforce, Is.False, "les réglages sont rétablis");
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.ManaCourant.ToNumber(), Is.GreaterThanOrEqualTo(5e5), "la partie est intacte");
        }

        [UnityTest, Description("#50/#66 : sauvegarder maintenant passe par le pipeline, et l'état le dit")]
        public IEnumerator Sauvegarder_maintenant_ecrit_et_le_dit()
        {
            SuiviDeSauvegarde.Oublier();
            yield return OuvrirLaCategorie("onglet-sauvegarde");
            yield return Doigt.Toucher(racine.Q<VisualElement>("sauvegarder-maintenant"));
            yield return null;
            // Hors navigateur, l'écriture locale est durable : confirmée tout de suite.
            Assert.That(SuiviDeSauvegarde.DeLaSeance.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.Enregistree));
            Assert.That(racine.Q<Label>("etat-de-la-sauvegarde").text, Does.StartWith("Enregistrée à "));
            Assert.That(File.Exists(Persistance.CheminDeLaSauvegarde(Boucle.DossierDeSauvegarde())), Is.True);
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
        public IEnumerator A_propos_dit_le_format_reconnu_et_le_format_choisi()
        {
            yield return OuvrirLaCategorie("onglet-a-propos");
            var format = racine.Q<Label>("a-propos-format");
            Assert.That(format, Is.Not.Null, "la ligne est dans À propos");
            Assert.That(format.text, Does.StartWith("Écran reconnu : ").And.Contain("choisi : "));
        }

        [UnityTest]
        public IEnumerator Envoyer_le_releve_l_ecrit_a_cote_de_la_partie_hors_navigateur()
        {
            yield return OuvrirLaCategorie("onglet-a-propos");
            var bouton = racine.Q<VisualElement>("envoyer-le-releve");
            Assert.That(bouton, Is.Not.Null, "le bouton est dans À propos");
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
            yield return OuvrirLaCategorie("onglet-sauvegarde");
            var bouton = racine.Q<VisualElement>("reinitialiser");
            bouton.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(bouton);
            yield return null;
            yield return null;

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
            yield return OuvrirLaCategorie("onglet-sauvegarde");
            var bouton = racine.Q<VisualElement>("reinitialiser");
            bouton.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(bouton);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(bouton);

            interfaceDeLaMare.Ouvrir(Tiroir.Toi);
            yield return null;
            interfaceDeLaMare.Ouvrir(Tiroir.Reglages);
            yield return new WaitForSeconds(0.5f);
            bouton.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(bouton);
            yield return null;
            yield return null;
            yield return Doigt.Toucher(bouton);
            Assert.That(ServicesDePartie.Partie.Etat.Cycle.ManaCourant.ToNumber(), Is.GreaterThanOrEqualTo(5e5));
        }
    }
}
