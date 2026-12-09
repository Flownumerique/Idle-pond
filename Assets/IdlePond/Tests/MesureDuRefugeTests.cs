using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// Que coûte le refuge, et que change-t-il ? (spec du premier refuge permanent, 5.3, D3.) Son
    /// prix provisoire — `FACTEUR_DE_PRIX_DU_REFUGE × CoutBaseDuPalier(CREUX_D_ANCRAGE_DU_REFUGE)` —
    /// est une graine que rien n'a mesurée. Une MESURE, pas une garde : `Explicit`, elle ne tourne
    /// qu'à la demande et écrit ses tableaux dans `Logs/mesures/refuge.md`. Elle ne change aucune
    /// constante : le facteur balayé passe par la politique (`FacteurDePrixDAmenagement`).
    ///
    /// Pour chaque facteur, un joueur qui met de côté pour le bâtir dès qu'il est proposé
    /// (`EpargnerPourAmenager`) ; et, au facteur du registre, celui qui ne l'achète que si le mana
    /// d'un relevé le paie déjà (la règle de la spec, sans épargne). La partie sans refuge est la
    /// politique par défaut, celle que la parité fige.
    ///
    /// Critères proposés à l'auteur (spec 5.3, 4) : payé dans la vie de la découverte ou la
    /// suivante, sans bloquer plus de ~10 % d'une vie ; le creux suivant pas retardé de plus du
    /// temps d'un creux ; un effet de quelques % sur les vies suivantes.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDuRefugeTests
    {
        const int CYCLES = 10;
        const long GRAINE = 7;

        static readonly (string Nom, double? Facteur, bool Amenage, bool Epargne)[] POLITIQUES =
        {
            ("sans refuge (actuelle)", null, false, false),
            ("facteur 0,1, épargne", 0.1, true, true),
            ("facteur 0,2, épargne", 0.2, true, true),
            ("facteur 0,25, épargne", 0.25, true, true),
            ("facteur 0,3, épargne", 0.3, true, true),
            ("facteur 0,4, épargne", 0.4, true, true),
            ("facteur 0,5, épargne", 0.5, true, true),
            ("facteur 1, épargne", 1, true, true),
            ("facteur 2, épargne", 2, true, true),
            ("facteur 5, épargne", 5, true, true),
            ("facteur 1, sans épargne", 1, true, false),
        };

        static string H(double secondes) => (secondes / 3600).ToString("F2", CultureInfo.InvariantCulture);
        static string P(double part) => (part * 100).ToString("F0", CultureInfo.InvariantCulture) + " %";

        [Test]
        public void Mesurer_le_prix_et_l_effet_du_refuge()
        {
            var refuge = Amenagements.ParId(Amenagements.REFUGE);
            var texte = new StringBuilder();
            texte.AppendLine($"# Le refuge — {CYCLES} cycles, graine {GRAINE}, {Assises.PALIERS_LIVRES} creux livrés");
            texte.AppendLine();
            texte.AppendLine($"Prix provisoire du registre : {Refuges.Prix(refuge)} mana " +
                             $"(facteur {Constantes.FACTEUR_DE_PRIX_DU_REFUGE.ToString(CultureInfo.InvariantCulture)} × coût de base du creux {Constantes.CREUX_D_ANCRAGE_DU_REFUGE}).");
            texte.AppendLine();

            var moments = new StringBuilder();
            moments.AppendLine("## Découverte et paiement");
            moments.AppendLine();
            moments.AppendLine("| Politique | Prix | Vie de la découverte | Mana à la découverte | Production à la découverte (/s) | Coût du creux suivant | Vie de la réalisation | Délai de paiement (h) | Part de la vie | Du paiement au creux suivant (h) |");
            moments.AppendLine("|---|---|---|---|---|---|---|---|---|---|");

            var vies = new StringBuilder();
            vies.AppendLine("## Les vies");
            vies.AppendLine();
            vies.AppendLine("| Politique | Vie | Refuge réalisé | Durée (h) | Creux ouverts en fin de vie | Retour au Gour (h de vie) | Pic (/s) | Souffle gagné |");
            vies.AppendLine("|---|---|---|---|---|---|---|---|");

            var premierDuGour = Assises.ParId("gour").IndexPremierPalier;

            foreach (var (nom, facteur, amenage, epargne) in POLITIQUES)
            {
                var politique = POLITIQUE_PAR_DEFAUT with
                {
                    PartDuManaPourAmenager = amenage ? 1 : 0,
                    EpargnerPourAmenager = epargne,
                    FacteurDePrixDAmenagement = facteur,
                };
                var prix = Refuges.Prix(AmenagementSelon(refuge, politique));

                // Les moments, relevés une fois chacun.
                int? vieDecouverte = null, vieRealisation = null;
                double tempsDecouverte = 0, tempsRealisation = 0, dureeDeVieALaRealisation = 0;
                Decimal manaDecouverte = Decimal.Zero, productionDecouverte = Decimal.Zero, coutSuivant = Decimal.Zero;
                int creuxALaRealisation = -1;
                double? jusquAuCreuxSuivant = null;
                // Par vie : quand le Gour est atteint (durée de la vie), et si le refuge tenait.
                var retourAuGour = new Dictionary<int, double>();
                var refugeDansLaVie = new Dictionary<int, bool>();

                void Observer(EtatJeu etat)
                {
                    var vie = etat.Permanent.NombreDeRenaissances;
                    if (vieDecouverte == null && Refuges.EstDecouvert(etat, refuge.Id))
                    {
                        vieDecouverte = vie;
                        tempsDecouverte = etat.TempsJeuSecondes;
                        manaDecouverte = etat.Cycle.ManaCourant;
                        productionDecouverte = Economie.ProductionTotaleParSeconde(etat);
                        coutSuivant = Economie.ToutEstCreuse(etat) ? Decimal.Zero : Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts);
                    }
                    if (vieRealisation == null && Refuges.EstRealise(etat, refuge.Id))
                    {
                        vieRealisation = vie;
                        tempsRealisation = etat.TempsJeuSecondes;
                        dureeDeVieALaRealisation = etat.Cycle.DureeSecondes;
                        creuxALaRealisation = etat.Cycle.PaliersOuverts;
                    }
                    if (vieRealisation == vie && jusquAuCreuxSuivant == null && etat.Cycle.PaliersOuverts > creuxALaRealisation)
                        jusquAuCreuxSuivant = etat.TempsJeuSecondes - tempsRealisation;
                    refugeDansLaVie[vie] = refugeDansLaVie.TryGetValue(vie, out var deja) && deja || Refuges.EstRealise(etat, refuge.Id);
                    if (etat.Cycle.PaliersOuverts > premierDuGour && !retourAuGour.ContainsKey(vie))
                        retourAuGour[vie] = etat.Cycle.DureeSecondes;
                }

                var resultat = Simuler(CYCLES, politique, GRAINE, Observer, Assises.PALIERS_LIVRES);

                string delai = "—", part = "—", suivant = "—";
                if (vieRealisation != null && vieDecouverte != null)
                {
                    delai = H(tempsRealisation - tempsDecouverte);
                    var vieDuPaiement = vieRealisation.Value < resultat.Cycles.Count ? resultat.Cycles[vieRealisation.Value].DureeEcouleeSecondes : 0;
                    // La part de la vie de la réalisation que l'attente a prise (bornée à la vie même).
                    var attenteDansLaVie = System.Math.Min(tempsRealisation - tempsDecouverte, dureeDeVieALaRealisation);
                    part = vieDuPaiement > 0 ? P(attenteDansLaVie / vieDuPaiement) : "—";
                    suivant = jusquAuCreuxSuivant.HasValue ? H(jusquAuCreuxSuivant.Value) : "aucun";
                }
                moments.AppendLine(
                    $"| {nom} | {(amenage ? prix.ToString() : "—")} | {(vieDecouverte.HasValue ? (vieDecouverte + 1).ToString() : "—")} | " +
                    $"{(vieDecouverte.HasValue ? manaDecouverte.ToString() : "—")} | {(vieDecouverte.HasValue ? productionDecouverte.ToString() : "—")} | " +
                    $"{(vieDecouverte.HasValue ? coutSuivant.ToString() : "—")} | {(vieRealisation.HasValue ? (vieRealisation + 1).ToString() : "jamais")} | " +
                    $"{delai} | {part} | {suivant} |");

                for (var i = 0; i < resultat.Cycles.Count; i += 1)
                {
                    var cycle = resultat.Cycles[i];
                    vies.AppendLine(
                        $"| {nom} | {i + 1} | {(refugeDansLaVie.TryGetValue(i, out var r) && r ? "oui" : "non")} | {H(cycle.DureeEcouleeSecondes)} | {cycle.PaliersOuverts} | " +
                        $"{(retourAuGour.TryGetValue(i, out var gour) ? H(gour) : "—")} | {cycle.ProductionPicParSeconde} | {cycle.SouffleGagne} |");
                }
                vies.AppendLine(
                    $"| {nom} | **total** | | {H(resultat.SecondesActives)} actives, {H(resultat.SecondesEcoulees)} écoulées | | | | |");
            }

            texte.Append(moments).AppendLine().Append(vies);
            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "refuge.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
            Assert.Pass(texte.ToString());
        }
    }
}
