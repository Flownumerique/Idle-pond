using IdlePond.Noyau;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu
{
    /// Le panneau Mare refait (2026-12-21) : combien de niveaux le bouton d'une tribu achète.
    /// Un réglage du joueur, choisi en haut de l'onglet Tribus ; ×1 par défaut.
    public enum QuantiteDAchat { Un, Cinq, Dix, Max }
}

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le lot que le bouton unique d'une tribu achète, d'après la quantité choisie, sur les prix
    /// du noyau. ×1, ×5, ×10 : exactement ce nombre, au prix du lot entier, payable ou non.
    /// Max : autant que le mana en paie ; sans de quoi payer un niveau, un niveau, impayable.
    /// </summary>
    public static class QuantitesDAchat
    {
        public static (int Crans, Decimal Cout, bool Payable) Lot(EtatJeu etat, Espece espece, QuantiteDAchat quantite)
        {
            (int Crans, Decimal Cout) lot;
            if (quantite == QuantiteDAchat.Max)
            {
                lot = Economie.LotMaximalDeNiveaux(etat, espece);
                if (lot.Crans == 0) lot = (1, lot.Cout);
            }
            else lot = Economie.LotDeNiveauxExact(etat, espece, Crans(quantite));
            return (lot.Crans, lot.Cout, Disponibilites.EnMana(etat, lot.Cout).Payable);
        }

        public static int Crans(QuantiteDAchat quantite) =>
            quantite == QuantiteDAchat.Cinq ? 5 : quantite == QuantiteDAchat.Dix ? 10 : 1;

        public static string Libelle(QuantiteDAchat quantite) =>
            quantite == QuantiteDAchat.Max ? "Max" : "×" + Crans(quantite);
    }
}
