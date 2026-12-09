using System.Collections;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// L'écran mobile (spec du 2026-10-07) : la mare au centre, un tiroir à la fois, et
    /// Creuser posé sur la mare tant qu'il reste de la roche.
    /// </summary>
    public class TiroirsTests
    {
        static readonly (Tiroir Quel, string Nom)[] TIROIRS =
        {
            (Tiroir.Toi, "tiroir-toi"), (Tiroir.Especes, "tiroir-especes"), (Tiroir.Debloquer, "tiroir-debloquer"),
            (Tiroir.Oeuf, "tiroir-oeuf"), (Tiroir.Journal, "tiroir-journal"),
        };

        RacineDeLInterface racine;
        VisualElement arbre;

        [UnitySetUp]
        public IEnumerator Preparer()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
            SauvegardeDeTest.Rediriger();
            ServicesDePartie.Installer(new Partie(new HorlogeFigee(1_700_000_000_000L)));
            yield return ScenePixelTests.ChargerLaMare(_ => { });
            for (var i = 0; i < 60 && (racine == null || racine.CadreDeScene == null); i++)
            {
                yield return null;
                racine = Object.FindAnyObjectByType<RacineDeLInterface>();
            }
            Assert.That(racine, Is.Not.Null);
            arbre = racine.GetComponent<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void Ranger()
        {
            ServicesDePartie.Oublier();
            Volet.Oublier();
        }

        static bool Visible(VisualElement e) => e.resolvedStyle.display != DisplayStyle.None;

        /// Le tiroir glisse : il est ouvert quand il porte la classe, qu'il reçoit une image
        /// après avoir été montré.
        static bool Ouvert(VisualElement e) => Visible(e) && e.ClassListContains("ouvert");

        [UnityTest]
        public IEnumerator Au_depart_la_mare_est_entiere()
        {
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun));
            Assert.That(Visible(arbre.Q("tiroir")), Is.False);
            Assert.That(Visible(arbre.Q("voile-du-tiroir")), Is.False);
            Assert.That(arbre.Q("dock").childCount, Is.EqualTo(5), "Héros, Tribus, Explorer, Carnet, L’œuf (navigation du 2026-12-08)");
        }

        [UnityTest]
        public IEnumerator Un_seul_tiroir_est_ouvert_a_la_fois()
        {
            foreach (var (quel, nom) in TIROIRS)
            {
                racine.Ouvrir(quel);
                yield return null;
                yield return null;
                Assert.That(Ouvert(arbre.Q("tiroir")), Is.True, nom);
                // Ticket #26 : les panneaux de jeu laissent la mare jouable, sans voile.
                Assert.That(Ouvert(arbre.Q("voile-du-tiroir")), Is.EqualTo(RacineDeLInterface.AvecVoile(quel)), nom);
                Assert.That(arbre.Q("voile-du-tiroir").pickingMode == PickingMode.Position, Is.EqualTo(RacineDeLInterface.AvecVoile(quel)), nom);
                Assert.That(arbre.Q("centre").ClassListContains(RacineDeLInterface.CLASSE_TIROIR_OUVERT), Is.True, nom);
                Assert.That(arbre.Q<Label>("tiroir-titre").text, Is.Not.Empty, nom + " a un titre");
                Assert.That(arbre.Q<Label>("tiroir-sous-titre").text, Is.Not.Empty, nom + " a un sous-titre");
                foreach (var (autre, autreNom) in TIROIRS)
                    Assert.That(Visible(arbre.Q(autreNom)), Is.EqualTo(autre == quel), $"{nom} ouvert, {autreNom}");
            }
            racine.Ouvrir(Tiroir.Aucun);
            yield return null;
            Assert.That(arbre.Q("tiroir").ClassListContains("ouvert"), Is.False, "le tiroir redescend aussitôt");
            Assert.That(arbre.Q("voile-du-tiroir").pickingMode, Is.EqualTo(PickingMode.Ignore), "le voile fermé laisse passer les touchers");
            // Une fois redescendu, il n'est plus là du tout.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Visible(arbre.Q("tiroir")), Is.False);
            Assert.That(Visible(arbre.Q("voile-du-tiroir")), Is.False);
        }

        [UnityTest, Description("ticket #26 : Espèces ouvert, toucher l'eau qui reste récolte et laisse le panneau ouvert")]
        public IEnumerator La_mare_reste_jouable_pendant_un_panneau()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            yield return null;
            var eau = arbre.Q("toucher");
            var b = eau.worldBound;
            Assert.That(b.height, Is.GreaterThan(0f), "il reste de l'eau à toucher");
            var partie = ServicesDePartie.Partie;
            var mana = partie.Etat.Cycle.ManaCourant;
            yield return Doigt.ToucherEn(eau, new Vector2(b.center.x, b.y + b.height * 0.5f));
            Assert.That(partie.Etat.Cycle.ManaCourant.Gt(mana), Is.True, "le toucher récolte");
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes), "sans fermer le panneau");
        }

        [UnityTest]
        public IEnumerator Creuser_est_pose_sur_la_mare_tant_qu_il_reste_de_la_roche()
        {
            yield return null;
            var creuser = arbre.Q("creuser");
            Assert.That(creuser.parent, Is.EqualTo(arbre.Q("centre")), "Creuser vit sur la mare, pas dans un tiroir");
            Assert.That(Visible(creuser), Is.True);
            Assert.That(arbre.Q("lieu").Q<Label>().text, Is.Not.Empty, "le lieu porte son nom");
        }

        [UnityTest, Description("navigation du 2026-12-08 : Explorer paraît au dock à la première descente, et mène à la carte sans rien acheter")]
        public IEnumerator Explorer_parait_a_la_premiere_descente_et_mene_a_la_carte()
        {
            var bouton = arbre.Q("dock-explorer");
            Assert.That(bouton, Is.Not.Null);
            // La règle « pas encore » se vérifie sur l'état seul (RevelationTests) : ici, la
            // charge de départ peut déjà payer un bonus, et la mémoire de séance le garderait.
            var partie = ServicesDePartie.Partie;
            var e = partie.Etat;
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 2 } });
            yield return null;
            yield return null;
            Assert.That(Visible(bouton), Is.True, "la première descente le révèle");
            Assert.That(bouton.Q<Label>().text, Is.EqualTo(Textes.Ecran.DOCK_EXPLORER));

            racine.Ouvrir(Tiroir.Debloquer);
            yield return new WaitForSecondsRealtime(0.5f);
            var avant = partie.Etat;
            yield return Doigt.Toucher(arbre.Q("explorer-carte"));
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun), "le volet rend la mare");
            Assert.That(racine.CarteOuverte, Is.True);
            Assert.That(partie.Etat.Cycle.Bonus.Count, Is.EqualTo(avant.Cycle.Bonus.Count), "rien d'acheté");
        }

        [UnityTest, Description("navigation du 2026-12-08 (#26) : trois hauteurs, gardées tiroir par tiroir, la mare toujours jouable")]
        public IEnumerator Le_volet_a_trois_hauteurs_et_s_en_souvient()
        {
            racine.Ouvrir(Tiroir.Toi);
            yield return new WaitForSecondsRealtime(0.5f);
            var racineVisuelle = arbre.Q("racine");
            Assert.That(racineVisuelle.ClassListContains(Volet.CLASSE_INTERMEDIAIRE), Is.True, "on part de l'intermédiaire");
            var eauAvant = arbre.Q("toucher").worldBound.height;

            // Arbitrage du 2026-12-09 : les commandes de disposition sont dans le menu des trois points.
            Assert.That(racine.MenuDuVoletOuvert, Is.False, "rangées tant que le menu est fermé");
            yield return Doigt.Toucher(arbre.Q("volet-menu-bouton"));
            yield return Doigt.Toucher(arbre.Q("volet-reduire"));
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Compact));
            Assert.That(racineVisuelle.ClassListContains(Volet.CLASSE_COMPACT), Is.True);
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Toi), "changer de hauteur ne ferme rien");

            yield return Doigt.Toucher(arbre.Q("volet-agrandir"));
            yield return Doigt.Toucher(arbre.Q("volet-agrandir"));
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Etendu));
            Assert.That(arbre.Q("volet-agrandir").ClassListContains("inactif"), Is.True, "plus haut, c'est fini");
            var eau = arbre.Q("toucher");
            Assert.That(eau.worldBound.height, Is.GreaterThan(0f), "la mare garde une bande d'eau");
            Assert.That(eau.worldBound.height, Is.LessThanOrEqualTo(eauAvant), "étendu, l'eau rapetisse");

            // Un autre tiroir, puis rien, puis le premier : la hauteur tient le temps de la session.
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Intermediaire), "Tribus garde sa propre hauteur");
            racine.Ouvrir(Tiroir.Aucun);
            yield return new WaitForSecondsRealtime(0.4f);
            racine.Ouvrir(Tiroir.Toi);
            yield return null;
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Etendu));
        }

        [UnityTest, Description("Codex v1.6 : l'ordre du dock est Héros, Tribus, Explorer, Carnet, L'œuf")]
        public IEnumerator Le_dock_suit_l_ordre_valide()
        {
            yield return null;
            var noms = new System.Collections.Generic.List<string>();
            foreach (var enfant in arbre.Q("dock").Children()) if (enfant.name.StartsWith("dock-") && enfant.name != "dock-pastille") noms.Add(enfant.name);
            Assert.That(noms, Is.EqualTo(new[] { "dock-toi", "dock-especes", "dock-explorer", "dock-journal", "dock-oeuf" }));
        }

        [UnityTest]
        public IEnumerator Debloquer_montre_une_vue_a_la_fois_et_achete_un_bonus()
        {
            racine.Ouvrir(Tiroir.Debloquer);
            yield return null;
            yield return null;
            Assert.That(Visible(arbre.Q("debloquer-lieux")), Is.True, "on ouvre sur les lieux");
            Assert.That(Visible(arbre.Q("debloquer-bonus")), Is.False);
            Assert.That(Visible(arbre.Q("lieu-noue")), Is.True, "la Noue est atteinte au départ");

            // Le tiroir glisse : on attend qu'il soit arrivé avant de toucher une puce.
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Doigt.Toucher(arbre.Q("debloquer-vue-techniques"));
            Assert.That(Visible(arbre.Q("debloquer-techniques")), Is.True);
            Assert.That(Visible(arbre.Q("debloquer-lieux")), Is.False);

            // Le premier bonus de la Noue s'achète avec la charge de départ, une fois chargé.
            var partie = ServicesDePartie.Partie;
            partie.Remplacer(partie.Etat with
            {
                Cycle = partie.Etat.Cycle with { ManaCourant = Economie.CoutDeBonus(partie.Etat, RegistreDesBonus.ParId("noue-vase")) },
            });
            partie.AcheterUnBonus("noue-vase");
            yield return null;
            Assert.That(Economie.RangDeBonus(partie.Etat, "noue-vase"), Is.EqualTo(1));
        }

        [UnityTest, Description("tickets #32 et #71 : à 4 brasses, « Creuser moins cher », en tête d'Explorer, ouvre en un geste le volet qui compare les réductions ; l'ouvrir n'achète ni ne creuse")]
        public IEnumerator Creuser_moins_cher_compare_et_achete_volontairement()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 4, ManaCourant = new Decimal(1e9) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e12) },
            });
            Assert.That(arbre.Q("creuser").Q("creuser-moins-cher"), Is.Null, "plus sous Creuser (ticket #71)");
            racine.Ouvrir(Tiroir.Debloquer);
            yield return new WaitForSecondsRealtime(0.5f);
            VisualElement lien = null;
            for (var i = 0; i < 60 && (lien == null || !Visible(lien)); i++)
            {
                yield return null;
                lien = arbre.Q("creuser-moins-cher");
            }
            Assert.That(lien, Is.Not.Null);
            Assert.That(Visible(lien), Is.True, "le lien paraît en tête d'Explorer");
            var avant = partie.Etat;
            yield return Doigt.Toucher(lien);
            yield return null;
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Debloquer));
            Assert.That(Visible(arbre.Q("debloquer-pour-creuser")), Is.True, "le volet compact");
            Assert.That(Visible(arbre.Q("debloquer-vues")), Is.False, "sans les puces de la liste complète");
            Assert.That(Visible(arbre.Q("debloquer-toute-la-liste")), Is.True);
            Assert.That(Visible(arbre.Q("comparaison-noue-vase")), Is.True);
            Assert.That(Visible(arbre.Q("comparaison-technique-pelle")), Is.True);
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(4), "ouvrir ne creuse pas");
            Assert.That(partie.Etat.Cycle.Bonus.Count, Is.EqualTo(0), "ouvrir n'achète pas");
            Assert.That(partie.Etat.Cycle.ManaCourant.Gte(avant.Cycle.ManaCourant), Is.True);

            // Acheter la Pelle de nacre : le prix de descente baisse aussitôt.
            var prix = Economie.CoutDeDescente(partie.Etat, 4);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Doigt.Toucher(arbre.Q("comparaison-technique-pelle").Q(className: "bouton"));
            yield return null;
            Assert.That(Economie.RangDeBonus(partie.Etat, "technique-pelle"), Is.EqualTo(1));
            Assert.That(Economie.CoutDeDescente(partie.Etat, 4).Lt(prix), Is.True);

            // La liste complète, à un toucher.
            yield return Doigt.Toucher(arbre.Q("debloquer-toute-la-liste"));
            Assert.That(Visible(arbre.Q("debloquer-lieux")), Is.True);
            Assert.That(Visible(arbre.Q("debloquer-vues")), Is.True);
        }

        [UnityTest, Description("ticket #40 : l'objectif ouvre son panneau, se replie en pastille et se rouvre")]
        public IEnumerator L_objectif_ouvre_son_panneau_et_se_replie()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            // Deux creux, aucun banc : le guidage s'est tu, l'objectif dit le premier banc.
            Boucle.ObtenirOuCreerLesReglages().Modifier(r => r with { ObjectifAffiche = true });
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 2 } });
            VisualElement carte = null;
            for (var i = 0; i < 60 && (carte == null || !Visible(carte)); i++)
            {
                yield return null;
                carte = arbre.Q("objectif-carte");
            }
            Assert.That(Visible(carte), Is.True);
            Assert.That(arbre.Q<Label>("objectif-texte").text, Is.EqualTo(Textes.Ecran.OBJECTIF_PREMIERE_TRIBU));
            // La boucle arrêtée le temps du geste : seul un toucher qui récolterait changerait le mana.
            var boucle = Object.FindAnyObjectByType<Boucle>();
            boucle.enabled = false;
            var mana = partie.Etat.Cycle.ManaCourant;
            yield return Doigt.Toucher(arbre.Q<Label>("objectif-texte"));
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes), "le toucher ouvre où l'on agit");
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(mana), "et ne récolte rien");
            boucle.enabled = true;
            racine.Ouvrir(Tiroir.Aucun);
            yield return new WaitForSecondsRealtime(0.5f);

            yield return Doigt.Toucher(arbre.Q("objectif-replier"));
            yield return null;
            Assert.That(Visible(arbre.Q("objectif-carte")), Is.False);
            Assert.That(Visible(arbre.Q("objectif-pastille")), Is.True);
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun), "replier n'ouvre rien");
            yield return Doigt.Toucher(arbre.Q("objectif-pastille"));
            yield return null;
            Assert.That(Visible(arbre.Q("objectif-carte")), Is.True);
        }

        [UnityTest, Description("ticket #40 : l'objectif est masqué par défaut, sur partie neuve comme avancée")]
        public IEnumerator L_objectif_est_masque_par_defaut()
        {
            var partie = ServicesDePartie.Partie;
            Assert.That(Boucle.ObtenirOuCreerLesReglages().Courants.ObjectifAffiche, Is.False);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Visible(arbre.Q("objectif")), Is.False, "partie neuve");
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 2 } });
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Visible(arbre.Q("objectif")), Is.False, "partie avancée");
        }

        [UnityTest, Description("ticket #40 : activé, l'objectif paraît, reste valide après un achat, et disparaît si on l'éteint")]
        public IEnumerator L_objectif_active_reste_valide_apres_un_achat()
        {
            var partie = ServicesDePartie.Partie;
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            magasin.Modifier(r => r with { ObjectifAffiche = true });
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 2 } });
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Visible(arbre.Q("objectif-carte")), Is.True);
            var avant = arbre.Q<Label>("objectif-texte").text;

            // Un achat : une tribu est accueillie, l'objectif change de but mais reste posé.
            var especes = new System.Collections.Generic.Dictionary<string, EtatEspece>(partie.Etat.Cycle.Especes);
            foreach (var id in Especes.Toutes.Where(x => x.Palier < 2).Take(1).Select(x => x.Id)) especes[id] = new EtatEspece(true, 1);
            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { Especes = especes } });
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Visible(arbre.Q("objectif-carte")), Is.True);
            Assert.That(arbre.Q<Label>("objectif-texte").text, Is.Not.EqualTo(avant).And.Not.Empty);

            magasin.Modifier(r => r with { ObjectifAffiche = false });
            for (var i = 0; i < 10; i++) yield return null;
            Assert.That(Visible(arbre.Q("objectif")), Is.False, "éteint, il disparaît");
        }

        /// Comme au clavier : la cible prend le focus (Tab), puis reçoit la touche.
        static void Touche(VisualElement cible, KeyCode touche)
        {
            cible.Focus();
            using (var e = KeyDownEvent.GetPooled('\0', touche, EventModifiers.None))
            {
                cible.SendEvent(e);
            }
        }

        static System.Collections.Generic.List<Label> Envols(VisualElement couche) =>
            couche.Query<Label>(className: "envol").ToList().Where(l => l.resolvedStyle.display == DisplayStyle.Flex).ToList();

        static Partie LaPartie() => ServicesDePartie.Partie;

        [UnityTest, Description("arbitrage du 2026-12-09 (#26) : la tête du panneau montre le menu de disposition et la fermeture ; réduire, agrandir, épingler et replier ne sont que dans le menu")]
        public IEnumerator La_tete_du_panneau_range_la_disposition_dans_un_menu()
        {
            racine.Ouvrir(Tiroir.Toi);
            yield return new WaitForSecondsRealtime(0.5f);
            arbre.Q("racine").EnableInClassList("pc", true);
            Assert.That(Visible(arbre.Q("tiroir-fermer")), Is.True, "la fermeture est en accès direct");
            Assert.That(Visible(arbre.Q("volet-menu-bouton")), Is.True, "le menu a son bouton");
            Assert.That(racine.MenuDuVoletOuvert, Is.False);
            Assert.That(arbre.Q("volet-menu-bouton").Q("volet-reduire"), Is.Null);
            foreach (var nom in new[] { "volet-reduire", "volet-agrandir", "volet-epingler", "volet-replier" })
                Assert.That(arbre.Q("volet-menu").Q(nom), Is.Not.Null, nom + " est rangé dans le menu");

            yield return Doigt.Toucher(arbre.Q("volet-menu-bouton"));
            Assert.That(racine.MenuDuVoletOuvert, Is.True);
            Assert.That(Visible(arbre.Q("volet-menu")), Is.True);
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Toi), "ouvrir le menu ne ferme rien");

            // L'épingle est dans le menu, au PC ; l'activer range le menu et garde le panneau.
            yield return Doigt.Toucher(arbre.Q("volet-epingler"));
            Assert.That(racine.VoletEpingle, Is.True);
            Assert.That(racine.MenuDuVoletOuvert, Is.False, "le choix fait, le menu se range");
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Toi));

            // Un menu ouvert se range en changeant de panneau.
            yield return Doigt.Toucher(arbre.Q("volet-menu-bouton"));
            Assert.That(racine.MenuDuVoletOuvert, Is.True);
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            Assert.That(racine.MenuDuVoletOuvert, Is.False);
        }

        [UnityTest, Description("arbitrage du 2026-12-09 (#26) : la fermeture directe ferme le panneau d'un geste")]
        public IEnumerator La_fermeture_directe_ferme_d_un_geste()
        {
            racine.Ouvrir(Tiroir.Toi);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Doigt.Toucher(arbre.Q("tiroir-fermer"));
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun));
        }

        [UnityTest, Description("arbitrage du 2026-12-09 (#26) : le redimensionnement et la fermeture se prennent au clavier (focus, Entrée, Espace)")]
        public IEnumerator Le_redimensionnement_et_la_fermeture_se_prennent_au_clavier()
        {
            racine.Ouvrir(Tiroir.Toi);
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (var nom in new[] { "volet-menu-bouton", "volet-reduire", "volet-agrandir", "tiroir-fermer" })
            {
                var e = arbre.Q(nom);
                Assert.That(e.focusable, Is.True, nom + " prend le focus");
                Assert.That(e.tabIndex, Is.GreaterThanOrEqualTo(0), nom + " est dans l'ordre de tabulation");
            }

            var avant = LaPartie().Etat;
            Touche(arbre.Q("volet-menu-bouton"), KeyCode.Return);
            yield return null; // l'événement clavier est traité à l'image suivante
            Assert.That(racine.MenuDuVoletOuvert, Is.True, "Entrée déplie le menu");
            Touche(arbre.Q("volet-reduire"), KeyCode.Space);
            yield return null; // l'événement clavier est traité à l'image suivante
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Compact), "Espace réduit");
            Touche(arbre.Q("volet-agrandir"), KeyCode.Return);
            yield return null; // l'événement clavier est traité à l'image suivante
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Intermediaire), "Entrée agrandit");
            Assert.That(LaPartie().Etat.Cycle.PaliersOuverts, Is.EqualTo(avant.Cycle.PaliersOuverts), "le clavier du panneau ne creuse pas");

            Touche(arbre.Q("tiroir-fermer"), KeyCode.Return);
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun), "Entrée sur la croix ferme");

            racine.Ouvrir(Tiroir.Toi);
            yield return null;
            Touche(arbre.Q("tiroir-fermer"), KeyCode.Space);
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun), "Espace sur la croix ferme aussi");
        }

        [UnityTest, Description("arbitrage du 2026-12-09 (#26) : panneau ouvert, un toucher sur l'eau crédite sans fermer ; un geste dans le panneau ne crédite aucun toucher")]
        public IEnumerator La_mare_reste_jouable_panneau_ouvert()
        {
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.5f);
            var couche = arbre.Q("toucher");
            Assert.That(couche.worldBound.height, Is.GreaterThan(0f), "il reste de l'eau à toucher");
            var cadre = couche.worldBound;

            // Un geste dans le panneau (le menu de disposition) : aucun toucher n'est crédité.
            yield return Doigt.Toucher(arbre.Q("volet-menu-bouton"));
            Assert.That(Envols(couche), Is.Empty, "rien ne s'envole depuis le panneau");
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes));

            // Un toucher sur l'eau : le gain s'envole, le panneau reste ouvert.
            var avant = LaPartie().Etat.Cycle.ManaCourant;
            var valeur = Economie.ValeurDuToucher(LaPartie().Etat);
            yield return Doigt.ToucherEn(couche, new Vector2(cadre.x + cadre.width * 0.2f, cadre.y + cadre.height * 0.2f));
            Assert.That(LaPartie().Etat.Cycle.ManaCourant.Sub(avant).Gte(valeur.Mul(0.999)), Is.True, "toucher l'eau n'a rien rapporté");
            Assert.That(Envols(couche), Has.Count.EqualTo(1), "le gain s'envole");
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes), "le panneau reste ouvert");
        }
    }
}
