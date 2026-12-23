using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La carte verticale des profondeurs découvertes (ticket #41), ouverte depuis la vue
    /// d'ensemble (#29). Une ligne par creux ouvert, regroupés par lieu : sa profondeur, le banc
    /// qui y vit (nommé s'il est accueilli, sinon « banc inconnu »), où regarde la caméra et où
    /// est le fond, distinct du héros mobile. Toucher une ligne y va (même caméra que #28).
    /// Sous le fond, un seul indice anonyme ; aucune profondeur future n'est listée.
    ///
    /// Rien que la caméra : consulter ou choisir ne coûte rien, ne récolte rien, ne découvre rien.
    /// </summary>
    public static class LectureDeLaCarte
    {
        /// `Lieu` : l'id du lieu, posé sur la première ligne de chaque lieu (son en-tête) ;
        /// null sur les suivantes. `Espece` : l'id du banc du creux ; `Accueillie` : on peut le nommer.
        public sealed record Ligne(int Bande, string Lieu, string Espece, bool Accueillie, bool Fond, bool Observee)
        {
            public bool Heros { get; init; }
        }

        public static IReadOnlyList<Ligne> Lire(EtatJeu etat, int? observee, int? heros = null)
        {
            var lignes = new List<Ligne>();
            var ouvertes = Math.Min(etat.Cycle.PaliersOuverts, Constantes.NOMBRE_DE_PALIERS);
            var fond = ouvertes - 1;
            var regardee = Math.Max(0, Math.Min(fond, observee ?? fond));
            var nageur = Math.Max(0, Math.Min(fond, heros ?? fond));
            string lieuPrecedent = null;
            for (var b = 0; b < ouvertes; b++)
            {
                var lieu = Assises.DuPalier(b).Id;
                var espece = Paliers.EspeceDuPalier(b);
                var accueillie = espece != null && etat.Cycle.Especes.TryGetValue(espece.Id, out var v) && v.Debloquee;
                lignes.Add(new Ligne(b, lieu != lieuPrecedent ? lieu : null, espece?.Id, accueillie, b == fond, b == regardee) { Heros = b == nageur });
                lieuPrecedent = lieu;
            }
            return lignes;
        }

        /// <summary>
        /// Où en est un lieu atteint (tickets #41, #32) : sa maîtrise dans cette vie, combien de
        /// ses bonus sont à prendre (ouverts, pas au maximum), et la maîtrise qui ouvre le
        /// prochain. Des comptes, pas des noms : la carte ne dit rien des bonus qu'on n'a pas vus.
        /// </summary>
        public sealed record EtatDuLieu(int Maitrise, int Creux, int BonusAPrendre, int? ProchaineMaitrise);

        public static EtatDuLieu DuLieu(EtatJeu etat, string lieu)
        {
            var assise = Assises.ParId(lieu);
            var bonus = RegistreDesBonus.DuLieu(lieu);
            var aPrendre = 0;
            int? prochaine = null;
            foreach (var b in bonus)
            {
                if (Economie.BonusOuvert(etat, b))
                {
                    if (!Economie.BonusAuMaximum(etat, b)) aPrendre++;
                }
                else if (b.Cavite == null)
                {
                    // Un bonus de cavité (#190) ne s'ouvre pas à une maîtrise : la carte n'en annonce rien.
                    var requise = Math.Max(1, b.MaitriseRequise);
                    if (!prochaine.HasValue || requise < prochaine.Value) prochaine = requise;
                }
            }
            return new EtatDuLieu(Economie.MaitriseDuLieu(etat, assise), assise.NombreDePaliers, aPrendre, prochaine);
        }

        /// Combien de bancs un lieu atteint accueille déjà, parmi ses creux ouverts (ticket #41 :
        /// « indiquer les espèces présentes »). Un compte : aucun nom, aucun banc non accueilli.
        public static int Accueillis(EtatJeu etat, string lieu)
        {
            var ouvertes = Math.Min(etat.Cycle.PaliersOuverts, Constantes.NOMBRE_DE_PALIERS);
            var n = 0;
            for (var b = 0; b < ouvertes; b++)
            {
                if (Assises.DuPalier(b).Id != lieu) continue;
                var espece = Paliers.EspeceDuPalier(b);
                if (espece != null && etat.Cycle.Especes.TryGetValue(espece.Id, out var v) && v.Debloquee) n++;
            }
            return n;
        }

        /// Reste-t-il de la roche sous le fond ? Elle se dit « ??? », sans nom ni faune.
        public static bool RocheAVenir(EtatJeu etat) => !Economie.ToutEstCreuse(etat);
    }

}
