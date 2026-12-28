using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — les expéditions : une tribu convaincue part pour un lieu ouvert, y reste
    /// un temps fixe, et rapporte du mana et peut-être une relique (spec 2026-11-27).
    ///
    /// Pur et sans hasard : le départ fige la durée et le mana promis ; le tirage de la
    /// relique n'a lieu qu'à l'arrivée, jamais sur le chemin continu.
    /// </summary>
    public static class Expeditions
    {
        /// Vrai dès que `PROFONDEUR_DES_EXPEDITIONS` paliers ont été ouverts, dans ce cycle ou un précédent.
        /// Dans la boucle des reliques, elles attendent la troisième phase, devant le mur de la Fosse.
        public static bool Debloquees(EtatJeu etat) =>
            BoucleDesReliques.Active(etat) ? Phases.Ouverte(etat, PhaseDeJeu.Voyager) :
            Math.Max(etat.Permanent.ProfondeurMaxAtteinte, etat.Cycle.PaliersOuverts) >= Constantes.PROFONDEUR_DES_EXPEDITIONS;

        /// Un lieu est ouvert quand son premier palier est creusé.
        public static bool LieuOuvert(EtatJeu etat, Assise lieu) => lieu.IndexPremierPalier < etat.Cycle.PaliersOuverts;

        /// Un lieu est atteint quand son premier palier a été creusé, dans ce cycle ou un précédent :
        /// la vitrine des reliques ne garde plus le secret d'un lieu atteint une fois.
        public static bool LieuAtteint(EtatJeu etat, Assise lieu) =>
            lieu.IndexPremierPalier < Math.Max(etat.Permanent.ProfondeurMaxAtteinte, etat.Cycle.PaliersOuverts);

        /// Le lieu de la tribu et celui juste avant lui, ouverts ou non, dans l'ordre des rangs :
        /// tout ce qu'elle pourra un jour viser. L'écran construit ses boutons d'après cette liste.
        public static IReadOnlyList<Assise> LieuxDeLaTribu(Espece espece)
        {
            var chezElle = Assises.ParId(espece.Assise);
            return Assises.Toutes
                .Where(a => a.Rang == chezElle.Rang || a.Rang == chezElle.Rang - 1)
                .OrderBy(a => a.Rang)
                .ToList();
        }

        /// Les lieux de la tribu qui sont ouverts, dans l'ordre des rangs.
        public static IReadOnlyList<Assise> LieuxCompatibles(EtatJeu etat, Espece espece) =>
            LieuxDeLaTribu(espece).Where(a => LieuOuvert(etat, a)).ToList();

        public static double DureeSecondes(Assise lieu) => Constantes.DUREES_D_EXPEDITION_SECONDES[lieu.Rang - 1];

        /// Les reliques d'expédition de ce lieu que cette tribu peut trouver, tenues ou non.
        public static IReadOnlyList<Relique> ReliquesPossibles(Espece espece, Assise lieu) =>
            Reliques.DuLieu(lieu.Id)
                .Where(r => r.Source == SourceDeRelique.Expedition && r.Tribus.Contains(espece.Id))
                .ToList();

        /// Les reliques d'expédition de ce lieu que cette tribu peut trouver et que le séjour ne tient pas encore.
        public static IReadOnlyList<Relique> ReliquesARapporter(EtatJeu etat, Espece espece, Assise lieu) =>
            ReliquesPossibles(espece, lieu).Where(r => !etat.Cycle.Reliques.Contains(r.Id)).ToList();

        /// B : ce que la tribu aurait capté sur place pendant le voyage, à sa production d'alors.
        public static Decimal Base(EtatJeu etat, Espece espece, Assise lieu) =>
            Economie.ProductionDeLEspece(etat, espece).Mul(DureeSecondes(lieu));

        /// <summary>
        /// R, le rendement du prochain départ, entier de `RENDEMENT_MIN_POURCENT` à
        /// `RENDEMENT_MAX_POURCENT` (#65). Lu sur la graine courante salée, **sans faire avancer**
        /// le flux : rien n'est tiré de plus, les reliques gardent leurs tirages. Le flux n'avance
        /// qu'à une arrivée ; d'ici là, repartir, changer de tribu ou de lieu, ou recharger redonne
        /// le même R — aucun moyen de relancer le dé.
        /// </summary>
        public static int RendementAuDepart(EtatJeu etat)
        {
            var etendue = Constantes.RENDEMENT_MAX_POURCENT - Constantes.RENDEMENT_MIN_POURCENT + 1;
            var (valeur, _) = Prng.Tirer(new EtatPrng(etat.Prng.Graine ^ Constantes.SEL_DU_RENDEMENT));
            // `valeur` est dans [0, 1[ : le Min ne garde que la forme.
            return Constantes.RENDEMENT_MIN_POURCENT + Math.Min((int)(valeur * etendue), etendue - 1);
        }

        /// Ce que la tribu rapportera si elle part maintenant : B × R / 100. Figé au départ ; R
        /// n'est **pas** montré avant le retour — l'écran montre la fourchette.
        public static Decimal ManaPromis(EtatJeu etat, Espece espece, Assise lieu) =>
            Base(etat, espece, lieu).Mul(RendementAuDepart(etat) / 100.0);

        /// Ce que l'écran annonce avant le départ : de 0,95 B à 1,25 B, sans dire où tombera le retour.
        public static (Decimal Bas, Decimal Haut) Fourchette(EtatJeu etat, Espece espece, Assise lieu)
        {
            var b = Base(etat, espece, lieu);
            return (b.Mul(Constantes.RENDEMENT_MIN_POURCENT / 100.0), b.Mul(Constantes.RENDEMENT_MAX_POURCENT / 100.0));
        }

        public static bool EnVoyage(EtatJeu etat, string especeId) =>
            BoucleDesReliques.Active(etat)
                // Un voyage passe la renaissance : dans la vie suivante, la tribu est à accueillir comme les autres.
                ? Voyages.EnCours(etat).Any(v => v.Espece == especeId && v.Vie == etat.Permanent.NombreDeRenaissances)
                : etat.Cycle.Expedition != null && etat.Cycle.Expedition.Espece == especeId;

        /// Son mana manque à la mare. La coque de boue cuite, tenue, garde une tribu en voyage présente.
        public static bool Manque(EtatJeu etat, string especeId) =>
            EnVoyage(etat, especeId) && !BoucleDesReliques.Joue(etat, RegleDeRelique.TribuEnVoyagePresente);

        /// <summary>
        /// La tribu rentre. Appelé par `Reducteur.TickDetaille` à l'instant exact de l'arrivée,
        /// jamais ailleurs : c'est le seul endroit du noyau où le PRNG est tiré pendant un pas.
        ///
        /// Le mana promis entre comme la production : borné par la contenance du moment, le
        /// surplus expire vers l'ambiant. Un premier tirage décide s'il y a une relique ; un
        /// second, seulement alors, choisit laquelle parmi celles que le séjour ne tient pas
        /// encore. S'il n'en reste aucune, un seul tirage et rien d'autre que le mana.
        /// </summary>
        public static (EtatJeu Etat, RetourDExpedition Retour) Arriver(EtatJeu etat)
        {
            var expedition = etat.Cycle.Expedition;
            if (expedition == null) return (etat, null);
            var espece = Especes.ParId(expedition.Espece);
            var lieu = Assises.ParId(expedition.Assise);

            var brut = etat.Cycle.ManaCourant.Add(expedition.ManaPromis);
            var manaCourant = Decimal.Min(brut, Economie.Contenance(etat));
            var expire = brut.Sub(manaCourant);
            // Jauge déjà pleine : rien n'entre, la promesse retourne à l'eau telle quelle (la
            // soustraction dans un grand solde la rognerait).
            if (!manaCourant.Gt(etat.Cycle.ManaCourant) && !manaCourant.Lt(etat.Cycle.ManaCourant)) expire = expedition.ManaPromis;

            var (valeur, prng) = Prng.Tirer(etat.Prng);
            string trouvee = null;
            var candidates = ReliquesARapporter(etat, espece, lieu);
            if (valeur < Constantes.CHANCES_DE_RELIQUE[lieu.Rang - 1] && candidates.Count > 0)
            {
                var (choix, suivant) = Prng.Tirer(prng);
                prng = suivant;
                // `choix` est dans [0, 1[ : l'index ne déborde pas, le Min ne garde que la forme.
                trouvee = candidates[Math.Min((int)(choix * candidates.Count), candidates.Count - 1)].Id;
            }

            var reliques = trouvee == null ? etat.Cycle.Reliques : etat.Cycle.Reliques.Append(trouvee).ToList();
            var journal = trouvee == null || etat.Permanent.ReliquesTrouvees.Contains(trouvee)
                ? etat.Permanent.ReliquesTrouvees
                : etat.Permanent.ReliquesTrouvees.Append(trouvee).ToList();

            var rentree = etat with
            {
                Prng = prng,
                Cycle = etat.Cycle with { ManaCourant = manaCourant, Expedition = null, Reliques = reliques },
                Permanent = etat.Permanent with
                {
                    ManaAmbiant = expire.Gt(0) ? etat.Permanent.ManaAmbiant.Add(expire) : etat.Permanent.ManaAmbiant,
                    ReliquesTrouvees = journal,
                },
            };
            // Rien n'expire : le crédit est exactement la promesse (la soustraction `nouveau −
            // ancien` la rognerait dans un grand solde). Sinon, ce qui est vraiment entré.
            var credite = expire.Gt(0) ? manaCourant.Sub(etat.Cycle.ManaCourant) : expedition.ManaPromis;
            if (credite.Lt(0)) credite = Decimal.Zero;
            var premiere = trouvee != null && !etat.Permanent.ReliquesTrouvees.Contains(trouvee);
            return (rentree, new RetourDExpedition(espece.Id, lieu.Id, expedition.ManaPromis, trouvee,
                credite, expire.Gt(0) ? expire : Decimal.Zero, premiere, expedition.RendementPourcent));
        }
    }
}
