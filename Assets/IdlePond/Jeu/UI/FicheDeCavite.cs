using System;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La fiche d'une cavité dans Explorer (2026-12-16, #190, fiche N-4 « le passage des loches ») :
    /// une cible achetable posée dans la carte de son lieu, comme la fiche du refuge. Inconnue, elle
    /// ne se montre pas (aucun indice, aucune silhouette). Découverte : son nom, son état, ce que
    /// les loches montrent (une phrase de narrateur), l'effet en clair (l'amélioration qu'il propose, #190 Q3), le prix et « Ouvrir » avec
    /// sa raison d'attente (disponibilité commune, #56). Ouverte : un rappel, sans bouton.
    ///
    /// L'achat d'ouverture vit ici, jamais au toucher du décor (complément Explorer du
    /// 16 décembre). Aucune règle : le noyau tranche (`Reducteur.OuvrirUneCavite`), et un second
    /// appui ne paie rien. Une seule cavité dans cette tranche : ses textes sont les siens.
    /// </summary>
    public sealed class FicheDeCavite
    {
        public readonly VisualElement Racine;
        public readonly string Id;
        readonly Label libelleDEtat;
        readonly Label indice;
        readonly Label effet;
        readonly Label uneFois;
        readonly Label ouverte;
        readonly BoutonDAchat bouton;
        readonly VisualElement achat;

        public FicheDeCavite(string id, Action<string> surOuvrir)
        {
            Id = id;
            Racine = Elements.Conteneur("tuile fiche-de-cavite", "fiche-de-cavite-" + id);
            var tete = Elements.Conteneur("rangee entre cavite-tete");
            tete.Add(Elements.Texte("titre base cavite-nom", E.PASSAGE_DES_LOCHES_NOM));
            libelleDEtat = Elements.Texte("sm carte-de-lieu-etat", "", "cavite-etat-" + id);
            tete.Add(libelleDEtat);
            Racine.Add(tete);
            indice = Elements.Texte("doux sm", E.PASSAGE_DES_LOCHES_INDICE);
            effet = Elements.Texte("sm", E.PASSAGE_DES_LOCHES_EFFET);
            uneFois = Elements.Texte("doux xs", E.PASSAGE_DES_LOCHES_UNE_FOIS);
            ouverte = Elements.Texte("sm", E.PASSAGE_DES_LOCHES_TIENT, "cavite-ouverte-" + id);
            Racine.Add(indice);
            Racine.Add(effet);
            Racine.Add(uneFois);
            achat = Elements.Conteneur("ligne-d-achat cavite-achat", "cavite-achat-" + id);
            var infos = Elements.Conteneur("ligne-d-achat-infos");
            bouton = new BoutonDAchat("bouton-ouvrir bouton-compact", E.OUVRIR, () => surOuvrir?.Invoke(Id));
            bouton.Racine.name = "bouton-ouvrir-" + id;
            bouton.Cout.name = "cavite-prix-" + id;
            bouton.Cout.AddToClassList("cavite-prix");
            infos.Add(bouton.Cout);
            bouton.PoserLaRaisonDans(infos);
            achat.Add(infos);
            achat.Add(bouton.Racine);
            Racine.Add(achat);
            Racine.Add(ouverte);
            Elements.Montrer(Racine, false);
        }

        /// <summary>
        /// L'état du bouton : la disponibilité commune en mana. Le réducteur tranche, l'écran ne
        /// recopie pas sa règle : s'il accepte, le bouton est allumé ; s'il refuse un prix payable
        /// (le creux des loches fermé dans cette vie), c'est une condition.
        /// </summary>
        public static Disponibilite DisponibiliteDuBouton(EtatJeu etat, string id)
        {
            var cavite = RegistreDesCavites.ParId(id);
            var prix = Cavites.Prix(cavite);
            var d = Disponibilites.EnMana(etat, prix);
            var accepte = !ReferenceEquals(Reducteur.OuvrirUneCavite(etat, id), etat);
            if (accepte) return d with { Cause = CauseDeBlocage.Aucune };
            return d.Payable ? Disponibilites.SousCondition(prix, E.PASSAGE_DES_LOCHES_CONDITION) : d;
        }

        public void Rafraichir(EtatJeu etat)
        {
            // La boucle des reliques : cette cavité se fouille, elle ne s'achète plus (`FicheDeFouille`).
            var lu = BoucleDesReliques.Active(etat) ? EtatDeCavite.Inconnue : Cavites.Lire(etat, Id);
            Elements.Montrer(Racine, lu != EtatDeCavite.Inconnue);
            if (lu == EtatDeCavite.Inconnue) return;
            var decouverte = lu == EtatDeCavite.Decouverte;
            Elements.Poser(libelleDEtat, decouverte ? E.CAVITE_DECOUVERTE : E.CAVITE_OUVERTE);
            Elements.Montrer(indice, decouverte);
            Elements.Montrer(effet, decouverte);
            Elements.Montrer(uneFois, decouverte);
            Elements.Montrer(achat, decouverte);
            Elements.Montrer(bouton.Racine, decouverte);
            Elements.Montrer(ouverte, !decouverte);
            if (!decouverte)
            {
                Elements.Montrer(bouton.Raison, false);
                return;
            }
            var d = DisponibiliteDuBouton(etat, Id);
            Elements.Poser(bouton.Cout, Format.Cout(d.Prix));
            bouton.Expliquer(d);
        }
    }
}
