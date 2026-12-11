using System.IO;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// #124 (option B, 2026-12-11) : le dernier regard sur la mare, gardé hors de la partie,
    /// revalidé contre elle à chaque reprise.
    public class DernierRegardTests
    {
        static EtatJeu Ouverts(int paliers, int renaissances = 0)
        {
            var e = Reducteur.EtatInitial(1);
            return e with
            {
                Cycle = e.Cycle with { PaliersOuverts = paliers },
                Permanent = e.Permanent with { NombreDeRenaissances = renaissances },
            };
        }

        [Test, Description("un creux se retient par son lieu et son rang, et se retrouve")]
        public void Un_creux_se_retrouve()
        {
            var gour = Assises.Toutes[1];
            var etat = Ouverts(gour.IndexPremierPalier + 3);
            var regard = DernierRegard.Depuis(ModeDeCadrage.Lieu, gour.IndexPremierPalier + 1, 48, 0);
            Assert.That(regard.Lieu, Is.EqualTo(gour.Id));
            Assert.That(regard.Creux, Is.EqualTo(1));
            Assert.That(DernierRegard.Revalider(regard, etat), Is.EqualTo(new DernierRegard.Cadre(ModeDeCadrage.Lieu, gour.IndexPremierPalier + 1, 48)));
        }

        [Test, Description("creux fermé depuis, renaissance, rien de gardé : au fond, cadrage par défaut")]
        public void Ce_qui_ne_tient_plus_ramene_au_fond()
        {
            var gour = Assises.Toutes[1];
            var regard = DernierRegard.Depuis(ModeDeCadrage.Heros, gour.IndexPremierPalier + 1, 0, 2);
            Assert.That(DernierRegard.Revalider(regard, Ouverts(gour.IndexPremierPalier, 2)), Is.EqualTo(DernierRegard.PAR_DEFAUT), "creux fermé");
            Assert.That(DernierRegard.Revalider(regard, Ouverts(gour.IndexPremierPalier + 4, 3)), Is.EqualTo(DernierRegard.PAR_DEFAUT), "une renaissance depuis : toujours au fond");
            Assert.That(DernierRegard.Revalider(null, Ouverts(5)), Is.EqualTo(DernierRegard.PAR_DEFAUT));
            Assert.That(DernierRegard.Revalider(regard with { Lieu = "inconnu" }, Ouverts(40, 2)), Is.EqualTo(DernierRegard.PAR_DEFAUT));
        }

        [Test, Description("la dernière bande ouverte est le fond ; l'ensemble demande deux profondeurs")]
        public void Le_fond_et_l_ensemble()
        {
            var noue = Assises.Toutes[0];
            var auFond = DernierRegard.Depuis(ModeDeCadrage.Lieu, 3, 0, 0);
            Assert.That(DernierRegard.Revalider(auFond, Ouverts(4)).Bande, Is.Null, "le creux 3 est le dernier ouvert : le fond");
            var ensemble = DernierRegard.Depuis(ModeDeCadrage.Ensemble, null, 0, 0);
            Assert.That(DernierRegard.Revalider(ensemble, Ouverts(1)).Mode, Is.EqualTo(ModeDeCadrage.Lieu));
            Assert.That(DernierRegard.Revalider(ensemble, Ouverts(noue.NombreDePaliers)).Mode, Is.EqualTo(ModeDeCadrage.Ensemble));
        }

        [Test, Description("le fichier se relit ; un fichier illisible ou d'une autre version : rien (au fond)")]
        public void Le_fichier_se_relit()
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-regard-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var regard = DernierRegard.Depuis(ModeDeCadrage.Ensemble, 2, -60, 1);
                Assert.That(DernierRegard.Ecrire(dossier, regard), Is.True);
                Assert.That(DernierRegard.Lire(dossier), Is.EqualTo(regard));
                File.WriteAllText(Path.Combine(dossier, DernierRegard.NOM_DU_FICHIER), "{ pas du json");
                Assert.That(DernierRegard.Lire(dossier), Is.Null);
                File.WriteAllText(Path.Combine(dossier, DernierRegard.NOM_DU_FICHIER), "{\"version\": 99}");
                Assert.That(DernierRegard.Lire(dossier), Is.Null);
                Assert.That(DernierRegard.Lire(Path.Combine(dossier, "absent")), Is.Null);
            }
            finally { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); }
        }
    }
}
