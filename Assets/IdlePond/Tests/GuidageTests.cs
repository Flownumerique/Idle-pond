using System.Collections.Generic;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// Le guidage des premiers gestes (ticket #21) : l'étape se lit dans l'état, sans mémoire.
    public class GuidageTests
    {
        static EtatJeu Neuve() => Reducteur.EtatInitial(1);

        static EtatJeu AvecLeVairon(EtatJeu e) => e with
        {
            Cycle = e.Cycle with { Especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, 1) } },
        };

        [Test, Description("une partie neuve n'a rien à montrer : l'onde du toucher suffit")]
        public void Une_partie_neuve_n_a_pas_d_indication()
        {
            Assert.That(Guidage.Lire(Neuve()), Is.EqualTo(EtapeDuGuidage.Aucune));
            Assert.That(Guidage.Lire(null), Is.EqualTo(EtapeDuGuidage.Aucune));
        }

        [Test, Description("le premier compagnon accueilli : on observe ce qu'il apporte")]
        public void Le_premier_compagnon_fait_observer()
        {
            var e = AvecLeVairon(Neuve());
            e = e with { Cycle = e.Cycle with { ManaCourant = Decimal.Zero } };
            Assert.That(Guidage.Lire(e), Is.EqualTo(EtapeDuGuidage.Observer));
            Assert.That(Guidage.PremierCompagnon(e), Is.EqualTo("vairon"));
        }

        [Test, Description("creuser payable : la pente vers le fond ; puis plus rien après la première descente")]
        public void Creuser_payable_montre_la_pente_jusqu_a_la_premiere_descente()
        {
            var e = AvecLeVairon(Neuve());
            var cout = Economie.CoutDeDescente(e, e.Cycle.PaliersOuverts);
            e = e with
            {
                Cycle = e.Cycle with { ManaCourant = cout },
                Permanent = e.Permanent with { ContenanceMana = cout.Mul(10) },
            };
            Assert.That(Guidage.Lire(e), Is.EqualTo(EtapeDuGuidage.Creuser));

            var creuse = Reducteur.Creuser(e);
            Assert.That(creuse.Cycle.PaliersOuverts, Is.EqualTo(2));
            Assert.That(Guidage.Lire(creuse), Is.EqualTo(EtapeDuGuidage.Aucune), "une fois descendu, on ne guide plus");

            var renee = e with { Permanent = e.Permanent with { NombreDeRenaissances = 1 } };
            Assert.That(Guidage.Lire(renee), Is.EqualTo(EtapeDuGuidage.Aucune), "après une renaissance, le joueur sait");
        }

        [Test, Description("la pente glisse vers le fond de la bande de l'alevin ; l'apport part du compagnon")]
        public void Les_gerbes_du_guidage_partent_au_bon_endroit()
        {
            var pente = Guidage.GerbeDe(EtapeDuGuidage.Creuser, 3.0, new Pixel(225, -40), null, 1);
            Assert.That(pente.Genre, Is.EqualTo(GenreDeGerbe.Pente));
            Assert.That(pente.Origine.X, Is.EqualTo(225));
            foreach (var p in Gerbes.Points(pente, 3.0 + Gerbes.DureeDe(GenreDeGerbe.Pente) * 0.95))
                Assert.That(p.Y, Is.GreaterThanOrEqualTo(-Gabarits.HAUTEUR_DE_BANDE), "elle reste dans la bande");

            var apport = Guidage.GerbeDe(EtapeDuGuidage.Observer, 3.0, new Pixel(225, -40), new Pixel(90, -30), 1);
            Assert.That(apport.Genre, Is.EqualTo(GenreDeGerbe.Apport));
            Assert.That(apport.Origine, Is.EqualTo(new Pixel(90, -30)));
            Assert.That(Guidage.GerbeDe(EtapeDuGuidage.Observer, 3.0, null, null, 1), Is.Null);
        }
    }
}
