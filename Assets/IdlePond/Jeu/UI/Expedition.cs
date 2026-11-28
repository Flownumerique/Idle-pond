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
    /// L'expédition, sous la fiche d'une tribu convaincue (spec du 2026-11-27, « Ce que vit le
    /// joueur »). Une fois les expéditions ouvertes, la fiche dit où la tribu peut aller — un
    /// bouton par lieu ouvert, sa durée dedans : la durée découle de la destination, il n'y a
    /// rien d'autre à choisir — et ce qu'elle peut rapporter, en silhouette tant que la vie ne
    /// le tient pas.
    ///
    /// Pendant un voyage, la fiche de la voyageuse dit où elle est et quand elle revient, et
    /// aucune autre fiche ne propose de partir : une seule tribu part à la fois.
    ///
    /// Les boutons et les reliques possibles sont construits une fois, pour tous les lieux
    /// que la tribu pourra un jour viser ; un lieu fermé les cache, il ne les détruit pas.
    /// </summary>
    sealed class Expedition
    {
        public readonly VisualElement Racine;
        readonly Espece espece;
        readonly Label voyage;
        readonly Label ailleurs;
        readonly VisualElement departs;
        readonly VisualElement rapporter;
        readonly List<(Assise Lieu, VisualElement Bouton)> boutons = new List<(Assise, VisualElement)>();
        readonly List<(Relique Relique, Assise Lieu, VisualElement Puce, Label Nom)> puces =
            new List<(Relique, Assise, VisualElement, Label)>();

        public Expedition(Espece espece, Action<string, string> surDepart)
        {
            this.espece = espece;
            Racine = Elements.Conteneur("expedition-de-tribu", "expedition-" + espece.Id);
            Racine.Add(Elements.Texte("souffle-doux xs expedition-titre", E.EXPEDITION));

            voyage = Elements.Texte("mana sm expedition-voyage", "", "voyage-" + espece.Id);
            Racine.Add(voyage);
            ailleurs = Elements.Texte("tu xs expedition-ailleurs");
            Racine.Add(ailleurs);

            // Les lieux qu'elle pourra viser : le sien et celui juste au-dessus (`LieuxCompatibles`).
            var chezElle = Assises.ParId(espece.Assise);
            var possibles = Assises.Toutes
                .Where(a => a.Rang == chezElle.Rang || a.Rang == chezElle.Rang - 1)
                .OrderBy(a => a.Rang)
                .ToList();

            departs = Elements.Conteneur("expedition-departs");
            foreach (var lieu in possibles)
            {
                var bouton = Elements.Conteneur("bouton expedition-depart", "partir-" + espece.Id + "-" + lieu.Id);
                bouton.Add(Elements.Texte("sm", Format.Remplir(E.PARTIR_VERS,
                    Format.NomDeLAssise(lieu.Id), Format.Duree(Expeditions.DureeSecondes(lieu)))));
                var cible = lieu.Id;
                bouton.AddManipulator(new Clickable(() => surDepart(espece.Id, cible)));
                departs.Add(bouton);
                boutons.Add((lieu, bouton));
            }
            Racine.Add(departs);

            rapporter = Elements.Conteneur("expedition-reliques");
            rapporter.Add(Elements.Texte("doux xs expedition-reliques-titre", E.PEUT_RAPPORTER));
            foreach (var lieu in possibles)
                foreach (var relique in Reliques.DuLieu(lieu.Id).Where(r => r.Source == SourceDeRelique.Expedition && r.Tribus.Contains(espece.Id)))
                {
                    var puce = Elements.Conteneur("puce-de-relique", "relique-de-" + espece.Id + "-" + relique.Id);
                    var nom = Elements.Texte("xs");
                    puce.Add(nom);
                    rapporter.Add(puce);
                    puces.Add((relique, lieu, puce, nom));
                }
            Racine.Add(rapporter);
        }

        /// `convaincue` : la fiche montre la tribu (atteinte et ralliée) ; sinon rien ici.
        public void Rafraichir(EtatJeu etat, bool convaincue)
        {
            var montre = convaincue && Expeditions.Debloquees(etat);
            Elements.Montrer(Racine, montre);
            if (!montre) return;

            var enCours = etat.Cycle.Expedition;
            var elle = enCours != null && enCours.Espece == espece.Id;
            Elements.Montrer(voyage, elle);
            if (elle)
                Elements.Poser(voyage, Format.Remplir(E.EN_EXPEDITION,
                    Format.NomDeLAssise(enCours.Assise), Format.Duree(enCours.SecondesRestantes)));
            Elements.Montrer(ailleurs, enCours != null && !elle);
            if (enCours != null && !elle)
                Elements.Poser(ailleurs, Format.Remplir(E.UNE_TRIBU_EN_VOYAGE, Format.Capitale(Format.NomDeLEspece(enCours.Espece))));

            Elements.Montrer(departs, enCours == null);
            foreach (var (lieu, bouton) in boutons) Elements.Montrer(bouton, Expeditions.LieuOuvert(etat, lieu));

            var uneVisible = false;
            foreach (var (relique, lieu, puce, nom) in puces)
            {
                var ouvert = Expeditions.LieuOuvert(etat, lieu);
                Elements.Montrer(puce, ouvert);
                uneVisible |= ouvert;
                var tenue = etat.Cycle.Reliques.Contains(relique.Id);
                Elements.Poser(nom, tenue ? Format.NomDeLaRelique(relique.Id) : E.RELIQUE_EN_SILHOUETTE);
                Elements.Marquer(puce, "tenue", tenue);
            }
            Elements.Montrer(rapporter, uneVisible);
        }
    }
}
