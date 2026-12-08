using System;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// L'écran d'accueil (spec du 2026-10-08) : une couche posée sur toute l'interface, la
    /// mare dessinée vivant derrière un voile. Le titre, ce qu'on sait de la partie, et
    /// les gestes : continuer (ou commencer), régler, la sauvegarde et ses données, quitter.
    ///
    /// Revue #66 : aucune action destructive à côté du bouton principal. Recommencer (Effacer la
    /// partie) vit dans Sauvegarde et données, avec l'import d'un code et la copie de secours.
    ///
    /// La partie avance pendant ce temps — un idle ne s'arrête pas pour un menu. Ouvrir les
    /// réglages efface la couche le temps du tiroir ; le refermer la ramène.
    /// </summary>
    public sealed class Accueil
    {
        const long DUREE_DU_FONDU_MS = 400;

        readonly VisualElement racine;
        readonly Func<bool> mouvementReduit;
        readonly Action surEntree;
        readonly Label principal;
        readonly VisualElement resume;
        readonly Label lieu;
        readonly Label mana;
        readonly Label absence;
        readonly Label vie;
        readonly Label avertissement;

        /// Vrai tant que le joueur n'est pas entré dans la mare.
        public bool Ouvert { get; private set; }

        /// `surEntree` : appelé quand le joueur entre dans la mare (ce qui attendait, comme
        /// les annonces de succès, peut alors se montrer).
        public Accueil(VisualElement racine, Action gererLaPartie, Action reglages,
            bool quitterDisponible, Action quitter, string version, Func<bool> mouvementReduit, Action surEntree)
        {
            this.racine = racine;
            this.mouvementReduit = mouvementReduit;
            this.surEntree = surEntree;
            racine.AddToClassList("accueil");

            var colonne = Elements.Conteneur("accueil-colonne");
            colonne.Add(Elements.Texte("titre accueil-titre", E.TITRE));
            colonne.Add(Elements.Texte("doux base accueil-sous-titre", E.ACCUEIL_SOUS_TITRE));

            resume = Elements.Conteneur("carte accueil-resume", "accueil-resume");
            lieu = Elements.Texte("titre lg");
            mana = Elements.Texte("chiffre mana base");
            absence = Elements.Texte("doux sm");
            vie = Elements.Texte("doux sm", "", "accueil-vie");
            resume.Add(lieu);
            resume.Add(mana);
            resume.Add(vie);
            resume.Add(absence);
            colonne.Add(resume);

            avertissement = Elements.Texte("carte base accueil-avertissement", "", "accueil-avertissement");
            colonne.Add(avertissement);

            var bouton = Elements.Conteneur("bouton accueil-principal", "accueil-principal");
            principal = Elements.Texte("base titre accueil-principal-texte", "", "accueil-principal-libelle");
            bouton.Add(principal);
            bouton.AddManipulator(new Clickable(Entrer));
            colonne.Add(bouton);

            colonne.Add(BoutonSobre(E.REGLAGES, "accueil-reglages", reglages));
            colonne.Add(BoutonSobre(E.ACCUEIL_GERER_LA_PARTIE, "accueil-partie", gererLaPartie));
            if (quitterDisponible) colonne.Add(BoutonSobre(E.QUITTER, "accueil-quitter", quitter));

            racine.Add(colonne);
            racine.Add(Elements.Texte("tu xs accueil-version", version, "accueil-version"));
            Elements.Montrer(racine, false);
        }

        static VisualElement BoutonSobre(string libelle, string nom, Action agir)
        {
            var bouton = Elements.Conteneur("bouton bouton-sobre", nom);
            bouton.Add(Elements.Texte("base titre", libelle));
            bouton.AddManipulator(new Clickable(agir));
            return bouton;
        }

        public void Ouvrir(ResumeDeLaPartie r)
        {
            Elements.Poser(principal, r.Principal);
            Elements.Montrer(resume, r.Lieu != null);
            Elements.Poser(lieu, r.Lieu ?? "");
            Elements.Poser(mana, r.Mana ?? "");
            Elements.Poser(absence, r.Absence ?? "");
            Elements.Montrer(absence, r.Absence != null);
            Elements.Poser(vie, r.Vie ?? "");
            Elements.Montrer(vie, r.Vie != null);
            Elements.Poser(avertissement, r.Avertissement ?? "");
            Elements.Montrer(avertissement, r.Avertissement != null);
            Ouvert = true;
            racine.RemoveFromClassList("accueil-sortant");
            Elements.Montrer(racine, true);
            CacherLeJeu(true);
        }

        /// Le tiroir des réglages ouvert depuis l'accueil passe devant : la couche s'efface
        /// le temps qu'il soit ouvert.
        public void Recouvrir(bool tiroirOuvert)
        {
            if (!Ouvert) return;
            Elements.Montrer(racine, !tiroirOuvert);
            CacherLeJeu(!tiroirOuvert);
        }

        /// <summary>
        /// Sous l'accueil, seule la mare dessinée se voit : la barre, le dock et le bouton
        /// de creusement s'effacent (classe sur la racine de l'interface, styles dans
        /// `Mare.uss`), sans quoi ils transparaîtraient sous le voile.
        /// </summary>
        void CacherLeJeu(bool cache) => racine.parent?.EnableInClassList("accueil-ouvert", cache);

        /// Entrée, au clavier (2026-12-01) : le geste du bouton principal.
        public void Continuer() => Entrer();

        /// Entrer dans la mare : la couche se fond, puis disparaît.
        void Entrer()
        {
            if (!Ouvert) return;
            Ouvert = false;
            racine.AddToClassList("accueil-sortant");
            CacherLeJeu(false);
            surEntree();
            var duree = mouvementReduit() ? 0 : DUREE_DU_FONDU_MS;
            racine.schedule.Execute(() =>
            {
                if (!Ouvert) Elements.Montrer(racine, false);
            }).StartingIn(duree);
        }
    }
}
