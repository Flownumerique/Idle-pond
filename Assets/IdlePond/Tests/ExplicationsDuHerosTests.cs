using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ticket #47 : le détail de la fiche redonne les valeurs affichées — rien d'additionné à
    /// la main — et ne se lit qu'avec le savoir de « Compter les siens ».
    /// </summary>
    public class ExplicationsDuHerosTests
    {
        [Test]
        public void Le_produit_des_lignes_du_toucher_est_le_toucher()
        {
            var etat = EtatDeTravail.Creer();
            var produit = Economie.DetailDuToucher(etat).Aggregate(1.0, (p, l) => p * l.Valeur);
            Assert.That(produit, Is.EqualTo(Economie.ValeurDuToucher(etat).ToNumber()).Within(1e-9).Percent);
            Assert.That(LectureDesExplications.LignesDuToucher(etat).Count, Is.EqualTo(Economie.DetailDuToucher(etat).Count));
        }

        [Ignore("capacité éteinte (2026-12-21)")]
        [Test]
        public void Les_facteurs_de_la_capacite_redonnent_la_capacite()
        {
            var etat = EtatDeTravail.Creer();
            etat = etat with { Cycle = etat.Cycle with { AcquisDeSejour = 3.5 } };
            var f = LectureDesExplications.Contenance(etat);
            var produit = f.Gardee.Mul(f.Sejour).Mul(f.Savoir);
            Assert.That(produit.ToNumber(), Is.EqualTo(Economie.Contenance(etat).ToNumber()).Within(1e-9).Percent);
            var lignes = LectureDesExplications.LignesDeLaContenance(etat);
            Assert.That(lignes.Count, Is.EqualTo(f.Savoir == 1 ? 2 : 3), "un facteur neutre ne s'écrit pas");
        }

        [Test, Description("revue Alevin : le héros multiplie, il ne produit pas ; la ligne est celle du noyau")]
        public void Le_multiplicateur_du_heros_est_celui_du_noyau()
        {
            var etat = EtatDeTravail.Creer();
            var lignes = LectureDesExplications.LignesDuHeros(etat);
            Assert.That(lignes.Count, Is.EqualTo(Economie.DetailDuHeros(etat).Count));
            Assert.That(lignes[0].Valeur, Is.EqualTo(Format.Terme(Economie.MultiplicateurDuHeros(etat))));
        }

        [Test, Description("#47 : chaque ligne dit sa nature, et la valeur effective reste celle du jeu")]
        public void Chaque_ligne_du_toucher_et_du_heros_dit_sa_nature_sans_changer_sa_valeur()
        {
            var etat = EtatDeTravail.Creer();
            foreach (var ligne in Economie.DetailDuToucher(etat).Concat(Economie.DetailDuHeros(etat)))
                Assert.That(Economie.NatureDeLaLigne(ligne), Is.Not.Null, ligne.Terme.ToString());
            var lignes = LectureDesExplications.LignesDuToucher(etat);
            var detail = Economie.DetailDuToucher(etat);
            for (var i = 0; i < lignes.Count; i++)
            {
                Assert.That(lignes[i].Valeur, Is.EqualTo(Format.Terme(detail[i].Valeur)));
                Assert.That(lignes[i].Source, Does.StartWith(Format.SourceDuTerme(detail[i].Source)));
                Assert.That(lignes[i].Source, Does.Contain(LectureDesExplications.Nature(Economie.NatureDeLaLigne(detail[i]))));
            }
            var produit = detail.Aggregate(1.0, (p, l) => p * l.Valeur);
            Assert.That(produit, Is.EqualTo(Economie.ValeurDuToucher(etat).ToNumber()).Within(1e-9).Percent);
        }

        [Test]
        public void La_nature_distingue_le_permanent_de_cette_vie_et_la_portee()
        {
            var etat = EtatDeTravail.Creer();
            var detail = Economie.DetailDuToucher(etat).ToDictionary(l => l.Terme);
            var drapeau = Economie.NatureDeLaLigne(detail[TermeDeFormule.MultiplicateurDrapeau]);
            Assert.That(drapeau, Is.EqualTo(new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.Permanent)));
            var profondeur = Economie.NatureDeLaLigne(detail[TermeDeFormule.MultiplicateurProfondeur]);
            Assert.That(profondeur, Is.EqualTo(new NatureDeTerme(PorteeDeTerme.ToutLaMare, DureeDeTerme.CetteVie)));
            var toucher = Economie.NatureDeLaLigne(detail[TermeDeFormule.MultiplicateurDuToucher]);
            Assert.That(toucher, Is.EqualTo(new NatureDeTerme(PorteeDeTerme.LeToucher, DureeDeTerme.Permanent)));
            var lieu = Economie.NatureDeLaLigne(new LigneDeCaptation(
                TermeDeFormule.MultiplicateurDeLieu, 1, new SourceDeTerme(QuoiSource.BonusDeLieu, 0)));
            Assert.That(lieu, Is.EqualTo(new NatureDeTerme(PorteeDeTerme.UneTribuOuUnLieu, DureeDeTerme.CetteVie)));
        }

        [Test]
        public void Les_lignes_de_la_capacite_disent_aussi_leur_nature()
        {
            var etat = EtatDeTravail.Creer();
            foreach (var l in LectureDesExplications.LignesDeLaContenance(etat))
                Assert.That(l.Source, Does.Contain(" — "));
        }

        [Test]
        public void Le_detail_suit_le_savoir_de_compter_les_siens()
        {
            var etat = Reducteur.EtatInitial(1);
            Assert.That(LectureDesExplications.Lisible(etat), Is.False);
            var sachant = etat with { Permanent = etat.Permanent with { NoeudsTechnique = new[] { "entretien-compte" } } };
            Assert.That(LectureDesExplications.Lisible(sachant), Is.True);
        }
    }
}
