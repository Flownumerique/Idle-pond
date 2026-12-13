using System.Collections.Generic;
using IdlePond.Noyau.Donnees;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — la faune d'ambiance dans la mare (Codex v1.3, §2) : elle vit, elle ne produit
    /// rien. Les bêtes de surface — libellules-lanternes, gerris-scribes et leurs runes,
    /// grenouilles-chantres, l'hydre — dans la première bande ; les jardins de la Sève au fond
    /// des bandes de la Noue ; la procession des écrevisses au fond de la bande d'une tribu qui
    /// vient d'être ralliée. Le QUAND et le OÙ sont dans `Faune`, pur et testé.
    ///
    /// Les pièces sont prises dans une réserve et éteintes quand elles ne servent plus : la
    /// procession va et vient sans rien créer ni détruire à chaque image.
    /// </summary>
    public sealed class FauneDAmbiance
    {
        /// La rune d'un gerris : un point pâle sur l'eau.
        static readonly Color RUNE = Briques.Couleur(0xFFF0C0);
        /// Les ronds de la pluie (#85) : l'eau claire de la surface.
        static readonly Color GOUTTE = Briques.Couleur(0xDDF4FF, 0.85f);
        /// Les étincelles de Sève : le pollen d'or et le vert tendre de la Noue (bible v0.3).
        static readonly Color[] SEVE = { Briques.Couleur(0xDFFFA0), Briques.Couleur(0xFFE070) };

        readonly Transform racine;
        readonly CatalogueDArt catalogue;
        readonly List<SpriteRenderer> pieces = new List<SpriteRenderer>();
        int utilisees;

        // Ce que la dernière vue a dit : la surface est-elle à la Noue, quelles bandes sont de
        // la Noue, combien de renaissances.
        bool surfaceDeLaNoue;
        readonly List<int> bandesDeLaNoue = new List<int>();
        int renaissances;
        int bandesOuvertes;
        PresenceDesEgares egares;
        // La Noue de cette vie (#30) : ses rangs, sa largeur.
        VueDeLaNoue noue = VueDeLaNoue.NATURELLE;
        readonly List<SpriteRenderer> glace = new List<SpriteRenderer>();
        int extensionDeLaGlace = -1;
        // La floraison (#85, prototype) : la vie où elle a eu lieu, et quand. Une mémoire de la
        // scène, pas de la sauvegarde : un rechargement peut la rejouer, il n'y a rien à rater.
        bool eauTroublee;
        int vieDeLaFloraison = -1;
        double debutDeLaFloraison;

        /// La saison du calendrier de l'appareil (décision du 2026-11-18), posée par la scène.
        public Saison Saison { get; set; } = Saison.Aucune;

        /// Le réglage « mouvement réduit », posé par la scène : les égarés gardent leur pose.
        public System.Func<bool> MouvementReduit { get; set; }

        public FauneDAmbiance(Transform parent, CatalogueDArt catalogue)
        {
            racine = new GameObject("Faune d'ambiance").transform;
            racine.SetParent(parent, false);
            this.catalogue = catalogue;
        }

        public void Dessiner(VueDeScene vue)
        {
            bandesDeLaNoue.Clear();
            surfaceDeLaNoue = false;
            if (vue == null) return;
            renaissances = vue.Heros != null ? vue.Heros.Renaissances : 0;
            bandesOuvertes = vue.Paliers.Count;
            noue = vue.Noue ?? VueDeLaNoue.NATURELLE;
            egares = vue.Egares;
            eauTroublee = vue.EauTroublee;
            foreach (var p in vue.Paliers)
            {
                // Les jardins de la Sève ne poussent que dans la Noue.
                if (p.Assise != "noue") continue;
                bandesDeLaNoue.Add(p.Index);
                if (p.Index == 0) surfaceDeLaNoue = true;
            }
        }

        /// À chaque image : seules les bandes visibles sont peuplées.
        public void Animer(double secondes, int premiere, int derniere, IReadOnlyList<Reaction> reactions)
        {
            utilisees = 0;
            var belleSaison = Saisons.BetesDeLaBelleSaison(Saison);
            PoserLaGlace(surfaceDeLaNoue && Saison == Saison.Gel);
            if (catalogue != null)
            {
                if (surfaceDeLaNoue && premiere <= 0)
                {
                    // La mare qui change : une libellule de plus à la 3ᵉ et à la 6ᵉ renaissance.
                    // L'hiver, ni libellules ni grenouilles : elles reviennent au printemps.
                    if (belleSaison)
                        for (var n = 0; n < Faune.Libellules(renaissances); n++) Poser(Faune.Libellule(n, secondes), OrdreDeRendu.SURFACE);
                    for (var n = 0; n < Faune.GERRIS_A_LA_SURFACE; n++)
                    {
                        Poser(Faune.Gerris(n, secondes), OrdreDeRendu.SURFACE);
                        var rune = Faune.RuneDuGerris(n, secondes);
                        if (rune != null && catalogue.Eclat != null)
                        {
                            var piece = Piece(catalogue.Eclat, OrdreDeRendu.SURFACE);
                            piece.transform.localPosition = new Vector3(rune.X, rune.Y, 0f);
                            piece.color = RUNE;
                        }
                    }
                    if (belleSaison)
                        for (var n = 0; n < Faune.Grenouilles(renaissances); n++)
                            Poser(Faune.Grenouille(n, secondes, renaissances), OrdreDeRendu.SURFACE);
                    for (var n = 0; n < Faune.Hydres(renaissances); n++) Poser(Faune.Hydre(secondes, n), OrdreDeRendu.HYDRE);
                }
                // La floraison (#85) : à la première vue de la Noue dans une vie, les fleurs s'ouvrent
                // d'un stade et une bouffée d'étincelles monte. Aucune avant la première renaissance.
                var noueVisible = false;
                foreach (var b in bandesDeLaNoue) if (b >= premiere && b <= derniere) { noueVisible = true; break; }
                if (noueVisible && renaissances > 0 && vieDeLaFloraison != renaissances)
                {
                    vieDeLaFloraison = renaissances;
                    debutDeLaFloraison = secondes;
                }
                var ecoule = secondes - debutDeLaFloraison;
                var enFloraison = vieDeLaFloraison == renaissances && Phenomenes.FloraisonEnCours(renaissances, ecoule, eauTroublee);
                var reduit = MouvementReduit?.Invoke() ?? false;
                // La pluie sur la Noue (#85) : des ronds à la surface, quelques minutes de calme
                // entre deux ; jamais sur la glace du gel ni pendant la floraison.
                if (surfaceDeLaNoue && premiere <= 0 && catalogue.Eclat != null)
                    foreach (var goutte in Phenomenes.Pluie(secondes, Saison == Saison.Gel, enFloraison, eauTroublee, reduit))
                    {
                        var piece = Piece(catalogue.Eclat, OrdreDeRendu.SURFACE);
                        piece.transform.localPosition = new Vector3(goutte.X, goutte.Y, 0f);
                        piece.color = GOUTTE;
                    }
                foreach (var bande in bandesDeLaNoue)
                {
                    if (bande < premiere || bande > derniere) continue;
                    foreach (var fleur in Faune.Jardin(bande, renaissances))
                        Poser(enFloraison ? fleur with { Image = Phenomenes.StadeEnFloraison(fleur.Image) } : fleur, OrdreDeRendu.JARDINS);
                    if (Saison == Saison.Frai) foreach (var grappe in Saisons.Frai(bande)) Poser(grappe, OrdreDeRendu.JARDINS);
                    // Les étincelles de Sève, de plus en plus nombreuses à chaque renaissance.
                    if (catalogue.Eclat != null)
                    {
                        // L'eau calme (#30) en ajoute, avant même la première renaissance.
                        for (var n = 0; n < Faune.Etincelles(renaissances) + NoueElargie.EtincellesDeLEauCalme(noue.EauCalme); n++)
                            Etincelle(Faune.Etincelle(bande, n, secondes), n);
                        for (var n = 0; n < NoueElargie.EtincellesDuBras(noue.EauCalme); n++)
                            Etincelle(NoueElargie.EtincelleDuBras(bande, n, secondes, noue.Extension), n);
                        if (enFloraison)
                            for (var n = 0; n < Phenomenes.EtincellesDeLaFloraison(renaissances); n++)
                                Etincelle(Phenomenes.EtincelleDeFloraison(bande, n, renaissances, ecoule, eauTroublee, reduit), n);
                    }
                }
                // L'herbier du bras (#30) : ses fleurs sur la vase du fond de la Noue.
                var fondDeLaNoue = bandesDeLaNoue.Count - 1;
                if (fondDeLaNoue >= premiere && fondDeLaNoue <= derniere)
                    foreach (var fleur in NoueElargie.FleursDuBras(noue, bandesDeLaNoue.Count)) Poser(fleur, OrdreDeRendu.JARDINS);
                // Épanouie, la Noue a une libellule de plus, au-dessus du bras.
                if (surfaceDeLaNoue && premiere <= 0 && belleSaison && noue.Aspect == AspectDuLieu.Epanoui)
                    Poser(NoueElargie.LibelluleDuBras(secondes, noue.Extension), OrdreDeRendu.SURFACE);
                // Les égarés du refuge (#133), dans la cavité sous les racines, quand sa bande se voit.
                var bandeDuRefuge = HabitantsDuRefuge.Bande;
                if (egares != PresenceDesEgares.Aucun && bandeDuRefuge >= premiere && bandeDuRefuge <= derniere)
                    foreach (var p in HabitantsDuRefuge.Poses(egares, bandesOuvertes, secondes, MouvementReduit?.Invoke() ?? false))
                        Poser(p, OrdreDeRendu.EGARES);
                // La crue : des feuilles mortes que le courant emporte.
                if (Saison == Saison.Crue)
                    for (var n = 0; n < Saisons.FEUILLES; n++)
                    {
                        var f = Saisons.Feuille(n, secondes, bandesOuvertes);
                        var bande = (int)System.Math.Floor(-(f.Y + 1) / (double)Gabarits.HAUTEUR_DE_BANDE);
                        if (bande >= premiere && bande <= derniere) Poser(f, OrdreDeRendu.SURFACE);
                    }
                if (reactions != null)
                    foreach (var r in reactions)
                    {
                        if (r.Genre != GenreDeReaction.Procession || r.EstFinie(secondes)) continue;
                        var espece = Especes.ParId(r.Source);
                        if (espece == null || espece.Palier < premiere || espece.Palier > derniere) continue;
                        foreach (var p in Faune.Procession(espece.Palier, r.Avancement(secondes))) Poser(p, OrdreDeRendu.PROCESSION);
                    }
            }
            for (var i = utilisees; i < pieces.Count; i++)
                if (pieces[i] != null && pieces[i].gameObject.activeSelf) pieces[i].gameObject.SetActive(false);
        }

        /// La glace du gel : pavée sur toute la largeur du décor, au ras de la surface.
        void PoserLaGlace(bool visible)
        {
            // La Noue élargie (#30) : la glace couvre aussi le bras ; elle se repose si la largeur change.
            if (glace.Count > 0 && extensionDeLaGlace != noue.Extension)
            {
                foreach (var g in glace) if (g != null) Object.Destroy(g.gameObject);
                glace.Clear();
            }
            if (glace.Count == 0)
            {
                if (!visible || catalogue == null) return;
                var images = catalogue.ImagesDeLaFaune(Faune.GLACE);
                if (images == null || images.Length == 0 || images[0] == null) return;
                glace.AddRange(Decoupes.Paver(racine, "Glace", images[0], Gabarits.GAUCHE_DU_DECOR,
                    NoueElargie.Bords(noue.Extension).Gauche, NoueElargie.DROITE_DU_DECOR, Saisons.YDeLaGlace,
                    Faune.DESSINS[Faune.GLACE].Cadre.Hauteur, OrdreDeRendu.GLACE));
                extensionDeLaGlace = noue.Extension;
            }
            foreach (var g in glace) if (g != null && g.enabled != visible) g.enabled = visible;
        }

        /// Une étincelle de Sève, un point de deux pixels ; rien quand elle est éteinte.
        void Etincelle(Pixel e, int numero)
        {
            if (e == null) return;
            var piece = Piece(catalogue.Eclat, OrdreDeRendu.JARDINS);
            piece.transform.localPosition = new Vector3(e.X, e.Y, 0f);
            piece.color = SEVE[numero % SEVE.Length];
        }

        void Poser(PoseDeFaune pose, int ordre)
        {
            var images = catalogue.ImagesDeLaFaune(pose.Nom);
            var sprite = images != null && pose.Image < images.Length ? images[pose.Image] : null;
            if (sprite == null) return;
            var piece = Piece(sprite, ordre);
            var largeur = Faune.DESSINS[pose.Nom].Cadre.Largeur;
            // Un sprite retourné garde son pied : on le décale de la largeur de son cadre.
            piece.flipX = !pose.VersLaDroite;
            piece.transform.localPosition = new Vector3(pose.VersLaDroite ? pose.X : pose.X + largeur, pose.Y, 0f);
            piece.color = Color.white;
        }

        SpriteRenderer Piece(Sprite sprite, int ordre)
        {
            if (utilisees == pieces.Count) pieces.Add(Briques.Poser(racine, "faune", sprite, 0, 0, ordre));
            var piece = pieces[utilisees++];
            piece.sprite = sprite;
            piece.sortingOrder = ordre;
            piece.flipX = false;
            if (!piece.gameObject.activeSelf) piece.gameObject.SetActive(true);
            return piece;
        }
    }
}
