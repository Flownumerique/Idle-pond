using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// <summary>En haut d'Explorer (2026-12-28) : le représentant de l'eau basse, ce qu'il demande, ce qu'on lui cède.</summary>
    public sealed class CarteDuRepresentant
    {
        readonly VisualElement racine, remplissage, choix;
        readonly Label demande, avancee, promesse;
        readonly List<(double Part, VisualElement Puce)> puces = new List<(double, VisualElement)>();

        public CarteDuRepresentant(VisualElement racine, Action<double> ceder)
        {
            this.racine = racine;
            racine.Add(Elements.Texte("titre base", TextesDesRepresentants.Ecran.TITRE));
            demande = Ajouter("doux sm");
            choix = Elements.Conteneur("filtres");
            foreach (var part in Representants.CESSIONS)
            {
                var cedee = part;
                var puce = Elements.Conteneur("filtre", "ceder-" + Format.Pourcent(part));
                puce.Add(Elements.Texte("sm", PhrasesDuRepresentant.Cession(part)));
                puce.AddManipulator(new Clic(() => ceder(cedee)));
                choix.Add(puce);
                puces.Add((part, puce));
            }
            racine.Add(choix);
            var jauge = Elements.Conteneur("jauge");
            remplissage = Elements.Conteneur("jauge-remplissage");
            jauge.Add(remplissage);
            racine.Add(jauge);
            avancee = Ajouter("sm");
            promesse = Ajouter("doux sm");
            Elements.Montrer(racine, false);
        }

        Label Ajouter(string classes)
        {
            var texte = Elements.Texte(classes);
            racine.Add(texte);
            return texte;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var carte = PhrasesDuRepresentant.Lire(etat);
            Elements.Montrer(racine, carte != null);
            if (carte == null) return;
            Elements.Poser(demande, carte.Demande);
            Elements.Poser(avancee, carte.Avancee);
            Elements.Poser(promesse, carte.Promesse);
            Elements.RegleLaLargeur(remplissage, carte.Part);
            Elements.Montrer(choix, carte.Cession != null);
            foreach (var (part, puce) in puces) Elements.Marquer(puce, "actif", carte.Cession == part);
        }
    }
}
