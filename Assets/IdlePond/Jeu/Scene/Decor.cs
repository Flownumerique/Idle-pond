using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — le décor (spec DA §4 ; le puits, 2026-11-25). Creuser ouvre un puits, pas les
    /// étages d'une tour : l'eau de chaque palier est une tranche d'un seul dégradé qui court sur
    /// tout le lieu ; deux parois de roche la bordent, et à chaque palier une corniche sort de
    /// l'une d'elles ; au fond seulement, un vrai sol. Sur la première bande, la berge et ses
    /// racines et les rayons du jour. Une assise sans dessin emprunte celui de la Noue ; la
    /// lumière, elle, vient d'`Eclairage`.
    ///
    /// Le sol qui s'ouvre : quand on creuse, la roche du palier neuf recule vers le bas
    /// (`Puits.RocheRestante`), et le sol du fond descend avec elle.
    ///
    /// La Noue élargie (#30, `NoueElargie`) : ses bandes s'étendent à gauche, faites des mêmes
    /// dessins découpés (`Decoupes`) — la paroi extérieure recule, l'ancienne paroi gauche reste
    /// en pilier ; le relief que ses rangs ajoutent, et la cavité du refuge, sont peints.
    /// </summary>
    public sealed class Decor
    {
        readonly Transform racine;
        readonly Transform ouverture;
        readonly CatalogueDArt catalogue;

        // Le sol du fond du puits (et son raccord dans la Noue élargie), et le palier où il est posé.
        readonly List<(SpriteRenderer Rendu, int X)> lits = new List<(SpriteRenderer, int)>();
        int palierDuLit = -1;

        // L'ouverture en cours : le palier qu'on creuse, quand, et la roche qui recule.
        int palierOuvert = -1;
        double debutDeLOuverture;
        double maintenant;
        SpriteRenderer rocheQuiRecule;
        int largeurQuiRecule = Gabarits.LARGEUR_DU_DECOR;

        // L'élargissement de la Noue au dernier dessin (#30), et son relief peint, gardé tant que
        // ce qui le dessine ne change pas.
        int extension;
        string clefDuRelief;
        (Texture2D Texture, Sprite Sprite, int X, int Y) relief;
        // N-4, le passage des loches (#190) : peint de même, gardé tant que son état ne change pas.
        string clefDuPassage;
        (Texture2D Texture, Sprite Sprite, int X, int Y) passage;

        const int G = Gabarits.GAUCHE_DU_DECOR;
        const int D = NoueElargie.DROITE_DU_DECOR;
        const int H = Gabarits.HAUTEUR_DE_BANDE;
        /// Ce qu'on prend de la roche profonde d'une paroi pour combler le côté d'un lieu qui ne
        /// s'élargit pas, sous la Noue élargie.
        const int LARGEUR_DE_COMBLE = 48;

        public Decor(Transform parent, CatalogueDArt catalogue)
        {
            racine = new GameObject("Decor").transform;
            racine.SetParent(parent, false);
            ouverture = new GameObject("Ouverture").transform;
            ouverture.SetParent(parent, false);
            this.catalogue = catalogue;
        }

        /// Le palier dont le sol s'ouvre, ou −1 : pour les tests.
        public int PalierQuiSOuvre => palierOuvert;

        /// L'élargissement de la Noue que le décor montre (#30) : pour les tests.
        public int Extension => extension;

        public void Dessiner(VueDeScene vue)
        {
            Briques.Vider(racine);
            lits.Clear();
            palierDuLit = -1;
            if (catalogue == null) return;
            var noue = vue.Noue ?? VueDeLaNoue.NATURELLE;
            extension = noue.Extension;
            var gaucheDeLaNoue = NoueElargie.Bords(extension).Gauche;
            var bandesDeLaNoue = 0;
            foreach (var p in vue.Paliers)
            {
                var art = catalogue.DecorDe(p.Assise);
                if (art == null) continue;
                var bas = -(p.Index + 1) * H;
                var rang = p.Index - Assises.DuPalier(p.Index).IndexPremierPalier;
                var delaNoue = NoueElargie.EstDeLaNoue(p.Assise);
                if (delaNoue) bandesDeLaNoue += 1;
                var elargie = delaNoue && extension > 0;
                // L'eau, l'ambiance et la berge pavent le décor dans leur phase d'origine :
                // élargir n'en décale aucun motif.
                var gauche = elargie ? gaucheDeLaNoue : G;
                var eau = art.EauDu(rang);
                if (eau != null) Decoupes.Paver(racine, "Eau " + p.Index, eau, G, gauche, D, bas, H, OrdreDeRendu.FOND);
                if (art.Ambiance != null)
                    Decoupes.Paver(racine, "Ambiance " + p.Index, art.Ambiance, G, gauche, D, bas, H, OrdreDeRendu.AMBIANCE);
                var parois = art.ParoisDu(rang);
                if (parois != null)
                {
                    if (elargie) PoserLesParoisElargies(p.Index, parois, bas);
                    else
                    {
                        Briques.Poser(racine, "Parois " + p.Index, parois, G, bas, OrdreDeRendu.PAROIS);
                        if (extension > 0) Combler("Comble " + p.Index, parois, bas);
                    }
                }
                var corniche = art.CornicheDu(rang);
                // Elle pend sous le bas de son palier (`PENDANT_DE_CORNICHE` : un septième de bande).
                if (corniche != null)
                    Briques.Poser(racine, "Corniche " + p.Index, corniche, G, bas - H / 7, OrdreDeRendu.CORNICHES);
                if (p.Index != 0) continue;
                if (RegistreDArt.DecorDe(p.Assise).Berge && art.Berge != null)
                    Decoupes.Paver(racine, "Berge", art.Berge, G, gauche, D, bas, H, OrdreDeRendu.BORD);
                if (art.Rayons != null)
                    Briques.Poser(racine, "Rayons", art.Rayons, (Gabarits.LARGEUR_VISEE - Gabarits.LARGEUR_DE_BERGE) / 2,
                        -Gabarits.HAUTEUR_DES_RAYONS, OrdreDeRendu.RAYONS);
            }
            // Le sol : au fond du puits seulement.
            if (vue.Paliers.Count > 0)
            {
                var fond = vue.Paliers[vue.Paliers.Count - 1];
                var art = catalogue.DecorDe(fond.Assise);
                if (art?.Lit != null)
                {
                    var gauche = extension > 0 && NoueElargie.EstDeLaNoue(fond.Assise) ? gaucheDeLaNoue : G;
                    foreach (var r in Decoupes.Paver(racine, "Sol du fond", art.Lit, G, gauche, D, -(fond.Index + 1) * H,
                                 (int)art.Lit.rect.height, OrdreDeRendu.LIT))
                        lits.Add((r, (int)r.transform.localPosition.x));
                    palierDuLit = fond.Index;
                }
                // Le fond du bras (#30), quand le puits continue sous la Noue élargie : la vase de
                // la Noue au bas de sa dernière bande, jusqu'au pilier qui la cache.
                var vase = catalogue.DecorDe(NoueElargie.LIEU)?.Lit;
                if (extension > 0 && bandesDeLaNoue > 0 && !NoueElargie.EstDeLaNoue(fond.Assise) && vase != null)
                    Decoupes.Paver(racine, "Fond du bras", vase, G, gaucheDeLaNoue, NoueElargie.JOINT_DU_PILIER,
                        NoueElargie.FondDuBras(bandesDeLaNoue), (int)vase.rect.height, OrdreDeRendu.LIT);
            }
            PoserLeRelief(noue, bandesDeLaNoue, vue.RefugeRealise, HabitantsDuRefuge.Arche(vue.Egares));
            PoserLePassageDesLoches(vue.PassageDesLoches, bandesDeLaNoue);
            // La lèvre de la vasque de chaque lieu qui s'ouvre par une cassure (2026-11-25),
            // qu'il soit déjà ouvert ou encore dans la roche qu'on voit venir.
            foreach (var index in vue.Paliers.Select(p => (p.Index, p.Assise)).Concat(vue.Roches.Select(r => (r.Index, r.Assise))))
            {
                if (!Lieux.ACassure(index.Index)) continue;
                var seuil = catalogue.DecorDe(index.Assise)?.Seuil;
                if (seuil != null && catalogue.DecorDe(index.Assise).Assise == index.Assise)
                    Briques.Poser(racine, "Seuil " + index.Index, seuil, G, Lieux.YDuSeuil(index.Index), OrdreDeRendu.SEUIL);
            }
            // La roche à creuser, sous l'eau. Aucune lumière de palier ne l'atteint : seule
            // l'ambiante la touche, et elle reste dans l'obscurité jusqu'à ce qu'on la creuse.
            foreach (var r in vue.Roches)
            {
                var roche = catalogue.DecorDe(r.Assise)?.Roche;
                if (roche == null) continue;
                var bas = -(r.Index + 1) * H;
                if (extension > 0 && NoueElargie.EstDeLaNoue(r.Assise))
                    Decoupes.Paver(racine, "Roche " + r.Index, roche, G, gaucheDeLaNoue, D, bas, H, OrdreDeRendu.ROCHE);
                else
                {
                    Briques.Paver(racine, "Roche " + r.Index, roche, G, bas, Gabarits.LARGEUR_DU_DECOR, H, OrdreDeRendu.ROCHE);
                    if (extension > 0) Combler("Comble de roche " + r.Index, roche, bas, OrdreDeRendu.ROCHE);
                }
            }
            // Le redessin vient souvent dans la même image que l'ouverture : le sol reprend tout
            // de suite sa place sur la roche qui recule.
            Animer(maintenant);
        }

        /// <summary>
        /// Les parois d'une bande de la Noue élargie (#30), des découpes du même dessin : la paroi
        /// droite et l'eau à leur place ; l'ancienne paroi gauche, à sa place, en pilier — sa face
        /// droite d'origine, et pour face gauche celle de la paroi droite à la même hauteur,
        /// décalée ; la paroi gauche d'origine, reculée de l'extension.
        /// </summary>
        void PoserLesParoisElargies(int index, Sprite parois, int bas)
        {
            const int FIN = NoueElargie.FIN_DE_LA_PAROI_GAUCHE;
            const int JOINT = NoueElargie.JOINT_DU_PILIER;
            const int FACE = NoueElargie.DEBUT_DE_LA_FACE;
            PoserUneParoi("Parois " + index, Decoupes.Partie(parois, FIN - G, D - FIN), FIN, bas);
            PoserUneParoi("Ancien bord " + index, Decoupes.Partie(parois, JOINT - G, FIN - JOINT), JOINT, bas);
            PoserUneParoi("Face de l'ancien bord " + index,
                Decoupes.Partie(parois, FACE - G, NoueElargie.FIN_DE_LA_FACE - FACE), FACE + NoueElargie.DECALAGE_DE_LA_FACE, bas);
            PoserUneParoi("Paroi extérieure " + index, Decoupes.Partie(parois, 0, FIN - G), G - extension, bas);
        }

        void PoserUneParoi(string nom, Sprite sprite, int x, int bas)
        {
            if (sprite != null) Briques.Poser(racine, nom, sprite, x, bas, OrdreDeRendu.PAROIS);
        }

        /// Sous la Noue élargie, le côté gauche d'un lieu qui ne s'élargit pas : sa roche profonde.
        void Combler(string nom, Sprite dessin, int bas, int ordre = OrdreDeRendu.PAROIS)
        {
            var comble = Decoupes.Partie(dessin, 0, LARGEUR_DE_COMBLE);
            if (comble != null) Briques.Paver(racine, nom, comble, G - extension, bas, extension, H, ordre);
        }

        /// Le relief peint de la Noue (#30), ses trois couches l'une sur l'autre : la cavité
        /// creusée (le relief naturel), ce que les rangs de la vie ajoutent, les abords du refuge
        /// réalisé (permanents), et l'arche de la cavité dans son état (#74). Repeint seulement
        /// quand ce qui le dessine change.
        void PoserLeRelief(VueDeLaNoue noue, int bandesDeLaNoue, bool refugeRealise, EtatDeLArche arche)
        {
            var clef = noue.Vase + ":" + noue.Herbier + ":" + noue.Racines + ":" + noue.EauCalme + ":" + bandesDeLaNoue
                       + (refugeRealise ? ":r" : "") + ":a" + (int)arche;
            if (clef != clefDuRelief)
            {
                Decoupes.Liberer(relief.Texture, relief.Sprite);
                relief = Decoupes.Peindre("Relief de la Noue",
                    NoueElargie.Cavite(bandesDeLaNoue)
                        .Concat(NoueElargie.Relief(noue, bandesDeLaNoue))
                        .Concat(NoueElargie.Abords(bandesDeLaNoue, refugeRealise))
                        .Concat(NoueElargie.Arche(bandesDeLaNoue, arche)));
                clefDuRelief = clef;
            }
            if (relief.Sprite != null) Briques.Poser(racine, "Relief de la Noue", relief.Sprite, relief.X, relief.Y, OrdreDeRendu.RELIEF);
        }

        /// N-4 (#190) : la poche de la paroi droite du creux 3, peinte devant la paroi. Repeinte
        /// seulement quand son état ou le nombre de creux ouverts change.
        void PoserLePassageDesLoches(EtatDeCavite etat, int bandesDeLaNoue)
        {
            var clef = (int)etat + ":" + (bandesDeLaNoue > PassageDesLoches.CREUX ? 1 : 0);
            if (clef != clefDuPassage)
            {
                Decoupes.Liberer(passage.Texture, passage.Sprite);
                passage = Decoupes.Peindre("Passage des loches", PassageDesLoches.Pixels(etat, bandesDeLaNoue));
                clefDuPassage = clef;
            }
            if (passage.Sprite != null) Briques.Poser(racine, "Passage des loches", passage.Sprite, passage.X, passage.Y, OrdreDeRendu.RELIEF);
        }

        /// Le sol du palier `palier` s'ouvre, à `instant` : sa roche va reculer vers le bas.
        public void Ouvrir(int palier, double instant)
        {
            if (rocheQuiRecule != null) Object.Destroy(rocheQuiRecule.gameObject);
            rocheQuiRecule = null;
            palierOuvert = palier;
            debutDeLOuverture = instant;
            maintenant = instant;
            var roche = catalogue != null ? catalogue.DecorDe(Assises.DuPalier(palier).Id)?.Roche : null;
            if (roche == null) return;
            // Dans la Noue élargie, elle couvre le bras aussi (#30).
            var gauche = NoueElargie.EstDeLaNoue(Assises.DuPalier(palier).Id) ? G - extension : G;
            largeurQuiRecule = D - gauche;
            rocheQuiRecule = Briques.Paver(ouverture, "Roche qui recule " + palier, roche, gauche,
                -(palier + 1) * H, largeurQuiRecule, H, OrdreDeRendu.ROCHE);
            // Dans la lumière de l'eau, la roche fraîchement entamée resterait trop claire.
            rocheQuiRecule.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        }

        public void Animer(double secondes)
        {
            maintenant = secondes;
            var reste = palierOuvert >= 0 ? Puits.RocheRestante(secondes - debutDeLOuverture) : 0;
            if (palierOuvert >= 0 && reste == 0)
            {
                if (rocheQuiRecule != null) Object.Destroy(rocheQuiRecule.gameObject);
                rocheQuiRecule = null;
                palierOuvert = -1;
            }
            if (rocheQuiRecule != null)
                rocheQuiRecule.size = new Vector2(largeurQuiRecule, reste);
            if (lits.Count > 0)
            {
                var bas = -(palierDuLit + 1) * H;
                var leve = palierDuLit == palierOuvert ? reste : 0;
                foreach (var (rendu, x) in lits)
                    if (rendu != null) rendu.transform.localPosition = new Vector3(x, bas + leve, 0f);
            }
        }
    }
}
