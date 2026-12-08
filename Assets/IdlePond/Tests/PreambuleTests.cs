using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le préambule (navigation du 2026-12-08) : le premier chapitre, une fois, à la première entrée.
    public class PreambuleTests
    {
        [Test]
        public void Le_preambule_est_le_premier_chapitre_du_recit()
        {
            Assert.That(Chapitres.Tous[0].Id, Is.EqualTo(Preambule.CHAPITRE), "le chapitre de la naissance");
            Assert.That(Textes.DuChapitre(Preambule.CHAPITRE).Titre, Is.Not.EqualTo("—"));
            Assert.That(Preambule.ANNONCE, Is.EqualTo(Partie.ANNONCE_DE_CHAPITRE + Preambule.CHAPITRE));
        }

        [Test]
        public void Il_ne_s_ouvre_qu_attendu_et_si_le_chapitre_attend()
        {
            var avec = new[] { Preambule.ANNONCE };
            Assert.That(Preambule.AOuvrir(true, avec), Is.True);
            Assert.That(Preambule.AOuvrir(false, avec), Is.False, "partie reprise, renaissance, retour : jamais");
            Assert.That(Preambule.AOuvrir(true, new string[0]), Is.False, "déjà annoncé : on ne le rejoue pas");
            Assert.That(Preambule.AOuvrir(true, null), Is.False);
        }
    }
}
