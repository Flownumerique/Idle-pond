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
    public sealed record JoueurDuRoyaume(bool Batit = true, bool Repartit = true, double HeuresPourRembourser = 1.5, double HeuresMax = 60);

    /// <summary>
    /// IdlePond — un joueur autour de la pierre (phase 4, 2026-12-28), sur le vrai noyau. À chaque changement
    /// du royaume il choisit la meilleure répartition ; chaque minute, il monte les tribus qui se remboursent
    /// vite et dédie le reste. Pour la MESURE, pas pour le jeu.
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
                var nom = string.Join("", Royaume.Peuples(e).Select(a => Royaume.TacheTenue(e, a).ToString()[0]));
                tenues[nom] = tenues.TryGetValue(nom, out var n) ? n + 1 : 1;
                // Il monte les tribus tant qu'un niveau se rembourse assez vite, et dédie le reste.
                e = Reducteur.Dedier(Investir(Reducteur.Tick(e, 60), joueur.HeuresPourRembourser * 3600));
                if (e.Permanent.Offrandes == franchis) continue;
                paliers.Add(new PalierDuRoyaume(e.TempsJeuSecondes - debutDuPalier, tenues.OrderByDescending(p => p.Value).First().Key));
                debutDuPalier = e.TempsJeuSecondes;
                tenues.Clear();
            }
            return new PartieDuRoyaume(e, Royaume.Acheve(e), paliers);
        }

        /// Accueillir ou monter la tribu qui se rembourse le plus vite, tant que c'est en moins de `delai` secondes.
        static EtatJeu Investir(EtatJeu e, double delai)
        {
            while (true)
            {
                var production = Economie.ProductionTotaleParSeconde(e);
                EtatJeu mieux = null; var plusCourt = delai;
                foreach (var espece in Especes.Toutes)
                {
                    var paye = Reducteur.Ameliorer(Reducteur.Debloquer(e, espece.Id), espece.Id);
                    if (ReferenceEquals(paye, e)) continue;
                    var gain = Economie.ProductionTotaleParSeconde(paye).Sub(production);
                    if (!gain.Gt(0)) continue;
                    var temps = e.Cycle.ManaCourant.Sub(paye.Cycle.ManaCourant).Div(gain).ToNumber();
                    if (temps < plusCourt) { plusCourt = temps; mieux = paye; }
                }
                if (mieux == null) return e;
                e = mieux;
            }
        }

        /// La meilleure des répartitions : le mana capté et purifié, et ce qu'on bâtit, qui sert plus longtemps.
        static EtatJeu Repartir(EtatJeu e, bool batit)
        {
            var valeurDuChantier = batit && Royaume.Chantier(e) != null ? 2.0 : 0;
            double Valeur(EtatJeu x) => Royaume.Part(x, Tache.Capter) + Royaume.Part(x, Tache.Purifier) + valeurDuChantier * Royaume.Part(x, Tache.Batir);
            // Chacun à son don d'abord ; puis, tant que cela gagne, on change la tâche de deux peuples à la fois.
            var lieux = Royaume.Peuples(e);
            var mieux = lieux.Aggregate(e, (x, l) => Royaume.Confier(x, l, RegistreDesOuvrages.DonDuPeuple(l)));
            var valeur = Valeur(mieux);
            for (var change = true; change;)
            {
                change = false;
                foreach (var a in lieux) foreach (var b in lieux) foreach (var ta in TACHES) foreach (var tb in TACHES)
                {
                    var essai = Royaume.Confier(Royaume.Confier(mieux, a, ta), b, tb);
                    var v = Valeur(essai);
                    if (v > valeur + 1e-9) { valeur = v; mieux = essai; change = true; }
                }
            }
            return mieux;
        }
    }
}
