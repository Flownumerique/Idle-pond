using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le journal qui raconte (2026-12-01, GDD §14.8 ; BACKEND lot 3) : en tête du tiroir de la
    /// Bibliothèque, qui, elle, inventorie. Les chapitres ouverts, le plus récent d'abord —
    /// c'est celui qu'on vient lire —, chacun sous le nom de son acte. Rien ne se dévoile d'un
    /// chapitre qui n'est pas ouvert : pas de silhouette, pas de compte. Le récit ne promet rien.
    ///
    /// Reconstruit seulement quand la table des chapitres change, ou quand ce qui est lu change.
    ///
    /// Ticket #25 (2026-12-07) : un chapitre ouvert depuis la dernière lecture porte la marque
    /// « nouveau », jusqu'à ce que la Bibliothèque se referme sur lui (`ToutLu`). Comme la
    /// pastille du dock, la mémoire est celle de la séance : au chargement, tout est lu.
    /// </summary>
    public sealed class JournalDuRecit
    {
        readonly VisualElement liste;
        readonly Label vide;
        object signature;
        HashSet<string> lus;
        EtatJeu dernier;

        /// Les chapitres ouverts, et ceux pas encore lus (ticket #39 : le sommaire les compte).
        public int Ouverts { get; private set; }
        public int Nouveaux { get; private set; }

        public JournalDuRecit(VisualElement parent)
        {
            parent.Add(Elements.Texte("titre base bibliotheque-titre", E.JOURNAL_RECIT));
            liste = Elements.Conteneur("liste journal-recit", "journal-recit");
            vide = Elements.Texte("doux sm", E.JOURNAL_VIDE, "journal-recit-vide");
            parent.Add(liste);
            parent.Add(vide);
        }

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;
            if (lus == null) lus = new HashSet<string>(etat.Permanent.Chapitres.Keys);
            if (ReferenceEquals(signature, etat.Permanent.Chapitres)) return;
            signature = etat.Permanent.Chapitres;
            liste.Clear();
            var ouverts = Recit.Ouverts(etat);
            Ouverts = ouverts.Count;
            Nouveaux = ouverts.Count(c => !lus.Contains(c.Id));
            Elements.Montrer(vide, ouverts.Count == 0);
            foreach (var chapitre in ouverts.Reverse())
            {
                var (titre, texte) = Textes.DuChapitre(chapitre.Id);
                var carte = Elements.Conteneur("carte journal-chapitre", "chapitre-" + chapitre.Id);
                if (!lus.Contains(chapitre.Id))
                {
                    carte.AddToClassList("journal-chapitre-nouveau");
                    carte.Add(Elements.Texte("mana xs gras journal-nouveau", E.JOURNAL_NOUVEAU));
                }
                carte.Add(Elements.Texte("doux xs journal-acte",
                    Format.Remplir(E.ACTE, Format.Romain(chapitre.Acte), Textes.TitreDeLActe(chapitre.Acte))));
                carte.Add(Elements.Texte("titre base", titre));
                carte.Add(Elements.Texte("sm journal-texte", texte));
                liste.Add(carte);
            }
        }

        /// La Bibliothèque se referme : ce qui y était ouvert est lu.
        public void ToutLu()
        {
            if (dernier == null || lus == null) return;
            var avant = lus.Count;
            lus.UnionWith(dernier.Permanent.Chapitres.Keys);
            if (lus.Count == avant) return;
            signature = null;
            Rafraichir(dernier);
        }

        /// Les chapitres marqués « nouveau » à l'instant.
        public bool EstNouveau(string chapitre) => lus != null && !lus.Contains(chapitre);
    }
}
