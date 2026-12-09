using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Les marques du héros dans sa fiche (ticket #20, arbitrage du 2026-12-09) : la liste, qui
    /// double les points du portrait pour qui ne les vise pas (revue #51 : « points corporels +
    /// liste »), et la fiche de la marque choisie — partie du corps, apparence, origine, magie,
    /// effet réel (aucun : le texte le dit).
    ///
    /// Seules les marques acquises ont une ligne ; une marque pas encore gagnée n'est pas nommée.
    /// Deux notes disent ce qui n'est PAS une marque : grandir (la forme du corps) et l'éveil
    /// (qui vient des renaissances, et ne se dit qu'une fois commencé).
    /// Les améliorations corporelles à venir (ticket #63) n'ont ici aucune place.
    /// </summary>
    public sealed class MarquesDuHeros
    {
        readonly VisualElement racine;
        readonly VisualElement liste;
        readonly Label aucune;
        readonly Label aide;
        readonly VisualElement fiche;
        readonly Label titreDeLaFiche;
        readonly Label[] lignes = new Label[5];
        readonly Label noteEveil;
        readonly Action<string> surChoix;
        readonly List<(VisualElement Ligne, LectureDesMarques.Marque Marque)> rangees = new List<(VisualElement, LectureDesMarques.Marque)>();
        string clef;

        /// La marque dont la fiche est ouverte (null : aucune).
        public string Choisie { get; private set; }

        /// Les lignes de la liste, une par marque acquise.
        public IReadOnlyList<VisualElement> Rangees => rangees.Select(r => r.Ligne).ToList();

        /// `surChoix` : prévenu de chaque choix (le portrait met alors son point en valeur).
        public MarquesDuHeros(VisualElement parent, Action<string> surChoix = null)
        {
            this.surChoix = surChoix;
            racine = Elements.Conteneur("carte marques-du-heros", "marques-du-heros");
            racine.Add(Elements.Texte("titre doux base", E.MARQUES_TITRE));
            aucune = Elements.Texte("doux sm marques-aucune", E.MARQUES_AUCUNE, "marques-aucune");
            racine.Add(aucune);
            liste = Elements.Conteneur("marques-liste", "marques-liste");
            racine.Add(liste);
            aide = Elements.Texte("doux xs marques-aide", E.MARQUES_AIDE, "marques-aide");
            racine.Add(aide);
            fiche = Elements.Conteneur("marque-fiche", "marque-fiche");
            titreDeLaFiche = Elements.Texte("titre base", "", "marque-fiche-titre");
            fiche.Add(titreDeLaFiche);
            for (var i = 0; i < lignes.Length; i++)
            {
                lignes[i] = Elements.Texte("sm", "", "marque-fiche-" + i);
                fiche.Add(lignes[i]);
            }
            Elements.Montrer(fiche, false);
            racine.Add(fiche);
            racine.Add(Elements.Texte("doux xs marques-note", E.MARQUES_NOTE_CROISSANCE, "marques-note-croissance"));
            noteEveil = Elements.Texte("doux xs marques-note", E.MARQUES_NOTE_EVEIL, "marques-note-eveil");
            Elements.Montrer(noteEveil, false);
            racine.Add(noteEveil);
            parent.Add(racine);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var marques = LectureDesMarques.Acquises(etat.Permanent.Couches);
            var nouvelle = string.Join(",", marques.Select(m => m.Id));
            if (nouvelle != clef)
            {
                clef = nouvelle;
                Reconstruire(marques);
            }
            Elements.Montrer(aucune, marques.Count == 0);
            Elements.Montrer(aide, marques.Count > 0);
            Elements.Montrer(noteEveil, Scene.Gabarits.EveilDe(etat.Permanent.NombreDeRenaissances) >= 1);
        }

        void Reconstruire(IReadOnlyList<LectureDesMarques.Marque> marques)
        {
            liste.Clear();
            rangees.Clear();
            foreach (var marque in marques)
            {
                var ligne = Elements.Conteneur("marque-ligne", "marque-ligne-" + marque.Id);
                ligne.focusable = true;
                ligne.Add(Elements.Texte("base", marque.Libelle));
                ligne.Add(Elements.Texte("doux xs", Format.Capitale(marque.Corps)));
                var id = marque.Id;
                ligne.AddManipulator(new Clickable(() => Choisir(id)));
                liste.Add(ligne);
                rangees.Add((ligne, marque));
            }
            // Une marque qui n'est plus là (une nouvelle partie) ne reste pas ouverte.
            if (Choisie != null && marques.All(m => m.Id != Choisie)) Choisir(null);
            else Choisir(Choisie);
        }

        /// Ouvre la fiche de la marque `id` ; null la ferme. Un identifiant qui n'est pas une
        /// marque acquise ferme aussi : rien d'une marque inconnue ne se dit.
        public void Choisir(string id)
        {
            var trouvee = rangees.FirstOrDefault(r => r.Marque.Id == id);
            Choisie = trouvee.Marque?.Id;
            foreach (var (ligne, marque) in rangees) Elements.Marquer(ligne, "choisi", marque.Id == Choisie);
            Elements.Montrer(fiche, trouvee.Marque != null);
            if (trouvee.Marque != null)
            {
                Elements.Poser(titreDeLaFiche, trouvee.Marque.Libelle);
                var textes = LectureDesMarques.Lignes(trouvee.Marque);
                for (var i = 0; i < lignes.Length; i++) Elements.Poser(lignes[i], textes[i]);
            }
            surChoix?.Invoke(Choisie);
        }
    }
}
