using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;
using Ecran = IdlePond.Jeu.UI.AmeliorationsDeRenaissance;

namespace IdlePond.Tests
{
    /// <summary>
    /// L'œuf (ticket #58) : les améliorations rangées par ce qu'elles touchent au noyau, et
    /// l'effet réel d'un rang de plus, lu sur une copie — la partie n'est jamais touchée.
    /// </summary>
    public class PagesDeLOeufTests
    {
        static EtatJeu Productif()
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes) { [Especes.Toutes[0].Id] = new EtatEspece(true, 5) };
            return e with { Cycle = e.Cycle with { Especes = especes } };
        }

        static EtatJeu AuRang(EtatJeu etat, string id, int rang) =>
            etat with { Permanent = etat.Permanent with { AmeliorationsDeRenaissance = new Dictionary<string, int> { [id] = rang } } };

        [Test]
        public void Chaque_amelioration_est_dans_un_groupe_et_un_seul()
        {
            var rangees = Ecran.Groupes().SelectMany(g => g.Membres).Select(a => a.Id).ToList();
            Assert.That(rangees, Is.Unique);
            // Capacité éteinte (2026-12-21) : celle du séjour sort de la boutique.
            Assert.That(rangees, Is.EquivalentTo(AmeliorationsDeRenaissance.Toutes
                .Where(a => Constantes.CONTENANCE_ACTIVE || a.Portee != PorteeDAmelioration.Sejour).Select(a => a.Id)));
            Assert.That(Ecran.Groupes().All(g => g.Membres.Count > 0), Is.True, "pas de groupe vide");
        }

        [Test]
        public void L_effet_se_lit_sans_toucher_a_la_partie()
        {
            var etat = Productif();
            var souffle = etat.Permanent.Souffle;
            var globale = AmeliorationsDeRenaissance.ParId(AmeliorationsDeRenaissance.GLOBALE_ID);
            var texte = Ecran.Effet(etat, globale);
            Assert.That(texte, Is.Not.Null.And.Contain("»").And.Contain("/ s"));
            Assert.That(etat.Permanent.Souffle.Eq(souffle), Is.True);
            Assert.That(Economie.RangDAmelioration(etat, globale.Id), Is.EqualTo(0));
        }

        [Test]
        public void Le_toucher_et_les_reliques_disent_avant_et_apres()
        {
            var etat = Reducteur.EtatInitial(1);
            var toucher = AmeliorationsDeRenaissance.ParId(AmeliorationsDeRenaissance.TOUCHER_ID);
            Assert.That(Ecran.Effet(etat, toucher), Does.Contain("par toucher"));
            var reliques = AmeliorationsDeRenaissance.ParId(AmeliorationsDeRenaissance.RELIQUES_ID);
            Assert.That(Ecran.Effet(etat, reliques), Does.EndWith("0 » 1"));
            var avantDernier = AuRang(etat, reliques.Id, Constantes.RANG_MAX_DE_L_AMELIORATION_DES_RELIQUES - 1);
            Assert.That(Ecran.Effet(avantDernier, reliques), Does.EndWith("» toutes"));
        }

        [Test]
        public void Au_maximum_rien_n_est_annonce_et_une_lointaine_reste_anonyme()
        {
            var etat = Reducteur.EtatInitial(1);
            var toucher = AmeliorationsDeRenaissance.ParId(AmeliorationsDeRenaissance.TOUCHER_ID);
            Assert.That(Ecran.Effet(AuRang(etat, toucher.Id, Constantes.RANG_MAX_DE_L_AMELIORATION_DU_TOUCHER), toucher), Is.Null);
            // Revue 2026-12-09 : une espèce pas encore accueillie dit son effet de fond exact,
            // le multiplicateur du noyau, sans jamais la nommer.
            var lointaine = Especes.Toutes.Last();
            var effet = Ecran.Effet(etat, AmeliorationsDeRenaissance.CibleeDe(lointaine.Id));
            Assert.That(effet, Does.StartWith("×1 »"));
            Assert.That(effet, Does.Not.Contain(IdlePond.Jeu.UI.Format.NomDeLEspece(lointaine.Id)));
        }
    }
}
