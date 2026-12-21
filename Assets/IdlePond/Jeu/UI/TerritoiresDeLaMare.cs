using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Sélecteur unique, commun aux onglets ; aucune caméra ni transaction dans ce composant.
    public sealed class TerritoiresDeLaMare
    {
        public VisualElement Racine { get; }
        public VisualElement Controles { get; }
        readonly Label gere;
        readonly Label observe;
        readonly VisualElement choix;
        readonly Dictionary<string, VisualElement> boutons = new Dictionary<string, VisualElement>();
        readonly VisualElement visiter;

        public TerritoiresDeLaMare(VisualElement parent, Action<string> selectionner, Action visiter)
        {
            var racine = Elements.Conteneur("mare-territoires", "mare-territoires");
            Racine = racine;
            gere = Elements.Texte("titre base", "", "mare-territoire-gere");
            observe = Elements.Texte("doux xs", "", "mare-territoire-observe");
            racine.Add(gere);
            Controles = Elements.Conteneur("mare-territoires-controles");
            Controles.Add(observe);
            choix = Elements.Conteneur("filtres", "mare-choix-territoire");
            foreach (var lieu in Assises.Toutes)
            {
                var id = lieu.Id;
                var bouton = Elements.Conteneur("filtre", "mare-territoire-" + id);
                bouton.Add(Elements.Texte("sm", Format.NomDeLAssiseCapitale(id)));
                bouton.AddManipulator(new Clic(() => selectionner(id)));
                boutons[id] = bouton;
                choix.Add(bouton);
            }
            Controles.Add(choix);
            this.visiter = Elements.Conteneur("lien", "mare-observer-territoire");
            this.visiter.Add(Elements.Texte("sm", E.MARE_OBSERVER_LE_TERRITOIRE));
            this.visiter.AddManipulator(new Clic(visiter));
            Controles.Add(this.visiter);
            racine.Add(Controles);
            parent.Insert(1, racine);
        }

        public void Rafraichir(EtatJeu etat, ContexteDeLaMare contexte, int? bandeObservee, int? bandeDuHeros)
        {
            var regarde = ContexteDeLaMare.Observe(etat, bandeObservee);
            var heros = ContexteDeLaMare.Observe(etat, bandeDuHeros);
            Elements.Poser(gere, Format.Remplir(E.MARE_TERRITOIRE_GERE, Format.NomDeLAssiseCapitale(contexte.Lieu)));
            Elements.Poser(observe, Format.Remplir(E.MARE_CONTEXTE, Format.NomDeLAssiseCapitale(regarde), Format.NomDeLAssiseCapitale(heros)));
            Elements.Montrer(observe, contexte.Lieu != regarde || contexte.Lieu != heros);
            Elements.Montrer(choix, ContexteDeLaMare.Accessibles(etat).Count > 1);
            Elements.Montrer(visiter, contexte.Lieu != regarde);
            foreach (var paire in boutons)
            {
                Elements.Montrer(paire.Value, ContexteDeLaMare.Accessible(etat, paire.Key));
                Elements.Marquer(paire.Value, "actif", paire.Key == contexte.Lieu);
            }
        }
    }
}
