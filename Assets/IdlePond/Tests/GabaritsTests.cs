using System.Collections.Generic;
using System.IO;
using IdlePond.Editeur;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// Les gabarits du dessin (spec DA §5) : ce qu'un sprite, provisoire ou vrai, doit
    /// respecter pour prendre sa place sans code.
    /// </summary>
    public class GabaritsTests
    {
        [Test, Description("le cadre d'un corps : sa longueur plus le contour, et une hauteur impaire")]
        public void Le_cadre_d_un_corps()
        {
            Assert.That(Gabarits.CadreDuCorps(0), Is.EqualTo(new Cadre(34, 22)));
            Assert.That(Gabarits.CadreDuCorps(1), Is.EqualTo(new Cadre(44, 31)));
            Assert.That(Gabarits.CadreDuCorps(2), Is.EqualTo(new Cadre(65, 45)));
            Assert.That(Gabarits.CadreDuCorps(3), Is.EqualTo(new Cadre(97, 62)));
            // La largeur suit toujours la longueur : le contour, d'un pixel de chaque côté.
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
                Assert.That(Gabarits.CadreDuCorps(stade).Largeur, Is.EqualTo(Gabarits.LONGUEURS_DU_CORPS[stade] + 2));
        }

        [Test, Description("un poisson de troupe mesure 24 px, dans un cadre commun aux six tribus")]
        public void Un_poisson_de_troupe_mesure_24_px()
        {
            Assert.That(Enumerable.Range(0, 21).Select(Gabarits.LongueurDEspece).All(l => l == 24), Is.True);
            Assert.That(Enumerable.Range(0, 21).Select(Gabarits.CadreDEspece).Distinct().Single(), Is.EqualTo(Gabarits.CADRE_D_ESPECE));
            Assert.That(Gabarits.CADRE_D_ESPECE.Largeur, Is.GreaterThan(Gabarits.LONGUEUR_DE_TROUPE), "la queue et le contour débordent du corps");
            Assert.That(Gabarits.CADRE_D_ESPECE.Hauteur, Is.LessThan(Gabarits.HAUTEUR_DE_BANDE / 2), "deux poissons tiennent l'un au-dessus de l'autre dans une bande");
        }

        [Test, Description("la scène fait 360 px de large : chaque mesure est celle de 240 fois 1,5")]
        public void La_scene_fait_360_px()
        {
            Assert.That(Gabarits.LARGEUR_VISEE, Is.EqualTo(360));
            Assert.That(Gabarits.HAUTEUR_DE_BANDE, Is.EqualTo(84));
            Assert.That(Gabarits.LARGEUR_DU_DECOR + 2 * Gabarits.GAUCHE_DU_DECOR, Is.EqualTo(Gabarits.LARGEUR_VISEE), "le décor déborde autant des deux côtés");
            Assert.That(Gabarits.LARGEUR_DU_DECOR % Gabarits.LARGEUR_DE_FOND, Is.EqualTo(0), "le fond pave le décor");
            Assert.That(Gabarits.HAUTEUR_DES_RAYONS, Is.EqualTo(2 * Gabarits.HAUTEUR_DE_BANDE), "les rayons couvrent deux bandes");
        }

        [Test, Description("chaque ancrage tombe dans le cadre de son stade, devant la queue qui bat")]
        public void Chaque_ancrage_tombe_dans_le_cadre()
        {
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
            {
                var cadre = Gabarits.CadreDuCorps(stade);
                foreach (AncrageId ancrage in System.Enum.GetValues(typeof(AncrageId)))
                {
                    var p = Gabarits.Ancrage(stade, ancrage);
                    Assert.That(p.X >= 0 && p.Y >= 0 && p.X < cadre.Largeur && p.Y < cadre.Hauteur, Is.True, $"stade {stade}, {ancrage} en ({p.X}, {p.Y})");
                }
                Assert.That(Gabarits.Ancrage(stade, AncrageId.Tete).X, Is.GreaterThan(Gabarits.Ancrage(stade, AncrageId.Queue).X), $"stade {stade} : il regarde à droite");
            }
        }

        [Test, Description("l'éveil : 0 sans renaissance, puis I à IV aux seuils ; les étoiles viennent avec le III")]
        public void L_eveil_suit_les_renaissances()
        {
            Assert.That(Enumerable.Range(0, 15).Select(Gabarits.EveilDe),
                Is.EqualTo(new[] { 0, 1, 1, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 4 }));
            Assert.That(Gabarits.EtoilesDe(5), Is.EqualTo(0));
            Assert.That(Gabarits.EtoilesDe(6), Is.EqualTo(3));
            Assert.That(Gabarits.EtoilesDe(7), Is.EqualTo(4));
            Assert.That(Gabarits.EtoilesDe(100), Is.EqualTo(8), "plafonnées");
        }

        [Test, Description("la Noue : six paliers éclairés, la lumière baisse, et ne dépasse jamais 1 avec l'ambiante")]
        public void La_lumiere_de_la_Noue_baisse_et_reste_sous_1()
        {
            var noue = Assises.Toutes[0];
            var lumieres = Enumerable.Range(noue.IndexPremierPalier, noue.NombreDePaliers).Select(RegistreDArt.LumiereDuPalier).ToList();
            for (var i = 1; i < lumieres.Count; i++) Assert.That(lumieres[i], Is.LessThan(lumieres[i - 1]));
            Assert.That(lumieres.All(l => l > 0 && l + RegistreDArt.LUMIERE_AMBIANTE <= 1.0), Is.True);
        }

        [Test, Description("la lumière du héros comble sa bande jusqu'à 1 : il reste d'or partout, jamais surexposé")]
        public void La_lumiere_du_heros_le_garde_d_or()
        {
            for (var palier = 0; palier < 18; palier++)
            {
                var bande = RegistreDArt.LumiereDuPalier(palier);
                var total = bande + RegistreDArt.LUMIERE_AMBIANTE + RegistreDArt.IntensiteDuHeros(bande);
                Assert.That(total, Is.EqualTo(1.0).Within(1e-9), $"palier {palier}");
            }
            Assert.That(RegistreDArt.IntensiteDuHeros(1.0), Is.EqualTo(0.0), "en plein jour, il n'ajoute rien");
            Assert.That(RegistreDArt.IntensiteDuHeros(RegistreDArt.LumiereDuPalier(17)),
                Is.GreaterThan(RegistreDArt.IntensiteDuHeros(RegistreDArt.LumiereDuPalier(0))), "plus on descend, plus il brille");
        }

        [Test, Description("une assise sans dessin emprunte le décor de la Noue, plus sombre, sans erreur")]
        public void Une_assise_sans_dessin_emprunte_la_Noue_assombrie()
        {
            // La première assise que RegistreDArt ne dessine pas (la Saumure, depuis la Faille).
            var sansDessin = Assises.Toutes.First(a => !RegistreDArt.ASSISES_DESSINEES.Contains(a.Id));
            var profonde = sansDessin.Id;
            var decor = RegistreDArt.DecorDe(profonde);
            Assert.That(decor.Assise, Is.EqualTo(profonde));
            Assert.That(decor.Berge, Is.False);
            Assert.That(RegistreDArt.LumiereDuPalier(sansDessin.IndexPremierPalier),
                Is.LessThan(RegistreDArt.LumiereDuPalier(Assises.Toutes[0].IndexPremierPalier + 5)));
            Assert.That(() => RegistreDArt.LumiereDuPalier(61), Throws.Nothing);
            Assert.That(RegistreDArt.MarqueDe(profonde), Is.Null);
            Assert.That(RegistreDArt.MarqueDe(null), Is.Null);
        }

        [Test, Description("chaque assise dessinée a sa marque et sa courbe de lumière")]
        public void Chaque_assise_dessinee_a_sa_marque_et_sa_lumiere()
        {
            Assert.That(RegistreDArt.ASSISES_DESSINEES, Is.EqualTo(new[] { "noue", "gour", "aven", "fosse", "faille" }));
            foreach (var assise in RegistreDArt.ASSISES_DESSINEES)
            {
                Assert.That(RegistreDArt.MarqueDe(assise), Is.Not.Null, assise);
                Assert.That(RegistreDArt.DecorDe(assise).Lumieres.Count,
                    Is.EqualTo(Assises.Toutes.First(a => a.Id == assise).NombreDePaliers), assise);
            }
        }

        /* ─── Les fichiers d'Art/ : ce qui est livré respecte son gabarit ──────────── */

        static Color32[] LirePng(string chemin, out int largeur, out int hauteur)
        {
            Assert.That(File.Exists(chemin), Is.True, chemin + " manque : lancer « IdlePond ▸ Générer les sprites provisoires »");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(texture.LoadImage(File.ReadAllBytes(chemin)), Is.True, chemin);
                largeur = texture.width;
                hauteur = texture.height;
                return texture.GetPixels32();
            }
            finally { Object.DestroyImmediate(texture); }
        }

        static int Rgb(Color32 c) => (c.r << 16) | (c.g << 8) | c.b;

        static string Art(string relatif) => Chemins.ART + "/" + relatif;

        [Test, Description("le corps : quatre images par stade, aux dimensions du gabarit")]
        public void Le_corps_a_ses_images_aux_dimensions_du_gabarit()
        {
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
                for (var image = 0; image < Gabarits.IMAGES_DE_NAGE; image++)
                {
                    LirePng(Art(Chemins.CorpsDuHeros(stade, image)), out var l, out var h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(Gabarits.CadreDuCorps(stade)), $"stade {stade}, image {image}");
                }
        }

        [Test, Description("les ancrages sont peints, et du même pixel dans les quatre images : seul la queue bat")]
        public void Les_ancrages_ne_bougent_pas_d_une_image_a_l_autre()
        {
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
            {
                var images = Enumerable.Range(0, Gabarits.IMAGES_DE_NAGE)
                    .Select(i => LirePng(Art(Chemins.CorpsDuHeros(stade, i)), out var l, out _)).ToList();
                var largeur = Gabarits.CadreDuCorps(stade).Largeur;
                foreach (AncrageId ancrage in System.Enum.GetValues(typeof(AncrageId)))
                {
                    var p = Gabarits.Ancrage(stade, ancrage);
                    var pixels = images.Select(px => px[p.Y * largeur + p.X]).ToList();
                    Assert.That(pixels.All(c => c.a == 255), Is.True, $"stade {stade}, {ancrage} transparent");
                    Assert.That(pixels.Select(Rgb).Distinct().Count(), Is.EqualTo(1), $"stade {stade}, {ancrage} bouge");
                }
            }
        }

        [Test, Description("une marque a le cadre du corps et ne déborde jamais du corps")]
        public void Une_marque_reste_sur_le_corps()
        {
            foreach (var assise in RegistreDArt.ASSISES_DESSINEES)
                for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
                {
                    var marque = LirePng(Art(Chemins.MarqueDAssise(assise, stade)), out var l, out var h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(Gabarits.CadreDuCorps(stade)), $"{assise}, stade {stade}");
                    var corps = LirePng(Art(Chemins.CorpsDuHeros(stade, 0)), out _, out _);
                    for (var i = 0; i < marque.Length; i++)
                        if (marque[i].a > 0) Assert.That(corps[i].a, Is.EqualTo(255), $"{assise}, stade {stade} : la marque déborde au pixel {i}");
                }
        }

        [Test, Description("les membranes du Gour : du bleu sur les nageoires, jamais plus d'un pixel du corps sur cinq")]
        public void Les_membranes_du_Gour_restent_sur_les_nageoires()
        {
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
            {
                var marque = LirePng(Art(Chemins.MarqueDAssise("gour", stade)), out _, out _);
                var corps = LirePng(Art(Chemins.CorpsDuHeros(stade, 0)), out _, out _);
                var bleus = marque.Count(c => c.a == 255);
                Assert.That(bleus, Is.GreaterThan(0), $"stade {stade} : aucune membrane");
                Assert.That(bleus * 5, Is.LessThan(corps.Count(c => c.a == 255)), $"stade {stade} : l'or doit rester");
            }
        }

        [Test, Description("l'éveil : les runes au cadre du corps et sur lui ; le voile, l'anneau, l'aura au cadre d'éveil")]
        public void L_eveil_a_ses_calques_a_ses_cadres()
        {
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
            {
                var corps = LirePng(Art(Chemins.CorpsDuHeros(stade, 0)), out _, out _);
                var runes = LirePng(Art(Chemins.Runes(stade)), out var l, out var h);
                Assert.That(new Cadre(l, h), Is.EqualTo(Gabarits.CadreDuCorps(stade)), $"runes, stade {stade}");
                Assert.That(runes.Count(c => c.a == 255), Is.GreaterThan(0), $"runes, stade {stade}");
                for (var i = 0; i < runes.Length; i++)
                    if (runes[i].a > 0) Assert.That(corps[i].a, Is.EqualTo(255), $"stade {stade} : une rune déborde au pixel {i}");
                var chemins = new[] { Chemins.Voile(stade, 0), Chemins.Voile(stade, 1), Chemins.Anneau(stade), Chemins.Aura(stade) };
                foreach (var chemin in chemins)
                {
                    LirePng(Art(chemin), out l, out h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(Gabarits.CadreDEveil(stade)), chemin);
                }
            }
            LirePng(Art(Chemins.ETOILE), out var le, out var he);
            Assert.That(new Cadre(le, he), Is.EqualTo(new Cadre(Gabarits.COTE_D_ETOILE, Gabarits.COTE_D_ETOILE)));
        }

        [Test, Description("les runes restent sur le corps : jamais sur un pixel des membranes du Gour")]
        public void Les_runes_ne_touchent_pas_les_membranes()
        {
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
            {
                var runes = LirePng(Art(Chemins.Runes(stade)), out _, out _);
                var gour = LirePng(Art(Chemins.MarqueDAssise("gour", stade)), out _, out _);
                for (var i = 0; i < runes.Length; i++)
                    Assert.That(runes[i].a > 0 && gour[i].a > 0, Is.False, $"stade {stade}, pixel {i}");
            }
        }

        [Test, Description("le renouveau : l'œuf, l'œuf fendu et la larve tiennent dans le cadre de l'alevin")]
        public void Le_renouveau_tient_dans_le_cadre_de_l_alevin()
        {
            var cadre = Gabarits.CadreDuCorps(0);
            LirePng(Art(Chemins.OEUF), out var lo, out var ho);
            LirePng(Art(Chemins.OEUF_FENDU), out var lf, out var hf);
            Assert.That((lf, hf), Is.EqualTo((lo, ho)), "l'œuf fendu a la taille de l'œuf");
            Assert.That(lo <= cadre.Largeur && ho <= cadre.Hauteur + 4, Is.True, "l'œuf");
            for (var i = 0; i < 2; i++)
            {
                LirePng(Art(Chemins.Larve(i)), out var l, out var h);
                Assert.That(l <= cadre.Largeur + 4 && h <= cadre.Hauteur, Is.True, $"la larve, image {i}");
            }
        }

        [Test, Description("#140 : chaque image de la sortie de l'œuf a la taille de la toile commune")]
        public void Les_images_de_la_sortie_ont_la_toile_commune()
        {
            foreach (var reduit in new[] { false, true })
                for (var i = 0; i < SortieDeLOeuf.NombreDImages(reduit); i++)
                {
                    var chemin = reduit ? Chemins.SortieReduite(i) : Chemins.SortieDeLOeuf(i);
                    LirePng(Art(chemin), out var l, out var h);
                    Assert.That((l, h), Is.EqualTo((SortieDeLOeuf.LARGEUR, SortieDeLOeuf.HAUTEUR)), chemin);
                }
        }

        [Test, Description("#140 : 4,4 s, puis le corps ; 2,9 s en mouvement réduit")]
        public void La_sortie_de_l_oeuf_suit_ses_images()
        {
            Assert.That(SortieDeLOeuf.Duree(false), Is.EqualTo(4.4).Within(0.02));
            Assert.That(SortieDeLOeuf.Duree(true), Is.EqualTo(2.9).Within(1e-9));
            Assert.That(SortieDeLOeuf.ImageA(0, false), Is.EqualTo(0));
            Assert.That(SortieDeLOeuf.ImageA(0.55, false), Is.EqualTo(1));
            var corps = SortieDeLOeuf.DebutDe(SortieDeLOeuf.PREMIERE_IMAGE_DU_CORPS, false);
            Assert.That(SortieDeLOeuf.ImageA(corps - 0.01, false), Is.EqualTo(SortieDeLOeuf.PREMIERE_IMAGE_DU_CORPS - 1));
            Assert.That(SortieDeLOeuf.ImageA(corps, false), Is.EqualTo(-1), "le vrai corps paraît");
            Assert.That(SortieDeLOeuf.ImageA(10, false), Is.EqualTo(-1));
            Assert.That(SortieDeLOeuf.EstFinie(SortieDeLOeuf.Duree(false), false), Is.True);
            Assert.That(SortieDeLOeuf.EstFinie(SortieDeLOeuf.Duree(false) - 0.01, false), Is.False);
            Assert.That(SortieDeLOeuf.ImageA(0.71, true), Is.EqualTo(1));
            Assert.That(SortieDeLOeuf.ImageA(2.1, true), Is.EqualTo(-1));
        }

        [Test, Description("#140, au refuge : l'alevin reste sous l'arche, puis nage jusqu'à sa place en ralentissant")]
        public void Au_refuge_l_alevin_nage_de_l_arche_a_sa_place()
        {
            var corps = SortieDeLOeuf.DebutDe(SortieDeLOeuf.PREMIERE_IMAGE_DU_CORPS, false);
            const double trajet = SortieDeLOeuf.TRAJET_DES_SORTIES_SUIVANTES;
            Assert.That(SortieDeLOeuf.PartDuChemin(0, false, trajet), Is.EqualTo(0));
            Assert.That(SortieDeLOeuf.PartDuChemin(corps - 0.01, false, trajet), Is.EqualTo(0));
            var fin = SortieDeLOeuf.Duree(false, trajet);
            var mi = SortieDeLOeuf.PartDuChemin(corps + trajet / 2, false, trajet);
            Assert.That(mi, Is.GreaterThan(0.5).And.LessThan(1), "il ralentit en arrivant");
            Assert.That(SortieDeLOeuf.PartDuChemin(fin, false, trajet), Is.EqualTo(1));
            Assert.That(SortieDeLOeuf.PartDuChemin(SortieDeLOeuf.DebutDe(SortieDeLOeuf.PREMIERE_IMAGE_REDUITE_DU_CORPS, true), true, 0), Is.EqualTo(1),
                "en mouvement réduit, il est à sa place d'emblée");
        }

        [Test, Description("le renouveau : l'œuf, puis fendu, puis la larve, puis finie")]
        public void Le_renouveau_suit_ses_phases()
        {
            Assert.That(HerosEnPixels.PhaseA(0f), Is.EqualTo(HerosEnPixels.PhaseDuRenouveau.Oeuf));
            Assert.That(HerosEnPixels.PhaseA(HerosEnPixels.FIN_DE_L_OEUF), Is.EqualTo(HerosEnPixels.PhaseDuRenouveau.OeufFendu));
            Assert.That(HerosEnPixels.PhaseA(HerosEnPixels.ECLATEMENT), Is.EqualTo(HerosEnPixels.PhaseDuRenouveau.Larve));
            Assert.That(HerosEnPixels.PhaseA(HerosEnPixels.DUREE_DU_RENOUVEAU), Is.EqualTo(HerosEnPixels.PhaseDuRenouveau.Finie));
        }

        [Test, Description("chaque espèce livrée a ses deux images, aux dimensions de son rang")]
        public void Chaque_espece_livree_a_ses_images()
        {
            var livrees = Chemins.EspecesLivrees().ToList();
            // Depuis la Saumure, tout le monde est livré.
            Assert.That(livrees.Select(e => e.Id), Is.EqualTo(Especes.Toutes.Select(e => e.Id)));
            foreach (var espece in livrees)
                for (var image = 0; image < Gabarits.IMAGES_D_ESPECE; image++)
                {
                    LirePng(Art(Chemins.ImageDEspece(espece.Id, image)), out var l, out var h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(Gabarits.CadreDEspece(espece.Rang)), espece.Id);
                }
        }

        [Test, Description("chaque tribu dessinée par stades a ses images des stades II à IV, au cadre de sa troupe")]
        public void Chaque_tribu_a_ses_stades()
        {
            foreach (var id in StadesDesTribus.TRIBUS_DESSINEES)
            {
                var espece = Especes.Toutes.First(e => e.Id == id);
                for (var stade = StadesDesTribus.EVEILLE; stade < StadesDesTribus.NOMBRE_DE_STADES; stade++)
                    for (var image = 0; image < Gabarits.IMAGES_D_ESPECE; image++)
                    {
                        var px = LirePng(Art(Chemins.ImageDEspeceAuStade(id, stade, image)), out var l, out var h);
                        Assert.That(new Cadre(l, h), Is.EqualTo(Gabarits.CadreDEspece(espece.Rang)), $"{id}, stade {stade}, image {image}");
                        Assert.That(px.Any(c => c.a == 255), Is.True, $"{id}, stade {stade}, image {image} vide");
                    }
            }
        }

        [Test, Description("chaque bête de la faune d'ambiance a ses images, au cadre de son dessin")]
        public void Chaque_bete_a_ses_images()
        {
            foreach (var bete in Faune.DESSINS)
                for (var image = 0; image < bete.Value.Images; image++)
                {
                    var px = LirePng(Art(Chemins.ImageDeFaune(bete.Key, image)), out var l, out var h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(bete.Value.Cadre), $"{bete.Key}, image {image}");
                    Assert.That(px.Any(c => c.a == 255), Is.True, $"{bete.Key}, image {image} vide");
                }
        }

        [Test, Description("chaque tribu livrée a son représentant : quatre images, au cadre commun des représentants")]
        public void Chaque_tribu_a_son_representant()
        {
            foreach (var espece in Chemins.EspecesLivrees())
            {
                var images = Enumerable.Range(0, Gabarits.IMAGES_DE_NAGE).Select(i =>
                {
                    var px = LirePng(Art(Chemins.ImageDuRepresentant(espece.Id, i)), out var l, out var h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(Gabarits.CADRE_DE_REPRESENTANT), $"{espece.Id}, image {i}");
                    return px;
                }).ToList();
                Assert.That(images.All(px => px.Any(c => c.a == 255)), Is.True, espece.Id + " : une image vide");
                // Seules la queue (et le voile de l'ombre) bougent : la tête, à droite, reste.
                var largeur = Gabarits.CADRE_DE_REPRESENTANT.Largeur;
                for (var i = 1; i < images.Count; i++)
                    for (var p = 0; p < images[0].Length; p++)
                        if (p % largeur > largeur * 3 / 4)
                            Assert.That(Rgb(images[i][p]) == Rgb(images[0][p]) && images[i][p].a == images[0][p].a, Is.True, $"{espece.Id} : la tête bouge, image {i}");
            }
        }

        [Test, Description("chaque lieu au décor dessiné — les lieux à venir compris — a son eau, ses parois, son fond, ses rayons, et sa berge si elle en déclare une")]
        public void Chaque_assise_dessinee_a_son_decor()
        {
            foreach (var assise in RegistreDArt.DECORS_DESSINES)
            {
                int l, h;
                foreach (var rang in Chemins.Rangs(assise))
                {
                    // Le puits (2026-11-25) : l'eau pave, les parois et la corniche couvrent le décor.
                    LirePng(Art(Chemins.Eau(assise, rang)), out l, out h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(new Cadre(Gabarits.LARGEUR_DE_FOND, Gabarits.HAUTEUR_DE_BANDE)));
                    LirePng(Art(Chemins.Parois(assise, rang)), out l, out h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(new Cadre(Gabarits.LARGEUR_DU_DECOR, Gabarits.HAUTEUR_DE_BANDE)));
                    LirePng(Art(Chemins.Corniche(assise, rang)), out l, out h);
                    Assert.That(l, Is.EqualTo(Gabarits.LARGEUR_DU_DECOR));
                }
                LirePng(Art(Chemins.Lit(assise)), out l, out h);
                Assert.That(Gabarits.LARGEUR_DU_DECOR % l, Is.EqualTo(0), "le sol pave le décor");
                var roche = LirePng(Art(Chemins.Roche(assise)), out l, out h);
                Assert.That(new Cadre(l, h), Is.EqualTo(new Cadre(Gabarits.LARGEUR_DU_DECOR, Gabarits.HAUTEUR_DE_BANDE)), "la roche couvre le décor d'un seul tenant");
                // Une tuile de 48 px répétait ses galets en grille (2026-11-27) : la roche ne se
                // répète plus à aucune période de tuile.
                foreach (var periode in new[] { Gabarits.LARGEUR_DE_FOND, 2 * Gabarits.LARGEUR_DE_FOND, 4 * Gabarits.LARGEUR_DE_FOND })
                {
                    var pareils = true;
                    for (var p = 0; p < roche.Length && pareils; p++)
                        if (p % l + periode < l && Rgb(roche[p]) != Rgb(roche[p + periode])) pareils = false;
                    Assert.That(pareils, Is.False, $"{assise} : la roche se répète tous les {periode} px");
                }
                LirePng(Art(Chemins.Rayons(assise)), out l, out h);
                Assert.That(new Cadre(l, h), Is.EqualTo(new Cadre(Gabarits.LARGEUR_DE_BERGE, Gabarits.HAUTEUR_DES_RAYONS)));
                if (RegistreDArt.DecorDe(assise).Berge)
                {
                    LirePng(Art(Chemins.Berge(assise)), out l, out h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(new Cadre(Gabarits.LARGEUR_DE_BERGE, Gabarits.HAUTEUR_DE_BANDE)));
                }
                if (RegistreDArt.DecorDe(assise).AUneAmbiance)
                {
                    LirePng(Art(Chemins.Ambiance(assise)), out l, out h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(new Cadre(Gabarits.LARGEUR_DE_BERGE, Gabarits.HAUTEUR_DE_BANDE)), "l'ambiance pave comme la berge");
                }
                // La lèvre de la vasque : pour un lieu qu'on atteint en perçant (2026-11-25).
                if (assise != RegistreDArt.ASSISES_DESSINEES[0])
                {
                    LirePng(Art(Chemins.Seuil(assise)), out l, out h);
                    Assert.That(new Cadre(l, h), Is.EqualTo(new Cadre(Gabarits.LARGEUR_DU_DECOR, Lieux.HAUTEUR_DU_SEUIL)), "le seuil couvre le décor");
                }
            }
        }

        [Test, Description("chaque pixel opaque d'Art/ appartient à la palette de sa famille, sans demi-transparence")]
        public void Chaque_pixel_appartient_a_sa_palette()
        {
            IReadOnlyList<int> PaletteDe(string relatif)
            {
                if (relatif.StartsWith("Heros/")) return RegistreDArt.PaletteDuHeros();
                if (relatif.StartsWith("Especes/")) return RegistreDArt.PaletteDesEspeces();
                if (relatif.StartsWith("Fonds/")) return RegistreDArt.PaletteDuDecor(relatif.Split('/')[1]);
                if (relatif.StartsWith("Faune/")) return RegistreDArt.PaletteDeLaFaune();
                if (relatif.StartsWith("Eau/")) return new[] { RegistreDArt.BLANC };
                Assert.Fail("famille inconnue : " + relatif);
                return null;
            }
            var fichiers = Directory.GetFiles(Chemins.ART, "*.png", SearchOption.AllDirectories);
            Assert.That(fichiers, Is.Not.Empty);
            foreach (var fichier in fichiers)
            {
                var relatif = fichier.Replace('\\', '/').Substring(Chemins.ART.Length + 1);
                var palette = new HashSet<int>(PaletteDe(relatif));
                foreach (var c in LirePng(fichier, out _, out _))
                {
                    Assert.That(c.a == 0 || c.a == 255, Is.True, relatif + " : demi-transparence");
                    if (c.a == 255) Assert.That(palette.Contains(Rgb(c)), Is.True, $"{relatif} : #{Rgb(c):X6} hors palette");
                }
            }
        }

        [Test, Description("le catalogue référence chaque sprite livré")]
        public void Le_catalogue_reference_chaque_sprite_livre()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<CatalogueDArt>(Chemins.CATALOGUE);
            Assert.That(catalogue, Is.Not.Null, Chemins.CATALOGUE);
            // Ce qui est lumière (les lueurs, les éclairs) se rend sans éclairage : le catalogue
            // porte le matériau, pour que le build l'embarque.
            Assert.That(catalogue.SansLumiere, Is.Not.Null, "le matériau sans lumière");
            Assert.That(catalogue.SansLumiere.shader.name, Does.Contain("Unlit"));
            for (var stade = 0; stade < Gabarits.LONGUEURS_DU_CORPS.Count; stade++)
            {
                for (var image = 0; image < Gabarits.IMAGES_DE_NAGE; image++) Assert.That(catalogue.CorpsDe(stade, image), Is.Not.Null);
                foreach (var assise in RegistreDArt.ASSISES_DESSINEES) Assert.That(catalogue.MarqueDe(assise, stade), Is.Not.Null);
                var eveil = catalogue.EveilDe(stade);
                Assert.That(eveil, Is.Not.Null, $"éveil du stade {stade}");
                Assert.That(eveil.Runes, Is.Not.Null);
                Assert.That(eveil.Voile.Length == 2 && eveil.Voile.All(v => v != null), Is.True);
                Assert.That(eveil.Anneau, Is.Not.Null);
                Assert.That(eveil.Aura, Is.Not.Null);
                // Le corps de l'alevin (#63) : quatre paliers de ventre, un fil et une breloque par
                // emplacement ; la croissance au stade 2 seulement.
                var corps = catalogue.AmeliorationsDe(stade);
                Assert.That(corps, Is.Not.Null, $"corps du stade {stade}");
                Assert.That(corps.Ventre.Length == CorpsDeLAlevin.RANGS_DU_VENTRE.Count && corps.Ventre.All(v => v != null), Is.True, $"ventre du stade {stade}");
                Assert.That(corps.Fils.Length == CorpsDeLAlevin.EMPLACEMENTS && corps.Fils.All(v => v != null), Is.True, $"fils du stade {stade}");
                Assert.That(corps.Breloques.Length == CorpsDeLAlevin.EMPLACEMENTS && corps.Breloques.All(v => v != null), Is.True, $"breloques du stade {stade}");
                Assert.That(corps.Croissance.Length, Is.EqualTo(stade == CorpsDeLAlevin.STADE_DE_LA_CROISSANCE ? CorpsDeLAlevin.NIVEAUX_DE_CROISSANCE.Count : 0));
                Assert.That(corps.Croissance.All(v => v != null), Is.True);
            }
            foreach (var espece in Chemins.EspecesLivrees())
            {
                for (var image = 0; image < Gabarits.IMAGES_D_ESPECE; image++) Assert.That(catalogue.EspeceDe(espece.Id, image), Is.Not.Null);
                for (var stade = 0; stade < StadesDesTribus.NOMBRE_DE_STADES; stade++)
                {
                    var images = catalogue.ImagesDeLEspece(espece.Id, stade);
                    Assert.That(images, Has.Length.EqualTo(Gabarits.IMAGES_D_ESPECE).And.All.Not.Null, $"{espece.Id}, stade {stade}");
                    var dessine = StadesDesTribus.TRIBUS_DESSINEES.Contains(espece.Id) && stade > StadesDesTribus.SAUVAGE;
                    Assert.That(images[0] != catalogue.EspeceDe(espece.Id, 0), Is.EqualTo(dessine), $"{espece.Id}, stade {stade} : son propre dessin");
                }
                var representant = catalogue.ImagesDuRepresentant(espece.Id);
                Assert.That(representant, Has.Length.EqualTo(Gabarits.IMAGES_DE_NAGE).And.All.Not.Null, espece.Id);
                Assert.That(catalogue.PortraitDe(espece.Id), Is.SameAs(representant[0]));
            }
            foreach (var assise in RegistreDArt.ASSISES_DESSINEES)
            {
                var rangs = Chemins.Rangs(assise).Count();
                Assert.That(catalogue.DecorDe(assise).Eaux, Has.Length.EqualTo(rangs).And.All.Not.Null, assise);
                Assert.That(catalogue.DecorDe(assise).Parois, Has.Length.EqualTo(rangs).And.All.Not.Null, assise);
                Assert.That(catalogue.DecorDe(assise).Corniches, Has.Length.EqualTo(rangs).And.All.Not.Null, assise);
                Assert.That(catalogue.DecorDe(assise).Lit, Is.Not.Null, assise);
                Assert.That(catalogue.DecorDe(assise).Roche, Is.Not.Null);
                Assert.That(catalogue.DecorDe(assise).Rayons, Is.Not.Null);
                if (RegistreDArt.DecorDe(assise).AUneAmbiance) Assert.That(catalogue.DecorDe(assise).Ambiance, Is.Not.Null, assise);
                if (assise != RegistreDArt.ASSISES_DESSINEES[0]) Assert.That(catalogue.DecorDe(assise).Seuil, Is.Not.Null, assise + " : son seuil");
            }
            foreach (var bete in Faune.DESSINS)
                Assert.That(catalogue.ImagesDeLaFaune(bete.Key), Has.Length.EqualTo(bete.Value.Images).And.All.Not.Null, bete.Key);
            Assert.That(catalogue.Voile, Is.Not.Null);
            Assert.That(catalogue.Etoile, Is.Not.Null);
            Assert.That(catalogue.Oeuf, Is.Not.Null);
            Assert.That(catalogue.OeufFendu, Is.Not.Null);
            Assert.That(catalogue.Larve, Has.Length.EqualTo(2).And.All.Not.Null);
            Assert.That(catalogue.SortieComplete(false), Is.True, "#140 : la sortie de l'œuf");
            Assert.That(catalogue.SortieComplete(true), Is.True, "#140 : la sortie de l'œuf, en mouvement réduit");
            Assert.That(catalogue.Eclat, Is.Not.Null);
            Assert.That(catalogue.Caustiques, Has.Length.EqualTo(Eau.COUCHES_DE_CAUSTIQUES).And.All.Not.Null);
        }

        [Test, Description("un sprite d'Art/ est importé net : 1 px par unité, filtrage Point, sans compression")]
        public void Un_sprite_est_importe_net()
        {
            var importeur = (TextureImporter)AssetImporter.GetAtPath(Art(Chemins.CorpsDuHeros(0, 0)));
            Assert.That(importeur.spritePixelsPerUnit, Is.EqualTo(1f));
            Assert.That(importeur.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importeur.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importeur.mipmapEnabled, Is.False);
        }
    }
}
