using System;
using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// La fin (spec du 2026-12-02, BACKEND lot 5) : la pierre au fond de tout, les offrandes qui
    /// font avancer les actes VII à IX, le relais qui ouvre le dialogue. Aucun effet sur l'économie.
    public class FinTests
    {
        static EtatJeu Depart() => Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);

        /// Tout est creusé dans cette vie ; de quoi payer l'offrande si demandé (`pleine`), la moitié sinon.
        static EtatJeu AuFond(bool pleine, int offrandes = 0)
        {
            var e = Depart();
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = Constantes.NOMBRE_DE_PALIERS },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = Constantes.NOMBRE_DE_PALIERS, Offrandes = offrandes },
            };
            var prix = Pierre.Prix(e);
            return e with { Cycle = e.Cycle with { ManaCourant = pleine ? prix : prix.Mul(0.5) } };
        }

        [Test, Description("la pierre n'est atteinte que quand tout est creusé dans cette vie")]
        public void La_pierre_n_est_atteinte_que_tout_creuse()
        {
            Assert.That(Pierre.Atteinte(Depart()), Is.False);
            Assert.That(Pierre.Atteinte(AuFond(pleine: false)), Is.True);
        }

        [Test, Description("sans capacité (2026-12-22) : l'offrande coûte le palier sous le fond, un cran de plus à chaque fois")]
        public void L_offrande_coute_le_palier_sous_le_fond()
        {
            Assert.That(Pierre.Prix(AuFond(false)).ToNumber(), Is.EqualTo(Economie.CoutBaseDuPalier(Constantes.NOMBRE_DE_PALIERS).ToNumber()).Within(1e-9).Percent);
            // Revue finale (I3) : ×1,5 par offrande, pas la pente des creux (×4,5 rendait la 8e hors d'atteinte).
            Assert.That(Pierre.Prix(AuFond(false, 3)).ToNumber(), Is.EqualTo(Economie.CoutBaseDuPalier(Constantes.NOMBRE_DE_PALIERS).ToNumber() * System.Math.Pow(1.5, 3)).Within(1e-9).Percent);
        }

        [Test, Description("sans capacité (2026-12-22) : l'offrande ne prend que son prix")]
        public void L_offrande_ne_prend_que_son_prix()
        {
            var e = AuFond(pleine: true);
            var prix = Pierre.Prix(e);
            e = e with { Cycle = e.Cycle with { ManaCourant = prix.Mul(3) } };
            var apres = Reducteur.Dedier(e);
            Assert.That(apres.Cycle.ManaCourant.ToNumber(), Is.EqualTo(prix.Mul(2).ToNumber()).Within(1e-9).Percent);
            Assert.That(apres.Permanent.Offrandes, Is.EqualTo(1));
        }

        [Test, Description("une offrande demande son prix, le prend, et se compte")]
        public void Dedier_demande_son_prix()
        {
            var amoitie = AuFond(pleine: false);
            Assert.That(Pierre.PeutDedier(amoitie), Is.False);
            Assert.That(Reducteur.Dedier(amoitie), Is.SameAs(amoitie), "sans le prix : rien");
            Assert.That(Reducteur.Dedier(Depart()), Is.SameAs(Depart()).Or.Property("Permanent").Property("Offrandes").EqualTo(0));

            var pleine = AuFond(pleine: true);
            Assert.That(Pierre.PeutDedier(pleine), Is.True);
            var apres = Reducteur.Dedier(pleine);
            Assert.That(apres.Cycle.ManaCourant.ToNumber(), Is.EqualTo(0));
            Assert.That(apres.Permanent.Offrandes, Is.EqualTo(1));
        }

        [Test, Description("loin de la pierre, dédier ne fait rien")]
        public void Loin_de_la_pierre_dedier_ne_fait_rien()
        {
            var e = Depart();
            e = e with { Cycle = e.Cycle with { ManaCourant = Pierre.Prix(e).Mul(10) } };
            Assert.That(Reducteur.Dedier(e), Is.SameAs(e));
        }

        [Test, Description("une offrande ne touche ni la production ni le Souffle, et survit à la renaissance")]
        public void Une_offrande_ne_touche_pas_l_economie()
        {
            var pleine = AuFond(pleine: true);
            var apres = Reducteur.Dedier(pleine);
            Assert.That(Economie.ProductionTotaleParSeconde(apres).ToNumber(),
                Is.EqualTo(Economie.ProductionTotaleParSeconde(pleine).ToNumber()));
            Assert.That(apres.Permanent.Souffle.ToNumber(), Is.EqualTo(pleine.Permanent.Souffle.ToNumber()));
            Assert.That(apres.Permanent.ContenanceMana.ToNumber(), Is.EqualTo(pleine.Permanent.ContenanceMana.ToNumber()));
            Assert.That(Renaissance.Renaitre(apres).Permanent.Offrandes, Is.EqualTo(1));
        }

        [Test, Description("le relais : la voix passe au dialogue au nombre d'offrandes du relais, pas avant")]
        public void Le_relais_ouvre_le_dialogue()
        {
            Assert.That(Voix.PalierDe(AuFond(false, Constantes.OFFRANDES_POUR_LE_RELAIS - 1)), Is.Not.EqualTo(PalierDeVoix.Dialogue));
            Assert.That(Voix.PalierDe(AuFond(false, Constantes.OFFRANDES_POUR_LE_RELAIS)), Is.EqualTo(PalierDeVoix.Dialogue));
        }

        [Test, Description("les offrandes ouvrent les actes VII à IX ; la dernière est « Franchir »")]
        public void Les_offrandes_ouvrent_la_fin()
        {
            var franchir = Chapitres.ParId(Chapitres.FRANCHIR);
            Assert.That(franchir, Is.Not.Null);
            Assert.That(franchir.Acte, Is.EqualTo(9));
            Assert.That(Chapitres.Tous.Last().Id, Is.EqualTo(Chapitres.FRANCHIR));

            var avant = Recit.Verifier(AuFond(false, (int)franchir.Declencheur.Seuil - 1));
            Assert.That(Recit.EstOuvert(avant, Chapitres.FRANCHIR), Is.False);
            Assert.That(Recit.EstOuvert(avant, "chapitre-la-source"), Is.True, "la pierre trouvée, à la profondeur 62");
            var fin = Recit.Verifier(AuFond(false, (int)franchir.Declencheur.Seuil));
            Assert.That(Recit.EstOuvert(fin, Chapitres.FRANCHIR), Is.True);
        }

        [Test, Description("une offrande s'annonce à l'habillage, au journal et au son : OffrandeFaite")]
        public void Une_offrande_fait_un_evenement()
        {
            var pleine = AuFond(pleine: true);
            var evenements = Evenements.Entre(pleine, Reducteur.Dedier(pleine), false);
            Assert.That(evenements.Select(e => e.Genre), Does.Contain(GenreDEvenement.OffrandeFaite));
        }

        [Test, Description("les offrandes se sauvegardent ; une save d'avant la pierre se lit à zéro")]
        public void Les_offrandes_se_sauvegardent()
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-fin-" + Guid.NewGuid().ToString("N"));
            try
            {
                var horloge = new HorlogeFigee(1_790_000_000_000L);
                new Partie(horloge, AuFond(false, 3)).Sauvegarder(dossier);
                Assert.That(Persistance.Charger(dossier, horloge).Etat.Permanent.Offrandes, Is.EqualTo(3));

                var chemin = Persistance.CheminDeLaSauvegarde(dossier);
                var json = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(chemin));
                var retirees = json.Descendants().OfType<Newtonsoft.Json.Linq.JProperty>().Where(p => p.Name == "offrandes").ToList();
                Assert.That(retirees.Count, Is.EqualTo(1), "la save écrit les offrandes");
                foreach (var propriete in retirees) propriete.Remove();
                File.WriteAllText(chemin, json.ToString());
                Assert.That(Persistance.Charger(dossier, horloge).Etat.Permanent.Offrandes, Is.EqualTo(0));
            }
            finally { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); }
        }

        [Test, Description("la partie dédie, et le dit aux abonnés : OffrandeFaite")]
        public void La_partie_dedie_et_le_dit()
        {
            var partie = new Partie(new HorlogeFigee(1_790_000_000_000L), AuFond(pleine: true));
            System.Collections.Generic.IReadOnlyList<EvenementDeJeu> recus = null;
            partie.EvenementsDeJeu += e => recus = e;
            partie.Dedier();
            Assert.That(partie.Etat.Permanent.Offrandes, Is.EqualTo(1));
            Assert.That(recus?.Select(e => e.Genre), Does.Contain(GenreDEvenement.OffrandeFaite));
        }

        [Test, Description("le compte des offrandes s'écrit au singulier puis au pluriel")]
        public void Le_compte_des_offrandes_s_ecrit()
        {
            Assert.That(IdlePond.Jeu.UI.Format.Offrandes(1), Is.EqualTo("1 offrande"));
            Assert.That(IdlePond.Jeu.UI.Format.Offrandes(8), Is.EqualTo("8 offrandes"));
        }

        [Test, Description("ce que le jeu ne dit jamais : aucun chapitre avant l'acte VII ne nomme la pierre")]
        public void Avant_l_acte_VII_la_pierre_n_est_pas_nommee()
        {
            foreach (var c in Chapitres.Tous.Where(c => c.Acte < 7))
            {
                var (titre, texte) = Textes.DuChapitre(c.Id);
                Assert.That((titre + " " + texte).ToLowerInvariant(), Does.Not.Contain("pierre"), c.Id);
            }
        }
    }
}
