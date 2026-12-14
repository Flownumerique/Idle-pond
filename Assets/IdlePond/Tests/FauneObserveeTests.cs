using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// #88, pilote du 2026-12-14 : observer les gerris-scribes en les touchant écrit leur fiche
    /// au Carnet, une fois, pour toujours. Rien n'est rapporté.
    /// </summary>
    public class FauneObserveeTests
    {
        [Test]
        public void Observer_ecrit_la_fiche_une_fois_et_rien_d_autre()
        {
            var e = Reducteur.EtatInitial(1);
            var observe = Reducteur.ObserverLaFaune(e, Observations.GERRIS);
            Assert.That(observe.Permanent.FauneObservee, Is.EqualTo(new[] { Observations.GERRIS }));
            Assert.That(Observations.EstObservee(observe, Observations.GERRIS), Is.True);
            Assert.That(observe.Cycle, Is.SameAs(e.Cycle), "ni mana, ni tribu, ni PRNG");
            Assert.That(observe.Prng, Is.EqualTo(e.Prng));
            Assert.That(Reducteur.ObserverLaFaune(observe, Observations.GERRIS), Is.SameAs(observe), "une seule fois");
            Assert.That(Reducteur.ObserverLaFaune(e, "hydre"), Is.SameAs(e), "hors du pilote : rien");
            Assert.That(Reducteur.ObserverLaFaune(e, "inconnue"), Is.SameAs(e));
        }

        [Test]
        public void L_observation_survit_a_la_renaissance()
        {
            var e = Reducteur.ObserverLaFaune(Reducteur.EtatInitial(1), Observations.GERRIS);
            var renee = Renaissance.Renaitre(e);
            Assert.That(renee.Permanent.FauneObservee, Does.Contain(Observations.GERRIS));
        }

        [Test]
        public void Sauvegardee_seulement_quand_il_y_en_a()
        {
            var e = Reducteur.EtatInitial(1);
            var vide = Persistance.Serialiser(e);
            Assert.That(vide.Contenu["permanent"]["fauneObservee"], Is.Null, "les anciennes saves et les références ne bougent pas");
            var observe = Reducteur.ObserverLaFaune(e, Observations.GERRIS);
            var save = Persistance.Serialiser(observe);
            Assert.That(save.Contenu["permanent"]["fauneObservee"].ToObject<string[]>(), Is.EqualTo(new[] { Observations.GERRIS }));
            var relu = Persistance.Deserialiser(save, e);
            Assert.That(relu.Permanent.FauneObservee, Is.EqualTo(new[] { Observations.GERRIS }));
            // Un identifiant que le registre ne connaît pas tombe.
            ((JObject)save.Contenu["permanent"])["fauneObservee"] = new JArray("gerris", "dragon");
            Assert.That(Persistance.Deserialiser(save, e).Permanent.FauneObservee, Is.EqualTo(new[] { Observations.GERRIS }));
        }

        [Test]
        public void La_premiere_observation_s_annonce_une_fois()
        {
            var partie = new Partie(new HorlogeFigee(1_700_000_000_000L), Reducteur.EtatInitial(1));
            partie.ObserverLaFaune(Observations.GERRIS);
            partie.ObserverLaFaune(Observations.GERRIS);
            Assert.That(partie.AAnnoncer.Count(a => a == Partie.ANNONCE_D_OBSERVATION + Observations.GERRIS), Is.EqualTo(1));
        }

        [Test]
        public void Chaque_observable_a_sa_fiche_et_son_texte()
        {
            foreach (var id in Observations.OBSERVABLES)
            {
                Assert.That(Observations.Faune, Does.Contain(id));
                Assert.That(Textes.OBSERVATIONS_DE_LA_FAUNE.ContainsKey(id), Is.True, id);
            }
        }
    }
}
