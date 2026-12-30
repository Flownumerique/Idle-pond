using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using B = IdlePond.Noyau.Donnees.TextesDeLaBoucle.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Une page de l'œuf où l'on prend ce qui reste pour toujours (étape 2, 2026-12-27) : ce qui se paie en
    /// savoir, dans l'ordre qu'on veut (2026-12-29), et le corail, nourri de fragments branche par branche (2026-12-30). En tête la
    /// réserve, puis ce qu'on peut prendre, puis ce qu'on a. La liste ne se refait que si ce qu'elle dit change.
    /// </summary>
    public sealed class PageDAcquis
    {
        readonly string nom;
        readonly Func<EtatJeu, string> reserve;
        readonly Func<EtatJeu, IReadOnlyList<PhrasesDeLaBoucle.Entree>> entrees;
        readonly Func<EtatJeu, string> suite;
        readonly string verbe;
        readonly Action<string> prendre;
        readonly Func<bool> estVisible;
        readonly Label compte, apres;
        readonly VisualElement liste;
        string signature;

        PageDAcquis(VisualElement racine, string nom, string titre, string intro, string verbe, Func<EtatJeu, string> reserve,
            Func<EtatJeu, IReadOnlyList<PhrasesDeLaBoucle.Entree>> entrees, Func<EtatJeu, string> suite, Action<string> prendre, Func<bool> estVisible)
        {
            this.nom = nom;
            this.reserve = reserve;
            this.entrees = entrees;
            this.suite = suite;
            this.verbe = verbe;
            this.prendre = prendre;
            this.estVisible = estVisible;
            racine.AddToClassList("panneau");
            var tete = Elements.Conteneur("rangee entre");
            tete.Add(Elements.Texte("titre doux lg", titre));
            compte = Elements.Texte("chiffre souffle sm", "", nom + "-reserve");
            tete.Add(compte);
            racine.Add(tete);
            racine.Add(Elements.Texte("doux sm", intro));
            liste = Elements.Conteneur("liste", nom + "-liste");
            racine.Add(liste);
            apres = Elements.Texte("doux sm", "", nom + "-suite");
            racine.Add(apres);
        }

        public static PageDAcquis DesSavoirs(VisualElement racine, Action<string> apprendre, Func<bool> estVisible) =>
            new PageDAcquis(racine, "savoirs", B.PAGE_SAVOIRS, B.SAVOIRS_INTRO, B.SAVOIR_APPRENDRE,
                e => Format.Remplir(B.SAVOIR_RESERVE, BoucleDesReliques.Acquis(e).Savoir),
                PhrasesDeLaBoucle.Savoirs, PhrasesDeLaBoucle.SuiteDesSavoirs, apprendre, estVisible);

        public static PageDAcquis DuCorail(VisualElement racine, Action<string> nourrir, Func<bool> estVisible) =>
            new PageDAcquis(racine, "corail", B.PAGE_CORAIL, B.CORAIL_INTRO, B.CORAIL_NOURRIR,
                e => Format.Remplir(B.CORAIL_RESERVE, BoucleDesReliques.Acquis(e).Fragments),
                PhrasesDeLaBoucle.Corail, e => CorailNourri.Entier(e) ? B.CORAIL_TOUT : null, nourrir, estVisible);

        public void Rafraichir(EtatJeu etat)
        {
            if (!BoucleDesReliques.Active(etat) || !estVisible()) return;
            Elements.Poser(compte, reserve(etat));
            var dite = suite(etat);
            Elements.Montrer(apres, dite != null);
            if (dite != null) Elements.Poser(apres, dite);

            var lues = entrees(etat);
            var cle = string.Join("|", lues.Select(l => l.Id + l.Nom + l.Etat + l.Manque + l.Payable));
            if (cle == signature) return;
            signature = cle;
            liste.Clear();
            string groupe = null;
            foreach (var entree in lues)
            {
                if (entree.Groupe != groupe && entree.Groupe != null) liste.Add(Elements.Texte("titre doux base", entree.Groupe));
                groupe = entree.Groupe;
                var carte = Elements.Conteneur("carte", nom + "-" + entree.Id);
                var tete = Elements.Conteneur("rangee entre");
                tete.Add(Elements.Texte("titre base", entree.Nom));
                tete.Add(Elements.Texte("doux sm", entree.Etat ?? entree.Prix));
                carte.Add(tete);
                carte.Add(Elements.Texte("doux sm", entree.Effet));
                if (entree.Manque != null) carte.Add(Elements.Texte("doux xs", entree.Manque));
                if (entree.Prix != null)
                {
                    var id = entree.Id;
                    var bouton = Elements.Conteneur("bouton bouton-souffle", nom + "-prendre");
                    bouton.Add(Elements.Texte("base", entree.Verbe ?? verbe));
                    Elements.Marquer(bouton, "inactif", !entree.Payable);
                    if (entree.Payable) bouton.AddManipulator(new Clic(() => prendre?.Invoke(id)));
                    carte.Add(bouton);
                }
                liste.Add(carte);
            }
        }
    }
}
