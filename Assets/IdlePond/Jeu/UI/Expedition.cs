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
    /// Les lieux et les reliques possibles viennent du noyau (`LieuxDeLaTribu`,
    /// `ReliquesPossibles`) : l'écran ne redit aucune règle, il ne peut pas diverger du départ
    /// que le réducteur accepte.
    ///
    /// Les phrases ne se refont que lorsque ce qu'elles disent change (une seconde du compte à
    /// rebours, une autre voyageuse, une relique trouvée) : pas une chaîne neuve à chaque tick.
    /// </summary>
    sealed class Expedition
    {
        public readonly VisualElement Racine;
        readonly Espece espece;
        readonly Label voyage;
        readonly Label ailleurs;
        readonly VisualElement departs;
        readonly VisualElement rapporter;
        readonly List<(Assise Lieu, VisualElement Bouton, Label Apercu)> boutons = new List<(Assise, VisualElement, Label)>();
        readonly Dictionary<string, string> apercusPoses = new Dictionary<string, string>();
        readonly List<Puce> puces = new List<Puce>();

        sealed class Puce
        {
            public Relique Relique;
            public Assise Lieu;
            public VisualElement Racine;
            public Label Nom;
            /// Null tant que la puce n'a rien dit ; ensuite, si elle montrait la relique tenue.
            public bool? Tenue;
        }

        // Ce que disent les phrases du moment : on ne les refait que si cela change.
        string assiseDuVoyage;
        long secondesDuVoyage = -1;
        string voyageuseAilleurs;

        /// La boucle des reliques : les départs changent avec ce que le joueur sait, leur liste se refait alors.
        readonly VisualElement voyages;
        readonly Action<string, string, ButDeVoyage, bool> surVoyage;
        string signatureDesVoyages;

        public Expedition(Espece espece, Action<string, string> surDepart, Action<string, string, ButDeVoyage, bool> surVoyage = null)
        {
            this.surVoyage = surVoyage;
            this.espece = espece;
            Racine = Elements.Conteneur("expedition-de-tribu", "expedition-" + espece.Id);
            Racine.Add(Elements.Texte("souffle-doux xs expedition-titre", E.EXPEDITION));

            voyage = Elements.Texte("mana sm expedition-voyage", "", "voyage-" + espece.Id);
            Racine.Add(voyage);
            ailleurs = Elements.Texte("tu xs expedition-ailleurs");
            Racine.Add(ailleurs);

            var possibles = Expeditions.LieuxDeLaTribu(espece);

            departs = Elements.Conteneur("expedition-departs");
            foreach (var lieu in possibles)
            {
                var bouton = Elements.Conteneur("bouton expedition-depart", "partir-" + espece.Id + "-" + lieu.Id);
                bouton.Add(Elements.Texte("sm", Format.Remplir(E.PARTIR_VERS,
                    Format.NomDeLAssise(lieu.Id), Format.Duree(Expeditions.DureeSecondes(lieu)))));
                var apercu = Elements.Texte("doux xs expedition-apercu", "", "apercu-" + espece.Id + "-" + lieu.Id);
                bouton.Add(apercu);
                var cible = lieu.Id;
                bouton.AddManipulator(new Clic(() => surDepart(espece.Id, cible)));
                departs.Add(bouton);
                boutons.Add((lieu, bouton, apercu));
            }
            Racine.Add(departs);
            voyages = Elements.Conteneur("expedition-departs", "voyages-" + espece.Id);
            Racine.Add(voyages);
            Elements.Montrer(voyages, false);

            rapporter = Elements.Conteneur("expedition-reliques");
            rapporter.Add(Elements.Texte("doux xs expedition-reliques-titre", E.PEUT_RAPPORTER));
            foreach (var lieu in possibles)
                foreach (var relique in Expeditions.ReliquesPossibles(espece, lieu))
                {
                    var puce = new Puce
                    {
                        Relique = relique,
                        Lieu = lieu,
                        Racine = Elements.Conteneur("puce-de-relique", "relique-de-" + espece.Id + "-" + relique.Id),
                        Nom = Elements.Texte("xs"),
                    };
                    puce.Racine.Add(puce.Nom);
                    rapporter.Add(puce.Racine);
                    puces.Add(puce);
                }
            Racine.Add(rapporter);
        }

        /// <summary>
        /// Ce que le départ peut rapporter, la fourchette du noyau (`Expeditions.Fourchette`, #65 :
        /// jamais le rendement tiré, qui ne se dit qu'au retour), à côté de ce que la tribu aurait
        /// produit sur place pendant la même durée : le joueur voit ce qu'il suspend. La phrase ne
        /// se refait que si un des montants affichés change.
        /// </summary>
        void PoserLApercu(EtatJeu etat, Assise lieu, Label apercu)
        {
            var aDemeure = Expeditions.Base(etat, espece, lieu);
            var (bas, haut) = Expeditions.Fourchette(etat, espece, lieu);
            var texte = Format.Remplir(E.APERCU_DU_DEPART, Format.Montant(bas), Format.Montant(haut), Format.Montant(aDemeure));
            if (apercusPoses.TryGetValue(lieu.Id, out var pose) && pose == texte) return;
            apercusPoses[lieu.Id] = texte;
            Elements.Poser(apercu, texte);
        }

        /// <summary>
        /// La boucle des reliques (2026-12-27) : un bouton par départ possible, ce que la tribu rapportera
        /// dessous, et pourquoi elle attend. Une tribu en voyage dit où elle est.
        /// </summary>
        bool RafraichirLesVoyages(EtatJeu etat)
        {
            Elements.Montrer(departs, false);
            Elements.Montrer(rapporter, false);
            Elements.Montrer(ailleurs, false);
            var sien = Voyages.EnCours(etat).FirstOrDefault(v => v.Espece == espece.Id && Expeditions.EnVoyage(etat, espece.Id));
            Elements.Montrer(voyage, sien != null);
            Elements.Montrer(voyages, sien == null);
            if (sien != null)
            {
                Elements.Poser(voyage, Format.Remplir(E.EN_EXPEDITION, Format.NomDeLAssise(sien.Assise), Format.Duree(sien.SecondesRestantes)));
                return true;
            }
            var possibles = PhrasesDeLaBoucle.Departs(etat, espece);
            var cle = string.Join("|", possibles.Select(d => d.Libelle + d.Rapportera + d.Refus));
            if (cle == signatureDesVoyages) return true;
            signatureDesVoyages = cle;
            voyages.Clear();
            foreach (var depart in possibles)
            {
                var bouton = Elements.Conteneur("bouton expedition-depart", "voyager-" + espece.Id + "-" + depart.Lieu.Id + "-" + depart.But + (depart.Traverse ? "-traverse" : ""));
                bouton.Add(Elements.Texte("sm", depart.Libelle));
                bouton.Add(Elements.Texte("doux xs expedition-apercu", depart.Rapportera));
                if (depart.Refus != null) bouton.Add(Elements.Texte("doux xs expedition-apercu", depart.Refus));
                Elements.Marquer(bouton, "inactif", depart.Refus != null);
                var elle = depart;
                if (depart.Refus == null) bouton.AddManipulator(new Clic(() => surVoyage?.Invoke(espece.Id, elle.Lieu.Id, elle.But, elle.Traverse)));
                voyages.Add(bouton);
            }
            if (possibles.Count > 0) voyages.Add(Elements.Texte("tu xs", TextesDeLaBoucle.Ecran.VOYAGE_SURVIT));
            return true;
        }

        /// `convaincue` : la fiche montre la tribu (atteinte et ralliée) ; sinon rien ici.
        /// Rend vrai si le bloc se montre : la fiche au-dessus s'y accroche alors.
        public bool Rafraichir(EtatJeu etat, bool convaincue)
        {
            var montre = convaincue && Expeditions.Debloquees(etat);
            Elements.Montrer(Racine, montre);
            if (!montre) return false;
            if (BoucleDesReliques.Active(etat)) return RafraichirLesVoyages(etat);

            var enCours = etat.Cycle.Expedition;
            var elle = enCours != null && enCours.Espece == espece.Id;
            Elements.Montrer(voyage, elle);
            if (elle)
            {
                var secondes = (long)Math.Ceiling(enCours.SecondesRestantes);
                if (secondes != secondesDuVoyage || enCours.Assise != assiseDuVoyage)
                {
                    secondesDuVoyage = secondes;
                    assiseDuVoyage = enCours.Assise;
                    Elements.Poser(voyage, Format.Remplir(E.EN_EXPEDITION,
                        Format.NomDeLAssise(enCours.Assise), Format.Duree(enCours.SecondesRestantes)));
                }
            }
            var ailleursEnVoyage = enCours != null && !elle;
            Elements.Montrer(ailleurs, ailleursEnVoyage);
            if (ailleursEnVoyage && enCours.Espece != voyageuseAilleurs)
            {
                voyageuseAilleurs = enCours.Espece;
                Elements.Poser(ailleurs, Format.Remplir(E.UNE_TRIBU_EN_VOYAGE, Format.Capitale(Format.NomDeLEspece(enCours.Espece))));
            }

            Elements.Montrer(departs, enCours == null);
            foreach (var (lieu, bouton, apercu) in boutons)
            {
                var ouvert = Expeditions.LieuOuvert(etat, lieu);
                Elements.Montrer(bouton, ouvert);
                if (ouvert && enCours == null) PoserLApercu(etat, lieu, apercu);
            }

            var uneVisible = false;
            foreach (var puce in puces)
            {
                var ouvert = Expeditions.LieuOuvert(etat, puce.Lieu);
                Elements.Montrer(puce.Racine, ouvert);
                uneVisible |= ouvert;
                var tenue = etat.Cycle.Reliques.Contains(puce.Relique.Id);
                if (puce.Tenue == tenue) continue;
                puce.Tenue = tenue;
                Elements.Poser(puce.Nom, tenue ? Format.NomDeLaRelique(puce.Relique.Id) : E.RELIQUE_EN_SILHOUETTE);
                Elements.Marquer(puce.Racine, "tenue", tenue);
            }
            Elements.Montrer(rapporter, uneVisible);
            return true;
        }
    }
}
