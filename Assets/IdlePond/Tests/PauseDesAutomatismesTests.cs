using NUnit.Framework;
using UnityEngine.UIElements;
using IdlePond.Noyau;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// #164, décision D : la pause générale se trouve dans « Ce que tu sais », dès qu'un verbe agit seul.
    public class PauseDesAutomatismesTests
    {
        static bool Montre(VisualElement e) => e.style.display != DisplayStyle.None;

        [Test]
        public void La_pause_se_montre_avec_les_verbes_et_se_bascule()
        {
            var racine = new VisualElement();
            bool? demande = null;
            var fiche = new IdlePond.Jeu.UI.FicheDuHeros(racine, mettreEnPause: v => demande = v);
            var neuf = Reducteur.EtatInitial(1);
            fiche.Rafraichir(neuf);
            Assert.That(Montre(racine.Q("automatismes-pause")), Is.False, "aucun verbe : rien à mettre en pause");

            var sachant = neuf with { Permanent = neuf.Permanent with { NoeudsTechnique = new[] { "amelioration-repetition", "amelioration-main-sure" } } };
            fiche.Rafraichir(sachant);
            Assert.That(Montre(racine.Q("automatismes-pause")), Is.True);
            Assert.That(Montre(racine.Q("automatismes-en-pause")), Is.False);
            Assert.That(racine.Q("automatismes-pause").Q<Label>().text, Is.EqualTo(E.AUTOMATISMES_PAUSE));

            fiche.Rafraichir(Reducteur.MettreLesAutomatismesEnPause(sachant, true));
            Assert.That(Montre(racine.Q("automatismes-en-pause")), Is.True);
            Assert.That(racine.Q("automatismes-pause").Q<Label>().text, Is.EqualTo(E.AUTOMATISMES_REPRISE));
        }
    }
}
