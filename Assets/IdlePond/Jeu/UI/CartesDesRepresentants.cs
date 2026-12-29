using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using T = IdlePond.Noyau.Donnees.TextesDesRepresentants.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// En haut d'Explorer (2026-12-28, 2026-12-29) : une carte par représentant rencontré, ce qu'il demande et les gestes
    /// possibles. Un geste sans retour pose sa question d'abord. Rien ne se montre avant le premier.
    /// </summary>
    public sealed class CartesDesRepresentants
    {
        readonly VisualElement racine;
        readonly Action<Func<EtatJeu, EtatJeu>> repondre;
        readonly List<(Label Avancee, VisualElement Jauge)> vivants = new List<(Label, VisualElement)>();
        string signature;
        /// Le geste qui attend sa confirmation : l'eau, puis le choix.
        string enSuspens;

        public CartesDesRepresentants(VisualElement racine, Action<Func<EtatJeu, EtatJeu>> repondre)
        {
            this.racine = racine;
            this.repondre = repondre;
            Elements.Montrer(racine, false);
        }

        static string Cle(PhrasesDesRepresentants.Carte carte, PhrasesDesRepresentants.Choix choix) => carte.Eau + "/" + choix.Id;

        public void Rafraichir(EtatJeu etat)
        {
            var cartes = PhrasesDesRepresentants.Lire(etat);
            Elements.Montrer(racine, cartes.Count > 0);
            // Ce qui change sans cesse se pose sur place ; le reste se rebâtit quand il change.
            var cle = enSuspens + "#" + string.Join("|", cartes.Select(c => c.Demande + (c.Part == null) + (c.Avancee == null)
                + string.Join(",", c.Choix.Select(x => x.Id + x.Actif + x.Confirmation))));
            if (cle != signature)
            {
                signature = cle;
                racine.Clear();
                vivants.Clear();
                foreach (var carte in cartes) racine.Add(Batir(carte));
            }
            for (var i = 0; i < cartes.Count; i++)
            {
                if (cartes[i].Avancee != null) Elements.Poser(vivants[i].Avancee, cartes[i].Avancee);
                if (cartes[i].Part is double part) Elements.RegleLaLargeur(vivants[i].Jauge, part);
            }
        }

        VisualElement Batir(PhrasesDesRepresentants.Carte carte)
        {
            var element = Elements.Conteneur("carte", "representant-" + carte.Eau);
            element.Add(Elements.Texte("titre base", carte.Titre));
            element.Add(Elements.Texte("doux sm", carte.Demande));
            var remplissage = Elements.Conteneur("jauge-remplissage");
            if (carte.Part != null)
            {
                var jauge = Elements.Conteneur("jauge");
                jauge.Add(remplissage);
                element.Add(jauge);
            }
            var avancee = Elements.Texte("sm");
            Elements.Montrer(avancee, carte.Avancee != null);
            element.Add(avancee);
            vivants.Add((avancee, remplissage));

            var question = carte.Choix.FirstOrDefault(c => Cle(carte, c) == enSuspens);
            var choix = Elements.Conteneur("filtres");
            if (question?.Confirmation != null)
            {
                element.Add(Elements.Texte("sm", question.Confirmation));
                choix.Add(Puce(carte.Eau + "-oui", T.OUI, false, () => { enSuspens = null; repondre(question.Geste); }));
                choix.Add(Puce(carte.Eau + "-non", T.NON, false, () => enSuspens = null));
            }
            else
                foreach (var c in carte.Choix)
                    choix.Add(Puce(carte.Eau + "-" + c.Id, c.Nom, c.Actif, () =>
                    {
                        if (c.Confirmation != null) enSuspens = Cle(carte, c);
                        else repondre(c.Geste);
                    }));
            if (choix.childCount > 0) element.Add(choix);
            element.Add(Elements.Texte("doux sm", carte.Promesse));
            return element;
        }

        static VisualElement Puce(string nom, string texte, bool actif, Action geste)
        {
            var puce = Elements.Conteneur("filtre", nom);
            puce.Add(Elements.Texte("sm", texte));
            puce.AddManipulator(new Clic(geste));
            Elements.Marquer(puce, "actif", actif);
            return puce;
        }
    }
}
