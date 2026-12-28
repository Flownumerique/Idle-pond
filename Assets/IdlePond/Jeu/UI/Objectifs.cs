using System;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    public enum GenreDObjectif { PremiereTribu, Rallier, Percer, Explorer, Renaissance, Pierre, Fouiller, Apprendre }

    /// <summary>
    /// L'objectif de la mare (ticket #40) : UN repère de progression, tiré de l'état réel à
    /// chaque fois — rien n'est mémorisé, rien n'est donné. Ni quête, ni récompense, ni ordre
    /// imposé, ni voix : une ligne, une jauge quand elle a un sens, et le panneau où l'on agit.
    ///
    /// Il se tait pendant le guidage des premiers gestes (#21), qui montre déjà le chemin, et ne
    /// répète pas les aperçus de Creuser (#19) : il dit le but (le bout du lieu, la percée, le
    /// banc à rallier), pas le prochain achat. Dans l'ordre :
    ///   1. tout est creusé : la pierre ;
    ///   2. aucun banc accueilli : le premier ;
    ///   3. une percée attend des tribus : les rallier ;
    ///   4. la roche est hors de portée (blocage doux) : rentrer dans l'œuf ;
    ///   5. le prochain creux est une percée : percer vers le lieu suivant ;
    ///   6. sinon : explorer le lieu jusqu'au bout.
    /// </summary>
    public static class Objectifs
    {
        /// `Part` : la jauge, de 0 à 1 ; null sans jauge. `Compte` : « 3 / 6 », ou null.
        /// `Ouvrir` : le panneau où l'on agit, ou Aucun (le geste est sur la mare).
        /// `Prix` : ce que coûte le prochain pas vers le but (le banc le moins cher, le creux
        /// suivant), ou null quand le but n'est pas un achat.
        public sealed record Objectif(GenreDObjectif Genre, string Texte, double? Part, string Compte, Tiroir Ouvrir, Decimal? Prix = null);

        /// `guidageEnCours` : le guidage #21 montre déjà le geste ; l'objectif attend qu'il finisse.
        public static Objectif Choisir(EtatJeu etat, bool guidageEnCours)
        {
            if (etat == null || guidageEnCours) return null;
            var mana = etat.Cycle.ManaCourant;

            // Le royaume (phase 4, 2026-12-28) : la réserve monte, et c'est là qu'on confie les tâches.
            if (Royaume.AuTravail(etat))
                return Royaume.Acheve(etat) ? null : new Objectif(GenreDObjectif.Pierre, TextesDuRoyaume.Ecran.OBJECTIF,
                    Progression.Part(Royaume.Lire(etat).Reserve, Royaume.PrixDuPalier(etat)),
                    Format.Remplir(E.OBJECTIF_COMPTE, etat.Permanent.Offrandes, Constantes.PALIERS_DU_ROYAUME), Tiroir.Especes);

            if (Economie.ToutEstCreuse(etat))
                // Sans capacité (revue finale I2) : l'offrande a un prix, la jauge le suit.
                return new Objectif(GenreDObjectif.Pierre, E.OBJECTIF_PIERRE,
                    Progression.Part(mana, Pierre.Prix(etat)), null, Tiroir.Aucun, Constantes.CONTENANCE_ACTIVE ? null : Pierre.Prix(etat));

            if (!etat.Cycle.Especes.Values.Any(e => e.Debloquee))
            {
                Decimal? moinsCher = null;
                foreach (var e in Especes.Toutes)
                {
                    if (e.Palier >= etat.Cycle.PaliersOuverts) continue;
                    var c = Economie.CoutDeDeblocage(etat, e);
                    if (!moinsCher.HasValue || c.Lt(moinsCher.Value)) moinsCher = c;
                }
                return new Objectif(GenreDObjectif.PremiereTribu, E.OBJECTIF_PREMIERE_TRIBU,
                    moinsCher.HasValue ? Progression.Part(mana, moinsCher.Value) : (double?)null, null, Tiroir.Especes, moinsCher);
            }

            var cible = etat.Cycle.PaliersOuverts;
            var manquent = Economie.TribusARallierPourPercer(etat);
            if (manquent.Count > 0)
            {
                var lieu = Assises.DuPalier(cible - 1);
                var peuple = Especes.DeLAssise(lieu.Id).Count(e => e.Palier < cible);
                var ralliees = Math.Max(0, peuple - manquent.Count);
                var noms = string.Join(E.ET, manquent.Select(e => Format.NomDeLEspece(e.Id)));
                return new Objectif(GenreDObjectif.Rallier,
                    Format.Remplir(E.OBJECTIF_RALLIER, noms, Format.NomDeLAssise(Assises.DuPalier(cible).Id)),
                    peuple > 0 ? ralliees / (double)peuple : (double?)null,
                    Format.Remplir(E.OBJECTIF_COMPTE, ralliees, peuple), Tiroir.Especes);
            }

            // La boucle des reliques (2026-12-27) : la roche demande des cavités, ou un savoir. Dit AVANT la
            // renaissance : le joueur ne doit pas lire « rentre dans l'œuf » quand seule une cavité manque.
            if (PhrasesDeLaBoucle.Mur(etat) is string mur)
            {
                var savoir = BoucleDesReliques.SavoirManquant(etat);
                if (BoucleDesReliques.CavitesManquantes(etat) > 0)
                    return new Objectif(GenreDObjectif.Fouiller, mur, null,
                        Format.Remplir(E.OBJECTIF_COMPTE, Constantes.CAVITES_POUR_PERCER - BoucleDesReliques.CavitesManquantes(etat), Constantes.CAVITES_POUR_PERCER), Tiroir.Debloquer);
                // Le prochain savoir est payable : on l'apprend ; sinon, une tribu doit voyager.
                return new Objectif(GenreDObjectif.Apprendre, mur, null, null,
                    savoir != null && Voyages.PeutApprendre(etat, Voyages.Suivant(etat)) ? Tiroir.Oeuf : Tiroir.Especes);
            }

            // Sans capacité (2026-12-22) : on piétine au mur (`PreteARenaitre`), ou tout est creusé.
            if (Economie.EstBloque(etat) || IdlePond.Noyau.Renaissance.PreteARenaitre(etat))
                return new Objectif(GenreDObjectif.Renaissance, E.OBJECTIF_RENAISSANCE, null, null, Tiroir.Oeuf);

            if (Economie.EstUnePercee(cible))
                return new Objectif(GenreDObjectif.Percer,
                    Format.Remplir(E.OBJECTIF_PERCER, Format.NomDeLAssise(Assises.DuPalier(cible).Id)),
                    Progression.Part(mana, Economie.CoutDeDescente(etat, cible)), null, Tiroir.Aucun, Economie.CoutDeDescente(etat, cible));

            var ici = Assises.DuPalier(Math.Max(0, cible - 1));
            var maitrise = Economie.MaitriseDuLieu(etat, ici);
            var fin = ici.IndexPremierPalier + ici.NombreDePaliers;
            var dernier = fin >= Math.Min(etat.LimiteDeContenu, Constantes.NOMBRE_DE_PALIERS);
            return new Objectif(GenreDObjectif.Explorer,
                Format.Remplir(dernier ? E.OBJECTIF_EXPLORER_DERNIER : E.OBJECTIF_EXPLORER, Format.NomDeLAssise(ici.Id)),
                maitrise / (double)Math.Max(1, ici.NombreDePaliers),
                Format.Remplir(E.OBJECTIF_COMPTE, maitrise, ici.NombreDePaliers), Tiroir.Aucun, Economie.CoutDeDescente(etat, cible));
        }
    }
}
