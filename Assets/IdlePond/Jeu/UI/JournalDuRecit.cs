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
    /// Reconstruit seulement quand la table des chapitres change.
    /// </summary>
    public sealed class JournalDuRecit
    {
        readonly VisualElement liste;
        readonly Label vide;
        object signature;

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
            if (ReferenceEquals(signature, etat.Permanent.Chapitres)) return;
            signature = etat.Permanent.Chapitres;
            liste.Clear();
            var ouverts = Recit.Ouverts(etat);
            Elements.Montrer(vide, ouverts.Count == 0);
            foreach (var chapitre in ouverts.Reverse())
            {
                var (titre, texte) = Textes.DuChapitre(chapitre.Id);
                var carte = Elements.Conteneur("carte journal-chapitre", "chapitre-" + chapitre.Id);
                carte.Add(Elements.Texte("doux xs journal-acte",
                    Format.Remplir(E.ACTE, Format.Romain(chapitre.Acte), Textes.TitreDeLActe(chapitre.Acte))));
                carte.Add(Elements.Texte("titre base", titre));
                carte.Add(Elements.Texte("sm journal-texte", texte));
                liste.Add(carte);
            }
        }
    }
}
