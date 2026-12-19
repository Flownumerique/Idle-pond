using System;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Ce que l'écran d'accueil dit de la partie (spec du 2026-10-08, revue #66). Pur : il se
    /// teste sans moteur. À la première partie, il n'y a rien à résumer ; sinon, le lieu le
    /// plus bas ouvert, le mana porté, la vie si une renaissance a eu lieu, et l'absence que
    /// le démarrage vient de créditer.
    ///
    /// Une sauvegarde illisible n'est pas une partie neuve : l'accueil le dit (`Avertissement`)
    /// au lieu d'un résumé à zéro, et ne propose rien qui écrase quoi que ce soit.
    /// </summary>
    public sealed record ResumeDeLaPartie(string Principal, string Lieu, string Mana, string Absence, string Vie,
        string Avertissement = null, string Montant = null)
    {
        public static ResumeDeLaPartie De(EtatJeu etat, AbsenceCreditee absence, bool premiereFois,
            LectureDeLaSauvegarde lecture = LectureDeLaSauvegarde.Lue)
        {
            if (lecture == LectureDeLaSauvegarde.Illisible)
                return new ResumeDeLaPartie(E.COMMENCER, null, null, null, null, E.ACCUEIL_ILLISIBLE);
            if (premiereFois) return new ResumeDeLaPartie(E.COMMENCER, null, null, null, null);
            var plusBas = Math.Max(0, etat.Cycle.PaliersOuverts - 1);
            var renaissances = etat.Permanent.NombreDeRenaissances;
            return new ResumeDeLaPartie(
                E.CONTINUER,
                Format.NomDeLAssiseCapitale(Assises.DuPalier(plusBas).Id),
                Format.Remplir(E.ACCUEIL_MANA, Format.Montant(etat.Cycle.ManaCourant)),
                absence != null ? Format.Remplir(E.ACCUEIL_ABSENT, Format.Duree(absence.SecondesCreditees)) : null,
                renaissances > 0 ? Format.Remplir(E.VIE_NUMERO, renaissances + 1) : null,
                lecture == LectureDeLaSauvegarde.RepriseDuSecours ? E.PARTIE_REPRISE_DU_SECOURS : null,
                // Refonte UI, phase 5 : l'accueil dit le montant seul, en police pixel.
                Format.Montant(etat.Cycle.ManaCourant));
        }
    }
}
