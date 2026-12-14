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

        [Test, Description("#115 : passé 90 % de l'acquis, l'œuf dit que rester n'élargit presque plus ; avant, rien")]
        public void L_oeuf_dit_quand_rester_n_elargit_presque_plus()
        {
            var (racine, ecran) = Ecran();
            var e = Reducteur.EtatInitial(1);
            EtatJeu Avec(double part) => e with { Cycle = e.Cycle with { AcquisDeSejour = part * Constantes.ACQUIS_MAX } };

            ecran.Rafraichir(Avec(0.89));
            Assert.That(Montre(racine.Q("sejour-presque-plein")), Is.False);
            ecran.Rafraichir(Avec(0.9));
            Assert.That(Montre(racine.Q("sejour-presque-plein")), Is.True);
            Assert.That(racine.Q("ouvrir-l-oeuf"), Is.Not.Null, "un constat : rien ne pousse à partir, rien ne bloque");
            // Pas de compte à rebours, pas de conseil de partir.
            Assert.That(E.SEJOUR_PRESQUE_PLEIN, Does.Not.Match("[0-9]"));
            Assert.That(E.SEJOUR_PRESQUE_PLEIN, Does.Not.Contain("rentre").IgnoreCase);
        }

        [Test]
        public void Le_conseil_ne_promet_rien_a_l_attente()
        {
            Assert.That(E.RESTER_OU_PARTIR, Does.Not.Contain("Rester plus longtemps fait monter"));
            Assert.That(E.RESTER_OU_PARTIR, Does.Contain("attendre seul ne le change pas"));
        }

        [Test]
        public void Le_bilan_dit_le_vrai_resultat_une_seule_fois_et_se_ferme()
        {
            var racine = new VisualElement();
            var noyau = Reducteur.EtatInitial(1);
            var avant = noyau with
            {
                Cycle = noyau.Cycle with { ProductionPicParSeconde = new Decimal(1e6) },
                Permanent = noyau.Permanent with { Souffle = new Decimal(40) },
            };
            var ecran = new EcranDeRenaissance(racine, _ => { }, () => true);
            ecran.Rafraichir(avant);
            Assert.That(Montre(racine.Q("bilan-de-renaissance")), Is.False, "rien avant le retour");

            ecran.Rentrer();
            var apres = IdlePond.Noyau.Renaissance.Renaitre(avant);
            ecran.Rafraichir(apres);
            Assert.That(Montre(racine.Q("bilan-de-renaissance")), Is.True);
            var gagne = apres.Permanent.Souffle.Sub(avant.Permanent.Souffle);
            Assert.That(racine.Q<Label>("bilan-souffle").text, Does.Contain(IdlePond.Jeu.UI.Format.Montant(gagne)));

            racine.Q("bilan-de-renaissance").style.display = DisplayStyle.None; // « Fermer » ne fait que cacher
            ecran.Rafraichir(apres);
            Assert.That(Montre(racine.Q("bilan-de-renaissance")), Is.False, "le même état ne le rejoue pas");
        }
    }
}
