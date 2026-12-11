using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le corps de l'alevin montre des achats qui existent (#63, phase A, validée le 2026-12-10).
    public class CorpsDeLAlevinTests
    {
        static EtatJeu Neuf() => Reducteur.EtatInitial(1);

        static EtatJeu Rangs(EtatJeu etat, int sejour, int reliques) =>
            etat with
            {
                Permanent = etat.Permanent with
                {
                    AmeliorationsDeRenaissance = new Dictionary<string, int>(etat.Permanent.AmeliorationsDeRenaissance)
                    {
                        [AmeliorationsDeRenaissance.SEJOUR_ID] = sejour,
                        [AmeliorationsDeRenaissance.RELIQUES_ID] = reliques,
                    },
                },
            };

        static EtatJeu Tenant(EtatJeu etat, params string[] reliques) => etat with { Cycle = etat.Cycle with { Reliques = reliques } };

        [Test, Description("une partie neuve : le corps nu, rien d'inventé")]
        public void Une_partie_neuve_a_le_corps_nu()
        {
            var vue = CorpsDeLAlevin.De(Neuf());
            Assert.That(vue.Ventre, Is.Zero);
            Assert.That(vue.Croissance, Is.Zero);
            Assert.That(vue.Emplacements, Is.Zero);
            Assert.That(vue.Breloques, Is.Empty);
            Assert.That(vue.Clef, Is.EqualTo(VueDuCorps.NU.Clef));
        }

        [Test, Description("le ventre se réchauffe aux rangs 1, 4, 7 et 10 de l'amélioration de séjour")]
        public void Le_ventre_suit_le_rang_de_sejour()
        {
            var attendus = new Dictionary<int, int> { [0] = 0, [1] = 1, [3] = 1, [4] = 2, [6] = 2, [7] = 3, [9] = 3, [10] = 4 };
            foreach (var (rang, palier) in attendus.Select(p => (p.Key, p.Value)))
                Assert.That(CorpsDeLAlevin.De(Rangs(Neuf(), rang, 0)).Ventre, Is.EqualTo(palier), $"rang {rang}");
        }

        [Test, Description("la croissance ne se lit qu'au stade 2 : écailles à 48 et 96, ligne d'or à 160, liseré à 220")]
        public void La_croissance_suit_le_niveau_au_stade_2()
        {
            var attendus = new Dictionary<int, int> { [1] = 0, [16] = 0, [47] = 0, [48] = 1, [96] = 2, [160] = 3, [220] = 4, [255] = 4, [256] = 0 };
            foreach (var (niveau, palier) in attendus.Select(p => (p.Key, p.Value)))
            {
                var etat = Neuf() with { Cycle = Neuf().Cycle with { NiveauDuHeros = niveau } };
                Assert.That(CorpsDeLAlevin.De(etat).Croissance, Is.EqualTo(palier), $"niveau {niveau}");
            }
        }

        [Test, Description("pendeloques : un emplacement par rang (quatre au plus), une breloque par relique réellement tenue")]
        public void Les_breloques_sont_les_reliques_tenues()
        {
            var r = Reliques.Toutes;
            Assert.That(CorpsDeLAlevin.De(Tenant(Rangs(Neuf(), 0, 0), r[0].Id)).Breloques, Is.Empty, "sans emplacement, aucune breloque");
            var deux = CorpsDeLAlevin.De(Rangs(Neuf(), 0, 2));
            Assert.That(deux.Emplacements, Is.EqualTo(2));
            Assert.That(deux.Breloques, Is.Empty, "rien tenu : les fils seuls");
            var tenues = CorpsDeLAlevin.De(Tenant(Rangs(Neuf(), 0, 2), r[0].Id, r[3].Id, r[4].Id));
            Assert.That(tenues.Breloques, Is.EqualTo(new[] { r[0].Assise, r[3].Assise }), "dans l'ordre du registre, pas plus que d'emplacements");
            var max = CorpsDeLAlevin.De(Tenant(Rangs(Neuf(), 0, 99), r.Select(x => x.Id).ToArray()));
            Assert.That(max.Emplacements, Is.EqualTo(CorpsDeLAlevin.EMPLACEMENTS));
            // Un tableau n'a pas de propriété Count pour le NUnit de Unity : on lit celle de la liste.
            Assert.That(max.Breloques.Count, Is.EqualTo(CorpsDeLAlevin.EMPLACEMENTS));
            Assert.That(CorpsDeLAlevin.De(Tenant(Rangs(Neuf(), 0, 4), "relique-inventee")).Breloques, Is.Empty, "jamais une relique inventée");
        }

        [Test, Description("chaque lieu de relique a la couleur de sa breloque")]
        public void Chaque_lieu_a_sa_breloque()
        {
            foreach (var relique in Reliques.Toutes)
                Assert.That(CorpsDeLAlevin.COULEURS_DES_BRELOQUES.ContainsKey(relique.Assise), Is.True, relique.Assise);
        }

        [Test, Description("le corps ne touche à rien : l'état lu est rendu tel quel")]
        public void Lire_le_corps_ne_change_rien()
        {
            var etat = Tenant(Rangs(Neuf(), 5, 3), Reliques.Toutes[0].Id);
            var avant = Persistance.Exporter(etat, 0);
            CorpsDeLAlevin.De(etat);
            Assert.That(Persistance.Exporter(etat, 0), Is.EqualTo(avant));
        }
    }
}
