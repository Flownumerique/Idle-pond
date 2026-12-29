using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using T = IdlePond.Noyau.Donnees.TextesDuRoyaume.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Mare ▸ Royaume (phase 4, 2026-12-28) : la réserve, l'ouvrage en chantier, et une carte par peuple
    /// avec ses quatre tâches. Les cartes ne se refont que si les peuples, les tâches ou les ouvrages changent.
    /// </summary>
    public sealed class PageDuRoyaume
    {
        readonly Action<string, Tache> confier;
        readonly Func<bool> estVisible;
        readonly Label seuil, reserve, temps, reste, entente, chantier, effet, avancee;
        readonly VisualElement remplissage, peuples, debout;
        string signature;

        public PageDuRoyaume(VisualElement racine, Action<string, Tache> confier, Func<bool> estVisible)
        {
            this.confier = confier;
            this.estVisible = estVisible;
            racine.AddToClassList("panneau");
            var tete = Elements.Conteneur("rangee entre");
            tete.Add(Elements.Texte("titre doux lg", T.PAGE));
            seuil = Ajouter(tete, "chiffre sm", "royaume-seuil");
            racine.Add(tete);
            racine.Add(Elements.Texte("doux sm", T.INTRO));
            racine.Add(Elements.Texte("doux sm", PhrasesDuRoyaume.Niveaux()));
            racine.Add(Elements.Texte("doux sm", PhrasesDuRoyaume.Seuils()));

            var pierre = Elements.Conteneur("carte", "royaume-reserve");
            reserve = Ajouter(pierre, "titre base");
            var jauge = Elements.Conteneur("jauge");
            remplissage = Elements.Conteneur("jauge-remplissage");
            jauge.Add(remplissage);
            pierre.Add(jauge);
            temps = Ajouter(pierre, "doux sm");
            reste = Ajouter(pierre, "doux xs");
            racine.Add(pierre);

            var ouvrage = Elements.Conteneur("carte", "royaume-chantier");
            chantier = Ajouter(ouvrage, "titre base");
            effet = Ajouter(ouvrage, "doux sm");
            avancee = Ajouter(ouvrage, "doux sm");
            racine.Add(ouvrage);

            entente = Ajouter(racine, "sm", "royaume-entente");
            peuples = Elements.Conteneur("liste", "royaume-peuples");
            racine.Add(peuples);
            debout = Elements.Conteneur("liste", "royaume-ouvrages");
            racine.Add(debout);
        }

        static Label Ajouter(VisualElement parent, string classes, string nom = null)
        {
            var texte = Elements.Texte(classes, "", nom);
            parent.Add(texte);
            return texte;
        }

        static void Dire(Label texte, string phrase)
        {
            Elements.Montrer(texte, phrase != null);
            if (phrase != null) Elements.Poser(texte, phrase);
        }

        public void Rafraichir(EtatJeu etat)
        {
            if (!estVisible() || !PhrasesDuRoyaume.Visible(etat)) return;
            var page = PhrasesDuRoyaume.Lire(etat);
            Dire(seuil, page.Seuil);
            Dire(reserve, page.Reserve);
            Elements.RegleLaLargeur(remplissage, page.Part);
            Dire(temps, page.Temps);
            Dire(reste, page.Reste);
            Dire(entente, page.Entente);
            Dire(chantier, page.Chantier);
            Dire(effet, page.Effet);
            Dire(avancee, page.Avancee);

            var cle = string.Join("|", page.Peuples.Select(p => p.Lieu + p.Tache)) + "#" + page.Debout.Count;
            if (cle == signature) return;
            signature = cle;
            peuples.Clear();
            foreach (var peuple in page.Peuples) peuples.Add(Carte(peuple));
            if (page.Peuples.Count > 0)
                foreach (Tache tache in Enum.GetValues(typeof(Tache))) peuples.Add(Elements.Texte("doux xs", TextesDuRoyaume.EffetDeLaTache(tache)));
            debout.Clear();
            foreach (var (nom, fait) in page.Debout)
            {
                var carte = Elements.Conteneur("carte");
                var tete = Elements.Conteneur("rangee entre");
                tete.Add(Elements.Texte("titre base", nom));
                tete.Add(Elements.Texte("doux sm", T.OUVRAGE_DEBOUT));
                carte.Add(tete);
                carte.Add(Elements.Texte("doux sm", fait));
                debout.Add(carte);
            }
        }

        VisualElement Carte(PhrasesDuRoyaume.Peuple peuple)
        {
            var carte = Elements.Conteneur("carte", "royaume-" + peuple.Lieu);
            var tete = Elements.Conteneur("rangee entre");
            tete.Add(Elements.Texte("titre base", peuple.Nom));
            tete.Add(Elements.Texte("doux sm", peuple.Don));
            carte.Add(tete);
            var choix = Elements.Conteneur("filtres");
            foreach (Tache tache in Enum.GetValues(typeof(Tache)))
            {
                var confiee = tache;
                var puce = Elements.Conteneur("filtre", "royaume-" + peuple.Lieu + "-" + tache.ToString().ToLowerInvariant());
                puce.Add(Elements.Texte("sm", TextesDuRoyaume.NomDeLaTache(tache)));
                puce.AddManipulator(new Clic(() => confier(peuple.Lieu, confiee)));
                Elements.Marquer(puce, "actif", peuple.Tache == tache);
                choix.Add(puce);
            }
            carte.Add(choix);
            return carte;
        }
    }
}
