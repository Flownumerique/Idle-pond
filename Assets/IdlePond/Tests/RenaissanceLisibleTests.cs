using IdlePond.Noyau;
using NUnit.Framework;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;
using EcranDeRenaissance = IdlePond.Jeu.UI.Renaissance;

namespace IdlePond.Tests
{
    /// <summary>
    /// Revue Renaissance et Souffle : le gain prévu, la réserve d'avant et d'après sont distincts ;
    /// un gain nul s'explique sans rien bloquer ; le conseil ne promet pas de Souffle à l'attente.
    /// </summary>
    public class RenaissanceLisibleTests
    {
        static (VisualElement Racine, EcranDeRenaissance Ecran) Ecran()
        {
            var racine = new VisualElement();
            return (racine, new EcranDeRenaissance(racine, _ => { }, () => true));
        }

        static bool Montre(VisualElement e) => e.style.display != DisplayStyle.None;

        [Test]
        public void Un_gain_nul_s_explique_sans_bloquer()
        {
            var (racine, ecran) = Ecran();
            var etat = Reducteur.EtatInitial(1);
            Assert.That(IdlePond.Noyau.Renaissance.GainDeSoufflePrevu(etat).Lte(0), Is.True, "une vie neuve n'a rien laissé");
            ecran.Rafraichir(etat);
            Assert.That(Montre(racine.Q("gain-nul")), Is.True);
            Assert.That(racine.Q("ouvrir-l-oeuf"), Is.Not.Null, "rentrer reste possible");
        }

        [Test]
        public void La_reserve_d_apres_ajoute_le_gain_prevu()
        {
            var (racine, ecran) = Ecran();
            var e = Reducteur.EtatInitial(1);
            var etat = e with
            {
                Cycle = e.Cycle with { ProductionPicParSeconde = new Decimal(1e6) },
                Permanent = e.Permanent with { Souffle = new Decimal(40) },
            };
            var prevu = IdlePond.Noyau.Renaissance.GainDeSoufflePrevu(etat);
            Assert.That(prevu.Gt(0), Is.True);
            ecran.Rafraichir(etat);
            Assert.That(Montre(racine.Q("gain-nul")), Is.False);
            var attendu = IdlePond.Jeu.UI.Format.Remplir(E.SOUFFLE_APRES_LE_RETOUR,
                IdlePond.Jeu.UI.Format.Montant(new Decimal(40)), IdlePond.Jeu.UI.Format.Montant(new Decimal(40).Add(prevu)));
            Assert.That(racine.Q<Label>("souffle-apres-le-retour").text, Is.EqualTo(attendu));
        }

        [Test]
        public void Le_conseil_ne_promet_rien_a_l_attente()
        {
            Assert.That(E.RESTER_OU_PARTIR, Does.Not.Contain("Rester plus longtemps fait monter"));
            Assert.That(E.RESTER_OU_PARTIR, Does.Contain("attendre seul ne le change pas"));
        }
    }
}
