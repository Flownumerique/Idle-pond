using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// L'historique des vies (ticket #45). Il ne lit que ce que la renaissance relève déjà,
    /// une fois et une seule, dans la télémétrie de la partie (`Renaissance` → `MesureDeCycle`,
    /// sauvegardée avec elle) : durée, profondeur atteinte, débit au plus fort, Souffle gagné.
    /// Le schéma de sauvegarde ne change pas, et l'économie non plus.
    ///
    /// Rien n'est inventé. Une vieille partie qui a des renaissances sans relevé les dit « sans
    /// relevé », et pas « zéro ». Les espèces rencontrées et le mana cumulé ne sont pas relevés :
    /// ils ne s'affichent pas. Tous les relevés sont gardés ; l'écran montre les plus récents.
    /// </summary>
    public static class LectureDesVies
    {
        public const int MONTREES_AU_PLUS = 12;

        /// `Numero` : la vie, à compter de 1. `Souffle` : null pour la vie en cours.
        public sealed record Vie(int Numero, double DureeSecondes, int PaliersOuverts, Decimal Pic, Decimal? Souffle);

        /// Les vies achevées, de la plus récente à la plus ancienne, au plus `MONTREES_AU_PLUS`.
        public static IReadOnlyList<Vie> Achevees(EtatJeu etat)
        {
            var cycles = etat.Telemetrie.Cycles;
            var vies = new List<Vie>();
            for (var i = cycles.Count - 1; i >= 0 && vies.Count < MONTREES_AU_PLUS; i--)
            {
                var c = cycles[i];
                vies.Add(new Vie(c.Index + 1, c.DureeEcouleeSecondes, c.PaliersOuverts, c.ProductionPicParSeconde, c.SouffleGagne));
            }
            return vies;
        }

        public static Vie Actuelle(EtatJeu etat) => new Vie(etat.Permanent.NombreDeRenaissances + 1,
            etat.Cycle.DureeSecondes, etat.Cycle.PaliersOuverts, etat.Cycle.ProductionPicParSeconde, null);

        /// Les renaissances faites avant qu'on relève les vies (vieilles parties).
        public static int SansReleve(EtatJeu etat) =>
            Math.Max(0, etat.Permanent.NombreDeRenaissances - etat.Telemetrie.Cycles.Count);

        /// Les vies relevées mais pas montrées, au-delà de `MONTREES_AU_PLUS`.
        public static int NonMontrees(EtatJeu etat) => Math.Max(0, etat.Telemetrie.Cycles.Count - MONTREES_AU_PLUS);

        public static string Detail(Vie vie) => Format.Remplir(E.VIE_DETAIL, Format.Duree(vie.DureeSecondes),
            Format.JusquA(Math.Max(0, vie.PaliersOuverts - 1)), Format.Montant(vie.Pic));
    }

    /// La section de la fiche du héros, repliable, visible après une première renaissance.
    public sealed class HistoriqueDesVies
    {
        readonly VisualElement racine;
        readonly VisualElement corps;
        readonly VisualElement liste;
        readonly Label sansReleve;
        readonly Label nonMontrees;
        bool ouvert;
        int renaissancesAffichees = -1;

        public HistoriqueDesVies(VisualElement parent)
        {
            racine = Elements.Conteneur("carte historique-des-vies", "historique-des-vies");
            var tete = Elements.Conteneur("rangee entre lien explications-tete", "historique-tete");
            tete.Add(Elements.Texte("titre doux base", E.VIES_TITRE));
            tete.AddManipulator(new Clickable(() =>
            {
                ouvert = !ouvert;
                Elements.Montrer(corps, ouvert);
                renaissancesAffichees = -1;
            }));
            racine.Add(tete);
            corps = Elements.Conteneur("historique-corps", "historique-corps");
            liste = Elements.Conteneur("historique-liste", "historique-liste");
            corps.Add(liste);
            nonMontrees = Elements.Texte("doux xs", "", "historique-non-montrees");
            corps.Add(nonMontrees);
            sansReleve = Elements.Texte("doux xs", "", "historique-sans-releve");
            corps.Add(sansReleve);
            corps.Add(Elements.Texte("doux xs", E.VIES_NOTE));
            racine.Add(corps);
            Elements.Montrer(corps, false);
            parent.Add(racine);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var renaissances = etat.Permanent.NombreDeRenaissances;
            Elements.Montrer(racine, renaissances > 0);
            if (renaissances == 0 || !ouvert) return;

            // La vie en cours bouge à chaque pas : sa ligne est réécrite à chaque fois ; les
            // vies achevées, seulement quand une renaissance en ajoute une.
            if (renaissances != renaissancesAffichees)
            {
                renaissancesAffichees = renaissances;
                liste.Clear();
                liste.Add(Ligne("historique-actuelle"));
                foreach (var vie in LectureDesVies.Achevees(etat))
                {
                    var ligne = Ligne("historique-vie-" + vie.Numero);
                    Poser(ligne, Format.Remplir(E.VIE_NUMERO, vie.Numero), LectureDesVies.Detail(vie),
                        Format.Remplir(E.VIE_SOUFFLE, Format.Montant(vie.Souffle.Value)));
                    liste.Add(ligne);
                }
                var sans = LectureDesVies.SansReleve(etat);
                Elements.Montrer(sansReleve, sans > 0);
                if (sans > 0) Elements.Poser(sansReleve, sans == 1 ? E.VIES_SANS_RELEVE_UNE : Format.Remplir(E.VIES_SANS_RELEVE, sans));
                var cachees = LectureDesVies.NonMontrees(etat);
                Elements.Montrer(nonMontrees, cachees > 0);
                if (cachees > 0) Elements.Poser(nonMontrees, Format.Remplir(E.VIES_NON_MONTREES, cachees));
            }
            Poser(liste[0], E.VIE_ACTUELLE, LectureDesVies.Detail(LectureDesVies.Actuelle(etat)), null);
        }

        static VisualElement Ligne(string nom)
        {
            var ligne = Elements.Conteneur("historique-ligne", nom);
            var tete = Elements.Conteneur("rangee entre");
            tete.Add(Elements.Texte("base"));
            tete.Add(Elements.Texte("chiffre souffle sm"));
            ligne.Add(tete);
            ligne.Add(Elements.Texte("doux xs"));
            return ligne;
        }

        static void Poser(VisualElement ligne, string titre, string detail, string souffle)
        {
            var tete = ligne[0];
            Elements.Poser((Label)tete[0], titre);
            var etiquette = (Label)tete[1];
            Elements.Montrer(etiquette, souffle != null);
            if (souffle != null) Elements.Poser(etiquette, souffle);
            Elements.Poser((Label)ligne[1], detail);
        }
    }
}
