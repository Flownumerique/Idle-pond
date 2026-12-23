using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// La carte des profondeurs (ticket #41) : les creux ouverts, regroupés par lieu, le fond et
    /// la position regardée ; rien de ce qui n'est pas découvert.
    /// </summary>
    public class CarteDesProfondeursTests
    {
        static EtatJeu Avec(int paliers, params string[] accueillies)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes);
            foreach (var id in accueillies) especes[id] = new EtatEspece(true, 1);
            return e with { Cycle = e.Cycle with { PaliersOuverts = paliers, Especes = especes } };
        }

        [Test]
        public void Une_ligne_par_creux_ouvert_et_rien_au_dela()
        {
            var percee = Assises.Toutes[1].IndexPremierPalier;
            var lignes = LectureDeLaCarte.Lire(Avec(percee + 2), null);
            Assert.That(lignes.Count, Is.EqualTo(percee + 2));
            Assert.That(lignes.Select(l => l.Bande), Is.EqualTo(Enumerable.Range(0, percee + 2)));
            // Un en-tête par lieu, sur sa première ligne.
            Assert.That(lignes[0].Lieu, Is.EqualTo(Assises.Toutes[0].Id));
            Assert.That(lignes[percee].Lieu, Is.EqualTo(Assises.Toutes[1].Id));
            Assert.That(lignes.Count(l => l.Lieu != null), Is.EqualTo(2));
            // Aucun lieu non atteint n'est nommé.
            Assert.That(lignes.Where(l => l.Lieu != null).Select(l => l.Lieu), Has.None.EqualTo(Assises.Toutes[2].Id));
        }

        [Test]
        public void Le_fond_et_la_bande_regardee()
        {
            var etat = Avec(4);
            var auFond = LectureDeLaCarte.Lire(etat, null);
            Assert.That(auFond.Single(l => l.Fond).Bande, Is.EqualTo(3));
            Assert.That(auFond.Single(l => l.Observee).Bande, Is.EqualTo(3), "sans visite, on regarde le fond");
            var enVisite = LectureDeLaCarte.Lire(etat, 1);
            Assert.That(enVisite.Single(l => l.Observee).Bande, Is.EqualTo(1));
            Assert.That(enVisite.Single(l => l.Fond).Bande, Is.EqualTo(3));
        }

        [Test]
        public void Un_banc_n_est_nomme_qu_une_fois_accueilli()
        {
            var espece = Paliers.EspeceDuPalier(0);
            Assert.That(espece, Is.Not.Null);
            Assert.That(LectureDeLaCarte.Lire(Avec(2), null)[0].Accueillie, Is.False);
            Assert.That(LectureDeLaCarte.Lire(Avec(2, espece.Id), null)[0].Accueillie, Is.True);
        }

        [Test]
        public void La_roche_a_venir_reste_anonyme_et_finit_avec_la_roche()
        {
            Assert.That(LectureDeLaCarte.RocheAVenir(Avec(3)), Is.True);
            Assert.That(LectureDeLaCarte.RocheAVenir(Avec(Constantes.NOMBRE_DE_PALIERS)), Is.False);
        }
        [Test, Description("tickets #41, #32 : la maîtrise et les bonus de chaque lieu, en comptes")]
        public void Chaque_lieu_dit_sa_maitrise_et_ses_bonus()
        {
            foreach (var paliers in new[] { 1, 3, Constantes.NOMBRE_DE_PALIERS })
            {
                var etat = Avec(paliers);
                foreach (var lieu in LectureDeLaCarte.Lire(etat, null).Where(l => l.Lieu != null).Select(l => l.Lieu))
                {
                    var assise = Assises.ParId(lieu);
                    var d = LectureDeLaCarte.DuLieu(etat, lieu);
                    Assert.That(d.Maitrise, Is.EqualTo(Economie.MaitriseDuLieu(etat, assise)), lieu);
                    Assert.That(d.Creux, Is.EqualTo(assise.NombreDePaliers), lieu);
                    var tous = RegistreDesBonus.DuLieu(lieu);
                    Assert.That(d.BonusAPrendre, Is.EqualTo(tous.Count(b => Economie.BonusOuvert(etat, b) && !Economie.BonusAuMaximum(etat, b))), lieu);
                    // Un bonus de cavité (#190) ne s'ouvre pas à une maîtrise : la carte n'en annonce aucune.
                    var aLaMaitrise = tous.Where(b => b.Cavite == null).ToList();
                    Assert.That(d.ProchaineMaitrise.HasValue, Is.EqualTo(aLaMaitrise.Count(b => Economie.BonusOuvert(etat, b)) < aLaMaitrise.Count), lieu);
                    if (d.ProchaineMaitrise.HasValue) Assert.That(d.ProchaineMaitrise.Value, Is.GreaterThan(d.Maitrise), lieu);
                }
            }
        }

        [Test, Description("ticket #41 : un compte de bancs accueillis par lieu, sans nom, sans creux fermé")]
        public void Chaque_lieu_compte_ses_bancs_accueillis()
        {
            var premier = Paliers.EspeceDuPalier(0);
            Assert.That(premier, Is.Not.Null);
            var lieu = Assises.DuPalier(0).Id;
            Assert.That(LectureDeLaCarte.Accueillis(Avec(2), lieu), Is.EqualTo(0));
            Assert.That(LectureDeLaCarte.Accueillis(Avec(2, premier.Id), lieu), Is.EqualTo(1));
            // Un banc accueilli dans un creux pas (ou plus) ouvert ne compte pas.
            // Le creux 1 n'a pas forcément d'espèce : on prend le premier creux suivant qui en a une.
            var b = 1;
            while (b < Constantes.NOMBRE_DE_PALIERS && Paliers.EspeceDuPalier(b) == null) b++;
            Assert.That(b, Is.LessThan(Constantes.NOMBRE_DE_PALIERS), "une deuxième espèce existe");
            var second = Paliers.EspeceDuPalier(b);
            var lieuDuSecond = Assises.DuPalier(b).Id;
            Assert.That(LectureDeLaCarte.Accueillis(Avec(b, premier.Id, second.Id), lieuDuSecond),
                Is.EqualTo(lieuDuSecond == lieu ? 1 : 0), "creux fermé : pas compté");
            Assert.That(LectureDeLaCarte.Accueillis(Avec(b + 1, premier.Id, second.Id), lieuDuSecond),
                Is.EqualTo(lieuDuSecond == lieu ? 2 : 1), "creux ouvert : compté");
        }

        [Test]
        public void Le_heros_le_regard_et_le_fond_sont_trois_reperes_distincts()
        {
            var lignes = LectureDeLaCarte.Lire(Avec(10), 1, 3);
            Assert.That(lignes.Single(l => l.Fond).Bande, Is.EqualTo(9));
            Assert.That(lignes.Single(l => l.Heros).Bande, Is.EqualTo(3));
            Assert.That(lignes.Single(l => l.Observee).Bande, Is.EqualTo(1));
            var ensemble = LectureDeLaCarte.Lire(Avec(4), 3, 3).Last();
            Assert.That(ensemble.Heros && ensemble.Fond && ensemble.Observee, Is.True);
        }
    }
}
