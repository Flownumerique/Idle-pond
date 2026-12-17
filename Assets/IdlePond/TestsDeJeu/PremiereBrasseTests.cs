using System.Collections;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IdlePond.TestsDeJeu
{
    /// <summary>
    /// La première brasse (ticket #22) : un double toucher sur « Creuser » ne dépense qu'une
    /// fois ; l'alevin plonge dans le creux ouvert ; une partie reprise ne replonge pas et ne
    /// redépense rien.
    /// </summary>
    public class PremiereBrasseTests
    {
        Partie partie;

        [SetUp]
        public void Preparer()
        {
            ServicesDePartie.Oublier();
            SauvegardeDeTest.Rediriger();
            partie = new Partie(new HorlogeFigee(1_700_000_000_000L));
            ServicesDePartie.Installer(partie);
        }

        [TearDown]
        public void Ranger() => ServicesDePartie.Oublier();

        /// Une partie neuve avec de quoi payer deux descentes.
        static EtatJeu DeQuoiDescendreDeuxFois()
        {
            var e = Reducteur.EtatInitial(1);
            var deux = Economie.CoutDeDescente(e, 1).Add(Economie.CoutDeDescente(e, 2)).Mul(2);
            e = e with { Permanent = e.Permanent with { ContenanceMana = deux.Mul(10) } };
            return e with { Cycle = e.Cycle with { ManaCourant = deux } };
        }

        [UnityTest]
        public IEnumerator Un_double_toucher_ne_creuse_qu_une_fois_et_l_alevin_plonge()
        {
            partie.Remplacer(DeQuoiDescendreDeuxFois());
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            VisualElement bouton = null;
            for (var i = 0; i < 120 && bouton == null; i++)
            {
                yield return null;
                bouton = Object.FindAnyObjectByType<UIDocument>()?.rootVisualElement?.Q("creuser")?.Q(className: "bouton");
            }
            Assert.That(bouton, Is.Not.Null);
            yield return null;
            Assert.That(scene.Heros.BandeAffichee, Is.EqualTo(0));

            var mana = partie.Etat.Cycle.ManaCourant;
            yield return Doigt.Toucher(bouton);
            yield return Doigt.Toucher(bouton);
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(2), "une seule descente");
            Assert.That(partie.Etat.Cycle.ManaCourant.Lt(mana), Is.True);

            yield return null;
            yield return null;
            Assert.That(scene.Promenade.EnRoute, Is.True, "il nage vers le creux ouvert");
            Assert.That(scene.Heros.Centre.Y, Is.GreaterThan(-126), "la descente est visible, sans téléportation");
            yield return new WaitForSecondsRealtime((float)(Gabarits.HAUTEUR_DE_BANDE / PromenadeDuHeros.VITESSE + 0.3));
            Assert.That(scene.BandeDuHeros, Is.EqualTo(1));
            Assert.That(scene.Promenade.EnRoute, Is.False);

            // Une partie reprise à la même profondeur : ni plongée, ni dépense.
            var reprise = partie.Etat;
            partie.Remplacer(reprise);
            yield return null;
            yield return null;
            Assert.That(scene.Promenade.EnRoute, Is.False, "la reprise ne relance aucun trajet");
            Assert.That(partie.Etat.Cycle.PaliersOuverts, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator En_mouvement_reduit_la_descente_garde_un_trajet_lineaire()
        {
            partie.Remplacer(DeQuoiDescendreDeuxFois());
            SceneDeLaMare scene = null;
            yield return ScenePixelTests.ChargerLaMare(s => scene = s);
            yield return null;
            scene.Heros.MouvementReduit = () => true;
            Assert.That(scene.Heros.BandeAffichee, Is.EqualTo(0));

            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { PaliersOuverts = 2 } });
            yield return null;
            yield return null;
            Assert.That(scene.Heros.BandeAffichee, Is.EqualTo(1), "il vit dans le nouvel espace");
            Assert.That(scene.Heros.PlongeesJouees, Is.EqualTo(0), "sans plongée");
            Assert.That(scene.Heros.EnPlongee(Time.timeAsDouble), Is.False);
            Assert.That(scene.Promenade.EnRoute, Is.True, "le déplacement demandé reste visible sans effet de plongée");
        }
    }
}
