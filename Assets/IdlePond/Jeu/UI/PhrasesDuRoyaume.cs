using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using T = IdlePond.Noyau.Donnees.TextesDuRoyaume.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>Ce que l'écran dit du royaume (phase 4, 2026-12-28). Pur : l'état entre, des phrases sortent.</summary>
    public static class PhrasesDuRoyaume
    {
        static string R(string phrase, params object[] valeurs) => Format.Remplir(phrase, valeurs);
        static int Pour100(double part) => (int)Math.Floor(Math.Max(0, Math.Min(1, part)) * 100);

        public static bool Visible(EtatJeu etat) => Phases.Ouverte(etat, PhaseDeJeu.Fonder);

        public sealed record Peuple(string Lieu, string Nom, string Don, Tache Tache);

        /// `Chantier` et `Effet` : l'ouvrage en cours, ou null. `Peuples` vide : la pierre n'est pas rejointe.
        public sealed record Page(string Seuil, string Reserve, double Part, string Temps, string Reste, string Entente,
            string Chantier, string Effet, string Avancee, IReadOnlyList<Peuple> Peuples, IReadOnlyList<(string Nom, string Effet)> Debout);

        public static string Niveaux() => R(T.NIVEAUX, Constantes.NIVEAU_DU_ROYAUME, Format.Pourcent(Constantes.FORCE_PAR_NIVEAU_AU_ROYAUME));

        public static string Seuils() => R(T.FORCE_DES_SEUILS, TextesDeLaBoucle.N(Constantes.FORCE_D_UN_SEUIL));

        public static string Seuil(EtatJeu etat) => R(T.SEUILS, Math.Min(etat.Permanent.Offrandes + 1, Constantes.PALIERS_DU_ROYAUME), Constantes.PALIERS_DU_ROYAUME);

        public static string Reserve(EtatJeu etat) => R(T.RESERVE, Format.Montant(Royaume.Lire(etat).Reserve), Format.Montant(Royaume.PrixDuPalier(etat)));

        public static Page Lire(EtatJeu etat)
        {
            var royaume = Royaume.Lire(etat);
            var debout = royaume.Ouvrages.Select(RegistreDesOuvrages.ParId)
                .Select(o => (TextesDuRoyaume.NomDeLOuvrage(o.Id), TextesDuRoyaume.EffetDeLOuvrage(o))).ToList();
            var acheve = Royaume.Acheve(etat);
            var part = acheve ? 1 : Progression.Part(royaume.Reserve, Royaume.PrixDuPalier(etat));
            var reserve = acheve ? null : Reserve(etat);
            var reste = acheve ? T.ACHEVE : R(T.RESTE_EN_TOUT, Format.Montant(Royaume.ResteEnTout(etat)));
            if (!Royaume.AuTravail(etat))
                return new Page(Seuil(etat), reserve, part, T.LOIN_DE_LA_PIERRE, reste, null, null, null, null, new Peuple[0], debout);

            var attente = Royaume.SecondesDuPalier(etat);
            var temps = acheve ? null : double.IsInfinity(attente) ? T.RESERVE_A_LA_MAIN : R(T.RESERVE_TEMPS, Format.Duree(attente));
            var entente = Royaume.Entente(etat);
            var chantier = Royaume.Chantier(etat);
            string avancee;
            if (chantier == null) avancee = royaume.Ouvrages.Count == RegistreDesOuvrages.Tous.Count ? T.CHANTIERS_FINIS : T.CHANTIER_VIDE;
            else
            {
                var fait = Pour100(Progression.Part(royaume.Avancee, Royaume.PrixDeLOuvrage(etat, chantier)));
                var secondes = Royaume.SecondesDuChantier(etat);
                avancee = double.IsInfinity(secondes) ? R(T.CHANTIER_AVANCE, fait) : R(T.CHANTIER_TEMPS, fait, Format.Duree(secondes));
            }
            return new Page(Seuil(etat), reserve, part, temps, reste,
                royaume.Ouvrages.Count == 0 ? null : entente >= 1 ? T.ENTENTE_ENTIERE : R(T.ENTENTE_BASSE, Pour100(entente)),
                chantier == null ? null : R(T.CHANTIER, TextesDuRoyaume.NomDeLOuvrage(chantier.Id)),
                chantier == null ? null : TextesDuRoyaume.EffetDeLOuvrage(chantier), avancee,
                Royaume.Peuples(etat).Select(a => new Peuple(a, R(T.PEUPLE, a == Representants.EAU_BASSE ? TextesDuRoyaume.DE_L_EAU_BASSE : Format.DuLieu(a)),
                    R(T.DON, TextesDuRoyaume.NomDeLaTache(RegistreDesOuvrages.DonDuPeuple(a))), Royaume.TacheDe(etat, a))).ToList(),
                debout);
        }

        /// Dédier : tout mana est bon à prendre, tant que l'eau n'est pas pure.
        public static Disponibilite PourDedier(EtatJeu etat)
        {
            if (Royaume.Acheve(etat)) return Disponibilites.AuMaximum();
            var prix = Royaume.ResteADedier(etat);
            return etat.Cycle.ManaCourant.Gt(0) ? new Disponibilite(CauseDeBlocage.Aucune, prix, IdlePond.Noyau.Decimal.Zero, 1) : Disponibilites.EnMana(etat, prix);
        }

        public static string OuvrageDebout(string id) =>
            R(T.ANNONCE_D_OUVRAGE, TextesDuRoyaume.NomDeLOuvrage(id), TextesDuRoyaume.EffetDeLOuvrage(RegistreDesOuvrages.ParId(id)));
    }
}
