using System;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le voyage en cours, lu sur l'état (ticket #43) : la tribu, sa destination, le temps qui
    /// reste et la part faite. Rien n'est mémorisé ; sans voyage, rien. La durée est celle du
    /// noyau (`Expeditions.DureeSecondes`) : aucune n'est changée ici.
    /// </summary>
    public static class LectureDuVoyage
    {
        public sealed record Voyage(string Espece, string Lieu, double SecondesRestantes, double Part);

        public static Voyage Lire(EtatJeu etat)
        {
            // Deux voyages possibles dans la boucle des reliques : on montre le premier qui rentre.
            var e = etat == null ? null : BoucleDesReliques.Active(etat)
                ? Voyages.EnCours(etat).OrderBy(v => v.SecondesRestantes).FirstOrDefault() : etat.Cycle.Expedition;
            if (e == null) return null;
            var lieu = Assises.ParId(e.Assise);
            var duree = lieu == null ? 0 : BoucleDesReliques.Active(etat) ? Voyages.Duree(etat, lieu, e.Traverse) : Expeditions.DureeSecondes(lieu);
            var part = duree > 0 ? Math.Max(0, Math.Min(1, 1 - e.SecondesRestantes / duree)) : 0;
            return new Voyage(e.Espece, e.Assise, Math.Max(0, e.SecondesRestantes), part);
        }
    }

    /// <summary>
    /// Le widget du voyage, sous l'objectif : il n'existe que pendant le voyage. Le toucher
    /// ouvre la fiche de la tribu dans Espèces. Le retour, lui, passe par les annonces (#25) et
    /// le bilan d'absence (#24), déjà là : le widget ne le répète pas.
    /// </summary>
    public sealed class VoyageSurLaMare
    {
        readonly VisualElement racine;
        readonly Label titre;
        readonly Label reste;
        readonly VisualElement remplissage;
        string especeAffichee;
        long secondesAffichees = -1;

        public VoyageSurLaMare(VisualElement racine, Action<string> surFiche)
        {
            this.racine = racine;
            if (racine == null) return;
            var carte = Elements.Conteneur("voyage-carte", "voyage-carte");
            titre = Elements.Texte("base voyage-titre", "", "voyage-titre");
            reste = Elements.Texte("doux xs voyage-reste", "", "voyage-reste");
            var rail = Elements.Conteneur("rail-de-seuil voyage-rail");
            remplissage = Elements.Conteneur("rail-de-seuil-remplissage");
            rail.Add(remplissage);
            carte.Add(titre);
            carte.Add(reste);
            carte.Add(rail);
            carte.AddManipulator(new Clic(() =>
            {
                if (especeAffichee != null) surFiche?.Invoke(especeAffichee);
            }));
            racine.Add(carte);
            Elements.Montrer(racine, false);
        }

        public void Rafraichir(EtatJeu etat)
        {
            if (racine == null) return;
            var voyage = LectureDuVoyage.Lire(etat);
            Elements.Montrer(racine, voyage != null);
            if (voyage == null)
            {
                especeAffichee = null;
                return;
            }
            if (voyage.Espece != especeAffichee)
            {
                especeAffichee = voyage.Espece;
                Elements.Poser(titre, Format.Remplir(E.VOYAGE_SUR_LA_MARE,
                    Format.Capitale(Format.NomDeLEspece(voyage.Espece)), Format.NomDeLAssise(voyage.Lieu)));
            }
            var secondes = (long)Math.Ceiling(voyage.SecondesRestantes);
            if (secondes != secondesAffichees)
            {
                secondesAffichees = secondes;
                Elements.Poser(reste, Format.Remplir(E.VOYAGE_RESTE, Format.Duree(voyage.SecondesRestantes)));
            }
            Elements.RegleLaLargeur(remplissage, voyage.Part);
        }
    }
}
