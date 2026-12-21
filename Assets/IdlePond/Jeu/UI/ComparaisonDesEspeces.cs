using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Les tris de la comparaison (ticket #57) ; aucun n'est « le bon ».
    public enum TriDeLaComparaison { Profondeur, Production, Niveau, Prix, ProcheDuSeuil, Amortissement }

    /// <summary>
    /// Ticket #57 : ce que la comparaison lit. Seules les tribus déjà accueillies y figurent,
    /// avec ce que leur carte montre déjà (niveau, prix du prochain niveau, production) et
    /// ce qu'un niveau de plus ajouterait — calculé par le vrai réducteur sur une copie
    /// (`Apercus.DeLEspece`) : l'état lu n'est jamais touché, rien de caché n'est révélé.
    /// </summary>
    public static class LectureDeLaComparaison
    {
        public sealed record Ligne(Espece Espece, int Niveau, Decimal Prix, bool Payable, Decimal Production,
            double Part, Decimal Gain, double? AmortissementSecondes, int NiveauxAvantLeSeuil);

        public static IReadOnlyList<Ligne> Lire(EtatJeu etat, TriDeLaComparaison tri, string lieu = null)
        {
            var lignes = new List<Ligne>();
            foreach (var espece in Especes.Toutes)
            {
                if (lieu != null && (!ContexteDeLaMare.Accessible(etat, lieu) || espece.Assise != lieu)) continue;
                if (!etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) || !vivante.Debloquee) continue;
                var prix = Economie.CoutDeNiveau(etat, espece, vivante.Niveau);
                var apercu = Apercus.DeLEspece(etat, espece, parLot: false);
                var gain = apercu == null ? Decimal.Zero : apercu.DebitApres.Sub(apercu.DebitAvant);
                if (gain.Lt(0)) gain = Decimal.Zero;
                double? amorti = gain.Gt(0) ? prix.Div(gain).ToNumber() : (double?)null;
                if (amorti.HasValue && (double.IsNaN(amorti.Value) || double.IsInfinity(amorti.Value))) amorti = null;
                lignes.Add(new Ligne(espece, vivante.Niveau, prix, Disponibilites.EnMana(etat, prix).Payable,
                    Economie.ProductionDeLEspece(etat, espece), Economie.PartDeLEspece(etat, espece), gain, amorti,
                    Economie.ProchainSeuilDeNiveau(vivante.Niveau) - vivante.Niveau));
            }
            return Trier(lignes, tri);
        }

        // Des tris stables : à égalité, l'ordre du registre (la profondeur) départage.
        public static IReadOnlyList<Ligne> Trier(List<Ligne> lignes, TriDeLaComparaison tri)
        {
            switch (tri)
            {
                case TriDeLaComparaison.Production:
                    return lignes.OrderByDescending(l => l.Production, ComparerDecimal.Instance).ToList();
                case TriDeLaComparaison.Niveau:
                    return lignes.OrderByDescending(l => l.Niveau).ToList();
                case TriDeLaComparaison.Prix:
                    return lignes.OrderBy(l => l.Prix, ComparerDecimal.Instance).ToList();
                case TriDeLaComparaison.ProcheDuSeuil:
                    return lignes.OrderBy(l => l.NiveauxAvantLeSeuil).ToList();
                case TriDeLaComparaison.Amortissement:
                    return lignes.OrderBy(l => l.AmortissementSecondes.HasValue ? 0 : 1)
                        .ThenBy(l => l.AmortissementSecondes ?? 0).ToList();
                default:
                    return lignes;
            }
        }

        sealed class ComparerDecimal : IComparer<Decimal>
        {
            public static readonly ComparerDecimal Instance = new ComparerDecimal();
            public int Compare(Decimal a, Decimal b) => a.Lt(b) ? -1 : a.Gt(b) ? 1 : 0;
        }
    }

    /// <summary>
    /// Ticket #57 : la comparaison, repliée par défaut sous les filtres des espèces. Elle ne
    /// réordonne jamais la liste simple : c'est un tableau à part, trié à la demande, sans
    /// meilleur achat désigné ; ses hypothèses sont dites en dessous.
    /// </summary>
    public sealed class ComparaisonDesEspeces
    {
        const float INTERVALLE = 0.5f;

        public readonly VisualElement Racine;
        readonly Label bascule;
        readonly VisualElement panneau;
        readonly VisualElement liste;
        readonly Dictionary<TriDeLaComparaison, VisualElement> puces = new Dictionary<TriDeLaComparaison, VisualElement>();
        EtatJeu dernier;
        /// Entre deux lectures, le planificateur d'UI Toolkit tient le délai (pas `Time`).
        bool enRepos;

        public bool Ouverte { get; private set; }
        public TriDeLaComparaison Tri { get; private set; } = TriDeLaComparaison.Profondeur;

        public ComparaisonDesEspeces(VisualElement parent)
        {
            Racine = Elements.Conteneur("comparaison", "comparaison");
            var lien = Elements.Conteneur("lien comparaison-bascule", "comparaison-bascule");
            bascule = Elements.Texte("sm", E.COMPARER);
            lien.Add(bascule);
            lien.AddManipulator(new Clic(() => Ouvrir(!Ouverte)));
            Racine.Add(lien);

            panneau = Elements.Conteneur("carte comparaison-panneau", "comparaison-panneau");
            var tris = Elements.Conteneur("filtres comparaison-tris", "comparaison-tris");
            tris.Add(Elements.Texte("doux sm", E.COMPARER_TRIER));
            PuceDeTri(tris, TriDeLaComparaison.Profondeur, E.TRI_PROFONDEUR);
            PuceDeTri(tris, TriDeLaComparaison.Production, E.TRI_PRODUCTION);
            PuceDeTri(tris, TriDeLaComparaison.Niveau, E.TRI_NIVEAU);
            PuceDeTri(tris, TriDeLaComparaison.Prix, E.TRI_PRIX);
            PuceDeTri(tris, TriDeLaComparaison.ProcheDuSeuil, E.TRI_SEUIL);
            PuceDeTri(tris, TriDeLaComparaison.Amortissement, E.TRI_AMORTISSEMENT);
            panneau.Add(tris);
            liste = Elements.Conteneur("comparaison-liste", "comparaison-liste");
            panneau.Add(liste);
            panneau.Add(Elements.Texte("doux xs comparaison-hypotheses", E.COMPARER_HYPOTHESES, "comparaison-hypotheses"));
            Racine.Add(panneau);
            parent.Add(Racine);
            Trier(TriDeLaComparaison.Profondeur);
            Ouvrir(false);
        }

        void PuceDeTri(VisualElement tris, TriDeLaComparaison tri, string libelle)
        {
            var puce = Elements.Conteneur("filtre", "tri-" + tri.ToString().ToLowerInvariant());
            puce.Add(Elements.Texte("sm", libelle));
            puce.AddManipulator(new Clic(() => Trier(tri)));
            tris.Add(puce);
            puces[tri] = puce;
        }

        public void Ouvrir(bool ouverte)
        {
            Ouverte = ouverte;
            Elements.Montrer(panneau, ouverte);
            Elements.Poser(bascule, ouverte ? E.COMPARER_FERMER : E.COMPARER);
            Relire();
        }

        public void Trier(TriDeLaComparaison tri)
        {
            Tri = tri;
            foreach (var paire in puces) Elements.Marquer(paire.Value, "actif", paire.Key == tri);
            Relire();
        }

        /// Fermée, elle ne calcule rien ; ouverte, elle relit au plus deux fois par seconde.
        string territoireGere;
        public string TerritoireGere
        {
            get => territoireGere;
            set { if (territoireGere == value) return; territoireGere = value; Relire(); }
        }

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;
            if (!Ouverte) return;
            if (enRepos) return;
            if (liste.panel != null)
            {
                enRepos = true;
                liste.schedule.Execute(() => enRepos = false).StartingIn((long)(INTERVALLE * 1000));
            }
            Remplir(etat);
        }

        void Relire()
        {
            enRepos = false;
            if (Ouverte && dernier != null) Remplir(dernier);
        }

        void Remplir(EtatJeu etat)
        {
            var lignes = LectureDeLaComparaison.Lire(etat, Tri, TerritoireGere);
            while (liste.childCount > lignes.Count) liste.RemoveAt(liste.childCount - 1);
            while (liste.childCount < lignes.Count) liste.Add(NouvelleLigne());
            // La part dans la production se lit avec « Compter les siens », comme la captation.
            var lisible = Economie.LitLesDebits(etat);
            for (var i = 0; i < lignes.Count; i++) PoserLaLigne(liste[i], lignes[i], lisible);
        }

        static VisualElement NouvelleLigne()
        {
            var ligne = Elements.Conteneur("comparaison-ligne");
            var tete = Elements.Conteneur("comparaison-ligne-tete");
            tete.Add(Elements.Texte("titre sm comparaison-nom"));
            tete.Add(Elements.Texte("doux xs comparaison-niveau"));
            ligne.Add(tete);
            var chiffres = Elements.Conteneur("comparaison-chiffres");
            foreach (var classe in new[] { "comparaison-prix", "comparaison-gain", "comparaison-part", "comparaison-amorti", "comparaison-seuil" })
                chiffres.Add(Elements.Texte("chiffre xs " + classe));
            ligne.Add(chiffres);
            return ligne;
        }

        static void PoserLaLigne(VisualElement element, LectureDeLaComparaison.Ligne ligne, bool partLisible)
        {
            element.name = "comparaison-" + ligne.Espece.Id;
            Elements.Poser(element.Q<Label>(className: "comparaison-nom"), Format.NomDeLEspece(ligne.Espece.Id));
            Elements.Poser(element.Q<Label>(className: "comparaison-niveau"), Format.Remplir(E.COMPARER_NIVEAU, ligne.Niveau));
            var prix = Format.Remplir(E.COMPARER_PRIX, Format.Cout(ligne.Prix));
            Elements.Poser(element.Q<Label>(className: "comparaison-prix"),
                ligne.Payable ? prix : prix + " · " + E.COMPARER_HORS_DE_PORTEE);
            Elements.Poser(element.Q<Label>(className: "comparaison-gain"),
                ligne.Gain.Gt(0) ? Format.Remplir(E.COMPARER_GAIN, Format.Production(ligne.Gain)) : E.COMPARER_GAIN_NUL);
            var part = element.Q<Label>(className: "comparaison-part");
            Elements.Montrer(part, partLisible);
            if (partLisible) Elements.Poser(part, Format.Remplir(E.COMPARER_PART, Format.Pourcent(ligne.Part)));
            var amorti = element.Q<Label>(className: "comparaison-amorti");
            Elements.Montrer(amorti, ligne.AmortissementSecondes.HasValue);
            if (ligne.AmortissementSecondes.HasValue)
                Elements.Poser(amorti, Format.Remplir(E.COMPARER_AMORTI, Format.Duree(ligne.AmortissementSecondes.Value)));
            Elements.Poser(element.Q<Label>(className: "comparaison-seuil"), ligne.NiveauxAvantLeSeuil == 1
                ? E.COMPARER_SEUIL_UN
                : Format.Remplir(E.COMPARER_SEUIL, ligne.NiveauxAvantLeSeuil));
            Elements.Marquer(element, "comparaison-hors-de-portee", !ligne.Payable);
        }
    }
}
