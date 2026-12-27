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
    ///   - le Carnet (tiroir `Journal`), à la première entrée à lire : un chapitre ouvert ou un
    ///     succès obtenu ;
    ///   - Explorer (tiroir `Debloquer`, tickets #55 et #190, Q1 décidée le 2026-12-16), à la
    ///     première expansion réellement possible : la découverte du passage des loches, ou la
    ///     Noue entière atteinte une fois (`Cavites.ExplorerEstRevele`). L'ancien seuil du
    ///     9 décembre (le passage au Gour ouvrable ou franchi) reste lu en secours : dans une
    ///     partie réelle il est déjà couvert. Aucune destination verrouillée ne justifie
    ///     l'entrée à elle seule ;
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
                case Tiroir.Journal: return etat.Permanent.Succes.Count > 0 || etat.Permanent.Chapitres.Count > 0;
                case Tiroir.Debloquer: return ExplorerUtile(etat);
                case Tiroir.Oeuf: return SouffleUtile(etat)
                    // Les savoirs et le corail s'y prennent aussi (boucle des reliques, 2026-12-27), dès la première vie.
                    || PhrasesDeLaBoucle.SavoirsVisibles(etat) || PhrasesDeLaBoucle.CorailVisible(etat);
                default: return true;
            }
        }

        /// La pastille du Souffle, et l'œuf : la renaissance approche, ou elle a déjà eu lieu.
        public static bool SouffleUtile(EtatJeu etat) =>
            etat.Permanent.NombreDeRenaissances > 0
            || etat.Permanent.Souffle.Gt(0)
            || Economie.EstBloque(etat)
            || NoyauRenaissance.GainDeSoufflePrevu(etat).Gt(0);

        /// <summary>
        /// Explorer (Q1, décidée le 2026-12-16) : le prédicat du noyau, lu sur l'état et qui ne
        /// redescend jamais (`Cavites.ExplorerEstRevele` : passage des loches découvert, ou
        /// profondeur maximale d'au moins six creux) ; ou l'ancien seuil du Gour, ci-dessous.
        /// Dans une partie jouée, l'ancien seuil implique le nouveau (les loches ralliées pour la
        /// percée sont accueillies, le creux 3 est ouvert) : il ne reste que pour un état bâti à
        /// la main, et pour qu'aucune partie ne perde l'entrée.
        /// </summary>
        public static bool ExplorerUtile(EtatJeu etat) => Cavites.ExplorerEstRevele(etat) || PassageAuGour(etat)
            // Une cavité à fouiller se montre (boucle des reliques, 2026-12-27) : sa fiche est dans Explorer.
            || BoucleDesReliques.Active(etat) && BoucleDesReliques.Acquis(etat).CreuxDeDecouverte.Count > 0;

        /// <summary>
        /// L'ancien seuil (#55, 2026-12-09) : le passage au Gour (le deuxième lieu) est franchi, ou peut l'être à
        /// l'instant. « Peut l'être » se lit dans le noyau, sans règle de plus : c'est le prochain
        /// creux, il est la percée vers le Gour (`EstUnePercee`), le peuple de la Noue suit
        /// (`PerceeOuverte`, donc plus aucune `TribusARallierPourPercer`) et le réducteur
        /// accepterait de creuser (mana et contenance). Avant cela, la carte n'a rien à offrir ;
        /// après, une sauvegarde rechargée retrouve l'entrée, puisque le creux du Gour est ouvert.
        /// </summary>
        static bool PassageAuGour(EtatJeu etat)
        {
            var gour = Assises.Toutes[1];
            var cible = etat.Cycle.PaliersOuverts;
            if (cible > gour.IndexPremierPalier) return true;
            return cible == gour.IndexPremierPalier
                && Economie.EstUnePercee(cible)
                && Economie.PerceeOuverte(etat)
                && !ReferenceEquals(Reducteur.Creuser(etat), etat);
        }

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
