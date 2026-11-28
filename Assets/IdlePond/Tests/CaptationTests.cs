using System;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le détail de captation (§8.2, GDD §14.3) et l'invariant qu'il protège :
    /// « aucun effet chiffré flottant, un nœud cible toujours un TermeDeFormule
    /// nommé » (§7.5 règle 3).
    ///
    /// `MultiplicateurDeProfondeur` multipliait la production sans être nommé dans
    /// le registre depuis une tâche antérieure, et aucun test ne l'avait remarqué.
    /// La tâche 9 ferme ce trou en même temps qu'elle ajoute un troisième
    /// multiplicateur global — la densité — à la production (finding 3,
    /// RESULTATS.md) : c'est l'occasion de verrouiller que production et registre
    /// ne peuvent plus diverger en silence.
    /// </summary>
    public class CaptationTests
    {
        /* ─── la production totale ne double-compte aucun multiplicateur global ─── */

        [Test, Description("somme des productions par espèce, plus l'ambiant, égale le total")]
        public void Somme_des_productions_par_espece_plus_l_ambiant_egale_le_total()
        {
            // État non trivial : plusieurs paliers ouverts, plusieurs espèces à des
            // niveaux différents, des densités inégales — un état plat ne prouverait
            // rien, tous les multiplicateurs y valant 1. Le héros a grandi : l'ambiant ne
            // doit pas porter son niveau.
            var etat = EtatDeTravail.Creer();
            etat = etat with { Cycle = etat.Cycle with { NiveauDuHeros = 4 } };

            // Le terme de l'ambiant vient du détail PUBLIÉ, pas d'une valeur refabriquée
            // ici : une copie à la main de `DEBIT_AMBIANT` et des multiplicateurs
            // globaux est exactement ce qui avait laissé la densité de côté (revue de
            // qualité de la tâche 9) sans que ce test s'en aperçoive. En passant par
            // `DetailDeLAmbiant` et par `MultiplicateursGlobaux` — la même fonction que
            // `ProductionTotaleParSeconde` utilise —, un multiplicateur global ajouté
            // demain sans y être répercuté fait diverger ce test, pas seulement la
            // production réelle.
            var ligneAmbiante = Economie.DetailDeLAmbiant(etat).FirstOrDefault(ligne => ligne.Terme == TermeDeFormule.DebitAmbiant);
            if (ligneAmbiante == null) throw new InvalidOperationException("le détail publié ne porte plus debit_ambiant");
            var termeDuHeros = new Decimal(ligneAmbiante.Valeur).Mul(Economie.MultiplicateursGlobaux(etat));

            var sommeDesEspeces = Especes.Toutes.Aggregate(
                new Decimal(0),
                (somme, espece) => somme.Add(Economie.ProductionDeLEspece(etat, espece)));

            Comparateur.ComparerATolerance(sommeDesEspeces.Add(termeDuHeros), Economie.ProductionTotaleParSeconde(etat));
        }

        /* ─── aucun multiplicateur global ne flotte hors du registre (§7.5 règle 3) ─── */

        [Test, Description("le produit des termes nommés du détail de captation égale la production réelle")]
        public void Le_produit_des_termes_nommes_du_detail_de_captation_egale_la_production_reelle()
        {
            // Un test qui se contenterait de LISTER les termes d'aujourd'hui ne dirait
            // rien d'un cinquième multiplicateur ajouté en silence demain : la liste
            // contiendrait toujours les mêmes noms. Celui-ci recalcule la production à
            // partir du SEUL détail publié — le produit de ses lignes — et le compare à
            // la vraie fonction de production : tout multiplicateur ajouté à
            // `ProductionDeLEspece` sans ligne correspondante ici fait diverger les
            // deux, quel que soit le nom qu'il porterait.
            var etat = EtatDeTravail.Creer();
            var especesOuvertes = Especes.Toutes.Where(e => e.Palier < etat.Cycle.PaliersOuverts).ToList();
            Assert.That(especesOuvertes.Count, Is.GreaterThan(0));

            foreach (var espece in especesOuvertes)
            {
                var produit = Economie.DetailDeCaptation(etat, espece).Aggregate(
                    new Decimal(1),
                    (acc, ligne) => acc.Mul(ligne.Valeur));
                Comparateur.ComparerATolerance(produit, Economie.ProductionDeLEspece(etat, espece));
            }
        }

        [Test, Description("avec des reliques tenues, le produit des lignes égale encore la production")]
        public void Le_produit_des_lignes_egale_la_production_avec_des_reliques_tenues()
        {
            var sans = EtatDeTravail.Creer();
            var etat = sans with { Cycle = sans.Cycle with { Reliques = new[] { "relique-noue-1", "relique-noue-2", "relique-gour-1", "relique-gour-exploit" } } };
            foreach (var espece in Especes.Toutes.Where(e => e.Palier < etat.Cycle.PaliersOuverts))
            {
                var detail = Economie.DetailDeCaptation(etat, espece);
                var produit = detail.Aggregate(new Decimal(1), (acc, ligne) => acc.Mul(ligne.Valeur));
                Comparateur.ComparerATolerance(produit, Economie.ProductionDeLEspece(etat, espece));
                var ligneDeReliques = detail.Single(l => l.Terme == TermeDeFormule.MultiplicateurDeReliques);
                Assert.AreEqual(Economie.MultiplicateurDesReliques(etat, espece), ligneDeReliques.Valeur, 1e-12, espece.Id);
            }
        }

        [Test, Description("une tribu en voyage : le produit des lignes égale encore la production, zéro")]
        public void Le_produit_des_lignes_egale_la_production_d_une_tribu_en_voyage()
        {
            var etat = Reducteur.PartirEnExpedition(EtatDeTravail.AvecExpeditions(EtatDeTravail.Creer()), "epinoche", Assises.Toutes[1].Id);
            Assert.That(etat.Cycle.Expedition, Is.Not.Null);
            var epinoche = Especes.ParId("epinoche");
            var detail = Economie.DetailDeCaptation(etat, epinoche);
            var produit = detail.Aggregate(new Decimal(1), (acc, ligne) => acc.Mul(ligne.Valeur));
            Assert.That(Economie.ProductionDeLEspece(etat, epinoche).ToNumber(), Is.EqualTo(0));
            Assert.That(produit.ToNumber(), Is.EqualTo(0));
            var ligne = detail.Single(l => l.Terme == TermeDeFormule.EnExpedition);
            Assert.That(ligne.Source.Quoi, Is.EqualTo(QuoiSource.Expedition));
            Assert.That(IdlePond.Jeu.UI.Format.SourceDuTerme(ligne.Source), Is.EqualTo(Textes.Ecran.EN_VOYAGE_NE_CAPTE_RIEN));
            // Les autres tribus, restées là, n'ont pas cette ligne.
            foreach (var espece in Especes.Toutes.Where(e => e.Id != "epinoche"))
                Assert.That(Economie.DetailDeCaptation(etat, espece).Any(l => l.Terme == TermeDeFormule.EnExpedition), Is.False, espece.Id);
        }

        [Test, Description("l'échelle de production est neutre : le détail de captation n'a pas de ligne pour elle")]
        public void L_echelle_de_production_est_neutre_tant_que_le_detail_ne_la_montre_pas()
        {
            // `ECHELLE_DE_PRODUCTION` multiplie toute la production (`MultiplicateursGlobaux`)
            // mais n'a pas de ligne dans `DetailDeCaptation` ni dans `DetailDuToucher` : le test
            // du produit, plus haut, ne passe que parce qu'elle vaut 1. Le jour où elle bouge,
            // ce test tombe d'abord : ajouter alors un terme, sa ligne dans les deux détails et
            // son texte, puis seulement changer la valeur.
            Assert.That(Constantes.ECHELLE_DE_PRODUCTION, Is.EqualTo(1),
                "ajouter la ligne de l'échelle aux détails de captation et du toucher avant de la changer");
        }
    }
}
