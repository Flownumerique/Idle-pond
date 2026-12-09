using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Noyau
{
    /// <summary>
    /// IdlePond — les aménagements dans l'état (2026-12-09, spec du premier refuge permanent).
    ///
    /// Trois gestes, purs comme le reste du noyau :
    ///   - `Verifier` : en fin de pas, après le récit, la proposition d'un aménagement devient
    ///     connue dès que son seuil est atteint (D2). Jamais de réalisation implicite ;
    ///   - `Realiser` : le joueur paie une fois, en mana (D3). Refusé, l'état revient inchangé ;
    ///   - `PointDeReveil` : où la renaissance réveille le héros (D4, D5). Le seul endroit qui le
    ///     calcule ; rien n'est stocké.
    ///
    /// Sans aménagement réalisé, rien ne change : c'est ce qui garde la parité (D11).
    /// </summary>
    public static class Refuges
    {
        public static bool EstDecouvert(EtatJeu etat, string id) =>
            id != null && etat.Permanent.Amenagements.ContainsKey(id);

        public static bool EstRealise(EtatJeu etat, string id) =>
            id != null && etat.Permanent.Amenagements.TryGetValue(id, out var entree) && entree.RealiseAuCycle.HasValue;

        /// Combien d'aménagements sont réalisés, toutes vies confondues.
        public static int Realises(EtatJeu etat)
        {
            var n = 0;
            foreach (var entree in etat.Permanent.Amenagements.Values)
                if (entree.RealiseAuCycle.HasValue) n += 1;
            return n;
        }

        /// <summary>
        /// Le prix d'un aménagement : `Facteur × CoutBaseDuPalier(CreuxDAncrage)`. Fixe, sans
        /// aucun levier — ni technique, ni succès, ni bonus ne le baissent.
        /// </summary>
        public static Decimal Prix(Amenagement amenagement) =>
            Economie.CoutBaseDuPalier(amenagement.Prix.CreuxDAncrage).Mul(amenagement.Prix.Facteur);

        /// Le site est ouvert dans cette vie : le creux de l'aménagement est creusé.
        public static bool SiteOuvert(EtatJeu etat, Amenagement amenagement) =>
            etat.Cycle.PaliersOuverts > amenagement.Creux;

        /// <summary>
        /// Rend connues les propositions dont le seuil vient d'être atteint ; rend le MÊME état si
        /// aucune. La table est reconstruite dans l'ordre du registre, comme les chapitres.
        /// </summary>
        public static EtatJeu Verifier(EtatJeu etat)
        {
            List<string> nouveaux = null;
            foreach (var amenagement in Amenagements.Tous)
            {
                if (EstDecouvert(etat, amenagement.Id)) continue;
                if (!RegleDesSucces.EstAtteint(etat, amenagement.Decouverte)) continue;
                (nouveaux ??= new List<string>()).Add(amenagement.Id);
            }
            if (nouveaux == null) return etat;

            var table = new Dictionary<string, EntreeDAmenagement>();
            foreach (var amenagement in Amenagements.Tous)
            {
                if (etat.Permanent.Amenagements.TryGetValue(amenagement.Id, out var deja)) table[amenagement.Id] = deja;
                else if (nouveaux.Contains(amenagement.Id))
                    table[amenagement.Id] = new EntreeDAmenagement(etat.Permanent.NombreDeRenaissances, null);
            }
            return etat with { Permanent = etat.Permanent with { Amenagements = table } };
        }

        /// <summary>
        /// Aménager (D3) : refusé — la MÊME référence — si l'aménagement est inconnu du registre,
        /// non découvert, déjà réalisé, si son site n'est pas ouvert dans cette vie, ou si le prix
        /// n'est pas payable. Sinon, dans une seule transition : le mana est débité et la vie de la
        /// réalisation est écrite. Aucun compteur de technique, aucun effet de production, le
        /// Souffle intact. Un second appel rend la même référence : rien n'est payé deux fois.
        ///
        /// `amenagement` est l'entrée du registre — la mesure du prix (`MesureDuRefugeTests`) y
        /// passe une copie au facteur changé, sans toucher aux constantes.
        /// </summary>
        public static EtatJeu Realiser(EtatJeu etat, Amenagement amenagement)
        {
            if (amenagement == null || Amenagements.ParId(amenagement.Id) == null) return etat;
            if (!etat.Permanent.Amenagements.TryGetValue(amenagement.Id, out var entree)) return etat;
            if (entree.RealiseAuCycle.HasValue) return etat;
            if (!SiteOuvert(etat, amenagement)) return etat;
            var prix = Prix(amenagement);
            if (etat.Cycle.ManaCourant.Lt(prix)) return etat;

            var table = new Dictionary<string, EntreeDAmenagement>();
            foreach (var a in Amenagements.Tous)
            {
                if (a.Id == amenagement.Id) table[a.Id] = entree with { RealiseAuCycle = etat.Permanent.NombreDeRenaissances };
                else if (etat.Permanent.Amenagements.TryGetValue(a.Id, out var autre)) table[a.Id] = autre;
            }
            return etat with
            {
                Cycle = etat.Cycle with { ManaCourant = etat.Cycle.ManaCourant.Sub(prix) },
                Permanent = etat.Permanent with { Amenagements = table },
            };
        }

        /// <summary>
        /// Où la renaissance réveille le héros : combien de creux restent ouverts.
        ///
        ///   min( LimiteDeContenu, max( PALIERS_OUVERTS_AU_DEPART, max(CreuxTenus des réalisés) ) )
        ///
        /// Sans aménagement réalisé, c'est `PALIERS_OUVERTS_AU_DEPART`, exactement comme avant.
        /// La profondeur de la vie qui s'achève n'entre pas ici (D5).
        /// </summary>
        public static int PointDeReveil(EtatJeu etat)
        {
            var tenus = 0;
            foreach (var amenagement in Amenagements.Tous)
                if (EstRealise(etat, amenagement.Id)) tenus = Math.Max(tenus, amenagement.CreuxTenus);
            if (tenus <= Constantes.PALIERS_OUVERTS_AU_DEPART) return Constantes.PALIERS_OUVERTS_AU_DEPART;
            return Math.Max(Constantes.PALIERS_OUVERTS_AU_DEPART, Math.Min(etat.LimiteDeContenu, tenus));
        }

        /// <summary>
        /// Consigner une mise en scène jouée (D7). Idempotent : la MÊME référence si l'id est
        /// inconnu ou déjà consigné. La liste suit l'ordre du registre. Aucun effet économique.
        /// </summary>
        public static EtatJeu ConsignerUneScene(EtatJeu etat, string id)
        {
            if (!MisesEnScene.Existe(id)) return etat;
            if (etat.Permanent.ScenesJouees.Contains(id)) return etat;
            var jouees = MisesEnScene.Toutes.Where(s => s == id || etat.Permanent.ScenesJouees.Contains(s)).ToArray();
            return etat with { Permanent = etat.Permanent with { ScenesJouees = jouees } };
        }
    }
}
