using System.Collections.Generic;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le trajet de l'alevin de l'arche à sa place (#140, arbitrage de l'auteur du 16 décembre) :
    /// 2,5 s la première fois qu'un refuge l'accueille, 1,5 s ensuite, immédiat en mouvement réduit.
    public class TrajetDeLaSortieTests
    {
        [Test, Description("la durée du trajet : 2,5 s la première fois, 1,5 s ensuite, aucune en mouvement réduit")]
        public void Duree_du_trajet()
        {
            Assert.That(SortieDeLOeuf.DureeDuTrajet(true, false), Is.EqualTo(2.5));
            Assert.That(SortieDeLOeuf.DureeDuTrajet(false, false), Is.EqualTo(1.5));
            Assert.That(SortieDeLOeuf.DureeDuTrajet(true, true), Is.EqualTo(0));
            Assert.That(SortieDeLOeuf.DureeDuTrajet(false, true), Is.EqualTo(0));
        }

        [Test, Description("le trajet est vraiment nagé en 2,5 s puis 1,5 s, du début du corps à l'arrivée, en ralentissant")]
        public void Le_trajet_dure_ce_qu_il_doit()
        {
            var depart = SortieDeLOeuf.DebutDe(SortieDeLOeuf.PREMIERE_IMAGE_DU_CORPS, false);
            foreach (var premiere in new[] { true, false })
            {
                var trajet = SortieDeLOeuf.DureeDuTrajet(premiere, false);
                Assert.That(SortieDeLOeuf.Duree(false, trajet) - depart, Is.EqualTo(trajet).Within(1e-9));
                Assert.That(SortieDeLOeuf.PartDuChemin(depart, false, trajet), Is.EqualTo(0));
                Assert.That(SortieDeLOeuf.PartDuChemin(depart + trajet - 0.05, false, trajet), Is.LessThan(1), "pas encore arrivé");
                Assert.That(SortieDeLOeuf.PartDuChemin(depart + trajet, false, trajet), Is.EqualTo(1));
                Assert.That(SortieDeLOeuf.EstFinie(depart + trajet - 0.01, false, trajet), Is.False);
                Assert.That(SortieDeLOeuf.EstFinie(depart + trajet, false, trajet), Is.True);
                // Ease-out : la première moitié du temps couvre plus de la moitié du chemin.
                Assert.That(SortieDeLOeuf.PartDuChemin(depart + trajet / 2, false, trajet), Is.EqualTo(0.75).Within(1e-9));
            }
            Assert.That(SortieDeLOeuf.Duree(false, 2.5), Is.GreaterThan(SortieDeLOeuf.Duree(false, 1.5)));
        }

        [Test, Description("en mouvement réduit : placement immédiat, séquence inchangée")]
        public void Mouvement_reduit_inchange()
        {
            var corps = SortieDeLOeuf.DebutDe(SortieDeLOeuf.PREMIERE_IMAGE_REDUITE_DU_CORPS, true);
            Assert.That(SortieDeLOeuf.Duree(true, 0), Is.EqualTo(2.9).Within(1e-9));
            Assert.That(SortieDeLOeuf.Duree(true, 2.5), Is.EqualTo(2.9).Within(1e-9));
            Assert.That(SortieDeLOeuf.PartDuChemin(corps, true, 0), Is.EqualTo(1));
        }

        [Test, Description("hors de l'arche, la durée reste celle des images")]
        public void Hors_de_l_arche_inchange()
        {
            Assert.That(SortieDeLOeuf.Duree(false), Is.EqualTo(4.4).Within(0.02));
        }

        static EtatJeu Etat(int? realise, int renaissances)
        {
            var e = EtatDeTravail.Creer();
            var table = new Dictionary<string, EntreeDAmenagement>();
            table[Amenagements.REFUGE] = new EntreeDAmenagement(0, realise);
            return e with { Permanent = e.Permanent with { Amenagements = table, NombreDeRenaissances = renaissances } };
        }

        [Test, Description("la première éclosion au refuge : la renaissance qui passe R à R + 1, R étant la vie de la réalisation")]
        public void Premiere_sortie_au_refuge()
        {
            Assert.That(VueDeScene.PremiereSortieAuRefugeDans(Etat(null, 3)), Is.False, "refuge non réalisé");
            Assert.That(VueDeScene.PremiereSortieAuRefugeDans(Etat(2, 2)), Is.False, "réalisé, pas encore renaît");
            Assert.That(VueDeScene.PremiereSortieAuRefugeDans(Etat(2, 3)), Is.True, "la première renaissance depuis");
            Assert.That(VueDeScene.PremiereSortieAuRefugeDans(Etat(2, 4)), Is.False, "les suivantes");
            Assert.That(VueDeScene.PremiereSortieAuRefugeDans(Etat(0, 1)), Is.True, "réalisé à la vie 0");
            var sans = EtatDeTravail.Creer();
            Assert.That(VueDeScene.PremiereSortieAuRefugeDans(sans with { Permanent = sans.Permanent with { Amenagements = new Dictionary<string, EntreeDAmenagement>() } }), Is.False);
            Assert.That(VueDeScene.Depuis(Etat(2, 3)).PremiereSortieAuRefuge, Is.True, "la vue la porte");
            Assert.That(VueDeScene.Depuis(Etat(2, 4)).PremiereSortieAuRefuge, Is.False);
        }
    }
}
