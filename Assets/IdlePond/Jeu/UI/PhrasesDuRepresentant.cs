using System;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using T = IdlePond.Noyau.Donnees.TextesDesRepresentants.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>Ce que l'écran dit du représentant de l'eau basse (2026-12-28). Pur : l'état entre, des phrases sortent.</summary>
    public static class PhrasesDuRepresentant
    {
        /// `Cession` : la part choisie ; null quand il n'y a plus rien à choisir.
        public sealed record Carte(string Demande, string Avancee, double Part, string Promesse, double? Cession);

        /// Null tant qu'il n'est pas rencontré.
        public static Carte Lire(EtatJeu etat)
        {
            var r = Representants.Lire(etat);
            if (r == null) return null;
            if (Representants.Accueilli(etat)) return new Carte(T.ACCUEILLI, TextesDesRepresentants.Service(), 1, T.AU_ROYAUME, null);
            var part = r.Donne / Constantes.DON_A_L_EAU_BASSE_SECONDES;
            var fait = (int)Math.Floor(part * 100);
            var secondes = Representants.SecondesDuDon(etat);
            return new Carte(T.DEMANDE,
                double.IsInfinity(secondes) ? Format.Remplir(T.AVANCEE, fait) : Format.Remplir(T.AVANCEE_TEMPS, fait, Format.Duree(secondes)),
                part, T.PROMESSE + " " + TextesDesRepresentants.Service(), r.Cession);
        }

        public static string Cession(double part) => part == 0 ? T.RIEN : Format.Remplir(T.PART, Format.Pourcent(part));
    }
}
