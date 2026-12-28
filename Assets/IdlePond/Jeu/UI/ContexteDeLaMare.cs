using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.UI
{
    public enum PageDeLaMare { Tribus, Ameliorations, Royaume }
    public sealed record PositionDeListe(double X = 0, double Y = 0);

    /// Consultation de séance uniquement. Le lieu géré n'est ni le regard ni la position du héros.
    public sealed class ContexteDeLaMare
    {
        readonly Dictionary<string, PageDeLaMare> pages = new Dictionary<string, PageDeLaMare>();
        readonly Dictionary<(string, PageDeLaMare), PositionDeListe> positions = new Dictionary<(string, PageDeLaMare), PositionDeListe>();
        int vie = -1;
        public string Lieu { get; private set; }
        public PageDeLaMare Page { get; private set; }
        public bool Ouvert { get; private set; }
        public long Revision { get; private set; }
        public PositionDeListe Position => Lieu != null && positions.TryGetValue((Lieu, Page), out var p) ? p : new PositionDeListe();

        public static IReadOnlyList<Assise> Accessibles(EtatJeu etat) => Assises.Toutes
            .Where(a => a.IndexPremierPalier < etat.Cycle.PaliersOuverts && a.IndexPremierPalier < Assises.PALIERS_LIVRES).ToArray();

        public static bool Accessible(EtatJeu etat, string id) => id != null && Accessibles(etat).Any(a => a.Id == id);

        public static string Observe(EtatJeu etat, int? bande)
        {
            var fond = Math.Max(0, Math.Min(Constantes.NOMBRE_DE_PALIERS, etat.Cycle.PaliersOuverts) - 1);
            return Assises.DuPalier(Math.Max(0, Math.Min(fond, bande ?? fond))).Id;
        }

        public void Ouvrir(EtatJeu etat, int? observee, string lieu = null, PageDeLaMare? page = null)
        {
            Revalider(etat, observee);
            Poser(Accessible(etat, lieu) ? lieu : Observe(etat, observee));
            if (page.HasValue) ChangerPage(page.Value);
            Ouvert = true;
            Revision++;
        }

        void Poser(string lieu)
        {
            if (Lieu != null) pages[Lieu] = Page;
            Lieu = lieu;
            Page = pages.TryGetValue(lieu, out var page) ? page : PageDeLaMare.Tribus;
            Revision++;
        }

        public bool Selectionner(EtatJeu etat, string lieu)
        {
            if (!Accessible(etat, lieu)) return false;
            if (lieu != Lieu) Poser(lieu);
            return true;
        }

        public void ChangerPage(PageDeLaMare page)
        {
            if (!Enum.IsDefined(typeof(PageDeLaMare), page)) return;
            if (Page == page) return;
            Page = page;
            if (Lieu != null) pages[Lieu] = page;
            Revision++;
        }

        public void Garder(double x, double y)
        {
            if (Lieu == null || !Ouvert) return;
            double Valide(double n) => double.IsNaN(n) || double.IsInfinity(n) ? 0 : Math.Max(0, n);
            positions[(Lieu, Page)] = new PositionDeListe(Valide(x), Valide(y));
        }

        // Garde de cible UI, distincte du prix et des prérequis que tranche toujours le noyau.
        public bool PeutViserTribu(EtatJeu etat, string id)
        {
            var espece = Especes.ParId(id);
            // Une seule liste (2026-12-21) : toute tribu atteinte s'achète, quel que soit le lieu.
            return Ouvert && Page == PageDeLaMare.Tribus && espece != null && espece.Palier < etat.Cycle.PaliersOuverts;
        }

        public bool PeutViserBonus(EtatJeu etat, string id)
        {
            var bonus = RegistreDesBonus.ParId(id);
            // Une seule liste (2026-12-21) : toute amélioration d'un lieu atteint s'achète.
            return Ouvert && Page == PageDeLaMare.Ameliorations && bonus != null && Accessible(etat, bonus.Assise);
        }

        public void Fermer() { Ouvert = false; Revision++; }

        public bool Revalider(EtatJeu etat, int? observee)
        {
            var nouvelleVie = etat.Permanent.NombreDeRenaissances;
            var reset = vie >= 0 && vie != nouvelleVie;
            vie = nouvelleVie;
            foreach (var id in pages.Keys.Where(id => !Accessible(etat, id)).ToArray()) pages.Remove(id);
            foreach (var cle in positions.Keys.Where(cle => !Accessible(etat, cle.Item1)).ToArray()) positions.Remove(cle);
            if (reset) { positions.Clear(); Revision++; }
            if (Accessible(etat, Lieu)) return reset;
            Lieu = null;
            Poser(Observe(etat, observee));
            return true;
        }
    }
}
