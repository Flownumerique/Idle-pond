using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace IdlePond.Tests
{
    /// <summary>
    /// Revue Carnet : un sommaire chronologique et un lecteur. Un chapitre est lu quand on
    /// l'ouvre, lui seul ; précédent et suivant ne mènent qu'aux chapitres ouverts.
    /// </summary>
    public class LecteurDuRecitTests
    {
        static EtatJeu AvecChapitres(int combien)
        {
            var e = Reducteur.EtatInitial(1);
            var chapitres = new Dictionary<string, EntreeDeSucces>();
            foreach (var c in Chapitres.Tous.Take(combien)) chapitres[c.Id] = new EntreeDeSucces(0, default);
            return e with { Permanent = e.Permanent with { Chapitres = chapitres } };
        }

        static bool Montre(VisualElement e) => e.style.display != DisplayStyle.None;

        static (JournalDuRecit Journal, VisualElement Racine) Journal()
        {
            var racine = new VisualElement();
            var journal = new JournalDuRecit(racine);
            journal.Rafraichir(AvecChapitres(1));
            journal.Rafraichir(AvecChapitres(3));
            return (journal, racine);
        }

        static string Id(int i) => Chapitres.Tous[i].Id;

        [Test]
        public void Seul_le_chapitre_ouvert_dans_le_lecteur_devient_lu()
        {
            var (journal, _) = Journal();
            Assert.That(journal.Nouveaux, Is.EqualTo(2), "le premier était là au chargement");
            journal.Lire(Id(1));
            Assert.That(journal.EstNouveau(Id(1)), Is.False);
            Assert.That(journal.EstNouveau(Id(2)), Is.True, "l'autre attend d'être ouvert");
            Assert.That(journal.Nouveaux, Is.EqualTo(1));
            journal.Lire(null);
            Assert.That(journal.EstNouveau(Id(2)), Is.True, "revenir au sommaire ne lit rien");
        }

        [Test]
        public void Un_chapitre_ferme_ne_s_ouvre_pas()
        {
            var (journal, _) = Journal();
            journal.Lire(Id(5));
            Assert.That(journal.EnLecture, Is.Null);
        }

        [Test]
        public void Precedent_et_suivant_restent_parmi_les_ouverts()
        {
            var (journal, racine) = Journal();
            journal.Lire(Id(0));
            Assert.That(Montre(racine.Q("journal-precedent")), Is.False);
            Assert.That(Montre(racine.Q("journal-suivant")), Is.True);
            journal.Lire(Id(2));
            Assert.That(Montre(racine.Q("journal-suivant")), Is.False, "pas de suivant vers un chapitre fermé");
            Assert.That(Montre(racine.Q("journal-precedent")), Is.True);
            Assert.That(Montre(racine.Q("journal-lecteur")), Is.True);
            Assert.That(Montre(racine.Q("journal-sommaire")), Is.False);
        }

        [Test]
        public void Le_sommaire_suit_l_ordre_du_registre_et_met_le_dernier_en_avant()
        {
            var (_, racine) = Journal();
            var noms = racine.Q("journal-recit").Query(className: "journal-chapitre").ToList().Select(c => c.name).ToList();
            Assert.That(noms, Is.EqualTo(new[] { "chapitre-" + Id(0), "chapitre-" + Id(1), "chapitre-" + Id(2) }));
            Assert.That(racine.Q("journal-dernier-carte"), Is.Not.Null);
        }
    }
}
