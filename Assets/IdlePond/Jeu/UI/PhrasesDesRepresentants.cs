using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using T = IdlePond.Noyau.Donnees.TextesDesRepresentants.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>Ce que l'écran dit des cinq représentants (2026-12-28, 2026-12-29). Pur : l'état entre, des phrases sortent.</summary>
    public static class PhrasesDesRepresentants
    {
        /// Un geste possible. `Confirmation` : la question à poser avant, quand on ne peut pas revenir dessus.
        public sealed record Choix(string Id, string Nom, bool Actif, Func<EtatJeu, EtatJeu> Geste, string Confirmation = null);

        /// `Part` : la jauge, null quand il n'y a plus rien à attendre.
        public sealed record Carte(string Eau, string Titre, string Demande, string Avancee, double? Part, string Promesse, IReadOnlyList<Choix> Choix);

        static readonly Choix[] AUCUN = new Choix[0];

        /// Ceux qu'on a rencontrés, et eux seuls : d'abord ceux qui attendent. Vide avant le premier.
        public static IReadOnlyList<Carte> Lire(EtatJeu etat) =>
            Eaux.Toutes.Where(e => Eaux.Rencontree(etat, e)).OrderBy(e => Eaux.Accueillie(etat, e)).Select(e => Une(etat, e)).ToList();

        static Carte Une(EtatJeu etat, string eau)
        {
            var titre = TextesDesRepresentants.Titre(eau);
            if (Eaux.Accueillie(etat, eau))
            {
                var fait = TextesDesRepresentants.Commun() + " " + T.AU_ROYAUME;
                if (eau != Eaux.PRISE) return new Carte(eau, titre, T.ACCUEILLI + " " + TextesDesRepresentants.Service(eau), null, null, fait, AUCUN);
                var portee = Eaux.TribuPorteeParLaPrise(etat);
                return new Carte(eau, titre, T.ACCUEILLI + " " + TextesDesRepresentants.Service(eau),
                    portee == null ? T.PRISE_A_CHOISIR : Format.Remplir(T.PRISE_PORTEE, Format.NomDeLEspece(portee)), null, fait,
                    portee != null ? AUCUN : Especes.Toutes.Where(t => etat.Cycle.Especes.TryGetValue(t.Id, out var v) && v.Debloquee)
                        .Select(t => new Choix(t.Id, Format.Capitale(Format.NomDeLEspece(t.Id)), false, e => Eaux.Porter(e, t.Id),
                            Format.Remplir(T.PRISE_CONFIRMER, Format.NomDeLEspece(t.Id)))).ToList());
            }
            var (avancee, part, choix) = eau == Eaux.BASSE ? Basse(etat) : eau == Eaux.ORAGE ? Orage(etat) : eau == Eaux.PRISE ? Prise(etat) : eau == Eaux.ROUGE ? Rouge(etat) : Close(etat);
            return new Carte(eau, titre, TextesDesRepresentants.Demande(eau), avancee, part, T.PROMESSE + " " + TextesDesRepresentants.Service(eau), choix);
        }

        static (string, double, IReadOnlyList<Choix>) Basse(EtatJeu etat)
        {
            var r = Representants.Lire(etat);
            var part = r.Donne / Constantes.DON_A_L_EAU_BASSE_SECONDES;
            var fait = (int)Math.Floor(part * 100);
            var secondes = Representants.SecondesDuDon(etat);
            return (double.IsInfinity(secondes) ? Format.Remplir(T.AVANCEE, fait) : Format.Remplir(T.AVANCEE_TEMPS, fait, Format.Duree(secondes)), part,
                Representants.CESSIONS.Select(c => new Choix("ceder-" + Format.Pourcent(c), c == 0 ? T.RIEN : Format.Remplir(T.PART, Format.Pourcent(c)),
                    r.Cession == c, e => Representants.Ceder(e, c))).ToList());
        }

        static double Fait(EtatJeu etat, string eau) => (double)Eaux.Avancee(etat, eau) / Eaux.Demande(eau);

        static (string, double, IReadOnlyList<Choix>) Orage(EtatJeu etat) =>
            (Format.Remplir(T.ORAGE_AVANCEE, Eaux.Avancee(etat, Eaux.ORAGE), Eaux.Demande(Eaux.ORAGE)) + " "
                + Format.Remplir(Eaux.OrageEnCours(etat) ? T.ORAGE_EN_COURS : T.ORAGE_A_VENIR, Format.Duree(Eaux.SecondesDeLOrage(etat))), Fait(etat, Eaux.ORAGE), AUCUN);

        static (string, double, IReadOnlyList<Choix>) Prise(EtatJeu etat)
        {
            var promise = Eaux.Promise(etat);
            var tenues = Eaux.Avancee(etat, Eaux.PRISE);
            return (promise == null ? T.PRISE_SANS_PROMESSE : Format.Remplir(T.PRISE_AVANCEE, Format.NomDeLaRelique(promise), tenues, Eaux.Demande(Eaux.PRISE)), Fait(etat, Eaux.PRISE),
                etat.Cycle.Reliques.Select(r => new Choix(r, Format.NomDeLaRelique(r), r == promise, e => Eaux.Promettre(e, r),
                    tenues > 0 && r != promise ? Format.Remplir(T.PRISE_CHANGER, Format.NomDeLaRelique(r)) : null)).ToList());
        }

        static (string, double, IReadOnlyList<Choix>) Rouge(EtatJeu etat) =>
            (Format.Remplir(T.ROUGE_AVANCEE, Eaux.Avancee(etat, Eaux.ROUGE), Eaux.Demande(Eaux.ROUGE)) + (etat.Cycle.Reliques.Count == 0 ? " " + T.ROUGE_SANS_RELIQUE : ""), Fait(etat, Eaux.ROUGE),
                etat.Cycle.Reliques.Select(r => new Choix(r, Format.NomDeLaRelique(r), false, e => Eaux.Sacrifier(e, r),
                    Format.Remplir(T.ROUGE_CONFIRMER, Format.NomDeLaRelique(r)))).ToList());

        static (string, double, IReadOnlyList<Choix>) Close(EtatJeu etat)
        {
            var lieux = Eaux.LieuxAMontrer(etat);
            return (Format.Remplir(T.CLOSE_AVANCEE, lieux, Eaux.LieuxDemandes), (double)lieux / Eaux.LieuxDemandes,
                lieux < Eaux.LieuxDemandes ? AUCUN : new[] { new Choix("montrer", T.CLOSE_MONTRER, false, Eaux.Montrer) });
        }
    }
}
