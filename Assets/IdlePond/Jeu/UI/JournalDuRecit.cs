using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le journal qui raconte (2026-12-01, GDD §14.8 ; BACKEND lot 3), dans le rayon Récit de
    /// la Bibliothèque. Rien ne se dévoile d'un chapitre qui n'est pas ouvert : pas de
    /// silhouette, pas de compte, pas d'acte futur. Le récit ne promet rien.
    ///
    /// Revue Carnet (2026-12-08) :
    /// - un sommaire chronologique — les actes ouverts dans l'ordre canonique, leurs chapitres
    ///   dans l'ordre du registre —, le dernier chapitre mis en avant à part ;
    /// - un lecteur, un chapitre à la fois, précédent et suivant parmi les seuls ouverts ;
    /// - un chapitre est lu quand on l'ouvre dans le lecteur, et seulement alors : fermer la
    ///   Bibliothèque, visiter un autre rayon ou recevoir l'annonce ne marque rien.
    /// La mémoire reste celle de la séance : au chargement, ce qui est déjà ouvert est lu.
    /// </summary>
    public sealed class JournalDuRecit
    {
        readonly VisualElement sommaire;
        readonly VisualElement dernierChapitre;
        readonly VisualElement liste;
        readonly Label vide;
        readonly VisualElement lecteur;
        readonly Label lecteurActe;
        readonly Label lecteurTitre;
        readonly Label lecteurTexte;
        readonly VisualElement precedent;
        readonly VisualElement suivant;
        object signature;
        HashSet<string> lus;
        EtatJeu dernier;
        List<Chapitre> ouverts = new List<Chapitre>();

        /// Les chapitres ouverts, et ceux pas encore lus (ticket #39 : le sommaire les compte).
        public int Ouverts { get; private set; }
        public int Nouveaux { get; private set; }

        /// Le dernier chapitre ouvert, que l'accueil du Carnet met en avant ; null s'il n'y en a pas.
        public Chapitre Dernier => ouverts.Count > 0 ? ouverts[ouverts.Count - 1] : null;

        /// Le chapitre ouvert dans le lecteur ; null sur le sommaire.
        public string EnLecture { get; private set; }

        /// Prévenu quand le lecteur s'ouvre ou se ferme : la racine remonte le tiroir en haut.
        public Action SurLecture;

        public JournalDuRecit(VisualElement parent)
        {
            sommaire = Elements.Conteneur("journal-sommaire", "journal-sommaire");
            sommaire.Add(Elements.Texte("titre base bibliotheque-titre", E.JOURNAL_RECIT));
            dernierChapitre = Elements.Conteneur("journal-dernier", "journal-dernier");
            sommaire.Add(dernierChapitre);
            liste = Elements.Conteneur("liste journal-recit", "journal-recit");
            vide = Elements.Texte("doux sm", E.JOURNAL_VIDE, "journal-recit-vide");
            sommaire.Add(liste);
            sommaire.Add(vide);
            parent.Add(sommaire);

            lecteur = Elements.Conteneur("carte journal-lecteur", "journal-lecteur");
            var retour = Elements.Conteneur("lien journal-retour", "journal-retour");
            retour.Add(Elements.Texte("sm", E.JOURNAL_TOUS_LES_CHAPITRES));
            retour.AddManipulator(new Clickable(() => Lire(null)));
            lecteur.Add(retour);
            lecteurActe = Elements.Texte("doux xs journal-acte", "", "journal-lecteur-acte");
            lecteurTitre = Elements.Texte("titre lg", "", "journal-lecteur-titre");
            lecteurTexte = Elements.Texte("base journal-lecteur-texte", "", "journal-lecteur-texte");
            lecteur.Add(lecteurActe);
            lecteur.Add(lecteurTitre);
            lecteur.Add(lecteurTexte);
            var navigation = Elements.Conteneur("rangee entre journal-navigation");
            precedent = Elements.Conteneur("lien journal-precedent", "journal-precedent");
            precedent.Add(Elements.Texte("sm", E.JOURNAL_PRECEDENT));
            precedent.AddManipulator(new Clickable(() => Voisin(-1)));
            suivant = Elements.Conteneur("lien journal-suivant", "journal-suivant");
            suivant.Add(Elements.Texte("sm", E.JOURNAL_SUIVANT));
            suivant.AddManipulator(new Clickable(() => Voisin(1)));
            navigation.Add(precedent);
            navigation.Add(suivant);
            lecteur.Add(navigation);
            parent.Add(lecteur);
            Elements.Montrer(lecteur, false);
        }

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;
            if (lus == null) lus = new HashSet<string>(etat.Permanent.Chapitres.Keys);
            if (ReferenceEquals(signature, etat.Permanent.Chapitres)) return;
            signature = etat.Permanent.Chapitres;
            Reconstruire();
        }

        void Reconstruire()
        {
            ouverts = Recit.Ouverts(dernier).ToList();
            Ouverts = ouverts.Count;
            Nouveaux = ouverts.Count(c => !lus.Contains(c.Id));
            Elements.Montrer(vide, ouverts.Count == 0);

            // Le dernier chapitre ouvert, en avant ; il n'est pas compté deux fois.
            dernierChapitre.Clear();
            Elements.Montrer(dernierChapitre, ouverts.Count > 0);
            if (ouverts.Count > 0)
            {
                dernierChapitre.Add(Elements.Texte("doux xs journal-dernier-titre", E.JOURNAL_DERNIER));
                dernierChapitre.Add(Carte(ouverts[ouverts.Count - 1], "journal-dernier-carte", avecExtrait: true));
            }

            liste.Clear();
            foreach (var acte in ouverts.GroupBy(c => c.Acte).OrderBy(g => g.Key))
            {
                liste.Add(Elements.Texte("doux xs journal-acte journal-acte-tete",
                    Format.Remplir(E.ACTE, Format.Romain(acte.Key), Textes.TitreDeLActe(acte.Key))));
                foreach (var chapitre in acte) liste.Add(Carte(chapitre, null, avecExtrait: false));
            }
            if (EnLecture != null) PoserLeLecteur();
        }

        VisualElement Carte(Chapitre chapitre, string nom, bool avecExtrait)
        {
            var (titre, texte) = Textes.DuChapitre(chapitre.Id);
            var carte = Elements.Conteneur("carte journal-chapitre", nom ?? "chapitre-" + chapitre.Id);
            if (!lus.Contains(chapitre.Id))
            {
                carte.AddToClassList("journal-chapitre-nouveau");
                carte.Add(Elements.Texte("mana xs gras journal-nouveau", E.JOURNAL_NOUVEAU));
            }
            if (avecExtrait)
                carte.Add(Elements.Texte("doux xs journal-acte",
                    Format.Remplir(E.ACTE, Format.Romain(chapitre.Acte), Textes.TitreDeLActe(chapitre.Acte))));
            carte.Add(Elements.Texte("titre base", titre));
            if (avecExtrait) carte.Add(Elements.Texte("sm journal-texte journal-extrait", Extrait(texte)));
            var id = chapitre.Id;
            carte.AddManipulator(new Clickable(() => Lire(id)));
            return carte;
        }

        static string Extrait(string texte)
        {
            const int LONGUEUR = 140;
            if (texte == null || texte.Length <= LONGUEUR) return texte;
            var coupe = texte.LastIndexOf(' ', LONGUEUR);
            return texte.Substring(0, coupe > 0 ? coupe : LONGUEUR) + "…";
        }

        /// <summary>
        /// Ouvre un chapitre dans le lecteur (null : revient au sommaire). Un chapitre qui n'est
        /// pas ouvert ne s'ouvre pas. L'ouvrir le marque lu — c'est le seul geste qui le fait.
        /// </summary>
        public void Lire(string chapitre)
        {
            if (chapitre != null && (dernier == null || ouverts.All(c => c.Id != chapitre))) return;
            EnLecture = chapitre;
            Elements.Montrer(sommaire, chapitre == null);
            Elements.Montrer(lecteur, chapitre != null);
            if (chapitre != null)
            {
                PoserLeLecteur();
                if (lus.Add(chapitre)) Reconstruire();
            }
            SurLecture?.Invoke();
        }

        void PoserLeLecteur()
        {
            var indice = ouverts.FindIndex(c => c.Id == EnLecture);
            if (indice < 0) return;
            var chapitre = ouverts[indice];
            var (titre, texte) = Textes.DuChapitre(chapitre.Id);
            Elements.Poser(lecteurActe, Format.Remplir(E.ACTE, Format.Romain(chapitre.Acte), Textes.TitreDeLActe(chapitre.Acte)));
            Elements.Poser(lecteurTitre, titre);
            Elements.Poser(lecteurTexte, texte);
            Elements.Montrer(precedent, indice > 0);
            Elements.Montrer(suivant, indice < ouverts.Count - 1);
        }

        void Voisin(int pas)
        {
            var indice = ouverts.FindIndex(c => c.Id == EnLecture) + pas;
            if (indice >= 0 && indice < ouverts.Count) Lire(ouverts[indice].Id);
        }

        /// Les chapitres marqués « nouveau » à l'instant.
        public bool EstNouveau(string chapitre) => lus != null && !lus.Contains(chapitre);
    }
}
