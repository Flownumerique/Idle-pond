using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using Renaissance = IdlePond.Noyau.Renaissance;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le refuge à l'écran (spec du premier refuge permanent, 7.3) : l'état du refuge ne dépend que
    /// de l'état permanent, la fiche et son bouton « Aménager », les annonces, l'éligibilité du
    /// premier retour à La Noue (#77), et les textes provisoires (D9, D14).
    /// </summary>
    public class RefugeALEcranTests
    {
        static EtatJeu Vie(int profondeur, int renaissances = 4)
        {
            var e = Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = profondeur },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = profondeur, NombreDeRenaissances = renaissances },
            };
            return Reducteur.Tick(e, 0.1);
        }

        static Decimal Prix => Refuges.Prix(Amenagements.ParId(Amenagements.REFUGE));

        static EtatJeu Propose(Decimal mana, int profondeur = 38)
        {
            var e = Vie(38);
            return e with { Cycle = e.Cycle with { ManaCourant = mana, PaliersOuverts = profondeur } };
        }

        static EtatJeu Realise() => Reducteur.Amenager(Propose(Prix.Mul(2)), Amenagements.REFUGE);

        static bool Montre(VisualElement e) => e.style.display != DisplayStyle.None;

        [Test, Description("l'état du refuge ne lit que l'état permanent : ni tribus, ni bonus, ni creux de la vie")]
        public void L_etat_du_refuge_ne_depend_que_du_permanent()
        {
            Assert.That(FicheDuRefuge.Lire(Vie(20)), Is.EqualTo(EtatDuRefuge.Inconnu));
            Assert.That(FicheDuRefuge.Lire(Propose(Prix)), Is.EqualTo(EtatDuRefuge.Propose));
            var fait = Realise();
            Assert.That(FicheDuRefuge.Lire(fait), Is.EqualTo(EtatDuRefuge.Realise));
            var autreVie = fait with
            {
                Cycle = Reducteur.EtatInitial(9).Cycle with
                {
                    Especes = new Dictionary<string, EtatEspece> { [Especes.Toutes[0].Id] = new EtatEspece(true, 99) },
                    Bonus = new Dictionary<string, int> { [RegistreDesBonus.Tous[0].Id] = 1 },
                },
            };
            Assert.That(FicheDuRefuge.Lire(autreVie), Is.EqualTo(EtatDuRefuge.Realise), "les achats de la vie n'y changent rien");
            Assert.That(FicheDuRefuge.Lire(Renaissance.Renaitre(fait)), Is.EqualTo(EtatDuRefuge.Realise), "il reste bâti après la renaissance");
        }

        [Test, Description("le bouton : la Noue à rouvrir est une condition, le mana qui manque se dit, payable il s'allume")]
        public void Le_bouton_dit_pourquoi_il_attend()
        {
            var ferme = FicheDuRefuge.DisponibiliteDuBouton(Propose(Prix.Mul(2), profondeur: 5));
            Assert.That(ferme.Cause, Is.EqualTo(CauseDeBlocage.Condition));
            Assert.That(ferme.Condition, Is.EqualTo(Textes.Ecran.REFUGE_CONDITION));

            var pauvre = FicheDuRefuge.DisponibiliteDuBouton(Propose(Prix.Mul(0.5)));
            Assert.That(pauvre.Payable, Is.False);
            Assert.That(pauvre.Prix, Is.EqualTo(Prix));

            var payable = FicheDuRefuge.DisponibiliteDuBouton(Propose(Prix.Mul(2)));
            Assert.That(payable.Payable, Is.True);
        }

        [Test, Description("la fiche : cachée avant la découverte (aucun indice), la proposition et « Aménager » ensuite, le rappel sans bouton une fois réalisé")]
        public void La_fiche_suit_l_etat_du_refuge()
        {
            var recus = new List<string>();
            var fiche = new FicheDuRefuge(recus.Add);
            var parent = new VisualElement();
            parent.Add(fiche.Racine);

            fiche.Rafraichir(Vie(20));
            Assert.That(Montre(fiche.Racine), Is.False, "rien avant « Un endroit »");

            fiche.Rafraichir(Propose(Prix.Mul(2)));
            Assert.That(Montre(fiche.Racine), Is.True);
            var bouton = fiche.Racine.Q("bouton-amenager");
            Assert.That(bouton, Is.Not.Null);
            Assert.That(Montre(bouton), Is.True);
            Assert.That(bouton.enabledSelf, Is.True, "payable : allumé");
            Assert.That(Montre(fiche.Racine.Q("refuge-tient")), Is.False);
            var textes = fiche.Racine.Query<Label>().ToList().Select(l => l.text).ToList();
            Assert.That(textes, Does.Contain(Textes.Ecran.AMENAGER));
            Assert.That(textes, Does.Contain(Textes.Ecran.REFUGE_EFFET));

            fiche.Rafraichir(Propose(Prix.Mul(0.5)));
            Assert.That(bouton.enabledSelf, Is.False, "le mana manque : éteint, jamais caché");
            Assert.That(Montre(bouton), Is.True);

            fiche.Rafraichir(Realise());
            Assert.That(Montre(fiche.Racine), Is.True, "il reste bâti");
            Assert.That(Montre(bouton), Is.False, "réalisé : plus de bouton");
            Assert.That(Montre(fiche.Racine.Q("refuge-tient")), Is.True);
        }

        [Test, Description("#77 : la scène n'est éligible qu'après un réveil au refuge, une seule fois")]
        public void Le_premier_retour_n_est_eligible_qu_une_fois()
        {
            Assert.That(PremierRetourALaNoue.Eligible(Propose(Prix)), Is.False, "avant la réalisation");
            var fait = Realise();
            Assert.That(PremierRetourALaNoue.Eligible(fait), Is.False, "réalisé, mais pas encore réveillé au refuge");
            var reveille = Renaissance.Renaitre(fait);
            Assert.That(PremierRetourALaNoue.Eligible(reveille), Is.True, "après la renaissance");
            Assert.That(PremierRetourALaNoue.Commence(reveille, PremierRetourALaNoue.BERGE), Is.True, "la caméra amenée sur la berge");
            Assert.That(PremierRetourALaNoue.Commence(reveille, null), Is.False, "le suivi de l'alevin n'est pas un retour");
            Assert.That(PremierRetourALaNoue.Commence(reveille, 3), Is.False);
            var jouee = Reducteur.ConsignerUneScene(reveille, MisesEnScene.PREMIER_RETOUR_A_LA_NOUE);
            Assert.That(PremierRetourALaNoue.Eligible(jouee), Is.False, "déjà consignée");
            var relue = Persistance.Deserialiser(Persistance.Serialiser(jouee), Reducteur.EtatInitial(1));
            Assert.That(PremierRetourALaNoue.Eligible(relue), Is.False, "pas de nouveau après un rechargement");
        }

        [Test, Description("sans scène dessinée, aucune caméra n'est amenée sur la berge : rien ne commence ni ne se consigne")]
        public void Sans_scene_le_premier_retour_ne_commence_pas()
        {
            var consignees = new List<string>();
            var retour = new PremierRetourALaNoue(null, () => null, consignees.Add);
            retour.Rafraichir(Renaissance.Renaitre(Realise()));
            Assert.That(consignees, Is.Empty, "sans scène, aucune caméra amenée : rien ne commence");
        }

        [Test, Description("les annonces du refuge sont narratives et ont leur texte")]
        public void Les_annonces_du_refuge()
        {
            var propose = Partie.ANNONCE_DE_PROPOSITION + Amenagements.REFUGE;
            var amenage = Partie.ANNONCE_D_AMENAGEMENT + Amenagements.REFUGE;
            var scene = Partie.ANNONCE_DE_SCENE + MisesEnScene.PREMIER_RETOUR_A_LA_NOUE;
            foreach (var id in new[] { propose, amenage, scene }) Assert.That(Annonces.EstNarrative(id), Is.True, id);
            Assert.That(Annonces.TexteDe(propose), Is.EqualTo(Textes.Ecran.REFUGE_PROPOSE));
            Assert.That(Annonces.TexteDe(amenage), Is.EqualTo(Textes.Ecran.REFUGE_AMENAGE));
            Assert.That(Annonces.TexteDe(scene), Is.EqualTo(Textes.Ecran.PREMIER_RETOUR_A_LA_NOUE));
        }

        [Test, Description("D9, D14 : les textes du refuge ne nomment ni un peuple de l'eau, ni le relais, ni la pierre ; « aménager » et « refuge » à l'écran")]
        public void Les_textes_du_refuge()
        {
            var textes = new[]
            {
                Textes.Ecran.REFUGE_NOM, Textes.Ecran.REFUGE_PROPOSE, Textes.Ecran.REFUGE_GESTE, Textes.Ecran.REFUGE_EFFET,
                Textes.Ecran.REFUGE_UNE_FOIS, Textes.Ecran.AMENAGER, Textes.Ecran.REFUGE_CONDITION, Textes.Ecran.REFUGE_AMENAGE,
                Textes.Ecran.REFUGE_TIENT, Textes.Ecran.PREMIER_RETOUR_A_LA_NOUE,
                Textes.DuChapitre(Chapitres.L_ARCHE_TIENT).Titre, Textes.DuChapitre(Chapitres.L_ARCHE_TIENT).Texte,
            };
            foreach (var texte in textes)
            {
                Assert.That(texte, Is.Not.Null.And.Not.Empty.And.Not.EqualTo("—"));
                var bas = texte.ToLowerInvariant();
                foreach (var interdit in new[] { "carapace", "relais", "pierre", "palier", "assise", "couche", "zone", "étage", "banc", "population" })
                    Assert.That(bas, Does.Not.Contain(interdit), texte);
            }
            Assert.That(Textes.Ecran.AMENAGER, Is.EqualTo("Aménager"));
            Assert.That(Textes.Ecran.REFUGE_NOM.ToLowerInvariant(), Does.Contain("refuge"));
        }
    }
}
