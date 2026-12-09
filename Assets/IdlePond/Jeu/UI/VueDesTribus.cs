using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.UI
{
    /// Ce que l'écran peut dire d'une tribu (décision auteur du 2026-12-09).
    public enum VueDeTribu
    {
        /// Ralliée dans cette vie : nommée, son effet agit.
        Ralliee,
        /// Connue d'une vie d'avant (`Bibliotheque.EstConnue`), pas ralliée dans celle-ci :
        /// nommée, avec cet état explicite.
        Connue,
        /// Son lieu est atteint, elle n'est pas connue : anonyme, comme la silhouette du Carnet.
        Apercue,
        /// Rien d'elle ne se montre : ni nom, ni portrait, ni représentant, ni lieu, ni compte.
        Inconnue,
    }

    /// <summary>
    /// Les règles de révélation des tribus dans les améliorations de renaissance (#58,
    /// décision auteur du 2026-12-09). Elles reprennent celles du Carnet (`Bibliotheque`) :
    /// aucune règle neuve, aucun achat retiré au noyau — seulement ce que l'écran nomme.
    /// </summary>
    public static class VueDesTribus
    {
        public static VueDeTribu De(EtatJeu etat, Espece espece)
        {
            if (etat.Cycle.Especes.TryGetValue(espece.Id, out var vivante) && vivante.Debloquee && vivante.Niveau > 0)
                return VueDeTribu.Ralliee;
            if (Bibliotheque.EstConnue(etat, espece.Id)) return VueDeTribu.Connue;
            if (RegleDesSucces.AssisesAtteintes(etat).Contains(espece.Assise)) return VueDeTribu.Apercue;
            return VueDeTribu.Inconnue;
        }

        public static bool Nommable(VueDeTribu vue) => vue == VueDeTribu.Ralliee || vue == VueDeTribu.Connue;

        /// Le nom que l'écran donne à la tribu : le sien si elle est nommable, « une tribu
        /// aperçue de la Noue » si son lieu est atteint, sinon rien (null).
        public static string Nom(EtatJeu etat, Espece espece)
        {
            var vue = De(etat, espece);
            if (Nommable(vue)) return Format.Capitale(Format.NomDeLEspece(espece.Id));
            if (vue == VueDeTribu.Apercue) return Format.Remplir(Textes.Ecran.TRIBU_APERCUE_NOM, Format.DuLieu(espece.Assise));
            return null;
        }
    }
}
