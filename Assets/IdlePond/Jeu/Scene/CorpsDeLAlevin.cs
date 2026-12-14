using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// Ce que le corps de l'alevin montre de ses achats (#63, phase A ; associations validées
    /// le 2026-12-09, calques validés le 2026-12-10) : le palier de la teinte du ventre, celui
    /// des détails de croissance, le nombre d'emplacements de pendeloques et, dans l'ordre,
    /// le lieu de chaque relique qui y pend. `Breloques` ne dépasse jamais `Emplacements`.
    /// </summary>
    /// `Force` : le palier de Prendre plus fort (#63, association 1) — il ne se dessine pas sur le
    /// corps, il élargit l'onde du toucher (`OndeDuHeros`).
    public sealed record VueDuCorps(int Ventre, int Croissance, int Emplacements, IReadOnlyList<string> Breloques, int Force = 0)
    {
        public static readonly VueDuCorps NU = new VueDuCorps(0, 0, 0, Array.Empty<string>());

        /// Pour la clé de la scène : deux corps qui se dessinent pareil ont la même.
        public string Clef => Ventre + ":" + Croissance + ":" + Emplacements + ":" + string.Join(",", Breloques ?? Array.Empty<string>()) + ":" + Force;
    }

    /// <summary>
    /// IdlePond — le corps de l'alevin raconte des achats qui EXISTENT déjà (#63, phase A) ; il
    /// n'ajoute ni bonus, ni rang, ni prix, ni donnée de sauvegarde. Pur : tout se lit dans l'état.
    ///   - Apprendre à porter → le ventre se réchauffe aux rangs 1, 4, 7 et 10 de l'amélioration
    ///     de séjour (une couleur, jamais la silhouette) ;
    ///   - Garde des reliques → un emplacement par rang (quatre au plus), et une breloque par
    ///     relique RÉELLEMENT tenue dans la vie, à la couleur de son lieu — jamais inventée ;
    ///   - Prendre plus fort → l'onde du toucher s'élargit aux rangs 1, 4, 7 et 10, un second
    ///     cercle dès le rang 4, deux étincelles par palier (prototype validé avec la base Q12) ;
    ///   - Grandir → au stade 2 (niveaux 16 à 255), des écailles aux niveaux 48 et 96, une ligne
    ///     d'or à 160, un liseré aux nageoires à 220.
    /// Ces seuils sont des seuils de DESSIN (Q12), pas des seuils économiques ; ajustables après
    /// la vraie partie. Les calques : `outils/da/planche_corps.py --ecrire`.
    /// </summary>
    public static class CorpsDeLAlevin
    {
        public static readonly IReadOnlyList<int> RANGS_DU_VENTRE = new[] { 1, 4, 7, 10 };
        public static readonly IReadOnlyList<int> RANGS_DE_FORCE = new[] { 1, 4, 7, 10 };
        public static readonly IReadOnlyList<int> NIVEAUX_DE_CROISSANCE = new[] { 48, 96, 160, 220 };
        public const int STADE_DE_LA_CROISSANCE = 2;
        public const int EMPLACEMENTS = 4;

        /// La couleur d'une breloque : celle de la marque de son lieu (RegistreDArt.MARQUES) ; la
        /// Saumure, qui n'ajoute aucune marque, sa nacre.
        public static readonly IReadOnlyDictionary<string, int> COULEURS_DES_BRELOQUES = new Dictionary<string, int>
        {
            ["noue"] = 0x8FE070, ["gour"] = 0x8FD8FF, ["aven"] = 0xC080FF,
            ["fosse"] = 0xBFF0FF, ["faille"] = 0xFF8A30, ["saumure"] = 0xE8E0D0,
        };

        /// Combien de seuils la valeur a franchis.
        public static int Palier(IReadOnlyList<int> seuils, int valeur) => seuils.Count(s => valeur >= s);

        public static VueDuCorps De(EtatJeu etat)
        {
            var ventre = Palier(RANGS_DU_VENTRE, Economie.RangDAmelioration(etat, AmeliorationsDeRenaissance.SEJOUR_ID));
            var niveau = etat.Cycle.NiveauDuHeros;
            var croissance = Gabarits.StadeDuNiveau(niveau) == STADE_DE_LA_CROISSANCE ? Palier(NIVEAUX_DE_CROISSANCE, niveau) : 0;
            var emplacements = Math.Min(EMPLACEMENTS, Economie.RangDAmelioration(etat, AmeliorationsDeRenaissance.RELIQUES_ID));
            var tenues = etat.Cycle.Reliques ?? Array.Empty<string>();
            var breloques = Reliques.Toutes
                .Where(r => tenues.Contains(r.Id))
                .Select(r => r.Assise)
                .Take(emplacements)
                .ToArray();
            var force = Palier(RANGS_DE_FORCE, Economie.RangDAmelioration(etat, AmeliorationsDeRenaissance.TOUCHER_ID));
            return new VueDuCorps(ventre, croissance, emplacements, breloques, force);
        }

        public static int CouleurDeLaBreloque(string assise) =>
            assise != null && COULEURS_DES_BRELOQUES.TryGetValue(assise, out var c) ? c : 0xFFFBEA;
    }
}
