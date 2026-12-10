using System;
using System.Collections.Generic;
using static IdlePond.Editeur.Synthe;

namespace IdlePond.Editeur
{
    /// <summary>
    /// IdlePond — les sons provisoires (spec du 2026-11-29), fabriqués par `Synthe` comme les
    /// sprites provisoires par le générateur : un vrai son prend la place d'un fichier en
    /// portant le même nom, sans toucher au code. Les timbres sont des esquisses, à l'oreille.
    /// </summary>
    public static class SonsProvisoires
    {
        public const double DUREE_D_AMBIANCE = 16.0;
        /// Ce qui est fondu sur le début d'une boucle d'ambiance.
        const double COUTURE = 0.5;

        public static string Chemin(string nom) => $"Sons/{nom}.wav";

        public static readonly string[] NOMS =
        {
            "ambiance-noue", "ambiance-gour",
            "toucher", "roche", "percee", "seuil", "ralliement", "trouble", "renaissance",
            // En queue (2026-12-01) : les noms déjà là gardent leur rang.
            "ambiance-aven",
            "ambiance-fosse", "ambiance-faille", "ambiance-saumure",
            // #136 (Q28, 2026-12-09) : les sons d'interface, très discrets.
            "ui-ouverture", "ui-fermeture", "ui-selection", "ui-achat", "ui-indisponible", "ui-important",
        };

        /// Chemin relatif à `Art/` → octets WAV.
        public static SortedDictionary<string, byte[]> Produire()
        {
            var sons = new Dictionary<string, Func<double[]>>
            {
                ["ambiance-noue"] = AmbianceNoue,
                ["ambiance-gour"] = AmbianceGour,
                ["toucher"] = Toucher,
                ["roche"] = Roche,
                ["percee"] = Percee,
                ["seuil"] = Seuil,
                ["ralliement"] = Ralliement,
                ["trouble"] = Trouble,
                ["renaissance"] = Renaissance,
                ["ambiance-aven"] = AmbianceAven,
                ["ambiance-fosse"] = AmbianceFosse,
                ["ambiance-faille"] = AmbianceFaille,
                ["ambiance-saumure"] = AmbianceSaumure,
                ["ui-ouverture"] = UiOuverture,
                ["ui-fermeture"] = UiFermeture,
                ["ui-selection"] = UiSelection,
                ["ui-achat"] = UiAchat,
                ["ui-indisponible"] = UiIndisponible,
                ["ui-important"] = UiImportant,
            };
            var sortie = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var nom in NOMS) sortie[Chemin(nom)] = Wav.Encoder(EnFlottants(sons[nom]()));
            return sortie;
        }

        // ── Les ambiances ─────────────────────────────────────────────────────────────────
        // Tout ce qui oscille fait un nombre entier de périodes en 16 s (fréquences multiples
        // de 1/16 Hz) ; le bruit est bouclé par `Boucler` ; les bruits brefs (bulles, gouttes,
        // grenouilles) tombent loin des deux bouts.

        static double[] Toile(out int n, out int m)
        {
            n = Echantillons(DUREE_D_AMBIANCE);
            m = Echantillons(COUTURE);
            return new double[n + m];
        }

        /// La Noue : l'eau calme, des bulles, deux grenouilles au loin, une nappe douce en quinte.
        static double[] AmbianceNoue()
        {
            var x = Toile(out var n, out var m);
            var eau = PasseBas(BruitBlanc(x.Length, 11), 380);
            Multiplier(eau, t => 0.9 + 0.1 * Math.Sin(2 * Math.PI * t * 2 / DUREE_D_AMBIANCE));
            Ajouter(x, eau, 1.0);
            foreach (var (f, a) in new[] { (220.0, 0.05), (330.0, 0.035), (440.0, 0.012) })
                Sinus(x, 0, x.Length / F, _ => f, t => a * (0.7 + 0.3 * Math.Sin(2 * Math.PI * t / DUREE_D_AMBIANCE)));
            var b = new Bruit(23);
            for (var i = 0; i < 11; i++) Bulle(x, 1.0 + b.Uniforme() * 14.0, 0.05 + 0.04 * b.Uniforme(), 350 + 300 * b.Uniforme());
            Grenouille(x, 4.3, 170);
            Grenouille(x, 11.6, 150);
            return Finir(Boucler(x, n, m), 0.5, 0);
        }

        /// Le Gour : le courant qui ondule, des gouttes qui résonnent, une nappe plus froide.
        static double[] AmbianceGour()
        {
            var x = Toile(out var n, out var m);
            var courant = PasseBas(BruitBlanc(x.Length, 37), 1100);
            Multiplier(courant, t => 0.6 + 0.4 * Math.Sin(2 * Math.PI * t * 3 / DUREE_D_AMBIANCE));
            Ajouter(x, courant, 0.6);
            foreach (var (f, a) in new[] { (110.0, 0.05), (130.8125, 0.03), (165.0, 0.03) })
                Sinus(x, 0, x.Length / F, _ => f, t => a * (0.7 + 0.3 * Math.Cos(2 * Math.PI * t / DUREE_D_AMBIANCE)));
            var gouttes = new double[x.Length];
            var b = new Bruit(41);
            for (var i = 0; i < 7; i++)
            {
                var hauteur = 1200 + 700 * b.Uniforme();
                Sinus(gouttes, 1.0 + b.Uniforme() * 13.0, 0.12, t => hauteur * (1 - 2.5 * t), Percussion(0.25, 0.002, 0.03));
            }
            Echo(gouttes, 0.23, 0.45, 3);
            Ajouter(x, gouttes);
            return Finir(Boucler(x, n, m), 0.5, 0);
        }

        /// <summary>
        /// L'Aven (2026-12-01) : l'Éclat. Un bourdonnement grave en quinte, comme une eau chargée ;
        /// des tintements de verre très hauts qui vont et viennent ; des crépitements secs, semés ;
        /// et deux décharges, une sifflée qui tombe. Pas d'eau qui coule : le récif est mort.
        /// </summary>
        static double[] AmbianceAven()
        {
            var x = Toile(out var n, out var m);
            var souffle = PasseBas(BruitBlanc(x.Length, 53), 240);
            Multiplier(souffle, t => 0.5 + 0.2 * Math.Sin(2 * Math.PI * t * 2 / DUREE_D_AMBIANCE));
            Ajouter(x, souffle, 0.5);
            foreach (var (f, a) in new[] { (55.0, 0.06), (82.5, 0.035), (110.0, 0.015) })
                Sinus(x, 0, x.Length / F, _ => f, t => a * (0.75 + 0.25 * Math.Sin(2 * Math.PI * t * 4 / DUREE_D_AMBIANCE)));
            foreach (var (f, a, p) in new[] { (1760.0, 0.010, 1.0), (2640.0, 0.006, 3.0) })
                Sinus(x, 0, x.Length / F, _ => f, t => a * Math.Max(0, Math.Sin(2 * Math.PI * t * p / DUREE_D_AMBIANCE)));
            var b = new Bruit(59);
            for (var i = 0; i < 40; i++)
            {
                var hauteur = 2500 + 3500 * b.Uniforme();
                Sinus(x, 0.6 + b.Uniforme() * 14.8, 0.012, _ => hauteur, Percussion(0.05 + 0.05 * b.Uniforme(), 0.0005, 0.003));
            }
            foreach (var debut in new[] { 5.2, 12.4 })
                Sinus(x, debut, 0.35, t => 2200 * (1 - 1.8 * t), Percussion(0.06, 0.002, 0.12));
            return Finir(Boucler(x, n, m), 0.5, 0);
        }

        /// <summary>
        /// La Fosse (2026-12-01) : le Gel, ce qui fait taire. Presque rien : un souffle froid très
        /// bas, des tintements de givre clairsemés qui s'éteignent longtemps, deux craquements de glace.
        /// </summary>
        static double[] AmbianceFosse()
        {
            var x = Toile(out var n, out var m);
            var vent = PasseBas(BruitBlanc(x.Length, 61), 160);
            Multiplier(vent, t => 0.35 + 0.15 * Math.Sin(2 * Math.PI * t / DUREE_D_AMBIANCE));
            Ajouter(x, vent, 0.5);
            Sinus(x, 0, x.Length / F, _ => 65.0, t => 0.025);
            var b = new Bruit(67);
            for (var i = 0; i < 9; i++)
            {
                var hauteur = 2000 + 1800 * b.Uniforme();
                Sinus(x, 0.8 + b.Uniforme() * 13.5, 1.2, _ => hauteur, Percussion(0.035, 0.002, 0.35));
            }
            foreach (var debut in new[] { 6.1, 13.3 })
            {
                var craque = PasseBas(BruitBlanc(Echantillons(0.08), 71), 2500);
                Multiplier(craque, t => Math.Exp(-t / 0.02));
                Ajouter(x, craque, 0.25, Echantillons(debut));
            }
            return Finir(Boucler(x, n, m), 0.5, 0);
        }

        /// <summary>
        /// La Faille : la Braise. Un grondement grave qui roule, des bulles de lave lourdes et lentes,
        /// un sifflement de vapeur qui va et vient.
        /// </summary>
        static double[] AmbianceFaille()
        {
            var x = Toile(out var n, out var m);
            var grondement = PasseBas(BruitBlanc(x.Length, 73), 110);
            Multiplier(grondement, t => 0.7 + 0.3 * Math.Sin(2 * Math.PI * t * 3 / DUREE_D_AMBIANCE));
            Ajouter(x, grondement, 1.0);
            foreach (var (f, a) in new[] { (41.25, 0.05), (61.875, 0.03) })
                Sinus(x, 0, x.Length / F, _ => f, t => a);
            var sifflement = PasseBas(BruitBlanc(x.Length, 79), 6000);
            Multiplier(sifflement, t => 0.04 * Math.Max(0, Math.Sin(2 * Math.PI * t * 2 / DUREE_D_AMBIANCE)));
            Ajouter(x, sifflement);
            var b = new Bruit(83);
            for (var i = 0; i < 8; i++) Bulle(x, 1.0 + b.Uniforme() * 14.0, 0.12 + 0.08 * b.Uniforme(), 90 + 80 * b.Uniforme());
            return Finir(Boucler(x, n, m), 0.5, 0);
        }

        /// <summary>
        /// La Saumure : une mer close. Une houle lente qui monte et descend deux fois par boucle,
        /// une nappe grave en quinte, et deux notes longues, très loin.
        /// </summary>
        static double[] AmbianceSaumure()
        {
            var x = Toile(out var n, out var m);
            var houle = PasseBas(BruitBlanc(x.Length, 89), 300);
            Multiplier(houle, t => 0.25 + 0.6 * Math.Pow(Math.Sin(Math.PI * t * 2 / DUREE_D_AMBIANCE), 2));
            Ajouter(x, houle, 0.9);
            foreach (var (f, a) in new[] { (48.0, 0.05), (72.0, 0.03) })
                Sinus(x, 0, x.Length / F, _ => f, t => a * (0.8 + 0.2 * Math.Cos(2 * Math.PI * t / DUREE_D_AMBIANCE)));
            Sinus(x, 3.0, 4.0, _ => 196.0, t => 0.025 * Math.Sin(Math.PI * t / 4.0));
            Sinus(x, 9.5, 4.0, _ => 294.0, t => 0.02 * Math.Sin(Math.PI * t / 4.0));
            return Finir(Boucler(x, n, m), 0.5, 0);
        }

        static void Bulle(double[] x, double debut, double duree, double depart) =>
            Sinus(x, debut, duree, t => depart * (1 + 6 * t / duree), Percussion(0.12, 0.003, duree / 3));

        /// Cinq coassements brefs : un grave riche en harmoniques, battu à 22 Hz.
        static void Grenouille(double[] x, double debut, double hauteur)
        {
            for (var k = 0; k < 5; k++)
                foreach (var (h, a) in new[] { (1.0, 0.05), (2.0, 0.03), (3.0, 0.02) })
                    Sinus(x, debut + k * 0.045, 0.04, _ => hauteur * h, t => a * Math.Sin(Math.PI * t / 0.04));
        }

        // ── Les sons d'interface (#136) ───────────────────────────────────────────────────
        // Courts, doux, sans attaque sèche : de l'eau et du bois plutôt que des clics. Ils
        // sont joués bas (`JoueurDeSons.BASE_INTERFACE`) ; la crête ici reste celle des autres
        // pour que le test « ni muet » s'applique à tous.

        /// Un panneau qui s'ouvre : un souffle d'eau qui monte, une petite note claire.
        static double[] UiOuverture()
        {
            var x = Effet(0.3);
            var souffle = PasseBas(BruitBlanc(x.Length, 101), i => 600 + 2400 * Math.Min(1, i / F / 0.2));
            Multiplier(souffle, t => Math.Min(1, t / 0.08) * Math.Exp(-t / 0.09));
            Ajouter(x, souffle, 0.6);
            Sinus(x, 0.04, 0.25, t => 660 + 220 * Math.Min(1, t / 0.08), Percussion(0.35, 0.01, 0.07));
            return Finir(x, 0.5, 0.03);
        }

        /// Un panneau qui se ferme : le même souffle, qui descend.
        static double[] UiFermeture()
        {
            var x = Effet(0.28);
            var souffle = PasseBas(BruitBlanc(x.Length, 103), i => 2600 - 2000 * Math.Min(1, i / F / 0.2));
            Multiplier(souffle, t => Math.Min(1, t / 0.03) * Math.Exp(-t / 0.08));
            Ajouter(x, souffle, 0.6);
            Sinus(x, 0.0, 0.22, t => 660 - 220 * Math.Min(1, t / 0.1), Percussion(0.3, 0.008, 0.06));
            return Finir(x, 0.5, 0.03);
        }

        /// Une sélection : une goutte de bois, très brève.
        static double[] UiSelection()
        {
            var x = Effet(0.12);
            Sinus(x, 0, 0.12, _ => 1046.5, Percussion(0.6, 0.002, 0.025));
            Sinus(x, 0, 0.12, _ => 2093.0, Percussion(0.15, 0.002, 0.012));
            return Finir(x, 0.45, 0.01);
        }

        /// Un achat ordinaire : deux notes qui montent d'une quinte, rondes.
        static double[] UiAchat()
        {
            var x = Effet(0.32);
            Sinus(x, 0.0, 0.2, _ => 784.0, Percussion(0.5, 0.004, 0.05));
            Sinus(x, 0.07, 0.25, _ => 1174.7, Percussion(0.45, 0.004, 0.07));
            return Finir(x, 0.5, 0.03);
        }

        /// Une action indisponible : un « tok » sourd et bas, sans reproche.
        static double[] UiIndisponible()
        {
            var x = Effet(0.18);
            Sinus(x, 0, 0.18, t => 220 - 60 * t, Percussion(0.7, 0.003, 0.04));
            var grain = PasseBas(BruitBlanc(x.Length, 107), 500);
            Multiplier(grain, t => Math.Exp(-t / 0.02));
            Ajouter(x, grain, 0.3);
            return Finir(x, 0.45, 0.02);
        }

        /// Un achat ou une découverte importante : trois notes en arpège et un halo.
        static double[] UiImportant()
        {
            var x = Effet(0.9);
            var notes = new[] { 659.25, 880.0, 1318.5 };
            for (var k = 0; k < notes.Length; k++)
            {
                var f = notes[k];
                Sinus(x, k * 0.08, 0.9 - k * 0.08, _ => f, Percussion(0.4, 0.006, 0.22));
            }
            Sinus(x, 0.16, 0.7, _ => 2637.0, Percussion(0.06, 0.05, 0.25));
            return Finir(x, 0.55, 0.06);
        }

        // ── Les effets ────────────────────────────────────────────────────────────────────

        static double[] Effet(double secondes) => new double[Echantillons(secondes)];

        /// Un plop d'eau : une goutte qui monte vite puis s'éteint.
        static double[] Toucher()
        {
            var x = Effet(0.25);
            Sinus(x, 0, 0.25, t => 280 + 700 * Math.Min(1, t / 0.035), Percussion(1, 0.002, 0.045));
            return Finir(x, 0.7, 0.02);
        }

        /// La roche qui cède : un choc sourd, puis des éclats qui roulent.
        static double[] Roche()
        {
            var x = Effet(0.7);
            Sinus(x, 0, 0.4, t => 75 - 30 * t, Percussion(0.9, 0.003, 0.09));
            var grain = PasseBas(BruitBlanc(x.Length, 53), 1400);
            Multiplier(grain, t => Math.Exp(-t / 0.12) + 0.6 * Eclat(t, 0.14) + 0.4 * Eclat(t, 0.29) + 0.25 * Eclat(t, 0.43));
            Ajouter(x, grain, 1.6);
            return Finir(x, 0.8, 0.05);
        }

        static double Eclat(double t, double a) => t < a ? 0 : Math.Exp(-(t - a) / 0.03);

        /// La percée : une gerbe d'eau qui jaillit, s'ouvre et retombe, et un éclat de Courant.
        static double[] Percee()
        {
            var x = Effet(2.2);
            var d = x.Length / F;
            var gerbe = PasseBas(BruitBlanc(x.Length, 67), i => 300 + 3200 * Math.Sin(Math.PI * Math.Min(1, i / F / d)));
            Multiplier(gerbe, t => Math.Min(1, t / 0.12) * Math.Exp(-t / 0.7));
            Ajouter(x, gerbe, 2.0);
            Sinus(x, 0.05, 1.8, t => 330 + 330 * t, Percussion(0.12, 0.2, 0.5));
            Sinus(x, 0.05, 1.8, t => 495 + 495 * t, Percussion(0.07, 0.2, 0.5));
            return Finir(x, 0.8, 0.1);
        }

        /// Un seuil : une cloche d'or, partiels inharmoniques qui s'éteignent chacun à son pas.
        static double[] Seuil()
        {
            var x = Effet(1.6);
            foreach (var (r, a, tau) in new[] { (1.0, 1.0, 0.6), (2.76, 0.45, 0.3), (5.4, 0.25, 0.15), (8.93, 0.1, 0.08) })
                Sinus(x, 0, 1.6, _ => 880 * r, Percussion(a, 0.002, tau));
            return Finir(x, 0.6, 0.05);
        }

        /// Un ralliement : un accord majeur qui monte, note à note.
        static double[] Ralliement()
        {
            var x = Effet(1.5);
            var notes = new[] { 440.0, 554.37, 659.25, 880.0 };
            for (var k = 0; k < notes.Length; k++)
            {
                var f = notes[k];
                Sinus(x, k * 0.11, 1.5 - k * 0.11, _ => f, Percussion(0.5, 0.01, 0.45));
                Sinus(x, k * 0.11, 1.5 - k * 0.11, _ => 2 * f, Percussion(0.15, 0.01, 0.25));
            }
            return Finir(x, 0.6, 0.08);
        }

        /// L'eau qui se trouble : un grondement sourd qui enfle et retombe.
        static double[] Trouble()
        {
            var x = Effet(2.0);
            var grondement = PasseBas(PasseBas(BruitBlanc(x.Length, 79), 160), 160);
            Multiplier(grondement, Enfle(0.7, 2.0));
            Ajouter(x, grondement, 6.0);
            Sinus(x, 0, 2.0, t => 55 - 8 * t, Enfle(0.7, 2.0));
            return Finir(x, 0.7, 0.1);
        }

        /// Monte en `attaque` secondes, redescend jusqu'à `fin`.
        static Func<double, double> Enfle(double attaque, double fin) =>
            t => t < attaque ? Math.Sin(Math.PI / 2 * t / attaque) : Math.Cos(Math.PI / 2 * Math.Min(1, (t - attaque) / (fin - attaque)));

        /// La renaissance : un souffle qui s'ouvre, et un accord grave qui monte d'une quinte.
        static double[] Renaissance()
        {
            var x = Effet(2.6);
            var souffle = PasseBas(BruitBlanc(x.Length, 97), i => 200 + 1800 * Math.Min(1, i / F / 1.2));
            Multiplier(souffle, Enfle(1.0, 2.6));
            Ajouter(x, souffle, 1.5);
            var enfle = Enfle(1.2, 2.6);
            foreach (var (f, a) in new[] { (110.0, 0.35), (165.0, 0.25), (220.0, 0.15) })
                Sinus(x, 0, 2.6, t => f * (1 + 0.5 * Math.Min(1, t / 1.6)), t => a * enfle(t));
            return Finir(x, 0.7, 0.1);
        }
    }
}
