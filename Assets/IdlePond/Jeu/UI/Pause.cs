using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le menu pause (2026-12-01) : la roue de la barre l'ouvre, Échap aussi — et le bouton
    /// Retour d'Android. Une couche comme celle de l'accueil, la mare vivante derrière le
    /// voile : **la partie continue**, un idle ne s'arrête pas pour un menu (décidé par
    /// l'auteur le 2026-12-01). « Pause » est la pause du joueur, pas celle de la mare.
    ///
    /// Quatre gestes — reprendre, régler, revenir à l'écran d'accueil, quitter (hors mobile
    /// et navigateur) — et, en dessous, les réglages qu'on veut changer sans chercher : le
    /// son, l'économie d'énergie, et les vibrations sur un téléphone. Ils passent par le
    /// magasin, comme dans le tiroir : les deux se répondent.
    ///
    /// Les réglages s'ouvrent dans le tiroir, par-dessus : la couche s'efface le temps qu'il
    /// soit ouvert, et le refermer la ramène (`Recouvrir`), comme pour l'accueil.
    /// </summary>
    public sealed class Pause
    {
        const long DUREE_DU_FONDU_MS = 250;

        readonly VisualElement racine;
        readonly MagasinDeReglages magasin;
        readonly Func<bool> mouvementReduit;
        readonly Action surReprise;
        readonly List<Action<Reglages>> rafraichisseurs = new List<Action<Reglages>>();

        /// Vrai de l'ouverture à la reprise, y compris pendant que les réglages la recouvrent.
        public bool Ouverte { get; private set; }

        public Pause(VisualElement racine, MagasinDeReglages magasin, bool mobile,
            Action reglages, Action ecranDAccueil, bool quitterDisponible, Action quitter, Func<bool> mouvementReduit,
            Action surReprise, Action<VueDeLaMare> surVue = null)
        {
            this.racine = racine;
            this.surReprise = surReprise;
            this.magasin = magasin;
            this.mouvementReduit = mouvementReduit;
            racine.AddToClassList("accueil");
            racine.AddToClassList("pause");

            var colonne = Elements.Conteneur("accueil-colonne");
            colonne.Add(Elements.Texte("titre pause-titre", E.PAUSE));
            colonne.Add(Elements.Texte("doux base accueil-sous-titre pause-sous-titre", E.PAUSE_SOUS_TITRE));

            // Refonte UI, phase 5 : le menu de l'accueil, dans le même cadre pixel ; les gestes
            // secondaires vont par paires.
            var menu = Elements.Conteneur("accueil-menu", "pause-menu");
            var reprendre = Elements.Conteneur("bouton accueil-principal", "pause-reprendre");
            reprendre.Add(Elements.Texte("base titre accueil-principal-texte", E.REPRENDRE));
            reprendre.AddManipulator(new Clic(Fermer));
            menu.Add(reprendre);
            // Ticket #46 : regarder la mare sans l'interface, ou avec le seul mana.
            if (surVue != null)
            {
                var vues = Elements.Conteneur("accueil-paire");
                vues.Add(BoutonSobre(E.CONTEMPLER_LA_MARE, "pause-contempler", () => surVue(VueDeLaMare.Contemplation)));
                vues.Add(BoutonSobre(E.AFFICHAGE_MINIMAL, "pause-minimal", () => surVue(VueDeLaMare.Minimaliste)));
                menu.Add(vues);
            }
            var paire = Elements.Conteneur("accueil-paire");
            paire.Add(BoutonSobre(E.REGLAGES, "pause-reglages", reglages));
            paire.Add(BoutonSobre(E.ECRAN_D_ACCUEIL, "pause-accueil", ecranDAccueil));
            menu.Add(paire);
            if (quitterDisponible) menu.Add(BoutonSobre(E.QUITTER, "pause-quitter", quitter));
            colonne.Add(menu);

            var rapides = Elements.Conteneur("carte pause-rapides");
            rapides.Add(Elements.Texte("doux sm", E.REGLAGES_RAPIDES));
            var puces = Elements.Conteneur("filtres pause-puces");
            Bascule(puces, E.SON_COUPE, "pause-muet", Icones.HAUT_PARLEUR, r => r.Muet, (r, v) => r with { Muet = v });
            Bascule(puces, E.ECONOMIE_D_ENERGIE, "pause-economie", Icones.PILE, r => r.EconomieDEnergie, (r, v) => r with { EconomieDEnergie = v });
            if (mobile) Bascule(puces, E.VIBRATIONS, "pause-vibrations", Icones.VIBREUR, r => r.Vibrations, (r, v) => r with { Vibrations = v });
            rapides.Add(puces);
            colonne.Add(rapides);

            // Revue #66 : l'état de la sauvegarde, dit tel qu'il est — jamais un vert de façade.
            var sauvegarde = Elements.Texte("doux sm pause-sauvegarde", "", "pause-sauvegarde");
            colonne.Add(sauvegarde);
            void LireLaSauvegarde() =>
                Elements.Poser(sauvegarde, Format.EtatDeSauvegarde(SuiviDeSauvegarde.DeLaSeance, Format.HeureLocale));
            LireLaSauvegarde();
            sauvegarde.schedule.Execute(() => { if (Ouverte) LireLaSauvegarde(); }).Every(1000);

            racine.Add(colonne);
            Elements.Montrer(racine, false);
            Rafraichir(magasin.Courants);
        }

        static VisualElement BoutonSobre(string libelle, string nom, Action agir)
        {
            var bouton = Elements.Conteneur("bouton bouton-sobre", nom);
            bouton.Add(Elements.Texte("base titre", libelle));
            bouton.AddManipulator(new Clic(agir));
            return bouton;
        }

        /// Une puce qui s'allume quand le réglage est vrai ; la toucher l'inverse. Son état se
        /// lit aussi en toutes lettres (« Son coupé : Oui ») : la couleur seule ne suffit pas (#66).
        void Bascule(VisualElement parent, string libelle, string nom, string[] pictogramme,
            Func<Reglages, bool> lire, Func<Reglages, bool, Reglages> ecrire)
        {
            var puce = Elements.Conteneur("filtre pause-bascule", nom);
            puce.Add(new Icone(pictogramme));
            var texte = Elements.Texte("sm", libelle, nom + "-etat");
            puce.Add(texte);
            puce.AddManipulator(new Clic(() => magasin.Modifier(r => ecrire(r, !lire(r)))));
            parent.Add(puce);
            rafraichisseurs.Add(r =>
            {
                Elements.Marquer(puce, "actif", lire(r));
                Elements.Poser(texte, Format.Remplir(E.BASCULE_ETAT, libelle, lire(r) ? E.OUI : E.NON));
            });
        }

        public void Rafraichir(Reglages r)
        {
            foreach (var rafraichir in rafraichisseurs) rafraichir(r);
        }

        public void Ouvrir()
        {
            Ouverte = true;
            racine.RemoveFromClassList("accueil-sortant");
            Elements.Montrer(racine, true);
            CacherLeJeu(true);
        }

        /// Reprendre : la couche se fond, puis disparaît.
        public void Fermer()
        {
            if (!Ouverte) return;
            Ouverte = false;
            racine.AddToClassList("accueil-sortant");
            CacherLeJeu(false);
            surReprise?.Invoke();
            racine.schedule.Execute(() =>
            {
                if (!Ouverte) Elements.Montrer(racine, false);
            }).StartingIn(mouvementReduit() ? 0 : DUREE_DU_FONDU_MS);
        }

        /// Le tiroir des réglages passe devant : la couche s'efface le temps qu'il soit ouvert.
        public void Recouvrir(bool tiroirOuvert)
        {
            if (!Ouverte) return;
            Elements.Montrer(racine, !tiroirOuvert);
            CacherLeJeu(!tiroirOuvert);
        }

        /// Sans fondu : l'écran d'accueil prend la place d'un coup.
        public void Effacer()
        {
            Ouverte = false;
            Elements.Montrer(racine, false);
            CacherLeJeu(false);
        }

        void CacherLeJeu(bool cache) => racine.parent?.EnableInClassList("pause-ouverte", cache);
    }
}
