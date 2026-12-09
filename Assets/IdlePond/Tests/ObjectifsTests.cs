using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// L'objectif de la mare (ticket #40) : un seul, tiré de l'état réel ; il se tait pendant le
    /// guidage des premiers gestes, et ne donne rien.
    /// </summary>
    public class ObjectifsTests
    {
        static EtatJeu Avec(int paliers, params string[] ralliees)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes);
            foreach (var id in ralliees) especes[id] = new EtatEspece(true, 1);
            return e with
            {
                Cycle = e.Cycle with { PaliersOuverts = paliers, Especes = especes },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e30) },
            };
        }

        static string[] PeupleDe(Assise lieu, int avant) =>
            Especes.DeLAssise(lieu.Id).Where(e => e.Palier < avant).Select(e => e.Id).ToArray();

        [Test]
        public void Partie_neuve_le_premier_banc_sauf_pendant_le_guidage()
        {
            var neuve = Avec(1);
            var o = Objectifs.Choisir(neuve, guidageEnCours: false);
            Assert.That(o.Genre, Is.EqualTo(GenreDObjectif.PremiereTribu));
            Assert.That(o.Ouvrir, Is.EqualTo(Jeu.UI.Tiroir.Especes));
            Assert.That(o.Prix.HasValue, Is.True, "le prix du banc le moins cher");
            Assert.That(Objectifs.Choisir(neuve, guidageEnCours: true), Is.Null, "le guidage #21 montre déjà le geste");
        }

        [Test]
        public void Au_milieu_d_un_lieu_l_explorer_jusqu_au_bout()
        {
            var noue = Assises.Toutes[0];
            var etat = Avec(3, PeupleDe(noue, 3));
            var o = Objectifs.Choisir(etat, false);
            Assert.That(o.Genre, Is.EqualTo(GenreDObjectif.Explorer));
            Assert.That(o.Compte, Is.EqualTo($"3 / {noue.NombreDePaliers}"));
            Assert.That(o.Part, Is.EqualTo(3.0 / noue.NombreDePaliers).Within(1e-9));
            Assert.That(o.Ouvrir, Is.EqualTo(Jeu.UI.Tiroir.Aucun), "Creuser est sur la mare");
            Assert.That(o.Prix.Value.Eq(Economie.CoutDeDescente(etat, 3)), Is.True, "le prix du creux suivant");
        }

        [Test]
        public void Devant_une_percee_rallier_les_tribus_puis_percer()
        {
            var noue = Assises.Toutes[0];
            var percee = Assises.Toutes[1].IndexPremierPalier;
            var peuple = PeupleDe(noue, percee);
            Assume.That(peuple.Length, Is.GreaterThan(1));
            var incomplet = Avec(percee, peuple.Take(1).ToArray());
            var rallier = Objectifs.Choisir(incomplet, false);
            Assert.That(rallier.Genre, Is.EqualTo(GenreDObjectif.Rallier));
            Assert.That(rallier.Compte, Is.EqualTo($"1 / {peuple.Length}"));
            Assert.That(rallier.Ouvrir, Is.EqualTo(Jeu.UI.Tiroir.Especes));
            Assert.That(rallier.Prix, Is.Null, "rallier n'est pas un achat unique");

            var complet = Avec(percee, peuple);
            var percer = Objectifs.Choisir(complet, false);
            Assert.That(percer.Genre, Is.EqualTo(GenreDObjectif.Percer));
            Assert.That(percer.Prix.Value.Eq(Economie.CoutDeDescente(complet, percee)), Is.True);
        }

        [Test]
        public void Roche_hors_de_portee_rentrer_dans_l_oeuf()
        {
            var noue = Assises.Toutes[0];
            var etat = Avec(3, PeupleDe(noue, 3));
            etat = etat with { Permanent = etat.Permanent with { ContenanceMana = new Decimal(1) } };
            Assume.That(Economie.EstBloque(etat), Is.True);
            var o = Objectifs.Choisir(etat, false);
            Assert.That(o.Genre, Is.EqualTo(GenreDObjectif.Renaissance));
            Assert.That(o.Ouvrir, Is.EqualTo(Jeu.UI.Tiroir.Oeuf));
        }

        [Test]
        public void Tout_creuse_la_pierre()
        {
            var etat = Avec(Constantes.NOMBRE_DE_PALIERS, "vairon");
            Assume.That(Economie.ToutEstCreuse(etat), Is.True);
            Assert.That(Objectifs.Choisir(etat, false).Genre, Is.EqualTo(GenreDObjectif.Pierre));
        }

        [Test]
        public void Choisir_ne_touche_pas_a_la_partie()
        {
            var etat = Avec(3, "vairon");
            var avant = etat.Cycle.ManaCourant;
            _ = Objectifs.Choisir(etat, false);
            Assert.That(etat.Cycle.ManaCourant.Eq(avant), Is.True);
        }
    }
}
