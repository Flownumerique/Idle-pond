using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Simulateur
{
    /// Ce qu'un palier a demandé : le temps qu'il a pris, et la répartition la plus longtemps tenue.
    public sealed record PalierDuRoyaume(double Secondes, string Repartition);

    public sealed record PartieDuRoyaume(EtatJeu Etat, bool Finie, IReadOnlyList<PalierDuRoyaume> Paliers)
    {
        public double Heures => Paliers.Sum(p => p.Secondes) / 3600;
    }

    /// `Batit` : il élève les ouvrages. `Repartit` : il confie les tâches au mieux ; sinon tous captent et il dédie.
    public sealed record JoueurDuRoyaume(bool Batit = true, bool Repartit = true, double PartPourLesTribus = 0.5, double HeuresMax = 60);

    /// <summary>
    /// IdlePond — un joueur autour de la pierre (phase 4, 2026-12-28), sur le vrai noyau. À chaque changement
    /// du royaume il choisit la meilleure répartition, dépense une part de son mana en niveaux et dédie le
    /// reste. Pour la MESURE, pas pour le jeu.
    /// </summary>
    public static class RoyaumeSimule
    {
        static readonly Tache[] TACHES = { Tache.Capter, Tache.Batir, Tache.Veiller, Tache.Purifier };

        public static PartieDuRoyaume Jouer(EtatJeu depart, JoueurDuRoyaume joueur)
        {
            var e = depart;
            var debut = e.TempsJeuSecondes;
            var paliers = new List<PalierDuRoyaume>();
            var tenues = new Dictionary<string, int>();
            var debutDuPalier = debut;
            var signature = "";
            while (!Royaume.Acheve(e) && e.TempsJeuSecondes - debut < joueur.HeuresMax * 3600)
            {
                var franchis = e.Permanent.Offrandes;
                var cle = franchis + "|" + Royaume.Lire(e).Ouvrages.Count + "|" + Royaume.Peuples(e).Count;
                if (joueur.Repartit && cle != signature) { signature = cle; e = Repartir(e, joueur.Batit); }
                var nom = string.Join("", Assises.Toutes.Select(a => Royaume.TacheTenue(e, a.Id).ToString()[0]));
                tenues[nom] = tenues.TryGetValue(nom, out var n) ? n + 1 : 1;
                // Il épargne une part de ce qu'il capte pour des niveaux, et dédie le reste.
                e = Simulateur.AcheterAuMieux(e);
                var epargne = e.Cycle.ManaCourant;
                var suivant = Reducteur.Tick(e, 60);
                var gagne = Decimal.Max(Decimal.Zero, suivant.Cycle.ManaCourant.Sub(epargne)).Mul(1 - joueur.PartPourLesTribus);
                var garde = suivant.Cycle.ManaCourant.Sub(gagne);
                e = Verser(Reducteur.Dedier(Verser(suivant, garde.Neg())), garde);
                if (e.Permanent.Offrandes == franchis) continue;
                paliers.Add(new PalierDuRoyaume(e.TempsJeuSecondes - debutDuPalier, tenues.OrderByDescending(p => p.Value).First().Key));
                debutDuPalier = e.TempsJeuSecondes;
                tenues.Clear();
            }
            return new PartieDuRoyaume(e, Royaume.Acheve(e), paliers);
        }

        static EtatJeu Verser(EtatJeu e, Decimal mana) => e with { Cycle = e.Cycle with { ManaCourant = e.Cycle.ManaCourant.Add(mana) } };

        /// La meilleure des répartitions : le mana capté et purifié, et ce qu'on bâtit, qui sert plus longtemps.
        static EtatJeu Repartir(EtatJeu e, bool batit)
        {
            var lieux = Royaume.Peuples(e).Select(a => a.Id).ToList();
            var valeurDuChantier = batit && Royaume.Chantier(e) != null ? 2.0 : 0;
            var mieux = e; var valeur = -1.0;
            for (var code = 0; code < (int)Math.Pow(TACHES.Length, lieux.Count); code++)
            {
                var essai = e; var reste = code;
                foreach (var lieu in lieux) { essai = Royaume.Confier(essai, lieu, TACHES[reste % TACHES.Length]); reste /= TACHES.Length; }
                var v = Royaume.Part(essai, Tache.Capter) + Royaume.Part(essai, Tache.Purifier) + valeurDuChantier * Royaume.Part(essai, Tache.Batir);
                if (v > valeur + 1e-9) { valeur = v; mieux = essai; }
            }
            return mieux;
        }
    }
}
