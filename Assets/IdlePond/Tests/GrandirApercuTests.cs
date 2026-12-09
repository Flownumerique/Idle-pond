using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// Ticket #56, revue auteur du 2026-12-09 : Grandir distingue le niveau visé, le prix,
    /// le toucher avant → après, ce que captent les tribus avant → après, et le changement de
    /// corps ; et dit que le héros ne produit rien lui-même. Tout vient du noyau, rien n'est dépensé.
    public class GrandirApercuTests
    {
        static bool Visible(VisualElement e) => e.style.display.value != DisplayStyle.None;

        [Test]
        public void Grandir_dit_chaque_effet_sur_sa_ligne()
        {
            var etat = EtatDeTravail.Creer();
            var racine = new VisualElement();
            new Heros(racine, () => { }).Rafraichir(etat);

            var n = etat.Cycle.NiveauDuHeros;
            var grandi = etat with { Cycle = etat.Cycle with { NiveauDuHeros = n + 1 } };
            Assert.That(racine.Q<Label>("heros-cible").text, Is.EqualTo(Format.Remplir(E.GRANDIR_VERS, n, n + 1)));
            Assert.That(racine.Q<Label>("heros-toucher").text, Is.EqualTo(Format.Remplir(E.GRANDIR_TOUCHER,
                Format.Montant(Economie.ValeurDuToucher(etat)), Format.Montant(Economie.ValeurDuToucher(grandi)))));
            var avant = Economie.ProductionTotaleParSeconde(etat);
            var apres = Economie.ProductionTotaleParSeconde(grandi);
            var global = racine.Q<Label>("heros-global");
            if (apres.Gt(avant))
            {
                Assert.That(global.text, Is.EqualTo(Format.Remplir(E.GRANDIR_TRIBUS, Format.Montant(avant), Format.Montant(apres))));
                Assert.That(Visible(racine.Q("heros-ne-produit-pas")), "le héros ne produit rien lui-même");
            }
            else Assert.That(Visible(global), Is.False);
            Assert.That(etat.Cycle.NiveauDuHeros, Is.EqualTo(n), "l'aperçu ne dépense rien");
        }

        [Test]
        public void Le_changement_de_corps_suit_les_seuils_de_la_mare()
        {
            foreach (var seuil in Gabarits.SEUILS_DE_STADE)
            {
                Assert.That(Heros.ChangeDeForme(seuil - 1), $"au niveau {seuil - 1}, grandir change le corps");
                Assert.That(Heros.ChangeDeForme(seuil), Is.False);
            }
        }
    }
}
