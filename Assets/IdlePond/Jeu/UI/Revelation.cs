using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NoyauRenaissance = IdlePond.Noyau.Renaissance;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Ce que l'écran montre quand cela devient utile (ticket #23, 2026-12-07). Dès la surface,
    /// cinq entrées, un Souffle à zéro et une jauge sans libellé se disputaient l'attention ; la
    /// mare garde désormais le mana, le débit, la profondeur et le prochain geste, et le reste
    /// paraît à son heure :
    ///   - Toi, toujours : c'est le héros ;
    ///   - Mare (tiroir `Especes`, arbitrage du 2026-12-09), dès qu'un banc est payable, qu'une
    ///     tribu est ralliée, ou qu'une amélioration du lieu est payable ou déjà achetée ;
    ///   - la Bibliothèque, à la première découverte : un succès, ou un second creux ouvert ;
    ///   - Explorer (tiroir `Debloquer`), dès la première descente (un second creux ouvert) :
    ///     il ne montre que des destinations, et la carte n'a de sens qu'à deux profondeurs ;
    ///   - l'œuf et le Souffle, à l'approche d'une renaissance : la roche hors de portée, du
    ///     Souffle à gagner en rentrant, ou du Souffle déjà en poche.
    /// Après une première renaissance, tout reste montré.
    ///
    /// La règle ne lit que l'état : une partie reprise retrouve d'emblée ses menus. Pendant la
    /// séance, ce qui a paru ne se cache plus (`Memoire`) — un œuf qui clignoterait au gré du
    /// solde ne se lirait pas.
    /// </summary>
    public static class Revelation
    {
        public static bool Montre(EtatJeu etat, Tiroir tiroir)
        {
            if (tiroir == Tiroir.Toi || tiroir == Tiroir.Aucun || tiroir == Tiroir.Reglages) return true;
            if (etat.Permanent.NombreDeRenaissances > 0) return true;
            switch (tiroir)
            {
                case Tiroir.Especes: return EspecesUtiles(etat) || AmeliorationsUtiles(etat);
                case Tiroir.Journal: return etat.Permanent.Succes.Count > 0 || etat.Cycle.PaliersOuverts > 1;
                case Tiroir.Debloquer: return ExplorerUtile(etat);
                case Tiroir.Oeuf: return SouffleUtile(etat);
                default: return true;
            }
        }

        /// La pastille du Souffle, et l'œuf : la renaissance approche, ou elle a déjà eu lieu.
        public static bool SouffleUtile(EtatJeu etat) =>
            etat.Permanent.NombreDeRenaissances > 0
            || etat.Permanent.Souffle.Gt(0)
            || Economie.EstBloque(etat)
            || NoyauRenaissance.GainDeSoufflePrevu(etat).Gt(0);

        /// Explorer : la première descente faite ; il n'y a de destination qu'à deux profondeurs.
        public static bool ExplorerUtile(EtatJeu etat) => etat.Cycle.PaliersOuverts > 1;

        /// Mare → Améliorations : un bonus de lieu déjà acheté, ou un qu'on peut payer.
        static bool AmeliorationsUtiles(EtatJeu etat) =>
            RegistreDesBonus.Tous.Any(b => b.Assise != null
                && (Economie.RangDeBonus(etat, b.Id) > 0 || ListeDeBonus.Achetable(etat, b)));

        static bool EspecesUtiles(EtatJeu etat)
        {
            if (etat.Cycle.Especes.Values.Any(e => e.Debloquee)) return true;
            var mana = etat.Cycle.ManaCourant;
            return Especes.Toutes.Any(e => e.Palier < etat.Cycle.PaliersOuverts && mana.Gte(Economie.CoutDeDeblocage(etat, e)));
        }

        /// La mémoire d'une séance : une fois montré, un menu reste.
        public sealed class Memoire
        {
            readonly HashSet<Tiroir> montres = new HashSet<Tiroir>();
            bool souffle;

            public bool Montre(EtatJeu etat, Tiroir tiroir)
            {
                if (montres.Contains(tiroir)) return true;
                if (!Revelation.Montre(etat, tiroir)) return false;
                montres.Add(tiroir);
                return true;
            }

            public bool SouffleUtile(EtatJeu etat) => souffle || (souffle = Revelation.SouffleUtile(etat));
        }
    }
}
