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
        /// Le bonus de profondeur ne compte que les creux au-delà de celui-ci (-1 : la marge du jeu).
        public static double MemoireDepuis = -1;
        /// Ce que valent les trois nœuds de Connaissances qui relevaient la mémoire (1 : plus rien).
        public static double NoeudsDeMemoire = 1.4;
        public static double Marge(double duJeu) => MemoireDepuis < 0 ? duJeu : MemoireDepuis;
        static readonly HashSet<string> enFouille = new();
        static bool murOuvert = true;
        public static bool Fouille(string lieu) => !demiMana && enFouille.Contains(lieu);
        public static bool RocheOuverte(int creux) => (murOuvert || creux < DEBUT_AVEN) && (faille || creux < FIN_FOSSE)
            && creux < murDuSavoir && creux < murDesCles;
        /// Le premier creux dont la relique-clé du lieu précédent n'a pas été trouvée.
        static int murDesCles = int.MaxValue;
        /// Le premier creux que le savoir acquis ne permet pas encore de percer.
        static int murDuSavoir = int.MaxValue;
        static bool faille = true;

        static readonly int DEBUT_AVEN = Assises.ParId("aven").IndexPremierPalier;
        static readonly int FIN_FOSSE = Assises.ParId("faille").IndexPremierPalier;
        static readonly string[] LIEUX = { "noue", "gour", "aven", "fosse", "faille", "saumure" };
        static bool demiMana;

        // ── Les réglages [P] ──
        static readonly Dictionary<string, double> R = new()
        {
            ["fouille"] = 1, ["mur"] = 1, ["memoire"] = 1, ["corail"] = 1,
            ["eveil"] = 0.5,          // ce qu'une relique de force gagne par vie où elle est gardée
            ["eveilMax"] = 2,    // au plus tant de vies d'éveil
            ["garder"] = 1,         // 1 : garde les plus fortes ; 0 : brise tout
            ["force1"] = 2, ["force2"] = 1, ["force3"] = 2.5,
            ["travail"] = 360000,   // niveaux × secondes, cavité 1 de la Noue
            ["travail2"] = 2, ["travail3"] = 4, ["parLieu"] = 1.2,
            ["reprise"] = 2,        // une cavité connue se refouille tant de fois plus vite
            ["perte"] = 0.15,       // il fouille un lieu qui donne au plus cette part de son mana
            ["perteAuMur"] = 0.15,  // la même part, quand aucun creux ne s'est ouvert depuis dix minutes
            ["part"] = 0.2,         // part du mana investie dans le lieu fouillé
            // Les travaux : améliorations nouvelles des anciens lieux, au prix du moment de la découverte.
            ["travaux"] = 1,        // 1 : ils portent la vitalité ; 0 : les niveaux seuls (première simulation)
            ["prix"] = 0.25,        // premier rang, en part du prix du creux record à la découverte
            ["ratio"] = 4.5,        // chaque rang coûte tant de fois plus
            ["rangs"] = 5,       // rangs au plus par cavité
            ["epargne"] = 0.3,      // part du débit mise de côté pour eux pendant une fouille
            ["poids"] = 0,        // ce que pèse encore un niveau de tribu (un rang pèse 100)
            ["voyage"] = 1,         // 1 : quitter la Fosse demande les trois reliques de voyage
            // Étape 2 : seuls les premiers lieux ont des cavités.
            ["lieux"] = 4, ["memoireDepuis"] = -1, ["noeuds"] = 1,  // noeuds=0 : les trois nœuds de mémoire ne valent plus rien
            ["raison"] = 0,         // à partir de cette vie, le joueur garde les plus fortes (0 : jamais)
            ["but"] = 0,            // creux où la partie simulée s'arrête (0 : sortie de la Fosse)
            ["auMoinsUne"] = 0,     // 1 : une place de garde ne reste jamais vide ; il garde alors la plus faible
            ["ancrageVie"] = 0,     // 1 : le prix des travaux part du creux de la vie en cours, pas du record
            ["noeudsDeCorail"] = 7, // combien de nœuds de corail existent
            // Expéditions de l'étape 2 : une à la fois, dès le creux 12.
            ["retours"] = 0,        // 1 : elles rapportent un relevé ou une relique
            ["retourMin"] = 20,     // minutes pour la Noue ; un quart de plus par lieu plus bas
            ["traverse"] = 1,       // 1 : le voyage continue après une renaissance ; 0 : elle l'annule
            ["releve"] = 0.25,      // part de la première fouille qu'un relevé fait avancer (0 : sans relevé)
            ["forceProfonde"] = 1.5, // la relique d'un lieu profond (Aven et plus bas ; 0 : aucune)
            // Le savoir : une monnaie permanente que rapportent les voyages. Il achète des améliorations, dans l'ordre.
            ["savoir"] = 0,         // 1 : actif
            ["savNb"] = 10,         // combien d'améliorations de savoir
            ["savPrix"] = 4, ["savRatio"] = 1.4, // prix de la première, puis de chaque suivante
            ["savForce"] = 3,       // ce que chacune apporte à toute la mare
            ["savAvecRelique"] = 1, // part du savoir d'un voyage que rapporte aussi celui de la première relique d'un lieu profond
            ["savMurs"] = 1,        // 1 : percer vers la Fosse, la Faille, la Saumure en demande 2, 5 et 8
            // Septième simulation : tout le contenu, dans les six lieux.
            ["apresGour"] = 0,      // 1 : aucune fouille avant l'ouverture du Gour
            ["cles"] = 0,           // chaque percée, dès l'Aven, demande tant de cavités connues dans le lieu précédent
            ["savDecale"] = 0,      // douzièmes de plus exigés du savoir à chaque percée
            ["profondesDes"] = 3,   // rang du premier lieu qui a une relique de voyage
            // Huitième simulation : un savoir par lieu change une règle. Valeur : le rang du savoir qui l'apporte (0 : absent).
            ["douce"] = 0,          // Noue : une seule tribu fouille, deux fois moins vite, le lieu garde son mana
            ["traversee"] = 0, ["traverseeDuree"] = 1.6, // Gour : un voyage visite aussi le lieu juste au-dessus
            ["profond"] = 0, ["profondFragments"] = 2,   // Aven : recreuser une cavité dont la relique est tenue, une fois par vie
            ["glace"] = 0,          // Fosse : une relique de plus passe la vie, sans agir
            ["fondre"] = 0, ["fondreMax"] = 2,           // Faille : une relique perdue sans fragments, un éveil de plus pour une gardée
            ["deuxVoyages"] = 0,    // Saumure : deux expéditions à la fois
            ["vies"] = 60, ["detail"] = 0, ["expeditions"] = 0, ["max"] = 60,
        };

        sealed class Cavite
        {
            public string Lieu; public int Rang; public double Travail, Force, Avance; public int Fragments;
            public bool Decouverte, Connue, Brisee; public double PremiereFois = -1; public int Gardee, Fondues; public bool Recreusee; public int Travaux; public Noyau.Decimal Prix; public double Minutes; public int RangFin, RecordDecouverte, RecordFin;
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

        /// Ce qui fait avancer une fouille.
        static double Allant(EtatJeu e, Cavite c) =>
            R["travaux"] > 0 ? 100 * c.Travaux + R["poids"] * Vitalite(e, c.Lieu) : Vitalite(e, c.Lieu);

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
            Memoire = R["memoire"]; MemoireDepuis = R["memoireDepuis"]; NoeudsDeMemoire = R["noeuds"] > 0 ? Memoire : 1; var but = R["but"] > 0 ? (int)R["but"] : FIN_FOSSE;
            var fouilleActive = R["fouille"] > 0;
            murOuvert = !(fouilleActive && R["mur"] > 0);
            var cavites = new List<Cavite>();
            if (fouilleActive)
                for (var l = 0; l < Math.Min(LIEUX.Length, (int)R["lieux"]); l++)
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
                AcheterUnBonusSelon = fouilleActive && R["travaux"] == 0 ? Investir : null,
            };
            var acquis = 0; var savoir = 0.0; var gagneEnSavoir = 0.0; var voyagesDeSavoir = 0;
            void Cles()
            {
                murDesCles = int.MaxValue;
                if (R["cles"] > 0) foreach (var l in Assises.Toutes.Where(l => l.Rang >= 3))
                { var avant = Assises.Toutes.First(a => a.Rang == l.Rang - 1); if (cavites.Any(c => c.Lieu == avant.Id) && cavites.Count(c => c.Lieu == avant.Id && c.Connue) < R["cles"]) murDesCles = Math.Min(murDesCles, l.IndexPremierPalier); }
            }
            Cles();
            bool Sait(string regle) => R[regle] > 0 && acquis >= R[regle];
            var douces = new HashSet<Cavite>(); Cavite enGlace = null; var nFondues = 0; var nRecreusees = 0; var nGlace = 0; var nDouces = 0;
            void Peser()
            {
                Force = 1;
                foreach (var c in tenues) Force *= c.Force > 1 ? c.Force * (1 + R["eveil"] * (Math.Min(R["eveilMax"], c.Gardee) + c.Fondues)) : 1;
                Force *= Math.Pow(R["savForce"], acquis);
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
            var prets = new List<Cavite>(); var cagnotte = Noyau.Decimal.Zero; int minutes = 0, minutesAvec = 0, rangs = 0, rangsNoue = 0, rangMax = 0;
            var auFond = 0; var voyages = new List<(string Lieu, double Reste, Action Retour)>(); int nReleves = 0, nPerdues = 0, nProfondes = 0;
            var profondes = R["retours"] > 0 && R["forceProfonde"] > 0
                ? Assises.Toutes.Where(l => l.Rang >= R["profondesDes"]).Select(l => new Cavite { Lieu = l.Id, Rang = 0, Force = R["forceProfonde"], Fragments = 2, Travail = 1 }).ToList() : new List<Cavite>();
            void Partir()
            {
                bool Ouvert(string l) => Assises.ParId(l).IndexPremierPalier < e.Cycle.PaliersOuverts && !enFouille.Contains(l) && voyages.All(v => v.Lieu != l);
                void Vers(string l, Action f) => voyages.Add((l, R["retourMin"] * 60 * (1 + 0.25 * (Assises.ParId(l).Rang - 1)), f));
                // Une relique jamais vue, puis un relevé, puis une relique à reprendre.
                var neuve = profondes.FirstOrDefault(c => !c.Connue && Ouvert(c.Lieu));
                if (neuve != null) { Vers(neuve.Lieu, () => { neuve.Connue = true; tenues.Add(neuve); nProfondes++; if (R["savoir"] > 0) { savoir += R["savAvecRelique"] * Assises.ParId(neuve.Lieu).Rang; Apprendre(); } Nouvelle("relique " + neuve.Lieu); Peser(); }); return; }
                if (R["savoir"] > 0 && acquis < R["savNb"])
                {
                    var ou = Assises.Toutes.LastOrDefault(l => Ouvert(l.Id));
                    if (ou != null)
                    {
                        var gain = ou.Rang; var duree = R["retourMin"] * 60 * (1 + 0.25 * (ou.Rang - 1));
                        // Traverser deux lieux ne vaut que si le savoir par minute y gagne.
                        if (Sait("traversee") && ou.Rang > 1 && (2.0 * ou.Rang - 1) / R["traverseeDuree"] > ou.Rang) { gain += ou.Rang - 1; duree *= R["traverseeDuree"]; }
                        voyages.Add((ou.Id, duree, () => { voyagesDeSavoir++; savoir += gain; gagneEnSavoir += gain; Apprendre(); })); return;
                    }
                }
                var aRelever = R["releve"] > 0 ? cavites.FirstOrDefault(c => c.Decouverte && !c.Connue && Ouvert(c.Lieu)) : null;
                if (aRelever != null) { Vers(aRelever.Lieu, () => { nReleves++; if (!aRelever.Connue) aRelever.Avance += R["releve"] * aRelever.Travail; }); return; }
                var perdue = profondes.Concat(cavites.Where(c => c.Connue && !prets.Contains(c))).Where(c => c.Connue && !tenues.Contains(c) && Ouvert(c.Lieu)).OrderByDescending(c => c.Force).ThenByDescending(c => c.Travail).FirstOrDefault();
                if (perdue != null) Vers(perdue.Lieu, () => { if (tenues.Add(perdue)) { nPerdues++; Peser(); } });
            }
            void Apprendre()
            {
                while (acquis < R["savNb"] && savoir >= Math.Round(R["savPrix"] * Math.Pow(R["savRatio"], acquis)))
                {
                    savoir -= Math.Round(R["savPrix"] * Math.Pow(R["savRatio"], acquis)); acquis++; Nouvelle("savoir " + acquis); Peser();
                }
                Murer();
            }
            void Murer() => murDuSavoir = !(R["savoir"] > 0 && R["savMurs"] > 0) ? int.MaxValue
                : acquis < R["savNb"] * (2 + R["savDecale"]) / 12 ? Assises.ParId("fosse").IndexPremierPalier : acquis < R["savNb"] * (5 + R["savDecale"]) / 12 ? FIN_FOSSE : acquis < R["savNb"] * (8 + R["savDecale"]) / 12 ? Assises.ParId("saumure").IndexPremierPalier : int.MaxValue;
            Murer();
            void Decouvrir(Cavite c)
            {
                c.Decouverte = true; c.RecordDecouverte = record;
                c.Prix = Economie.CoutDeDescente(e, Math.Max(1, Math.Min(R["ancrageVie"] > 0 ? e.Cycle.PaliersOuverts : record, 61))).Mul(R["prix"]);
            }
            faille = !(fouilleActive && R["voyage"] > 0);
            void Affecter()
            {
                // La fouille ne se montre qu'une fois le Gour ouvert (spec §5).
                if (R["apresGour"] > 0 && record <= Assises.ParId("gour").IndexPremierPalier) return;
                foreach (var c in cavites.Where(c => !c.Decouverte))
                {
                    var ouvert = Vitalite(e, c.Lieu) > 0;
                    c.Decouverte = c.Rang switch
                    {
                        1 => ouvert,
                        2 => ouvert && Especes.DeLAssise(c.Lieu).All(t => e.Cycle.Especes.TryGetValue(t.Id, out var v) && v.Niveau >= 50),
                        _ => ouvert && tenues.Any(t => t.Lieu != c.Lieu),
                    };
                    if (c.Decouverte) Decouvrir(c);
                }
                // Un lieu à la fois par cavité ; d'abord ce qui n'a jamais été trouvé, puis les reprises utiles.
                prets.Clear(); var anciennesDouces = douces.ToList(); douces.Clear(); var places = corail.Contains("deux-fouilles") ? 2 : 1;
                var pris = 0;
                foreach (var c in cavites.Where(c => c.Decouverte && !tenues.Contains(c) && Vitalite(e, c.Lieu) > 0)
                             .OrderBy(c => c.Connue ? 0 : 1).ThenBy(c => (c.Travail / (c.Connue ? R["reprise"] : 1) - c.Avance) / Math.Max(1, Allant(e, c))))
                {
                    if (prets.Any(p => p.Lieu == c.Lieu)) continue;
                    // Commencée, une fouille se termine ; sinon il attend que le lieu devienne mineur.
                    var douce = anciennesDouces.Contains(c);
                    if (!douce && !enFouille.Contains(c.Lieu) && !demiMana && PartDuLieu(e, c.Lieu) > (e.Cycle.DureeSecondes - e.Cycle.DureeAuDernierCreux > 600 ? Math.Max(R["perte"], R["perteAuMur"]) : R["perte"])) { if (!Sait("douce")) continue; douce = true; }
                    var gratuite = c.Connue && corail.Contains("seules");
                    if (!gratuite && pris >= places) continue;
                    prets.Add(c); if (!gratuite) pris++; if (douce) { douces.Add(c); if (!anciennesDouces.Contains(c)) nDouces++; }
                }
                // Rien d'autre à fouiller : une cavité dont la relique est tenue se recreuse, une fois par vie.
                if (Sait("profond") && pris < places && cavites.Where(c => c.Connue && !c.Recreusee && tenues.Contains(c) && prets.All(p => p.Lieu != c.Lieu) && Vitalite(e, c.Lieu) > 0
                        && (demiMana || enFouille.Contains(c.Lieu) || PartDuLieu(e, c.Lieu) <= R["perteAuMur"])).OrderBy(c => c.Travail).FirstOrDefault() is Cavite recreusee) prets.Add(recreusee);
                enFouille.Clear(); foreach (var c in prets) if (!douces.Contains(c)) enFouille.Add(c.Lieu);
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
                    if (record >= but && faille) { fin = e.TempsJeuSecondes; break; }
                    if (e.TempsJeuSecondes > R["max"] * 3600) break;
                    // Il rentre quand il piétine, sauf si une trouvaille arrive dans le quart d'heure.
                    var bientot = prets.Any(c => (c.Travail / (c.Connue ? R["reprise"] : 1) - c.Avance) / Math.Max(1, Allant(e, c)) < 900);
                    if (!bientot && Simulateur.Simulateur.DoitRenaitre(e, politique)) break;
                    if (prets.Any(c => !c.Connue)) { tempsFouille += 60; fouilleVie += 60; } else if (prets.Count > 0) { tempsReprise += 60; repriseVie += 60; }
                    if (R["retours"] > 0 && record >= Constantes.PROFONDEUR_DES_EXPEDITIONS)
                    {
                        for (var i = voyages.Count - 1; i >= 0; i--)
                        {
                            var v = voyages[i]; voyages.RemoveAt(i);
                            if (v.Reste - 60 <= 0) v.Retour(); else voyages.Insert(i, (v.Lieu, v.Reste - 60, v.Retour));
                        }
                        while (voyages.Count < (Sait("deuxVoyages") ? 2 : 1)) { var avant = voyages.Count; Partir(); if (voyages.Count == avant) break; }
                    }
                    e = Reducteur.Tick(e, 60);
                    var debit = Economie.ProductionTotaleParSeconde(e).Mul(60); if (prets.Count > 0) minutesAvec++; minutes++; if (record >= FIN_FOSSE) auFond++;
                    if (R["travaux"] > 0 && prets.Any(c => c.Travaux < R["rangs"]))
                    {
                        // Il met de côté pour le rang suivant de la fouille la plus avancée en prix.
                        var part = debit.Mul(R["epargne"]); if (part.Gt(e.Cycle.ManaCourant)) part = e.Cycle.ManaCourant;
                        e = e with { Cycle = e.Cycle with { ManaCourant = e.Cycle.ManaCourant.Sub(part) } };
                        cagnotte = cagnotte.Add(part);
                        while (prets.Any(x => x.Travaux < R["rangs"]))
                        {
                            var c = prets.Where(x => x.Travaux < R["rangs"]).OrderBy(x => x.Prix.Mul(Math.Pow(R["ratio"], x.Travaux)).ToNumber()).First();
                            var prix = c.Prix.Mul(Math.Pow(R["ratio"], c.Travaux));
                            if (prix.Gt(cagnotte)) break;
                            cagnotte = cagnotte.Sub(prix); c.Travaux++; rangs++; if (c.Travaux > rangMax) rangMax = c.Travaux;
                            if (c.Lieu == "noue") rangsNoue++;
                        }
                    }
                    foreach (var c in prets.ToList())
                    {
                        if (!c.Connue) c.Minutes++;
                        c.Avance += 60 * Allant(e, c) * (douces.Contains(c) ? 0.5 : 1);
                        if (c.Avance < c.Travail / (c.Connue ? R["reprise"] : 1)) continue;
                        c.Avance = 0;
                        if (tenues.Contains(c)) { c.Recreusee = true; fragments += (int)R["profondFragments"]; nRecreusees++; continue; }
                        tenues.Add(c);
                        if (!c.Connue) { c.Connue = true; Cles(); c.RangFin = c.Travaux; c.RecordFin = record; c.PremiereFois = e.TempsJeuSecondes; Nouvelle("relique " + c.Nom); if (c.Lieu == "noue" && c.Rang == 1) murOuvert = true;
                            if (cavites.Where(x => (x.Lieu, x.Rang) is ("gour", 1) or ("aven", 2) or ("fosse", 2)).All(x => x.Connue)) faille = true; }
                        Peser();
                    }
                }
                var duree = e.TempsJeuSecondes - debut; durees.Add(duree); if (neuf.Count == 0) viesVides++;
                // Dans l'œuf : garder ou briser, puis nourrir le corail.
                var forceEnFin = Force; var tenuesEnFin = tenues.Count; var gagnes = 0;
                if (fin == null)
                {
                    var places = 1 + corail.Count(c => c.StartsWith("garder"));
                    var gardees = R["garder"] > 0 || (R["raison"] > 0 && vie >= R["raison"]) ? tenues.Where(c => c.Force > 1).OrderByDescending(c => c.Force).ThenByDescending(c => c.Gardee).ThenByDescending(c => c.Travail).Take(places).ToList() : R["auMoinsUne"] > 0 ? tenues.OrderBy(c => c.Force).ThenBy(c => c.Travail).Take(1).ToList() : new List<Cavite>();
                    var sortie = enGlace; enGlace = null;
                    if (gardees.Count > 0 && Sait("glace"))
                    { enGlace = tenues.Except(gardees).Where(c => c.Force > 1).OrderByDescending(c => c.Force * (1 + R["eveil"] * Math.Min(R["eveilMax"], c.Gardee))).FirstOrDefault(); if (enGlace != null) { tenues.Remove(enGlace); nGlace++; } }
                    if (gardees.Count > 0 && Sait("fondre") && gardees.Where(c => c.Gardee >= R["eveilMax"] && c.Fondues < R["fondreMax"]).FirstOrDefault() is Cavite forge && tenues.Except(gardees).OrderBy(c => c.Fragments).FirstOrDefault() is Cavite fondue)
                    { tenues.Remove(fondue); fondue.Gardee = fondue.Fondues = 0; forge.Fondues++; nFondues++; }
                    if (sortie != null && sortie != enGlace) { gardees.Add(sortie); tenues.Add(sortie); }
                    foreach (var c in tenues.Except(gardees)) { gagnes += c.Fragments * (c.Brisee ? 1 : 3); c.Brisee = true; c.Gardee = c.Fondues = 0; }
                    foreach (var c in gardees) c.Gardee++;
                    fragments += gagnes; tenues = new HashSet<Cavite>(gardees);
                    foreach (var c in cavites.Where(c => c.Connue)) c.Avance = 0;
                    foreach (var c in cavites) { c.Travaux = 0; c.Recreusee = false; } douces.Clear(); cagnotte = Noyau.Decimal.Zero;
                    if (R["corail"] > 0) foreach (var (id, prix) in CORAIL.Take((int)R["noeudsDeCorail"])) if (!corail.Contains(id)) { if (fragments < prix) break; fragments -= prix; corail.Add(id); Nouvelle("corail " + id); }
                    Peser(); enFouille.Clear();
                }
                lignes.Add($"| {vie} | {F(duree / 60, "0")} | {recordAvant}→{maxCreuxVie} | {F(fouilleVie / 60, "0")} | {F(repriseVie / 60, "0")} | {tenuesEnFin} | ×{forceEnFin.ToString("G3", CultureInfo.InvariantCulture)} | {gagnes} | {string.Join(", ", neuf.Where(n => !n.StartsWith("creux")))} |");
                neuf.Clear(); if (R["traverse"] == 0) voyages.Clear(); recordAvant = record; maxCreuxVie = 0; fouilleVie = repriseVie = 0;
                if (fin != null || e.TempsJeuSecondes > R["max"] * 3600) break;
                e = Simulateur.Simulateur.AcheterAuMieux(Renaissance.Renaitre(e)); debut = e.TempsJeuSecondes;
            }
            durees.Sort();
            Console.WriteLine($"{nom} | {string.Join(" · ", jalons)} | {(R["but"] > 0 ? "creux " + but : "fin de la Fosse")} {(fin is double x ? F(x / 3600) + " h" : "NON, creux " + record + " à " + F(e.TempsJeuSecondes / 3600) + " h")} | {lignes.Count} vies, médiane {F(durees[durees.Count / 2] / 60, "0")} min, max {F(durees[^1] / 60, "0")} | vides {viesVides} | plus longue attente {F(pireAttente / 60, "0")} min ({pireOu}) | fouilles neuves {F(tempsFouille / 3600)} h, reprises {F(tempsReprise / 3600)} h | force ×{Force.ToString("G3", CultureInfo.InvariantCulture)}, mémoire ×{Densite.Multiplicateur(e).ToString("G3", CultureInfo.InvariantCulture)} | corail {corail.Count}/{(int)R["noeudsDeCorail"]} | cavités {cavites.Count(c => c.Connue)}/{cavites.Count} | en fouille {F(100.0 * minutesAvec / Math.Max(1, minutes), "0")} % du temps | attente au fond {F(auFond / 60.0)} h | travaux {rangs} rangs, dont Noue {rangsNoue}, au plus {rangMax} par cavité" + (R["retours"] > 0 ? $" | voyages : {nProfondes} reliques neuves, {nReleves} relevés, {nPerdues} reprises" + (R["savoir"] > 0 ? $", {voyagesDeSavoir} de savoir, {acquis}/{(int)R["savNb"]} acquis" : "") : "") + (R["douce"] + R["glace"] + R["fondre"] + R["profond"] > 0 ? $" | règles : {nDouces} fouilles douces, {nRecreusees} recreusées, {nGlace} en glace, {nFondues} fondues" : ""));
            if (R["detail"] > 0)
            {
                Console.WriteLine("| Vie | Minutes | Record avant→atteint | Fouille neuve (min) | Reprises (min) | Reliques | Force | Fragments | Nouveautés |\n|---|---|---|---|---|---|---|---|---|");
                lignes.ForEach(Console.WriteLine);
                foreach (var c in cavites.Where(c => c.PremiereFois >= 0)) Console.WriteLine($"  {c.Nom} : {F(c.PremiereFois / 3600)} h, fouillée {c.Minutes} min, {c.RangFin} rangs, découverte au record {c.RecordDecouverte}, trouvée au record {c.RecordFin}");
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
