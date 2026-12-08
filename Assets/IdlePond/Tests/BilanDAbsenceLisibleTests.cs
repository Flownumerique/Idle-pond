using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le bilan d'absence (revue #66, §5) : quand le plafond a coupé l'absence, la carte le dit
    /// en avant, pas dans le détail replié ; et un lien mène à la Bibliothèque seulement s'il y
    /// a de quoi y lire.
    /// </summary>
    public class BilanDAbsenceLisibleTests
    {
        static RapportDeRetour Rapport(double absentes, double creditees, string[] succes = null) =>
            new RapportDeRetour(absentes, creditees, new Decimal(100), Decimal.Zero, false, false, false,
                succes ?? new string[0], PlafondSecondes: creditees);

        static bool Montre(VisualElement e) => e.style.display != DisplayStyle.None;

        [Test, Description("une absence plafonnée se dit hors du détail")]
        public void Le_plafond_se_dit_en_avant()
        {
            var racine = new VisualElement();
            var retour = new Retour(racine, () => { }, () => { });
            retour.Afficher(new AbsenceCreditee(3600), Rapport(10 * 3600, 3600));
            var plafonne = racine.Q<Label>("retour-plafonne");
            Assert.That(Montre(plafonne), Is.True);
            Assert.That(racine.Q("retour-detail").Contains(plafonne), Is.False);
        }

        [Test, Description("le lien vers la Bibliothèque n'apparaît qu'avec un succès ou une relique")]
        public void Le_lien_vers_la_bibliotheque_suit_ce_qui_s_est_passe()
        {
            var racine = new VisualElement();
            var retour = new Retour(racine, () => { }, () => { });
            retour.Afficher(new AbsenceCreditee(600), Rapport(600, 600));
            Assert.That(Montre(racine.Q("retour-bibliotheque")), Is.False);

            retour.Afficher(new AbsenceCreditee(600), Rapport(600, 600, new[] { "un-succes" }));
            Assert.That(Montre(racine.Q("retour-bibliotheque")), Is.True);
        }
    }
}
