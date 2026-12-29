using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    public sealed record VueDEspece(string Id, int Rang, int Niveau, int StadeDessine = 0);

    public sealed record VueDePalier(
        int Index,
        string Assise,
        // 1 à 6.
        int RangDAssise,
        // L'espèce débloquée que ce palier porte, ou rien.
        VueDEspece Espece,
        // #141 : elle est en expédition. Son creux reste le sien, vide le temps du voyage.
        bool EnVoyage = false);

    /// Un palier pas encore creusé : de la roche, dans l'obscurité, jusqu'au bas de l'assise.
    public sealed record VueDeRoche(int Index, string Assise);

    /// `Stade` : 0 à 3, la taille dessinée du corps (spec DA §3). Il remplace l'échelle
    /// continue de la spec 2026-09-17 [D12] : le pixel art ne s'agrandit pas.
    /// `Renaissances` : le compte de ses renaissances, qui ne se perd jamais — il porte son éveil
    /// (bible v0.4).
    /// `Corps` : ce que son corps montre de ses achats (#63) ; null se dessine nu.
    public sealed record VueDuHeros(int Niveau, int Stade, IReadOnlyList<string> Couches, int Renaissances = 0, VueDuCorps Corps = null);

    /// <summary>
    /// IdlePond — la vue de la scène : ce que la scène dessine, sans Unity.
    ///
    /// Projection PURE de l'état (spec 2026-09-17 [D9]). La scène ne lit jamais
    /// `EtatJeu` : elle reçoit cette structure et la dessine. C'est ce qui rend le
    /// décor testable par ses données, et remplaçable par de vrais sprites sans toucher
    /// au noyau. Même contrainte de pureté que le noyau : aucune référence à
    /// UnityEngine (`VueDeSceneTests` le vérifie).
    /// </summary>
    public sealed class VueDeScene
    {
        /// Au-delà, le banc ne grossit plus : il resterait illisible dans une bande de 56.
        public const int POISSONS_MAX_PAR_GROUPE = 14;

        string clef;

        public VueDeScene(IReadOnlyList<VueDePalier> paliers, VueDuHeros heros, bool eauTroublee, bool sature,
            IReadOnlyList<VueDeRoche> roches = null, VueDeLaNoue noue = null, bool refugeRealise = false,
            PresenceDesEgares egares = PresenceDesEgares.Aucun, EtatDeCavite passageDesLoches = EtatDeCavite.Inconnue,
            bool premiereSortieAuRefuge = false)
        {
            PremiereSortieAuRefuge = premiereSortieAuRefuge;
            PassageDesLoches = passageDesLoches;
            Paliers = paliers;
            Roches = roches ?? Array.Empty<VueDeRoche>();
            Noue = noue ?? VueDeLaNoue.NATURELLE;
            RefugeRealise = refugeRealise;
            Egares = egares;
            Heros = heros;
            EauTroublee = eauTroublee;
            Sature = sature;
        }

        public IReadOnlyList<VueDePalier> Paliers { get; }

        /// La roche à creuser, sous l'eau : vide quand tout le contenu livré est creusé.
        public IReadOnlyList<VueDeRoche> Roches { get; }
        /// Les améliorations locales de la Noue dans cette vie (#30) : sa largeur et son aspect.
        public VueDeLaNoue Noue { get; }
        /// La troisième couche de la Noue (#30, décisions complémentaires du 2026-12-09) : le refuge
        /// réalisé, qui reste d'une vie à l'autre — sa cavité aménagée et ses abords.
        public bool RefugeRealise { get; }
        /// Les égarés qui habitent la cavité (#133), déduits de l'état du refuge.
        public PresenceDesEgares Egares { get; }
        /// N-4, le passage des loches, dans la paroi droite du creux 3 de la Noue (#190, tranche
        /// 4b) : inconnue par défaut, rien n'est dessiné.
        public EtatDeCavite PassageDesLoches { get; }
        /// Le héros vient-il de renaître pour la première fois depuis que le refuge est réalisé ?
        /// Vrai pendant toute cette vie-là : la scène s'en sert à la renaissance, pour ralentir le
        /// trajet de l'alevin de l'arche à sa place (#140).
        public bool PremiereSortieAuRefuge { get; }

        /// La même vue, avec un autre état pour N-4 : pour les captures de contrôle.
        public VueDeScene AvecLePassageDesLoches(EtatDeCavite etat) =>
            new VueDeScene(Paliers, Heros, EauTroublee, Sature, Roches, Noue, RefugeRealise, Egares, etat, PremiereSortieAuRefuge);
        public VueDuHeros Heros { get; }
        public bool EauTroublee { get; }
        public bool Sature { get; }

        /// <summary>
        /// La mue (spec DA §3) : le corps passe à un stade plus grand. Jamais au premier
        /// dessin — une partie chargée n'a pas mué —, jamais en rapetissant — la renaissance
        /// n'est pas une mue. La vue ne connaît qu'un état : c'est la scène qui retient le
        /// stade qu'elle affiche.
        /// </summary>
        public static bool EstUneMue(int? stadeAffiche, int nouveauStade) =>
            stadeAffiche.HasValue && nouveauStade > stadeAffiche.Value;

        /// <summary>
        /// L'effectif dessiné d'un banc : `1 + ⌊log₂ niveau⌋`, plafonné. Un logarithme,
        /// parce que le niveau d'une espèce monte à des centaines : le joueur doit voir
        /// le banc grossir, pas le compter.
        /// </summary>
        public static int EffectifDesPoissons(int niveau) =>
            Math.Min(POISSONS_MAX_PAR_GROUPE, 1 + (int)Math.Floor(Math.Log(Math.Max(1, niveau), 2)));

        /// <summary>
        /// Les paliers à dessiner en roche : du premier fermé jusqu'au bas de l'assise où l'on
        /// creuse — on voit ce qui reste de la Noue, pas les soixante paliers de la suite — et,
        /// dessous, le premier palier de l'assise suivante (2026-11-25, « voir venir le lieu
        /// suivant ») : sa roche à elle, où sa magie suinte. Rien au-delà du contenu livré.
        /// </summary>
        public static IReadOnlyList<int> IndicesDeRoche(int paliersOuverts, int limiteDeContenu)
        {
            if (paliersOuverts >= limiteDeContenu) return Array.Empty<int>();
            var assise = Assises.DuPalier(Math.Max(0, paliersOuverts - 1));
            var finDeLAssise = assise.IndexPremierPalier + assise.NombreDePaliers;
            var jusqua = Math.Min(limiteDeContenu, Math.Max(finDeLAssise, paliersOuverts) + 1);
            return Enumerable.Range(paliersOuverts, jusqua - paliersOuverts).ToArray();
        }

        public static VueDeScene Depuis(EtatJeu etat)
        {
            var paliers = new List<VueDePalier>();
            for (var index = 0; index < etat.Cycle.PaliersOuverts; index += 1)
            {
                var palier = DuPalier(index);
                var assise = Assises.DuPalier(index);
                VueDEspece espece = null;
                if (palier.Espece != null)
                {
                    var definition = Especes.ParId(palier.Espece);
                    if (etat.Cycle.Especes.TryGetValue(palier.Espece, out var vivante) && vivante.Debloquee && definition != null)
                        espece = new VueDEspece(definition.Id, definition.Rang, vivante.Niveau,
                            StadesDesTribus.StadeDessine(etat, definition.Id, vivante.Niveau));
                }
                paliers.Add(new VueDePalier(index, assise.Id, assise.Rang, espece, espece != null && Expeditions.EnVoyage(etat, espece.Id)));
            }
            return new VueDeScene(
                paliers,
                new VueDuHeros(etat.Cycle.NiveauDuHeros, Gabarits.StadeDuNiveau(etat.Cycle.NiveauDuHeros), etat.Permanent.Couches,
                    etat.Permanent.NombreDeRenaissances, CorpsDeLAlevin.De(etat)),
                Economie.EauTroublee(etat),
                Economie.EstSature(etat),
                IndicesDeRoche(etat.Cycle.PaliersOuverts, etat.LimiteDeContenu)
                    .Select(i => new VueDeRoche(i, Assises.DuPalier(i).Id)).ToArray(),
                NoueElargie.Lire(etat.Cycle.Bonus),
                RefugeRealiseDans(etat),
                HabitantsDuRefuge.Presence(etat),
                Cavites.Lire(etat, RegistreDesCavites.PASSAGE_DES_LOCHES),
                PremiereSortieAuRefugeDans(etat));
        }

        /// <summary>
        /// Le refuge sous les racines est-il réalisé ? Lu dans l'état PERMANENT, jamais dans la vie :
        /// il survit à la renaissance : l'entrée `refuge-sous-les-racines` d'`EtatPermanent.Amenagements`.
        /// </summary>
        public static bool RefugeRealiseDans(EtatJeu etat) =>
            IdlePond.Noyau.Refuges.EstRealise(etat, IdlePond.Noyau.Donnees.Amenagements.REFUGE);

        /// <summary>
        /// La première renaissance depuis la réalisation du refuge ? Il est réalisé à la vie R
        /// (`RealiseAuCycle` = `NombreDeRenaissances` d'alors) ; la renaissance qui suit porte le
        /// compte à R + 1. Déduit de l'état : rien n'est sauvegardé pour cela.
        /// </summary>
        public static bool PremiereSortieAuRefugeDans(EtatJeu etat) =>
            etat.Permanent.Amenagements.TryGetValue(IdlePond.Noyau.Donnees.Amenagements.REFUGE, out var entree)
            && entree.RealiseAuCycle.HasValue
            && etat.Permanent.NombreDeRenaissances == entree.RealiseAuCycle.Value + 1;

        static Palier DuPalier(int index) => IdlePond.Noyau.Donnees.Paliers.Tous[index];

        /// <summary>
        /// Une clé de comparaison : deux vues qui dessinent la même chose ont la même clé.
        /// En C#, les `record` ne comparent pas leurs listes ; le TypeScript comparait le
        /// JSON de la vue, et une chaîne coûte moins qu'un redessin. Il n'y a que des entiers,
        /// des identifiants et des booléens dans la clé : aucune écriture de flottant.
        /// </summary>
        public string Clef
        {
            get
            {
                if (clef != null) return clef;
                var sb = new StringBuilder();
                foreach (var p in Paliers)
                {
                    sb.Append(p.Index).Append(':').Append(p.Assise).Append(':').Append(p.RangDAssise);
                    if (p.Espece != null) sb.Append(':').Append(p.Espece.Id).Append(':').Append(p.Espece.Rang).Append(':').Append(p.Espece.Niveau).Append(':').Append(p.Espece.StadeDessine);
                    if (p.EnVoyage) sb.Append(":v");
                    sb.Append(';');
                }
                sb.Append('#').Append(Roches.Count);
                sb.Append('|').Append(Heros.Niveau).Append(':').Append(Heros.Stade)
                  .Append(':').Append(string.Join(",", Heros.Couches ?? Array.Empty<string>()))
                  .Append(':').Append(Heros.Renaissances)
                  .Append(':').Append((Heros.Corps ?? VueDuCorps.NU).Clef)
                  .Append('|').Append(EauTroublee ? 1 : 0).Append(Sature ? 1 : 0)
                  .Append("|n").Append(Noue.Vase).Append(':').Append(Noue.Herbier)
                  .Append(':').Append(Noue.Racines).Append(':').Append(Noue.EauCalme)
                  .Append(RefugeRealise ? "|r" : "")
                  .Append(Egares != PresenceDesEgares.Aucun ? "|e" + (int)Egares : "")
                  .Append(PassageDesLoches != EtatDeCavite.Inconnue ? "|p" + (int)PassageDesLoches : "");
                return clef = sb.ToString();
            }
        }
    }
}
