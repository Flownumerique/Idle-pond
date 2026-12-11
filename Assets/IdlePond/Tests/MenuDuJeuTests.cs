using System;
using System.IO;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le menu en jeu (revue Accueil et réglages, #66) : un réglage rapide se lit en toutes
    /// lettres, pas seulement à sa couleur, et l'état de la sauvegarde est celui du suivi —
    /// jamais un « enregistré » de façade.
    /// </summary>
    public class MenuDuJeuTests
    {
        string dossier;

        [SetUp]
        public void Preparer()
        {
            dossier = Path.Combine(Path.GetTempPath(), "idlepond-menu-" + Guid.NewGuid().ToString("N"));
            SuiviDeSauvegarde.Oublier();
        }

        [TearDown]
        public void Ranger()
        {
            SuiviDeSauvegarde.Oublier();
            if (Directory.Exists(dossier)) Directory.Delete(dossier, true);
        }

        Pause Construire(VisualElement racine, MagasinDeReglages magasin) =>
            new Pause(racine, magasin, mobile: false, () => { }, () => { }, false, () => { }, () => false, null);

        [Test, Description("un réglage rapide dit son état, et le suit")]
        public void Un_reglage_rapide_dit_son_etat()
        {
            var magasin = MagasinDeReglages.Ouvrir(dossier);
            var racine = new VisualElement();
            var pause = Construire(racine, magasin);
            var etat = racine.Q<Label>("pause-muet-etat");
            // Coupé par défaut (2026-12-11).
            Assert.That(etat.text, Is.EqualTo(string.Format(E.BASCULE_ETAT, E.SON_COUPE, E.OUI)));
            Assert.That(racine.Q<VisualElement>("pause-muet").ClassListContains("actif"), Is.True);

            magasin.Modifier(r => r with { Muet = false });
            pause.Rafraichir(magasin.Courants);
            Assert.That(etat.text, Is.EqualTo(string.Format(E.BASCULE_ETAT, E.SON_COUPE, E.NON)));
            Assert.That(racine.Q<VisualElement>("pause-muet").ClassListContains("actif"), Is.False);
        }

        [Test, Description("l'état de la sauvegarde est celui du suivi, et rien n'est annoncé avant d'être confirmé")]
        public void L_etat_de_la_sauvegarde_est_celui_du_suivi()
        {
            var racine = new VisualElement();
            Construire(racine, MagasinDeReglages.Ouvrir(dossier));
            Assert.That(racine.Q<Label>("pause-sauvegarde").text, Is.EqualTo(E.SAUVEGARDE_AUCUNE));
        }

        [Test, Description("hors prise en charge, pas de Quitter")]
        public void Sans_prise_en_charge_pas_de_quitter()
        {
            var racine = new VisualElement();
            Construire(racine, MagasinDeReglages.Ouvrir(dossier));
            Assert.That(racine.Q<VisualElement>("pause-quitter"), Is.Null);
            Assert.That(racine.Q<VisualElement>("pause-reprendre"), Is.Not.Null);
        }
    }
}
