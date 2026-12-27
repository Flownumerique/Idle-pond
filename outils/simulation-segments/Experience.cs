using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Simulateur;

namespace IdlePond
{
    /// Une expérience par processus : les champs statiques sont lus par la copie du noyau.
    public static class Experience
    {
        // ── Ce que la copie du noyau lit ──
        public static double Force = 1;
        public static double Memoire = 1.4;
        static readonly HashSet<string> enFouille = new();
        static bool murOuvert = true;
        public static bool Fouille(string lieu) => !demiMana && enFouille.Contains(lieu);
        public static bool RocheOuverte(int creux) => murOuvert || creux < DEBUT_AVEN;

        static readonly int DEBUT_AVEN = Assises.ParId("aven").IndexPremierPalier;
        static readonly int FIN_FOSSE = Assises.ParId("faille").IndexPremierPalier;
        static readonly string[] LIEUX = { "noue", "gour", "aven", "fosse" };
        static bool demiMana;

        // ── Les réglages [P] ──
        static readonly Dictionary<string, double> R = new()
        {
            ["fouille"] = 1, ["mur"] = 1, ["memoire"] = 1.2, ["corail"] = 1,
            ["eveil"] = 0.5,          // ce qu'une relique de force gagne par vie où elle est gardée
            ["garder"] = 1,         // 1 : garde les plus fortes ; 0 : brise tout
            ["force1"] = 2, ["force2"] = 1, ["force3"] = 2.5,
            ["travail"] = 720000,   // niveaux × secondes, cavité 1 de la Noue
            ["travail2"] = 2, ["travail3"] = 4, ["parLieu"] = 1.5,
            ["reprise"] = 2,        // une cavité connue se refouille tant de fois plus vite
            ["perte"] = 0.15,       // il fouille un lieu qui donne au plus cette part de son mana
            ["part"] = 0.2,         // part du mana investie dans le lieu fouillé
            ["vies"] = 60, ["detail"] = 0, ["expeditions"] = 0, ["max"] = 60,
        };

        sealed class Cavite
        {
            public string Lieu; public int Rang; public double Travail, Force, Avance; public int Fragments;
            public bool Decouverte, Connue, Brisee; public double PremiereFois = -1; public int Gardee;
            public string Nom => $"{Lieu} {Rang}";
        }

        // Le corail nourri : prix en fragments [P], dans l'ordre où le joueur simulé les prend.
        static readonly (string Id, int Prix)[] CORAIL =
        {
            ("garder2", 4), ("deux-fouilles", 6), ("garder3", 9), ("seules", 12), ("demi-mana", 16),
            ("garder4", 22), ("paires", 30),
        };

        static string F(double x, string f = "0.0") => x.ToString(f, CultureInfo.InvariantCulture);

        static double Vitalite(EtatJeu e, string lieu) =>
            Especes.DeLAssise(lieu).Sum(t => e.Cycle.Especes.TryGetValue(t.Id, out var v) && v.Debloquee ? v.Niveau : 0);

        /// La part du mana que donne ce lieu : ce que le fouiller coûterait. Comptée hors fouille.
        static double PartDuLieu(EtatJeu e, string lieu)
        {
            var avant = enFouille.ToList(); enFouille.Clear();
            var total = Economie.ProductionTotaleParSeconde(e); var duLieu = Noyau.Decimal.Zero;
            foreach (var t in Especes.DeLAssise(lieu)) duLieu = duLieu.Add(Economie.ProductionDeLEspece(e, t));
            foreach (var l in avant) enFouille.Add(l);
            return duLieu.Div(total).ToNumber();
        }

        static EtatJeu Investir(EtatJeu e)
        {
            // Le joueur nourrit le lieu qu'il fouille : le niveau le moins cher, s'il coûte peu.
            Espece choix = null; var prix = Noyau.Decimal.Zero;
            foreach (var lieu in enFouille)
                foreach (var t in Especes.DeLAssise(lieu))
                {
                    if (!e.Cycle.Especes.TryGetValue(t.Id, out var v) || !v.Debloquee) continue;
                    var c = Economie.CoutDeNiveau(e, t, v.Niveau);
                    if (choix == null || c.Lt(prix)) { choix = t; prix = c; }
                }
            if (choix == null || prix.Gt(e.Cycle.ManaCourant.Mul(R["part"]))) return e;
            return Reducteur.Ameliorer(e, choix.Id);
        }

        static void Jouer(string nom)
        {
            Memoire = R["memoire"];
            var fouilleActive = R["fouille"] > 0;
            murOuvert = !(fouilleActive && R["mur"] > 0);
            var cavites = new List<Cavite>();
            if (fouilleActive)
                for (var l = 0; l < LIEUX.Length; l++)
                    for (var r = 1; r <= 3; r++)
                        cavites.Add(new Cavite
                        {
                            Lieu = LIEUX[l], Rang = r, Force = R["force" + r], Fragments = 1 << (r - 1),
                            Travail = R["travail"] * Math.Pow(R["parLieu"], l) * (r == 1 ? 1 : R["travail" + r]),
                        });
            var tenues = new HashSet<Cavite>(); var corail = new HashSet<string>(); var fragments = 0;
            var politique = Simulateur.Simulateur.POLITIQUE_PAR_DEFAUT with
            {
                PartDuManaPourUnBonus = 0.5, PartirEnExpedition = R["expeditions"] > 0,
                AcheterUnBonusSelon = fouilleActive ? Investir : null,
            };
            void Peser()
            {
                Force = 1;
                foreach (var c in tenues) Force *= c.Force > 1 ? c.Force * (1 + R["eveil"] * c.Gardee) : 1;
                if (corail.Contains("paires"))
                    foreach (var g in tenues.GroupBy(c => c.Lieu)) if (g.Count() >= 2) Force *= 1.5;
                demiMana = corail.Contains("demi-mana"); // approché : le lieu fouillé garde tout son mana
            }

            var e = Reducteur.EtatInitial(1);
            var record = 0; var debut = 0.0; var jalons = new List<string>(); var neuf = new List<string>();
            var viesVides = 0; var pireAttente = 0.0; var pireOu = ""; var derniereNouvelle = 0.0; var tempsFouille = 0.0; var tempsReprise = 0.0;
            var lignes = new List<string>(); var durees = new List<double>(); double? fin = null; var maxCreuxVie = 0; var recordAvant = 0; var fouilleVie = 0.0; var repriseVie = 0.0;
            void Nouvelle(string quoi)
            {
                var t = e.TempsJeuSecondes;
                if (t - derniereNouvelle > pireAttente) { pireAttente = t - derniereNouvelle; pireOu = quoi; }
                derniereNouvelle = t; neuf.Add(quoi);
            }
            var prets = new List<Cavite>();
            void Affecter()
            {
                foreach (var c in cavites.Where(c => !c.Decouverte))
                {
                    var ouvert = Vitalite(e, c.Lieu) > 0;
                    c.Decouverte = c.Rang switch
                    {
                        1 => ouvert,
                        2 => ouvert && Especes.DeLAssise(c.Lieu).All(t => e.Cycle.Especes.TryGetValue(t.Id, out var v) && v.Niveau >= 50),
                        _ => ouvert && tenues.Any(t => t.Lieu != c.Lieu),
                    };
                }
                // Un lieu à la fois par cavité ; d'abord ce qui n'a jamais été trouvé, puis les reprises utiles.
                prets.Clear(); var places = corail.Contains("deux-fouilles") ? 2 : 1;
                var pris = 0;
                foreach (var c in cavites.Where(c => c.Decouverte && !tenues.Contains(c) && Vitalite(e, c.Lieu) > 0)
                             .OrderBy(c => c.Connue ? 0 : 1).ThenBy(c => (c.Travail / (c.Connue ? R["reprise"] : 1) - c.Avance) / Vitalite(e, c.Lieu)))
                {
                    if (prets.Any(p => p.Lieu == c.Lieu)) continue;
                    // Commencée, une fouille se termine ; sinon il attend que le lieu devienne mineur.
                    if (!enFouille.Contains(c.Lieu) && !demiMana && PartDuLieu(e, c.Lieu) > R["perte"]) continue;
                    var gratuite = c.Connue && corail.Contains("seules");
                    if (!gratuite && pris >= places) continue;
                    prets.Add(c); if (!gratuite) pris++;
                }
                enFouille.Clear(); foreach (var c in prets) enFouille.Add(c.Lieu);
            }

            for (var vie = 1; vie <= R["vies"] && fin == null; vie++)
            {
                while (true)
                {
                    if (fouilleActive) Affecter();
                    e = Simulateur.Simulateur.DepenserSelonLaPolitique(e, politique);
                    if (politique.PartirEnExpedition && Simulateur.Simulateur.ExpeditionAuMieux(e) is var (a, b)) e = Reducteur.PartirEnExpedition(e, a, b);
                    maxCreuxVie = Math.Max(maxCreuxVie, e.Cycle.PaliersOuverts);
                    if (e.Cycle.PaliersOuverts > record)
                    {
                        var avant = record; record = e.Cycle.PaliersOuverts; Nouvelle($"creux {record}");
                        foreach (var l in Assises.Toutes) if (l.Rang > 1 && avant <= l.IndexPremierPalier && record > l.IndexPremierPalier) jalons.Add($"{l.Id} {F(e.TempsJeuSecondes / 3600)} h (vie {vie})");
                    }
                    if (record >= FIN_FOSSE) { fin = e.TempsJeuSecondes; break; }
                    if (e.TempsJeuSecondes > R["max"] * 3600) break;
                    // Il rentre quand il piétine, sauf si une trouvaille arrive dans le quart d'heure.
                    var bientot = prets.Any(c => (c.Travail / (c.Connue ? R["reprise"] : 1) - c.Avance) / Math.Max(1, Vitalite(e, c.Lieu)) < 900);
                    if (!bientot && Simulateur.Simulateur.DoitRenaitre(e, politique)) break;
                    if (prets.Any(c => !c.Connue)) { tempsFouille += 60; fouilleVie += 60; } else if (prets.Count > 0) { tempsReprise += 60; repriseVie += 60; }
                    e = Reducteur.Tick(e, 60);
                    foreach (var c in prets.ToList())
                    {
                        c.Avance += 60 * Vitalite(e, c.Lieu);
                        if (c.Avance < c.Travail / (c.Connue ? R["reprise"] : 1)) continue;
                        c.Avance = 0; tenues.Add(c);
                        if (!c.Connue) { c.Connue = true; c.PremiereFois = e.TempsJeuSecondes; Nouvelle("relique " + c.Nom); if (c.Lieu == "noue" && c.Rang == 1) murOuvert = true; }
                        Peser();
                    }
                }
                var duree = e.TempsJeuSecondes - debut; durees.Add(duree); if (neuf.Count == 0) viesVides++;
                // Dans l'œuf : garder ou briser, puis nourrir le corail.
                var forceEnFin = Force; var tenuesEnFin = tenues.Count; var gagnes = 0;
                if (fin == null)
                {
                    var places = 1 + corail.Count(c => c.StartsWith("garder"));
                    var gardees = R["garder"] > 0 ? tenues.Where(c => c.Force > 1).OrderByDescending(c => c.Force).ThenByDescending(c => c.Gardee).ThenByDescending(c => c.Travail).Take(places).ToList() : new List<Cavite>();
                    foreach (var c in tenues.Except(gardees)) { gagnes += c.Fragments * (c.Brisee ? 1 : 3); c.Brisee = true; c.Gardee = 0; }
                    foreach (var c in gardees) c.Gardee++;
                    fragments += gagnes; tenues = new HashSet<Cavite>(gardees);
                    foreach (var c in cavites.Where(c => c.Connue)) c.Avance = 0;
                    if (R["corail"] > 0) foreach (var (id, prix) in CORAIL) if (!corail.Contains(id)) { if (fragments < prix) break; fragments -= prix; corail.Add(id); Nouvelle("corail " + id); }
                    Peser(); enFouille.Clear();
                }
                lignes.Add($"| {vie} | {F(duree / 60, "0")} | {recordAvant}→{maxCreuxVie} | {F(fouilleVie / 60, "0")} | {F(repriseVie / 60, "0")} | {tenuesEnFin} | ×{forceEnFin.ToString("G3", CultureInfo.InvariantCulture)} | {gagnes} | {string.Join(", ", neuf.Where(n => !n.StartsWith("creux")))} |");
                neuf.Clear(); recordAvant = record; maxCreuxVie = 0; fouilleVie = repriseVie = 0;
                if (fin != null || e.TempsJeuSecondes > R["max"] * 3600) break;
                e = Simulateur.Simulateur.AcheterAuMieux(Renaissance.Renaitre(e)); debut = e.TempsJeuSecondes;
            }
            durees.Sort();
            Console.WriteLine($"{nom} | {string.Join(" · ", jalons)} | fin de la Fosse {(fin is double x ? F(x / 3600) + " h" : "NON, creux " + record + " à " + F(e.TempsJeuSecondes / 3600) + " h")} | {lignes.Count} vies, médiane {F(durees[durees.Count / 2] / 60, "0")} min, max {F(durees[^1] / 60, "0")} | vides {viesVides} | plus longue attente {F(pireAttente / 60, "0")} min ({pireOu}) | fouilles neuves {F(tempsFouille / 3600)} h, reprises {F(tempsReprise / 3600)} h | force ×{Force.ToString("G3", CultureInfo.InvariantCulture)}, mémoire ×{Densite.Multiplicateur(e).ToString("G3", CultureInfo.InvariantCulture)} | corail {corail.Count}/{CORAIL.Length}");
            if (R["detail"] > 0)
            {
                Console.WriteLine("| Vie | Minutes | Record avant→atteint | Fouille neuve (min) | Reprises (min) | Reliques | Force | Fragments | Nouveautés |\n|---|---|---|---|---|---|---|---|---|");
                lignes.ForEach(Console.WriteLine);
                foreach (var c in cavites.Where(c => c.PremiereFois >= 0)) Console.WriteLine($"  {c.Nom} : {F(c.PremiereFois / 3600)} h");
                Console.WriteLine("  niveaux par lieu à la fin : " + string.Join(", ", LIEUX.Select(l => $"{l} {Vitalite(e, l)}")));
            }
        }

        public static void Main(string[] args)
        {
            foreach (var a in args.Skip(1)) { var kv = a.Split('='); if (!R.ContainsKey(kv[0])) throw new ArgumentException("réglage inconnu : " + kv[0]); R[kv[0]] = double.Parse(kv[1], CultureInfo.InvariantCulture); }
            Jouer(args.Length > 0 ? args[0] : "boucle");
        }
    }
}
