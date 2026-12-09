using System.Collections.Generic;
using IdlePond.Jeu.UI;
using Renaissance = IdlePond.Jeu.UI.Renaissance;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;
using Registre = IdlePond.Noyau.Donnees.AmeliorationsDeRenaissance;

namespace IdlePond.Tests
{
    /// Revue Renaissance (#58) : l'effet des reliques se lit au choix, une expédition en route
    /// se dit perdue, et une garde incomplète avertit sans bloquer.
    public class PreparerLaRenaissanceTests
    {
        static readonly string[] DEUX = { "relique-noue-1", "relique-gour-1" };

        static EtatJeu AuRang(int rang, EtatExpedition expedition = null)
        {
            var etat = EtatDeTravail.Creer();
            return etat with
            {
                Cycle = etat.Cycle with { Reliques = DEUX, Expedition = expedition },
                Permanent = etat.Permanent with
                {
                    AmeliorationsDeRenaissance = new Dictionary<string, int> { [Registre.RELIQUES_ID] = rang },
                },
            };
        }

        static (VisualElement Racine, Renaissance Tiroir) Ouvrir(EtatJeu etat)
        {
            var racine = new VisualElement();
            var tiroir = new Renaissance(racine, _ => { }, () => true);
            tiroir.Rafraichir(etat);
            return (racine, tiroir);
        }

        static bool Visible(VisualElement e) => e.style.display.value != DisplayStyle.None;

        [Test]
        public void Chaque_relique_tenue_dit_son_effet_reel()
        {
            var (racine, _) = Ouvrir(AuRang(1));
            foreach (var id in DEUX)
            {
                var relique = System.Linq.Enumerable.First(IdlePond.Noyau.Donnees.Reliques.Toutes, r => r.Id == id);
                Assert.That(racine.Q<Label>("effet-" + id).text, Is.EqualTo(Format.EffetDeRelique(relique)));
            }
        }

        [Test]
        public void Une_garde_incomplete_avertit_puis_se_tait()
        {
            var (racine, _) = Ouvrir(AuRang(1));
            var encore = racine.Q<Label>("reliques-encore-a-choisir");
            Assert.That(Visible(encore));
            Assert.That(encore.text, Is.EqualTo(Format.Remplir(E.RELIQUES_ENCORE_A_CHOISIR, 1)));
            // Le bouton « Rentrer » reste là : la garde n'est qu'un avertissement.
            Assert.That(Visible(racine.Q("ouvrir-l-oeuf")));
        }

        [Test]
        public void Une_expedition_en_route_se_dit_perdue_seulement_si_elle_existe()
        {
            var (sans, _) = Ouvrir(AuRang(1));
            Assert.That(Visible(sans.Q("laisse-expedition")), Is.False);
            var enRoute = new EtatExpedition("epinoche", IdlePond.Noyau.Donnees.Assises.Toutes[1].Id, 5, new Decimal(1e9));
            var (avec, _) = Ouvrir(AuRang(1, enRoute));
            Assert.That(Visible(avec.Q("laisse-expedition")));
        }

        [Test]
        public void La_capacite_avant_apres_vient_de_la_vraie_renaissance()
        {
            var etat = AuRang(1);
            var (racine, _) = Ouvrir(etat);
            var apres = IdlePond.Noyau.Renaissance.Renaitre(etat).Permanent;
            Assert.That(racine.Q<Label>("capacite-avant-apres").text, Is.EqualTo(Format.Remplir(E.CAPACITE_AVANT_APRES,
                Format.Montant(etat.Permanent.ContenanceMana), Format.Montant(apres.ContenanceMana))));
        }

        [Test]
        public void La_densite_ne_se_dit_que_si_la_renaissance_la_fait_monter()
        {
            var etat = AuRang(1);
            var (racine, _) = Ouvrir(etat);
            var apres = IdlePond.Noyau.Renaissance.Renaitre(etat).Permanent;
            var monte = false;
            for (var i = 0; i < apres.Densites.Count; i++) monte |= apres.Densites[i] > etat.Permanent.Densites[i];
            Assert.That(Visible(racine.Q("densite-gagnee")), Is.EqualTo(monte));
        }
    }
}
