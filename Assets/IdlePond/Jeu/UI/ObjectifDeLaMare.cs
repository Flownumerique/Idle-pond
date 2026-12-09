using System;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// L'objectif posé sur la mare (ticket #40), sous le nom du lieu : une ligne, un compte, une
    /// jauge. Le toucher ouvre le panneau où l'on agit, s'il y en a un ; sinon le geste est sur
    /// la mare (Creuser). Une croix le replie en une pastille « Objectif », qu'un toucher rouvre ;
    /// le choix est gardé dans les réglages. Il est facultatif : masqué tant que le joueur ne l'a
    /// pas demandé dans les réglages (arbitrage du 2026-12-09). Jamais de quoi cacher l'eau : il est petit, et
    /// laisse passer les touchers à côté de lui.
    /// </summary>
    public sealed class ObjectifDeLaMare
    {
        readonly VisualElement racine;
        readonly VisualElement carte;
        readonly Label texte;
        readonly Label compte;
        readonly Label prix;
        readonly VisualElement rail;
        readonly VisualElement remplissage;
        readonly VisualElement pastille;
        readonly Func<bool> guidageEnCours;
        readonly Func<bool> demande;
        readonly Func<bool> replie;
        readonly Action<bool> replier;
        readonly Action<Tiroir> ouvrir;
        Objectifs.Objectif courant;

        public Objectifs.Objectif Courant => courant;

        public ObjectifDeLaMare(VisualElement racine, Func<bool> guidageEnCours, Func<bool> demande, Func<bool> replie, Action<bool> replier, Action<Tiroir> ouvrir)
        {
            this.racine = racine;
            this.guidageEnCours = guidageEnCours;
            this.demande = demande;
            this.replie = replie;
            this.replier = replier;
            this.ouvrir = ouvrir;
            racine.AddToClassList("objectif");

            carte = Elements.Conteneur("objectif-carte", "objectif-carte");
            var tete = Elements.Conteneur("objectif-tete");
            texte = Elements.Texte("sm objectif-texte", "", "objectif-texte");
            tete.Add(texte);
            var fermer = Elements.Conteneur("objectif-replier", "objectif-replier");
            fermer.Add(new Icone(Icones.CROIX));
            fermer.tooltip = E.OBJECTIF_REPLIER;
            fermer.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            fermer.AddManipulator(new Clickable(() => this.replier?.Invoke(true)));
            tete.Add(fermer);
            carte.Add(tete);
            var pied = Elements.Conteneur("objectif-pied");
            rail = Elements.Conteneur("rail-de-seuil objectif-rail");
            remplissage = Elements.Conteneur("rail-de-seuil-remplissage");
            rail.Add(remplissage);
            pied.Add(rail);
            compte = Elements.Texte("chiffre doux xs objectif-compte", "", "objectif-compte");
            pied.Add(compte);
            prix = Elements.Texte("chiffre mana xs objectif-prix", "", "objectif-prix");
            pied.Add(prix);
            carte.Add(pied);
            carte.AddManipulator(new Clickable(() =>
            {
                if (courant != null && courant.Ouvrir != Tiroir.Aucun) this.ouvrir?.Invoke(courant.Ouvrir);
            }));
            racine.Add(carte);

            pastille = Elements.Conteneur("objectif-pastille", "objectif-pastille");
            pastille.Add(Elements.Texte("xs", E.OBJECTIF));
            pastille.AddManipulator(new Clickable(() => this.replier?.Invoke(false)));
            racine.Add(pastille);
            Elements.Montrer(racine, false);
        }

        public void Rafraichir(EtatJeu etat)
        {
            courant = demande != null && demande()
                ? Objectifs.Choisir(etat, guidageEnCours != null && guidageEnCours())
                : null;
            Elements.Montrer(racine, courant != null);
            if (courant == null) return;
            var estReplie = replie != null && replie();
            Elements.Montrer(carte, !estReplie);
            Elements.Montrer(pastille, estReplie);
            if (estReplie) return;
            Elements.Poser(texte, courant.Texte);
            Elements.Marquer(carte, "objectif-actionnable", courant.Ouvrir != Tiroir.Aucun);
            Elements.Montrer(rail, courant.Part.HasValue);
            if (courant.Part.HasValue) Elements.RegleLaLargeur(remplissage, courant.Part.Value);
            Elements.Montrer(compte, courant.Compte != null);
            if (courant.Compte != null) Elements.Poser(compte, courant.Compte);
            Elements.Montrer(prix, courant.Prix.HasValue);
            if (courant.Prix.HasValue) Elements.Poser(prix, Format.Remplir(E.OBJECTIF_PRIX, Format.Cout(courant.Prix.Value)));
        }
    }
}
