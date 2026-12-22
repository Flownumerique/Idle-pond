using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;
using Ecran = IdlePond.Jeu.UI.AmeliorationsDeRenaissance;
using Registre = IdlePond.Noyau.Donnees.AmeliorationsDeRenaissance;

namespace IdlePond.Tests
{
    /// <summary>
    /// #58, décision auteur du 2026-12-09 : quatre cartes, un sous-écran des tribus par lieu,
    /// et une tribu ne se nomme que si le Carnet la nomme. Une ralliée, une connue d'une autre
    /// vie, une aperçue (son lieu atteint), une inconnue.
    /// </summary>
    public class VueDesTribusTests
    {
        internal static Espece Ralliee => Especes.Toutes.Where(e => e.Assise == Assises.Toutes[0].Id).ElementAt(0);
        internal static Espece Connue => Especes.Toutes.Where(e => e.Assise == Assises.Toutes[0].Id).ElementAt(1);
        internal static Espece Apercue => Especes.Toutes.First(e => e.Assise == Assises.Toutes[1].Id);
        internal static Espece Inconnue => Especes.Toutes.Last();

        internal static EtatJeu Partie(double souffle = 0)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { [Ralliee.Id] = new EtatEspece(true, 5) };
            var succes = new Dictionary<string, EntreeDeSucces>(e.Permanent.Succes)
            {
                [$"seuil-{Connue.Id}-{IdlePond.Jeu.Bibliotheque.NIVEAU_QUI_FAIT_CONNAITRE}"] = new EntreeDeSucces(0, PalierDeVoix.Pente),
            };
            return e with
            {
                Cycle = e.Cycle with { Especes = especes },
                Permanent = e.Permanent with
                {
                    Succes = succes,
                    ProfondeurMaxAtteinte = Apercue.Palier + 1,
                    Souffle = new Decimal(souffle),
                },
            };
        }

        [Test]
        public void Les_quatre_etats_suivent_les_regles_du_carnet()
        {
            var etat = Partie();
            Assume.That(RegleDesSucces.AssisesAtteintes(etat), Does.Not.Contain(Inconnue.Assise));
            Assert.That(VueDesTribus.De(etat, Ralliee), Is.EqualTo(VueDeTribu.Ralliee));
            Assert.That(VueDesTribus.De(etat, Connue), Is.EqualTo(VueDeTribu.Connue));
            Assert.That(VueDesTribus.De(etat, Apercue), Is.EqualTo(VueDeTribu.Apercue));
            Assert.That(VueDesTribus.De(etat, Inconnue), Is.EqualTo(VueDeTribu.Inconnue));
            Assert.That(VueDesTribus.Nom(etat, Inconnue), Is.Null, "rien d'une tribu inconnue");
            Assert.That(VueDesTribus.Nom(etat, Apercue), Does.Not.Contain(Format.NomDeLEspece(Apercue.Id)));
        }

        [Test]
        public void Une_tribu_connue_reste_nommee_apres_la_renaissance()
        {
            var apres = IdlePond.Noyau.Renaissance.Renaitre(Partie(), new string[0]);
            Assert.That(VueDesTribus.De(apres, Connue), Is.EqualTo(VueDeTribu.Connue));
        }

        [Test]
        public void Quatre_cartes_puis_les_tribus_par_lieu()
        {
            // Capacité éteinte (2026-12-21) : trois cartes, celle du séjour sort.
            Assert.That(Ecran.Principales().Select(a => a.Id), Is.EqualTo(Constantes.CONTENANCE_ACTIVE
                ? new[] { Registre.GLOBALE_ID, Registre.TOUCHER_ID, Registre.SEJOUR_ID, Registre.RELIQUES_ID }
                : new[] { Registre.GLOBALE_ID, Registre.TOUCHER_ID, Registre.RELIQUES_ID }));
            var parLieu = Ecran.TribusParLieu();
            var ids = parLieu.SelectMany(g => g.Membres).Select(m => m.Amelioration.Id).ToList();
            Assert.That(ids, Is.Unique);
            Assert.That(ids, Is.EquivalentTo(Registre.Toutes.Where(a => a.Portee == PorteeDAmelioration.Ciblee).Select(a => a.Id)));
            foreach (var (assise, membres) in parLieu)
                Assert.That(membres.All(m => m.Espece.Assise == assise), assise);
        }

        [Test]
        public void L_ecran_ne_nomme_ni_ne_montre_une_tribu_inconnue()
        {
            var etat = Partie();
            var racine = new VisualElement();
            var ecran = new Ecran(racine, _ => { });
            ecran.Rafraichir(etat);
            bool Visible(VisualElement v) => v.style.display.value != DisplayStyle.None;

            Assert.That(Visible(racine.Q("ameliorations-principales")));
            Assert.That(Visible(racine.Q("ameliorations-des-tribus")), Is.False);
            ecran.OuvrirLesTribus(true);
            Assert.That(Visible(racine.Q("ameliorations-des-tribus")));

            Assert.That(Visible(racine.Q("amelioration-" + Registre.CibleeDe(Inconnue.Id).Id)), Is.False);
            Assert.That(Visible(racine.Q("lieu-" + Inconnue.Assise)), Is.False, "pas même le titre de son lieu");
            Assert.That(racine.Q<Label>("nom-" + Registre.CibleeDe(Apercue.Id).Id).text, Does.Not.Contain(Format.NomDeLEspece(Apercue.Id)));
            Assert.That(racine.Q<Label>("etat-" + Registre.CibleeDe(Connue.Id).Id).text, Is.EqualTo(E.TRIBU_CONNUE_PAS_RALLIEE));
            Assert.That(racine.Q<Label>("etat-" + Registre.CibleeDe(Ralliee.Id).Id).text, Is.EqualTo(E.TRIBU_RALLIEE));
            foreach (var label in racine.Query<Label>().ToList().Where(Visible))
                Assert.That(label.text, Does.Not.Contain(Format.NomDeLEspece(Inconnue.Id)), label.name);
        }

        [Test]
        public void Chaque_carte_dit_rang_prix_portee_et_effet()
        {
            var etat = Partie(1e6);
            var racine = new VisualElement();
            new Ecran(racine, _ => { }).Rafraichir(etat);
            foreach (var a in Ecran.Principales())
            {
                Assert.That(racine.Q<Label>("rang-" + a.Id).text, Is.EqualTo(Ecran.TexteDuRang(a, 0)), a.Id);
                Assert.That(racine.Q<Label>("portee-" + a.Id).text, Is.EqualTo(Format.Remplir(E.PORTEE, Ecran.PorteeDe(a))), a.Id);
                Assert.That(racine.Q<Label>("effet-" + a.Id).text, Does.Contain("»"), a.Id);
            }
            Assert.That(Ecran.TexteDuRang(Registre.ParId(Registre.TOUCHER_ID), 3), Does.Contain("/ " + Constantes.RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER));
            Assert.That(Ecran.TexteDuRang(Registre.ParId(Registre.GLOBALE_ID), 3), Does.Not.Contain("/"), "pas de plafond inventé");
        }

        [Test]
        public void Une_tribu_pas_ralliee_dit_son_effet_de_fond_exact()
        {
            var etat = Partie();
            var effet = Ecran.Effet(etat, Registre.CibleeDe(Connue.Id));
            var r = Economie.MultiplicateurDAmelioration(etat, Connue);
            Assert.That(effet, Does.StartWith("×" + r.ToString("0.##", Format.Chiffres) + " »"));
        }
    }
}
