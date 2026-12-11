using System.Collections.Generic;
using IdlePond.Jeu.Scene;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Tests
{
    /// #30 : l'aperçu, dans la Noue, du prochain rang d'une de ses améliorations.
    public class ApercuDansLeLieuTests
    {
        static EtatJeu AvecRangs(int vase, int herbier = 0, int racines = 0, int eauCalme = 0)
        {
            var e = Reducteur.EtatInitial(1);
            var bonus = new Dictionary<string, int>
            {
                [NoueElargie.VASE] = vase, [NoueElargie.HERBIER] = herbier,
                [NoueElargie.RACINES] = racines, [NoueElargie.EAU_CALME] = eauCalme,
            };
            return e with { Cycle = e.Cycle with { Bonus = bonus } };
        }

        static string Apercu(EtatJeu etat, string id) => ListeDeBonus.ApercuDansLeLieu(etat, RegistreDesBonus.ParId(id));

        [Test, Description("chaque amélioration de la Noue dit ce qu'elle ajoute au lieu")]
        public void Chaque_amelioration_dit_ce_qu_elle_ajoute()
        {
            var neuf = AvecRangs(0);
            Assert.That(Apercu(neuf, NoueElargie.VASE), Does.StartWith(E.DANS_LA_NOUE_VASE));
            Assert.That(Apercu(neuf, NoueElargie.HERBIER), Does.StartWith(E.DANS_LA_NOUE_HERBIER));
            Assert.That(Apercu(neuf, NoueElargie.RACINES), Does.StartWith(E.DANS_LA_NOUE_RACINES));
            Assert.That(Apercu(neuf, NoueElargie.EAU_CALME), Does.StartWith(E.DANS_LA_NOUE_EAU_CALME));
        }

        [Test, Description("le rang qui franchit un pas dit comment la Noue s'élargit ; sinon, combien il en reste")]
        public void Le_franchissement_d_un_pas_se_dit()
        {
            Assert.That(Apercu(AvecRangs(0), NoueElargie.VASE), Does.EndWith(Textes.Ecran.AVANT_D_ELARGIR.Replace("{0}", "2")), "0 → 1 : encore 2 avant 3");
            Assert.That(Apercu(AvecRangs(1), NoueElargie.VASE), Does.EndWith(E.AVANT_D_ELARGIR_UN));
            Assert.That(Apercu(AvecRangs(2), NoueElargie.VASE), Does.EndWith(E.LA_NOUE_S_ELARGIT[0]), "2 → 3 : premier pas");
            Assert.That(Apercu(AvecRangs(3, 4), NoueElargie.HERBIER), Does.EndWith(E.LA_NOUE_S_ELARGIT[1]), "7 → 8 : deuxième pas");
            Assert.That(Apercu(AvecRangs(5, 5, 2), NoueElargie.RACINES), Does.EndWith(E.LA_NOUE_S_ELARGIT[2]), "12 → 13 : troisième pas");
            Assert.That(Apercu(AvecRangs(5, 5, 3), NoueElargie.EAU_CALME), Is.EqualTo(E.DANS_LA_NOUE_EAU_CALME), "épanouie : plus d'élargissement à annoncer");
        }

        [Test, Description("au maximum, ou hors de la Noue, rien")]
        public void Au_maximum_ou_ailleurs_rien()
        {
            var vase = RegistreDesBonus.ParId(NoueElargie.VASE);
            Assert.That(Apercu(AvecRangs(vase.RangMax), NoueElargie.VASE), Is.Null);
            foreach (var bonus in RegistreDesBonus.Tous)
                if (bonus.Assise != NoueElargie.LIEU)
                    Assert.That(ListeDeBonus.ApercuDansLeLieu(AvecRangs(0), bonus), Is.Null, bonus.Id);
        }
    }
}
