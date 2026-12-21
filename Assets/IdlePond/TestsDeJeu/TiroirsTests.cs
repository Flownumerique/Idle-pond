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

        /// Les trois hauteurs du volet sont celles du téléphone et de la tablette : au PC en
        /// paysage, le panneau est une colonne fixe (refonte du 18 décembre). Ces tests se
        /// jouent donc au format téléphone ; `Ranger` rend le format d'origine.
        IEnumerator AuTelephone()
        {
            var magasin = Boucle.ObtenirOuCreerLesReglages();
            formatDOrigine ??= magasin.Courants.Affichage;
            magasin.Modifier(r => r with { Affichage = FormatDAffichage.Telephone });
            yield return null;
            yield return null;
        }

        FormatDAffichage? formatDOrigine;

        [TearDown]
        public void Ranger()
        {
            if (formatDOrigine.HasValue)
            {
                var origine = formatDOrigine.Value;
                Boucle.ObtenirOuCreerLesReglages().Modifier(r => r with { Affichage = origine });
                formatDOrigine = null;
            }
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
            Assert.That(arbre.Q("dock").childCount, Is.EqualTo(5), "Héros, Mare, Explorer, Carnet, L’œuf (ticket #32, arbitrage du 2026-12-09)");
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

        [UnityTest, Description("refonte, phase 5 : le prix payé s'envole du bouton d'achat, puis s'efface")]
        public IEnumerator Le_prix_paye_s_envole_du_bouton()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 4, ManaCourant = new Decimal(1e9) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e12) },
            });
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Doigt.Toucher(arbre.Q("mare-ameliorations"));
            yield return null;
            var rangee = arbre.Q("bonus-noue-vase");
            var bouton = rangee.Q(className: "bouton-compact");
            var cout = rangee.Q<Label>(className: "bouton-cout").text;
            Assert.That(rangee.Q(className: "envol-d-achat"), Is.Null, "rien ne s'envole avant l'achat");
            arbre.Q<ScrollView>("defilement").ScrollTo(rangee);
            yield return null;
            yield return Doigt.Toucher(bouton);
            Assert.That(Economie.RangDeBonus(partie.Etat, "noue-vase"), Is.EqualTo(1), "l'achat a eu lieu");
            var envol = bouton.parent.Q<Label>(className: "envol-d-achat");
            Assert.That(envol, Is.Not.Null);
            Assert.That(Visible(envol), Is.True, "le prix s'envole");
            Assert.That(envol.text, Is.EqualTo("\u2212" + cout), "le prix payé, précédé d'un moins");
            Assert.That(envol.pickingMode, Is.EqualTo(PickingMode.Ignore), "il ne prend pas le prochain clic");
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(Visible(envol), Is.False, "puis il s'efface");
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

        [UnityTest, Description("navigation du 2026-12-09 (#55) : Explorer paraît au dock une fois le passage au Gour franchi, et mène à la carte sans rien acheter")]
        public IEnumerator Explorer_parait_au_passage_du_gour_et_mene_a_la_carte()
        {
            var bouton = arbre.Q("dock-explorer");
            Assert.That(bouton, Is.Not.Null);
            // La règle « pas encore » se vérifie sur l'état seul (RevelationTests) : ici, la
            // charge de départ peut déjà payer un bonus, et la mémoire de séance le garderait.
            var partie = ServicesDePartie.Partie;
            var e = partie.Etat;
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = Assises.Toutes[1].IndexPremierPalier + 1 } });
            yield return null;
            yield return null;
            Assert.That(Visible(bouton), Is.True, "le passage au Gour franchi le révèle");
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
            yield return AuTelephone();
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
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Intermediaire), "Mare garde sa propre hauteur");
            racine.Ouvrir(Tiroir.Aucun);
            yield return new WaitForSecondsRealtime(0.4f);
            racine.Ouvrir(Tiroir.Toi);
            yield return null;
            Assert.That(racine.HauteurChoisie, Is.EqualTo(HauteurDuVolet.Etendu));
        }

        [UnityTest, Description("Codex v1.6, arbitrage du 2026-12-09 : l'ordre du dock est Héros, Mare, Explorer, Carnet, L'œuf")]
        public IEnumerator Le_dock_suit_l_ordre_valide()
        {
            yield return null;
            var noms = new System.Collections.Generic.List<string>();
            foreach (var enfant in arbre.Q("dock").Children()) if (enfant.name.StartsWith("dock-") && enfant.name != "dock-pastille") noms.Add(enfant.name);
            Assert.That(noms, Is.EqualTo(new[] { "dock-toi", "dock-especes", "dock-explorer", "dock-journal", "dock-oeuf" }));
            Assert.That(arbre.Q("dock-especes").Q<Label>().text, Is.EqualTo(Textes.Ecran.DOCK_MARE), "Mare remplace Tribus");
        }

        [UnityTest, Description("arbitrage du 2026-12-09 : Explorer ne montre que les destinations, sans rien à acheter")]
        public IEnumerator Explorer_ne_montre_que_les_destinations()
        {
            racine.Ouvrir(Tiroir.Debloquer);
            yield return null;
            yield return null;
            var explorer = arbre.Q("tiroir-debloquer");
            Assert.That(Visible(arbre.Q("debloquer-lieux")), Is.True, "on ouvre sur les lieux");
            Assert.That(Visible(arbre.Q("lieu-noue")), Is.True, "la Noue est atteinte au départ");
            Assert.That(explorer.Q("bonus-noue-vase"), Is.Null, "les bonus de lieu sont dans Mare");
            Assert.That(explorer.Q("bonus-technique-pelle"), Is.Null, "les techniques sont chez le héros");
            // L'ouverture d'une cavité est le seul geste d'Explorer (composition validée du 2026-12-21).
            Assert.That(explorer.Query(className: "bouton-compact").Where(b => !b.ClassListContains("bouton-ouvrir")).First(), Is.Null, "aucun achat de bonus");
            Assert.That(explorer.Q("creuser-moins-cher"), Is.Null, "le raccourci de #71 est remplacé par Mare → Améliorations");
        }

        [UnityTest, Description("ticket #32, arbitrage du 2026-12-09 : avant le Gour, Mare → Améliorations montre Vase meuble — prix, rang, effet sur la prochaine descente — et l'achète volontairement ; ouvrir n'achète ni ne creuse")]
        public IEnumerator Mare_ameliorations_achete_vase_meuble_avant_le_gour()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 4, ManaCourant = new Decimal(1e9) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e12) },
            });
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(arbre.Q<Label>("tiroir-titre").text, Is.EqualTo(Textes.Ecran.DOCK_MARE));
            Assert.That(Visible(arbre.Q("pages-de-la-mare")), Is.True, "deux onglets");
            Assert.That(Visible(arbre.Q("page-tribus")), Is.True, "on ouvre sur les tribus");
            Assert.That(Visible(arbre.Q("ameliorations-du-lieu")), Is.False);
            Assert.That(Visible(arbre.Q("mare-ameliorations-point")), Is.True, "un bonus du lieu est payable : l'onglet le dit");

            var avant = partie.Etat;
            yield return Doigt.Toucher(arbre.Q("mare-ameliorations"));
            yield return null;
            yield return null;
            Assert.That(racine.PageDeLaMareOuverte, Is.EqualTo(PageDeLaMare.Ameliorations));
            Assert.That(Visible(arbre.Q("ameliorations-du-lieu")), Is.True);
            Assert.That(Visible(arbre.Q("page-tribus")), Is.False);
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo("noue"), "le lieu actuel");
            Assert.That(arbre.Q("ameliorations-lieu-noue").ClassListContains("actif"), Is.True);
            Assert.That(arbre.Q("tiroir-especes").Q("bonus-technique-pelle"), Is.Null, "les techniques sont chez le héros");
            var rangee = arbre.Q("bonus-noue-vase");
            Assert.That(Visible(rangee), Is.True);
            var vase = RegistreDesBonus.ParId("noue-vase");
            var reduction = Reductions.De(partie.Etat, vase);
            Assert.That(arbre.Q<Label>("bonus-niveau-noue-vase").text, Is.EqualTo(Format.Remplir(Textes.Ecran.REDUCTION_NIVEAU, 0, vase.RangMax)));
            // Depuis le pilote de la Noue (#162), le Vase meuble produit : son effet se dit en captation.
            Assert.That(arbre.Q<Label>("bonus-effet-noue-vase").text, Does.StartWith("Tes tribus captent"));
            Assert.That(rangee.Q(className: "bouton-compact").Q<Label>(className: "bouton-cout").text,
                Is.EqualTo(Format.Cout(Economie.CoutDeBonus(partie.Etat, vase))));
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(4), "ouvrir ne creuse pas");
            Assert.That(partie.Etat.Cycle.Bonus.Count, Is.EqualTo(0), "ouvrir n'achète pas");
            Assert.That(partie.Etat.Cycle.ManaCourant.Gte(avant.Cycle.ManaCourant), Is.True);

            // Acheter Vase meuble : le rang monte, le prix se paie, la descente ne change pas.
            var prix = Economie.CoutDeDescente(partie.Etat, 4);
            var coutDuVase = Economie.CoutDeBonus(partie.Etat, vase);
            var manaAvantAchat = partie.Etat.Cycle.ManaCourant;
            arbre.Q<ScrollView>("defilement").ScrollTo(rangee);
            yield return null;
            yield return Doigt.Toucher(rangee.Q(className: "bouton-compact"));
            yield return null;
            yield return null;
            Assert.That(Economie.RangDeBonus(partie.Etat, "noue-vase"), Is.EqualTo(1));
            var nouveauPrix = Economie.CoutDeDescente(partie.Etat, 4);
            Assert.That(nouveauPrix.Eq(prix), Is.True, "la Noue ne remet plus rien");
            Assert.That(partie.Etat.Cycle.ManaCourant.Lte(manaAvantAchat.Sub(coutDuVase).Add(new Decimal(1))), Is.True, "le prix est payé");
            Assert.That(arbre.Q<Label>("bonus-niveau-noue-vase").text, Is.EqualTo(Format.Remplir(Textes.Ecran.REDUCTION_NIVEAU, 1, vase.RangMax)));
            Assert.That(arbre.Q(className: "bouton-creuser").Q<Label>(className: "bouton-cout").text, Is.EqualTo(Format.Cout(nouveauPrix)));
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes), "acheter ne ferme rien");

            // Un lien vers une tribu ramène à l'onglet des tribus.
            racine.OuvrirLaFicheDeLEspece("vairon");
            yield return null;
            Assert.That(racine.PageDeLaMareOuverte, Is.EqualTo(PageDeLaMare.Tribus));
            Assert.That(Visible(arbre.Q("page-tribus")), Is.True);
        }

        [UnityTest, Description("arbitrage du 2026-12-09 : les techniques paraissent chez le héros dès la première ouverte, et s'y achètent")]
        public IEnumerator Les_techniques_sont_chez_le_heros_des_la_premiere()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 1 } });
            racine.Ouvrir(Tiroir.Toi);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Visible(arbre.Q("techniques")), Is.False, "aucune technique ouverte");

            partie.Remplacer(e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 2, ManaCourant = new Decimal(1e9) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e12) },
            });
            yield return null;
            yield return null;
            Assert.That(Visible(arbre.Q("techniques")), Is.True, "la Pelle de nacre s'ouvre à deux creux");
            var pelle = arbre.Q("tiroir-toi").Q("bonus-technique-pelle");
            Assert.That(pelle, Is.Not.Null);
            Assert.That(Visible(pelle), Is.True);
            Assert.That(pelle.Q<Label>(className: "etiquette-de-genre").text, Is.EqualTo(Textes.Ecran.PORTEE_PARTOUT));
            var prix = Economie.CoutDeDescente(partie.Etat, 2);
            // Les techniques sont sous la carte du héros : on y descend, comme le doigt.
            arbre.Q<ScrollView>("defilement").ScrollTo(pelle);
            yield return null;
            yield return Doigt.Toucher(pelle.Q(className: "bouton-compact"));
            yield return null;
            Assert.That(Economie.RangDeBonus(partie.Etat, "technique-pelle"), Is.EqualTo(1));
            Assert.That(Economie.CoutDeDescente(partie.Etat, 2).Lt(prix), Is.True);
        }

        [UnityTest, Description("ticket #32 : une sauvegarde avancée retrouve ses rangs locaux dans Mare et ses techniques chez le héros")]
        public IEnumerator Une_partie_avancee_retrouve_ses_rangs()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            var gour = Assises.ParId("gour");
            var etat = e with
            {
                Cycle = e.Cycle with
                {
                    PaliersOuverts = gour.IndexPremierPalier + 2,
                    Bonus = new System.Collections.Generic.Dictionary<string, int> { ["noue-vase"] = 3, ["gour-roche-tendre"] = 1, ["technique-pelle"] = 2 },
                },
            };
            // Le rechargement : l'état passe par la sauvegarde, comme au lancement.
            partie.Remplacer(Persistance.Deserialiser(Persistance.Serialiser(etat), Reducteur.EtatInitial(0)));
            racine.OuvrirLesAmeliorations();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes));
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo("gour"), "le lieu actuel est le Gour");
            Assert.That(arbre.Q<Label>("bonus-niveau-gour-roche-tendre").text, Is.EqualTo(Format.Remplir(Textes.Ecran.REDUCTION_NIVEAU, 1, 5)));
            yield return Doigt.Toucher(arbre.Q("mare-territoire-noue"));
            yield return null;
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo("noue"));
            Assert.That(arbre.Q<Label>("bonus-niveau-noue-vase").text, Is.EqualTo(Format.Remplir(Textes.Ecran.REDUCTION_NIVEAU, 3, 5)));

            racine.Ouvrir(Tiroir.Toi);
            yield return null;
            yield return null;
            Assert.That(arbre.Q<Label>("bonus-niveau-technique-pelle").text, Is.EqualTo(Format.Remplir(Textes.Ecran.REDUCTION_NIVEAU, 2, 5)));
            // Mare refermée, ses améliorations reviennent au lieu actuel.
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo("gour"));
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

            // L'épingle est dans le menu, au PC ; épinglé par défaut (#135, Q27), la toucher
            // désépingle, range le menu et garde le panneau.
            Assert.That(racine.VoletEpingle, Is.True, "au PC, le volet est épinglé par défaut");
            yield return Doigt.Toucher(arbre.Q("volet-epingler"));
            Assert.That(racine.VoletEpingle, Is.False);
            Assert.That(racine.MenuDuVoletOuvert, Is.False, "le choix fait, le menu se range");
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Toi));

            // Un menu ouvert se range en changeant de panneau.
            yield return Doigt.Toucher(arbre.Q("volet-menu-bouton"));
            Assert.That(racine.MenuDuVoletOuvert, Is.True);
            racine.Ouvrir(Tiroir.Especes);
            yield return null;
            Assert.That(racine.MenuDuVoletOuvert, Is.False);
        }

        [UnityTest, Description("#135 (Q27) : les boutons du dock et des panneaux se prennent au clavier (Tab, Entrée, Espace)")]
        public IEnumerator Le_dock_et_les_boutons_se_prennent_au_clavier()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            var dockToi = arbre.Q("dock-toi");
            Assert.That(dockToi.focusable, Is.True, "le dock prend le focus");
            Assert.That(dockToi.tabIndex, Is.GreaterThanOrEqualTo(0));
            Touche(dockToi, KeyCode.Return);
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Toi), "Entrée ouvre le panneau");
            Touche(dockToi, KeyCode.Space);
            yield return null;
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Aucun), "Espace le referme");

            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.5f);
            var boutons = arbre.Q("tiroir").Query(className: "bouton").ToList()
                .Where(b => b.resolvedStyle.display == DisplayStyle.Flex).ToList();
            Assert.That(boutons, Is.Not.Empty);
            foreach (var b in boutons) Assert.That(b.focusable, Is.True, b.name + " prend le focus");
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
            yield return AuTelephone();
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

        [UnityTest, Description("recette du 18 décembre : percer vers le Gour, l'onglet Mare ouvert, garde les tribus ralliées en vue")]
        public IEnumerator Percer_vers_le_gour_onglet_mare_ouvert_garde_les_tribus()
        {
            var partie = ServicesDePartie.Partie;
            var auBord = ScenePixelTests.EtatDeLaNoue(16, false);
            for (var acquis = 1.0; acquis <= 64 && Economie.EstBloque(auBord); acquis *= 2)
                auBord = auBord with { Cycle = auBord.Cycle with { AcquisDeSejour = acquis } };
            partie.Remplacer(auBord with { Cycle = auBord.Cycle with { ManaCourant = Economie.Contenance(auBord) } });
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.5f);
            var paliers = partie.Etat.Cycle.PaliersOuverts;
            partie.Creuser();
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(paliers + 1), "la percée a eu lieu");
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(racine.TiroirOuvert, Is.EqualTo(Tiroir.Especes));
            var textes = arbre.Q("page-tribus").Query<Label>().Where(l => Visible(l) && l.worldBound.height > 0).ToList().Select(l => l.text).ToList();
            Assert.That(textes, Has.Some.EqualTo("La Noue"), "la Noue reste dans la liste");
            Assert.That(racine.TerritoireGere, Is.EqualTo("noue"), "la percée ne change pas le territoire géré");
            Assert.That(Visible(arbre.Q("mare-territoire-gour")), Is.True, "le Gour devient une destination de gestion");
            Assert.That(arbre.Q("filtre-toutes").ClassListContains("actif"), Is.True, "la liste s'ouvre entière");
        }

        [UnityTest, Description("recette du 18 décembre : au PC en paysage, la colonne de gauche tient lieu de dock, dans sa langue")]
        public IEnumerator Au_pc_la_colonne_remplace_le_dock()
        {
            yield return null;
            var racineVisuelle = arbre.Q(className: "racine");
            Assume.That(racineVisuelle.ClassListContains("pc") && racineVisuelle.ClassListContains("paysage"), "format PC en paysage");
            Assert.That(Visible(arbre.Q("dock")), Is.False, "pas de dock en bas");
            var colonne = arbre.Q("navigation-laterale");
            Assert.That(Visible(colonne), Is.True);
            var mare = colonne.Q("navigation-especes");
            Assert.That(mare.Q<Icone>(), Is.Not.Null, "chaque tuile porte l'icône du dock");
            racine.Ouvrir(Tiroir.Especes);
            // La colonne se rafraîchit au rythme du jeu, pas à chaque image.
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(mare.ClassListContains("actif"), Is.True);
            Assert.That(mare.Query(className: "navigation-sous-menu").Where(Visible).ToList().Count, Is.EqualTo(2), "Tribus, Améliorations");
            yield return Doigt.Toucher(colonne.Q("navigation-replier"));
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(racineVisuelle.ClassListContains("navigation-repliee"), Is.True);
            Assert.That(Visible(mare.Q<Icone>()), Is.True, "repliée, l'icône reste");
            Assert.That(Visible(mare.Q(className: "navigation-libelle")), Is.False, "le libellé s'efface");
            Assert.That(colonne.worldBound.width, Is.LessThan(arbre.Q("centre").worldBound.xMin + 1), "la colonne ne couvre pas la mare");
            racineVisuelle.RemoveFromClassList("navigation-repliee");
        }
        [UnityTest]
        public IEnumerator Mare_gere_un_territoire_commun_sans_deplacer_la_camera()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 10 } });
            yield return null;
            yield return null;
            var scene = Object.FindAnyObjectByType<IdlePond.Jeu.Scene.SceneDeLaMare>();
            scene.Observer(0);
            yield return null;
            racine.Ouvrir(Tiroir.Especes);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(racine.TerritoireGere, Is.EqualTo("noue"));
            var x = scene.Navigation.CibleX;
            var y = scene.Navigation.CibleY;
            var zoom = scene.Navigation.Zoom;
            var boucle = Object.FindAnyObjectByType<Boucle>();
            boucle.enabled = false;
            var mana = partie.Etat.Cycle.ManaCourant;
            yield return Doigt.Toucher(arbre.Q("mare-territoire-gour"));
            Assert.That(racine.TerritoireGere, Is.EqualTo("gour"));
            Assert.That(Visible(arbre.Q("espece-vairon")), Is.False);
            Assert.That(Visible(arbre.Q("espece-chabot")), Is.True);
            yield return Doigt.Toucher(arbre.Q("mare-ameliorations"));
            Assert.That(racine.LieuDesAmeliorations, Is.EqualTo("gour"));
            Assert.That(scene.Navigation.CibleX, Is.EqualTo(x));
            Assert.That(scene.Navigation.CibleY, Is.EqualTo(y));
            Assert.That(scene.Navigation.Zoom, Is.EqualTo(zoom));
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(mana));
            partie.Remplacer(e with { Permanent = e.Permanent with { NombreDeRenaissances = 1 } });
            yield return null;
            yield return null;
            Assert.That(racine.TerritoireGere, Is.EqualTo("noue"));
            Assert.That(Visible(arbre.Q("mare-choix-territoire")), Is.False);
            boucle.enabled = true;
        }

        [UnityTest]
        public IEnumerator Mare_memorise_onglet_et_liste_par_territoire()
        {
            var partie = ServicesDePartie.Partie;
            var e = Reducteur.EtatInitial(1);
            var especes = new System.Collections.Generic.Dictionary<string, EtatEspece>(e.Cycle.Especes);
            foreach (var espece in Especes.Toutes) if (espece.Palier < 10) especes[espece.Id] = new EtatEspece(true, 1);
            partie.Remplacer(e with { Cycle = e.Cycle with { PaliersOuverts = 10, Especes = especes } });
            yield return null;
            yield return null;
            racine.OuvrirLaMare(PageDeLaMare.Tribus, "noue");
            yield return new WaitForSecondsRealtime(0.5f);
            var liste = arbre.Q<ScrollView>("defilement");
            // Le test porte sur la mémoire, indépendamment de la densité des cartes de la refonte.
            var espace = new VisualElement();
            espace.style.minHeight = 2000;
            liste.contentContainer.Add(espace);
            yield return null;
            liste.scrollOffset = new Vector2(0, 120);
            var position = liste.scrollOffset.y;
            Assert.That(position, Is.GreaterThan(0));
            // Le sélecteur reste dans l'en-tête fixe, même après avoir fait défiler la liste.
            Assert.That(arbre.Q("mare-territoires").parent, Is.EqualTo(arbre.Q("tiroir")));
            yield return Doigt.Toucher(arbre.Q("mare-territoire-gour"));
            yield return Doigt.Toucher(arbre.Q("mare-ameliorations"));
            yield return Doigt.Toucher(arbre.Q("mare-territoire-noue"));
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(racine.PageDeLaMareOuverte, Is.EqualTo(PageDeLaMare.Tribus));
            Assert.That(liste.scrollOffset.y, Is.EqualTo(position).Within(1));
            yield return Doigt.Toucher(arbre.Q("mare-territoire-gour"));
            Assert.That(racine.PageDeLaMareOuverte, Is.EqualTo(PageDeLaMare.Ameliorations));
        }
}
}
