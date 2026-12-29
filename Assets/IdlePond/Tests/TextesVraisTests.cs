using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Ce qui est écrit est ce qui se passe (« Trois segments de jeu », §8, 2026-12-27) : un texte
    /// qui chiffre un effet donne le chiffre du registre, et un geste n'a qu'un nom à l'écran.
    /// </summary>
    public class TextesVraisTests
    {
        static string Nombre(double valeur) =>
            Math.Round(valeur, 1).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');

        [Test, Description("un nœud qui baisse un prix écrit sa vraie baisse, pas le total de la branche")]
        public void Un_noeud_de_cout_dit_sa_vraie_baisse()
        {
            foreach (var n in NoeudsTechnique.Tous)
            {
                if (n.Branche == BrancheTechnique.Construction) continue; // muette, jamais montrée
                if (n.Effet.Nature != NatureDEffet.Chiffre || !(n.Effet.Facteur < 1)) continue;
                Assert.That(Textes.DuNoeud(n.Id).Effet, Does.Contain($" {Nombre((1 - n.Effet.Facteur) * 100)}\u00A0%"), n.Id);
            }
        }

        [Test, Description("les nœuds d'héritage et l'élan disent leur valeur")]
        public void Les_autres_noeuds_chiffres_disent_leur_valeur()
        {
            foreach (var id in new[] { "renaissance-heure", "renaissance-ce-qui-reste", "renaissance-coquille" })
                Assert.That(Textes.DuNoeud(id).Effet, Does.Contain("×" + Nombre(NoeudsTechnique.Tous.Single(n => n.Id == id).Effet.Facteur) + "."), id);
            var elan = NoeudsTechnique.Tous.Single(n => n.Id == "amelioration-elan");
            Assert.That(Textes.DuNoeud(elan.Id).Effet, Does.Contain("niveau " + Nombre(elan.Effet.Facteur)));
        }

        [Test, Description("la boucle des reliques : savoirs, habitudes, corail et règles de reliques disent la vraie valeur")]
        public void La_boucle_des_reliques_dit_ses_vraies_valeurs()
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true });
            e = BoucleDesReliques.Avec(e, BoucleDesReliques.Acquis(e));
            foreach (var s in RegistreDesSavoirs.Tous)
            {
                if (s.Tribu == null) continue;
                var su = BoucleDesReliques.Avec(e, BoucleDesReliques.Acquis(e) with { Savoirs = new[] { s.Id } });
                var force = s.Stade == 3 ? BoucleDesReliques.ForceDuStade(su, Especes.ParId(s.Tribu)) : BoucleDesReliques.ForceDuSavoir(su);
                Assert.That(TextesDeLaBoucle.EffetDuSavoir(s), Does.Contain("×" + Nombre(force)), s.Id);
            }
            var places = 1;
            foreach (var n in RegistreDuCorail.Tous.Where(n => n.Effet == EffetDeCorail.UneGardeDePlus))
                Assert.That(TextesDeLaBoucle.EffetDuNoeudDeCorail(n), Does.Contain($" {++places} "), n.Id);
            // Ces trois habitudes ne montent plus la production dans la boucle : leur texte ne promet aucun facteur.
            foreach (var id in new[] { "renaissance-heure", "renaissance-ce-qui-reste", "renaissance-coquille" })
                Assert.That(TextesDeLaBoucle.EffetDeLHabitude(id), Is.Not.Null.And.Not.Contains("×"), id);
            foreach (var c in RegistreDesFouilles.Toutes.Where(c => c.Regle != RegleDeRelique.Aucune))
                Assert.That(TextesDeLaBoucle.RegleDeLaRelique(c.Regle), Is.Not.Null.And.Not.Empty, c.Relique);
        }

        [Test, Description("les améliorations de Souffle disent la part que l'économie applique")]
        public void Les_ameliorations_de_Souffle_disent_leur_part()
        {
            Assert.That(Textes.AMELIORATION_GLOBALE.Effet, Does.Contain($" {Nombre(Constantes.AMELIORATION_GLOBALE_PAR_RANG * 100)}\u00A0%"));
            Assert.That(Textes.AMELIORATION_CIBLEE.Effet, Does.Contain("×" + Nombre(1 + Constantes.AMELIORATION_CIBLEE_PAR_RANG)));
        }

        [Test, Description("le centième niveau dit ce qu'il laisse pour toujours")]
        public void Le_centieme_niveau_dit_son_vrai_gain()
        {
            foreach (var espece in Especes.Toutes)
                Assert.That(Textes.DuSucces($"seuil-{espece.Id}-100").Rapport,
                    Does.Contain($" {Nombre(Constantes.BONUS_GLOBAL_A_CENT_INDIVIDUS * 100)}\u00A0% de plus, pour toujours"), espece.Id);
        }

        [Test, Description("un seul verbe dans l'interface : accueillir")]
        public void Un_seul_verbe_pour_accueillir()
        {
            var autres = new Regex(@"\b(re)?(ralli|convain)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            var fautes = typeof(Textes.Ecran).GetFields()
                .Where(f => f.FieldType == typeof(string))
                .Where(f => autres.IsMatch((string)f.GetValue(null) ?? ""))
                .Select(f => f.Name).ToList();
            Assert.That(fautes, Is.Empty);
        }
    }
}
