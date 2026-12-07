using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Les aperçus d'achat (ticket #19, 2026-12-07) : ce qu'une descente ou un cran ferait, calculé
    /// par le réducteur même de l'achat, sur une copie de l'état. Consulter ne dépense rien.
    /// </summary>
    public class ApercusTests
    {
        static EtatJeu Surface(double mana)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { ["vairon"] = new EtatEspece(true, 2) };
            return e with
            {
                Cycle = e.Cycle with { Especes = especes, ManaCourant = new Decimal(mana) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e9) },
            };
        }

        static string S(Decimal d) => d.ToString();

        [Test, Description("la descente : destination, prix, débit après calculé par Creuser")]
        public void La_descente_se_previsualise_avec_le_reducteur_de_l_achat()
        {
            var etat = Surface(1e6);
            var apercu = Apercus.DeLaDescente(etat);
            Assert.That(apercu, Is.Not.Null);
            Assert.That(apercu.Apres, Is.EqualTo(etat.Cycle.PaliersOuverts), "le creux qui s'ouvre");
            Assert.That(Format.Profondeur(apercu.Apres), Is.EqualTo(Format.Profondeur(etat.Cycle.PaliersOuverts)));
            Assert.That(S(apercu.Cout), Is.EqualTo(S(Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts))));
            Assert.That(S(apercu.DebitAvant), Is.EqualTo(S(Economie.ProductionTotaleParSeconde(etat))));
            Assert.That(S(apercu.DebitApres), Is.EqualTo(S(Economie.ProductionTotaleParSeconde(Reducteur.Creuser(etat)))));
            Assert.That(apercu.Manque.Gt(0), Is.False);
        }

        [Test, Description("le mana manque : le prix, ce qu'il manque, et l'après quand même")]
        public void Sans_le_mana_l_apercu_dit_ce_qu_il_manque()
        {
            var etat = Surface(10);
            var apercu = Apercus.DeLaDescente(etat);
            var cout = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts);
            Assert.That(cout.Gt(10), Is.True, "la fixture : la descente coûte plus que 10");
            Assert.That(S(apercu.Manque), Is.EqualTo(S(cout.Sub(new Decimal(10)))));
            var paye = etat with { Cycle = etat.Cycle with { ManaCourant = cout } };
            Assert.That(S(apercu.DebitApres), Is.EqualTo(S(Economie.ProductionTotaleParSeconde(Reducteur.Creuser(paye)))));
        }

        [Test, Description("consulter ne dépense rien")]
        public void Consulter_ne_depense_rien()
        {
            var etat = Surface(10);
            var mana = S(etat.Cycle.ManaCourant);
            Apercus.DeLaDescente(etat);
            Apercus.DeLEspece(etat, Especes.Toutes.First(e => e.Id == "vairon"), parLot: false);
            Apercus.DeLEspece(etat, Especes.Toutes.First(e => e.Id == "vairon"), parLot: true);
            Assert.That(S(etat.Cycle.ManaCourant), Is.EqualTo(mana));
            Assert.That(etat.Cycle.Especes["vairon"].Niveau, Is.EqualTo(2));
        }

        [Test, Description("un cran : le niveau atteint et le débit après, comme Ameliorer")]
        public void Un_cran_se_previsualise_comme_Ameliorer()
        {
            var etat = Surface(1e6);
            var vairon = Especes.Toutes.First(e => e.Id == "vairon");
            var apercu = Apercus.DeLEspece(etat, vairon, parLot: false);
            Assert.That(apercu.Avant, Is.EqualTo(2));
            Assert.That(apercu.Apres, Is.EqualTo(3));
            Assert.That(S(apercu.Cout), Is.EqualTo(S(Economie.CoutDeNiveau(etat, vairon, 2))));
            Assert.That(S(apercu.DebitApres), Is.EqualTo(S(Economie.ProductionTotaleParSeconde(Reducteur.Ameliorer(etat, "vairon")))));
        }

        [Test, Description("le lot jusqu'au seuil franchit le multiplicateur : l'aperçu aussi")]
        public void Le_lot_franchit_le_multiplicateur_comme_l_achat()
        {
            var etat = Surface(1e9);
            var vairon = Especes.Toutes.First(e => e.Id == "vairon");
            var apercu = Apercus.DeLEspece(etat, vairon, parLot: true);
            var achete = Reducteur.AmeliorerJusquAuSeuil(etat, "vairon");
            Assert.That(apercu.Apres, Is.EqualTo(achete.Cycle.Especes["vairon"].Niveau));
            Assert.That(apercu.Apres, Is.EqualTo(Economie.ProchainSeuilDeNiveau(2)), "jusqu'au seuil");
            Assert.That(S(apercu.Cout), Is.EqualTo(S(etat.Cycle.ManaCourant.Sub(achete.Cycle.ManaCourant))));
            Assert.That(S(apercu.DebitApres), Is.EqualTo(S(Economie.ProductionTotaleParSeconde(achete))));
        }

        [Test, Description("une espèce à convaincre : de 0 à 1, au prix du déblocage")]
        public void Convaincre_se_previsualise()
        {
            var e = Reducteur.EtatInitial(1);
            var etat = e with { Cycle = e.Cycle with { ManaCourant = new Decimal(1e6) }, Permanent = e.Permanent with { ContenanceMana = new Decimal(1e9) } };
            var vairon = Especes.Toutes.First(x => x.Id == "vairon");
            Assume.That(etat.Cycle.Especes.TryGetValue("vairon", out var v) && v.Debloquee, Is.False);
            var apercu = Apercus.DeLEspece(etat, vairon, parLot: false);
            Assert.That(apercu.Avant, Is.EqualTo(0));
            Assert.That(apercu.Apres, Is.EqualTo(1));
            Assert.That(S(apercu.Cout), Is.EqualTo(S(Economie.CoutDeDeblocage(etat, vairon))));
            Assert.That(S(apercu.DebitApres), Is.EqualTo(S(Economie.ProductionTotaleParSeconde(Reducteur.Debloquer(etat, "vairon")))));
        }

        [Test, Description("une annonce à la fois : la narrative d'abord, dans l'ordre d'arrivée ; sinon la dernière")]
        public void Une_annonce_a_la_fois()
        {
            string Texte(string id) => id;
            var chapitre = Partie.ANNONCE_DE_CHAPITRE + "chapitre-la-pente";
            var lieu = Partie.ANNONCE_DE_LIEU + "gour";
            Assert.That(Annonces.LaSuivante(new[] { "succes-a", chapitre, "succes-b", lieu }, Texte), Is.EqualTo(chapitre));
            Assert.That(Annonces.LaSuivante(new[] { "succes-a", "succes-b" }, Texte), Is.EqualTo("succes-b"));
            Assert.That(Annonces.LaSuivante(new string[0], Texte), Is.Null);
            Assert.That(Annonces.EstNarrative(chapitre), Is.True);
            Assert.That(Annonces.EstNarrative("succes-a"), Is.False);
        }
    }
}
