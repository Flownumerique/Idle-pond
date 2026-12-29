using System.Collections.Generic;
using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Le récit dans l'état (2026-12-01, BACKEND lot 3) : des chapitres relus en fin de pas,
    /// consignés dans l'état permanent, sauvegardés, et sans effet sur l'économie.
    public class RecitTests
    {
        static EtatJeu Depart() => Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);

        [Test, Description("le registre : des identifiants uniques, des actes de I à IX, un texte et un titre d'acte chacun")]
        public void Chaque_chapitre_a_son_texte_et_son_acte()
        {
            Assert.That(Chapitres.Tous.Select(c => c.Id), Is.Unique);
            foreach (var c in Chapitres.Tous)
            {
                Assert.That(c.Acte, Is.InRange(1, 9), c.Id);
                Assert.That(Textes.TEXTES_DES_CHAPITRES.ContainsKey(c.Id), Is.True, c.Id);
                Assert.That(Textes.TITRES_DES_ACTES.ContainsKey(c.Acte), Is.True, c.Id);
            }
            Assert.That(Chapitres.Tous.Select(c => c.Acte), Is.Ordered, "le registre suit l'arc");
            Assert.That(Enumerable.Range(1, 9).All(a => Chapitres.Tous.Any(c => c.Acte == a)), Is.True, "chaque acte a son chapitre");
        }

        [Test, Description("un chapitre ne repose que sur un seuil qui ne redescend pas")]
        public void Les_declencheurs_ne_redescendent_pas()
        {
            var permis = new[] { QuoiDeclencheur.Renaissances, QuoiDeclencheur.ProfondeurMax,
                QuoiDeclencheur.EspecesDebloquees, QuoiDeclencheur.NiveauxCumules, QuoiDeclencheur.Offrandes,
                // Le refuge (2026-12-09, D8) : un aménagement réalisé ne se défait pas.
                QuoiDeclencheur.AmenagementsRealises,
                // Les cinq eaux (2026-12-29) : une rencontre et un accueil sont pour toujours.
                QuoiDeclencheur.EauRencontree, QuoiDeclencheur.EauAccueillie, QuoiDeclencheur.EauxALaPierre };
            foreach (var c in Chapitres.Tous) Assert.That(permis, Does.Contain(c.Declencheur.Quoi), c.Id);
        }

        [Test, Description("le premier chapitre s'ouvre au premier pas, les autres attendent leur seuil")]
        public void Le_premier_chapitre_s_ouvre_au_premier_pas()
        {
            var etat = Depart();
            Assert.That(etat.Permanent.Chapitres, Is.Empty);
            var apres = Reducteur.Tick(etat, 0.1);
            Assert.That(apres.Permanent.Chapitres.Keys, Is.EqualTo(new[] { "chapitre-la-premiere-heure" }));
            Assert.That(apres.Permanent.Chapitres["chapitre-la-premiere-heure"].ObtenuAuCycle, Is.EqualTo(0));
            Assert.That(Recit.Verifier(apres), Is.SameAs(apres), "rien de neuf : le même état");
        }

        [Test, Description("une renaissance ouvre « Rentrer » ; la table suit l'ordre du registre")]
        public void Une_renaissance_ouvre_rentrer()
        {
            var etat = Reducteur.Tick(Depart(), 0.1);
            etat = etat with { Permanent = etat.Permanent with { NombreDeRenaissances = 1, ProfondeurMaxAtteinte = 6 } };
            var apres = Recit.Verifier(etat);
            Assert.That(apres.Permanent.Chapitres.Keys, Is.EqualTo(new[]
            {
                "chapitre-la-premiere-heure", "chapitre-la-pente", "chapitre-elargir", "chapitre-rentrer",
            }));
            Assert.That(apres.Permanent.Chapitres["chapitre-rentrer"].ObtenuAuCycle, Is.EqualTo(1));
        }

        [Test, Description("le récit ne touche à rien d'autre que sa table")]
        public void Le_recit_ne_touche_pas_l_economie()
        {
            var etat = Reducteur.Tick(Depart(), 0.1);
            var sans = etat with { Permanent = etat.Permanent with { Chapitres = new Dictionary<string, EntreeDeSucces>() } };
            var rendu = Recit.Verifier(sans);
            Assert.That(rendu with { Permanent = rendu.Permanent with { Chapitres = sans.Permanent.Chapitres } }, Is.EqualTo(sans));
        }

        [Test, Description("les chapitres font l'aller-retour de la save ; une save d'avant le récit n'en a aucun")]
        public void Les_chapitres_font_l_aller_retour()
        {
            var etat = Reducteur.Tick(Depart(), 0.1);
            etat = Recit.Verifier(etat with { Permanent = etat.Permanent with { NombreDeRenaissances = 2 } });
            var relu = Persistance.Deserialiser(Persistance.Serialiser(etat), Depart());
            Assert.That(relu.Permanent.Chapitres, Is.EqualTo(etat.Permanent.Chapitres));

            var save = Persistance.Serialiser(etat);
            ((Newtonsoft.Json.Linq.JObject)save.Contenu["permanent"]).Remove("chapitres");
            Assert.That(Persistance.Deserialiser(save, Depart()).Permanent.Chapitres, Is.Empty);
        }

        [Test, Description("un acte s'écrit en chiffres romains")]
        public void Les_actes_en_romain()
        {
            Assert.That(Format.Romain(1), Is.EqualTo("I"));
            Assert.That(Format.Romain(3), Is.EqualTo("III"));
            Assert.That(Format.Romain(9), Is.EqualTo("IX"));
        }
    }
}
