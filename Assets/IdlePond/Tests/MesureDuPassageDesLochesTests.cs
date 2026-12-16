using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// #190, étape 4d — le prix du passage des loches (fiche N-4, candidate), mesuré
    /// (2026-12-16). Une MESURE, pas une garde : `Explicit`, elle ne tourne qu'à la demande et
    /// écrit `Logs/mesures/passage-des-loches.md`.
    ///
    /// La cavité n'existe pas dans le noyau : la mesure l'émule. Elle devient achetable quand les
    /// loches ont été accueillies une fois et que le creux 3 est ouvert dans la vie ; son prix,
    /// `facteur × CoutBaseDuPalier(5)`, est retiré du mana une fois par vie, sans aucun effet en
    /// retour (fiche N-4 : ni production, ni remise). Ce qu'on mesure est donc ce qu'elle COÛTE :
    /// le retard sur la percée du Gour et sur la fin de la vie, contre une partie qui ne l'achète
    /// pas. Rien du registre, des constantes ni des références ne bouge.
    /// </summary>
    [Explicit("mesure, à la demande")]
    public class MesureDuPassageDesLochesTests
    {
        const int CYCLES = 3;
        const long GRAINE = 7;
        const int CREUX_DES_LOCHES = 3;
        const int CREUX_D_ANCRAGE = 5;
        const double PART_OPPORTUNISTE = 0.1;

        static readonly double[] FACTEURS = { 0.5, 1, 2 };
        static readonly Assise NOUE = Assises.ParId("noue");
        static int FinDeLaNoue => NOUE.IndexPremierPalier + NOUE.NombreDePaliers;

        enum Facon { Jamais, DesQuePayable, Opportuniste, Epargne }

        static string F(double x, int d = 1) => x.ToString("F" + d, CultureInfo.InvariantCulture);
        static string M(double secondes) => F(secondes / 60);

        sealed class Vie
        {
            public int Index;
            public double? Decouverte;
            public double? Achat;
            public double? Gour;
            public double Duree;
        }

        static bool Decouverte(EtatJeu etat) =>
            etat.Cycle.PaliersOuverts > CREUX_DES_LOCHES
            && (etat.Permanent.TribusAccueillies ?? Array.Empty<string>()).Contains("loche");

        static List<Vie> Jouer(Facon facon, double facteur)
        {
            // Une réserve d'une vie ne passe pas à la suivante : la renaissance vide la mare.
            var vieDeLaReserve = -1;
            var prix = Economie.CoutBaseDuPalier(CREUX_D_ANCRAGE).Mul(facteur);
            var achetee = new HashSet<int>();
            // `Epargne` : le joueur met de côté tout ce qui arrive après la découverte, jusqu'au prix.
            // La réserve ne dépasse jamais la contenance : au-delà, la mare déborde, comme en jeu.
            var reserve = new Decimal(0);
            var vies = new List<Vie>();
            Vie vie = null;
            EtatJeu dernier = null;

            EtatJeu Acheteur(EtatJeu etat)
            {
                var index = etat.Permanent.NombreDeRenaissances;
                if (facon == Facon.Jamais || achetee.Contains(index) || !Decouverte(etat)) return etat;
                if (facon == Facon.Epargne)
                {
                    if (vieDeLaReserve != index) { vieDeLaReserve = index; reserve = new Decimal(0); }
                    var contenance = Economie.Contenance(etat);
                    if (prix.Gt(contenance)) return etat;
                    var total = reserve.Add(etat.Cycle.ManaCourant);
                    if (total.Gt(contenance)) total = contenance;
                    if (total.Gte(prix))
                    {
                        achetee.Add(index);
                        reserve = new Decimal(0);
                        if (vie != null && vie.Index == index) vie.Achat = etat.Cycle.DureeSecondes;
                        return etat with { Cycle = etat.Cycle with { ManaCourant = total.Sub(prix) } };
                    }
                    if (etat.Cycle.ManaCourant.Lte(new Decimal(0))) return etat;
                    reserve = total;
                    return etat with { Cycle = etat.Cycle with { ManaCourant = new Decimal(0) } };
                }
                var plafond = facon == Facon.Opportuniste ? etat.Cycle.ManaCourant.Mul(PART_OPPORTUNISTE) : etat.Cycle.ManaCourant;
                if (prix.Gt(plafond)) return etat;
                achetee.Add(index);
                if (vie != null && vie.Index == index) vie.Achat = etat.Cycle.DureeSecondes;
                return etat with { Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(prix) } };
            }

            void Observer(EtatJeu e)
            {
                var index = e.Permanent.NombreDeRenaissances;
                if (vie == null || vie.Index != index)
                {
                    if (vie != null && dernier != null) vie.Duree = dernier.Cycle.DureeSecondes;
                    vie = new Vie { Index = index };
                    vies.Add(vie);
                }
                if (vie.Decouverte == null && Decouverte(e)) vie.Decouverte = e.Cycle.DureeSecondes;
                if (vie.Gour == null && e.Cycle.PaliersOuverts > FinDeLaNoue) vie.Gour = e.Cycle.DureeSecondes;
                dernier = e;
            }

            var politique = POLITIQUE_PAR_DEFAUT with
            {
                PartDuManaPourAmenager = 1,
                EpargnerPourAmenager = true,
                AcheterUnBonusSelon = facon == Facon.Jamais ? null : Acheteur,
            };
            var resultat = Simuler(CYCLES, politique, GRAINE, Observer);
            Assert.That(resultat.CycleNonConvergent, Is.Null, $"{facon} ×{facteur} : une vie ne converge pas");
            return vies.Where(v => v.Index < CYCLES).ToList();
        }

        [Test]
        public void Mesurer()
        {
            var texte = new StringBuilder();
            var prixDeBase = Economie.CoutBaseDuPalier(CREUX_D_ANCRAGE).ToNumber();
            texte.AppendLine("# Le passage des loches (N-4), mesuré — #190, étape 4d").AppendLine()
                .AppendLine($"Simulateur de référence, graine {GRAINE}, {CYCLES} vies, refuge aménagé dès sa proposition. " +
                            $"Prix = facteur × CoutBaseDuPalier({CREUX_D_ANCRAGE}) = facteur × {F(prixDeBase)} mana, une fois par vie, sans effet en retour.").AppendLine()
                .AppendLine("Temps en minutes depuis le début de la vie. « Retard » : écart à la partie qui n'achète jamais.").AppendLine()
                .AppendLine("| Façon | Facteur | Prix | Vie | Découverte | Achat | Attente après découverte | Gour | Retard au Gour | Durée de la vie | Retard en fin de vie |")
                .AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");

            var temoin = Jouer(Facon.Jamais, 0);
            void Ligne(string nom, double facteur, IReadOnlyList<Vie> vies)
            {
                foreach (var v in vies)
                {
                    var t = temoin.FirstOrDefault(x => x.Index == v.Index);
                    string Ecart(double? a, double? b) => a is double x && b is double y ? M(x - y) : "—";
                    string Ou(double? x) => x is double s ? M(s) : "—";
                    texte.AppendLine($"| {nom} | {(facteur > 0 ? "×" + F(facteur) : "—")} | {(facteur > 0 ? F(prixDeBase * facteur, 0) : "—")} | {v.Index + 1} | " +
                                     $"{Ou(v.Decouverte)} | {Ou(v.Achat)} | {Ecart(v.Achat, v.Decouverte)} | {Ou(v.Gour)} | {Ecart(v.Gour, t?.Gour)} | " +
                                     $"{M(v.Duree)} | {(t != null ? M(v.Duree - t.Duree) : "—")} |");
                }
            }

            Ligne("jamais (témoin)", 0, temoin);
            foreach (var (facon, nom) in new[] { (Facon.Epargne, "épargne dès la découverte"), (Facon.DesQuePayable, "dès que payable"), (Facon.Opportuniste, "opportuniste (≤ 10 % du mana)") })
                foreach (var facteur in FACTEURS)
                    Ligne(nom, facteur, Jouer(facon, facteur));

            var dossier = Path.GetFullPath(Path.Combine("Logs", "mesures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "passage-des-loches.md"), texte.ToString());
            TestContext.Out.WriteLine(texte.ToString());
            Assert.Pass("Logs/mesures/passage-des-loches.md");
        }
    }
}
