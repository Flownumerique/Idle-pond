using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// La miniature d'un lieu (#41, arbitrage du 2026-12-16) : elle ne montre que ce que l'état
    /// autorise, ses tribus dans leurs quatre états, le héros sans cacher une tribu, et elle grandit
    /// avec la partie (creux, élargissement, cavités, refuge).
    /// </summary>
    public class MiniatureDuLieuTests
    {
        const string NOUE = "noue";

        static EtatJeu Avec(int paliers, IDictionary<string, int> niveaux = null, IEnumerable<string> dejaAccueillies = null,
            IDictionary<string, int> bonus = null)
        {
            var e = Reducteur.EtatInitial(1);
            var especes = new Dictionary<string, EtatEspece>(e.Cycle.Especes);
            if (niveaux != null) foreach (var kv in niveaux) especes[kv.Key] = new EtatEspece(true, kv.Value);
            return e with
            {
                Cycle = e.Cycle with
                {
                    PaliersOuverts = paliers,
                    Especes = especes,
                    Bonus = bonus != null ? new Dictionary<string, int>(bonus) : e.Cycle.Bonus,
                },
                Permanent = e.Permanent with
                {
                    ProfondeurMaxAtteinte = paliers,
                    TribusAccueillies = (dejaAccueillies ?? Enumerable.Empty<string>()).ToList(),
                },
            };
        }

        static string PremiereTribuDeLaNoue => Paliers.EspeceDuPalier(Enumerable.Range(0, 6).First(b => Paliers.EspeceDuPalier(b) != null)).Id;
        static int CreuxDe(string espece) => Enumerable.Range(0, 6).First(b => Paliers.EspeceDuPalier(b)?.Id == espece);

        [Test, Description("un creux fermé ne dit rien : ni tribu, ni numéro touchable")]
        public void Les_creux_fermes_ne_disent_rien()
        {
            var l = MiniatureDuLieu.Lire(Avec(2), NOUE, null);
            Assert.That(l.Creux.Count, Is.EqualTo(Assises.ParId(NOUE).NombreDePaliers));
            Assert.That(l.Creux.Take(2).All(c => c.Ouvert), Is.True);
            Assert.That(l.Creux.Skip(2).All(c => !c.Ouvert && c.Espece == null && c.Tribu == TribuDeLaMiniature.Aucune), Is.True);
            Assert.That(l.Creux.Select(c => c.Numero), Is.EqualTo(Enumerable.Range(1, l.Creux.Count)));
        }

        [Test, Description("silhouette inconnue, désaturée si accueillie dans une vie passée, en couleur et en troupe si accueillie")]
        public void Les_quatre_etats_d_une_tribu()
        {
            var id = PremiereTribuDeLaNoue;
            var creux = CreuxDe(id);
            var ouvertes = creux + 1;
            Assert.That(MiniatureDuLieu.Lire(Avec(ouvertes), NOUE, null).Creux[creux].Tribu, Is.EqualTo(TribuDeLaMiniature.Inconnue));
            Assert.That(MiniatureDuLieu.Lire(Avec(ouvertes, dejaAccueillies: new[] { id }), NOUE, null).Creux[creux].Tribu,
                Is.EqualTo(TribuDeLaMiniature.Decouverte));
            var petite = MiniatureDuLieu.Lire(Avec(ouvertes, new Dictionary<string, int> { [id] = 1 }), NOUE, null).Creux[creux];
            var grande = MiniatureDuLieu.Lire(Avec(ouvertes, new Dictionary<string, int> { [id] = 200 }), NOUE, null).Creux[creux];
            Assert.That(petite.Tribu, Is.EqualTo(TribuDeLaMiniature.Accueillie));
            Assert.That(petite.Effectif, Is.EqualTo(1));
            Assert.That(grande.Effectif, Is.GreaterThan(petite.Effectif), "la troupe grandit avec la tribu");
            Assert.That(grande.Effectif, Is.LessThanOrEqualTo(MiniatureDuLieu.TROUPE_MAX));
        }

        [Test, Description("le héros au fond s'il est dans ce lieu ; la bande observée seulement si elle y est")]
        public void Le_heros_et_le_regard()
        {
            var l = MiniatureDuLieu.Lire(Avec(3), NOUE, null);
            Assert.That(l.BandeDuHeros, Is.EqualTo(2));
            Assert.That(l.BandeObservee, Is.EqualTo(2), "sans visite, la caméra montre le fond");
            Assert.That(MiniatureDuLieu.Lire(Avec(3), NOUE, 0).BandeObservee, Is.EqualTo(0));

            var gour = Assises.Toutes[1];
            var plusBas = Avec(gour.IndexPremierPalier + 2);
            var noue = MiniatureDuLieu.Lire(plusBas, NOUE, null);
            Assert.That(noue.BandeDuHeros, Is.Null, "le héros nage dans le Gour");
            Assert.That(noue.BandeObservee, Is.Null);
            Assert.That(MiniatureDuLieu.Lire(plusBas, gour.Id, null).BandeDuHeros, Is.EqualTo(gour.IndexPremierPalier + 1));
        }

        [Test, Description("le héros ne cache pas la tribu de son creux (point 4 de l'arbitrage)")]
        public void Le_heros_ne_cache_pas_une_tribu()
        {
            for (var ouvertes = 1; ouvertes <= 6; ouvertes++)
            {
                var l = MiniatureDuLieu.Lire(Avec(ouvertes), NOUE, null);
                var heros = MiniatureDuLieu.PositionDuHeros(l).Value;
                var tribu = MiniatureDuLieu.PositionDeLaTribu(l, ouvertes - 1);
                Assert.That(heros.Y, Is.EqualTo(tribu.Y));
                Assert.That(heros.X - tribu.X, Is.GreaterThanOrEqualTo(25), $"{ouvertes} creux : assez d'eau entre eux");
            }
        }

        [Test, Description("toucher : un creux ouvert répond, un creux fermé ou la marge non")]
        public void Toucher_un_creux()
        {
            var l = MiniatureDuLieu.Lire(Avec(3), NOUE, null);
            Assert.That(MiniatureDuLieu.CreuxSous(l, 1), Is.Null, "la marge du haut");
            Assert.That(MiniatureDuLieu.CreuxSous(l, MiniatureDuLieu.MilieuDuCreux(1)).Bande, Is.EqualTo(1));
            Assert.That(MiniatureDuLieu.CreuxSous(l, MiniatureDuLieu.MilieuDuCreux(4)), Is.Null, "fermé : inaccessible");
            Assert.That(MiniatureDuLieu.CreuxSous(l, MiniatureDuLieu.Hauteur(l) - 1), Is.Null, "la marge du bas");
        }

        static int Eau(LectureDeLaMiniature l)
        {
            var t = MiniatureDuLieu.TeintesDe(l.Lieu);
            var pixels = MiniatureDuLieu.Dessiner(l);
            // L'eau : tout ce qui n'est ni la roche ni son bord ; compté sur les lignes des creux.
            var roche = new HashSet<int> { t.Paroi, t.ParoiSombre, t.Bord };
            var w = MiniatureDuLieu.Largeur(l.Lieu);
            var n = 0;
            for (var y = MiniatureDuLieu.MARGE_HAUTE; y < MiniatureDuLieu.Hauteur(l) - MiniatureDuLieu.MARGE_BASSE; y++)
                for (var x = 0; x < w; x++)
                    if (!roche.Contains(pixels[y * w + x]) && !IsMelangeDeRoche(pixels[y * w + x], t)) n++;
            return n;
        }

        static bool IsMelangeDeRoche(int c, MiniatureDuLieu.Teintes t)
        {
            // La strate sombre de la roche : la moyenne de la paroi et de la paroi sombre.
            int Moy(int s) => (int)System.Math.Round((((t.Paroi >> s) & 0xFF) + ((t.ParoiSombre >> s) & 0xFF)) / 2.0);
            return c == ((Moy(16) << 16) | (Moy(8) << 8) | Moy(0));
        }

        [Test, Description("la miniature grandit : plus de creux, plus d'eau ; l'élargissement de la Noue gagne sur la roche")]
        public void La_miniature_grandit_avec_la_partie()
        {
            var deux = Eau(MiniatureDuLieu.Lire(Avec(2), NOUE, null));
            var six = Eau(MiniatureDuLieu.Lire(Avec(6), NOUE, null));
            Assert.That(six, Is.GreaterThan(deux * 2));

            var epanouie = MiniatureDuLieu.Lire(Avec(6, bonus: new Dictionary<string, int>
            {
                [NoueElargie.VASE] = 5, [NoueElargie.HERBIER] = 5, [NoueElargie.RACINES] = 3,
            }), NOUE, null);
            Assert.That(epanouie.Extension, Is.EqualTo(NoueElargie.EXTENSION_MAX));
            Assert.That(Eau(epanouie), Is.GreaterThan(six), "le bras acquis se voit");
        }

        [Test, Description("les dimensions : une ligne de 12 pixels par creux, la largeur fixe du lieu")]
        public void Les_dimensions()
        {
            var l = MiniatureDuLieu.Lire(Avec(1), NOUE, null);
            var pixels = MiniatureDuLieu.Dessiner(l);
            Assert.That(pixels.Length, Is.EqualTo(MiniatureDuLieu.Largeur(NOUE) * MiniatureDuLieu.Hauteur(l)));
            Assert.That(MiniatureDuLieu.Hauteur(l), Is.EqualTo(4 + 12 * l.Lignes + 4));
            // Les deux dessins d'un même état sont identiques : rien n'y dépend du hasard.
            Assert.That(MiniatureDuLieu.Dessiner(l), Is.EqualTo(pixels));
        }

        [Test, Description("les creux ouverts, puis une seule ligne de roche : la miniature ne dit pas la taille du lieu")]
        public void Une_seule_ligne_de_roche()
        {
            Assert.That(MiniatureDuLieu.Lire(Avec(1), NOUE, null).Lignes, Is.EqualTo(2));
            Assert.That(MiniatureDuLieu.Lire(Avec(4), NOUE, null).Lignes, Is.EqualTo(5));
            Assert.That(MiniatureDuLieu.Lire(Avec(6), NOUE, null).Lignes, Is.EqualTo(6), "tout est ouvert : pas de roche en plus");
            var gour = Assises.Toutes[1];
            var l = MiniatureDuLieu.Lire(Avec(gour.IndexPremierPalier + 3), gour.Id, null);
            Assert.That(l.Lignes, Is.EqualTo(4));
            Assert.That(MiniatureDuLieu.Hauteur(l), Is.EqualTo(MiniatureDuLieu.Hauteur(4)));
        }

        [Test, Description("chaque territoire a ses couleurs")]
        public void Chaque_territoire_a_ses_couleurs()
        {
            var teintes = Assises.Toutes.Select(a => MiniatureDuLieu.TeintesDe(a.Id)).ToList();
            Assert.That(teintes.Select(t => t.Eau).Distinct().Count(), Is.EqualTo(Assises.Toutes.Count));
            Assert.That(teintes.Select(t => t.Paroi).Distinct().Count(), Is.EqualTo(Assises.Toutes.Count));
        }

        [Test, Description("le refuge : l'arche se dessine dès qu'elle est découverte, en or Sève une fois tenue")]
        public void L_arche_du_refuge()
        {
            var noue = Assises.ParId(NOUE);
            var dessous = noue.IndexPremierPalier + noue.NombreDePaliers;
            var e = Avec(dessous);
            var cachee = MiniatureDuLieu.Lire(e, NOUE, null);
            Assert.That(cachee.Arche, Is.EqualTo(EtatDeLArche.Cachee));

            EtatJeu AvecRefuge(int? realise) => e with
            {
                Permanent = e.Permanent with
                {
                    Amenagements = new Dictionary<string, EntreeDAmenagement> { [Amenagements.REFUGE] = new EntreeDAmenagement(0, realise) },
                },
            };
            var affaissee = MiniatureDuLieu.Lire(AvecRefuge(null), NOUE, null);
            var tenue = MiniatureDuLieu.Lire(AvecRefuge(0), NOUE, null);
            Assert.That(affaissee.Arche, Is.EqualTo(EtatDeLArche.Affaissee));
            Assert.That(tenue.Arche, Is.EqualTo(EtatDeLArche.Tenue));
            Assert.That(MiniatureDuLieu.Dessiner(tenue), Has.Some.EqualTo(0xE2B248), "la voûte d'or");
            Assert.That(MiniatureDuLieu.Dessiner(affaissee), Has.None.EqualTo(0xE2B248));
            Assert.That(MiniatureDuLieu.Dessiner(cachee), Is.Not.EqualTo(MiniatureDuLieu.Dessiner(affaissee)));
        }

        [Test, Description("le passage des loches : rien tant qu'il est inconnu, la vase une fois découvert, l'eau une fois ouvert")]
        public void Le_passage_des_loches()
        {
            var cavite = RegistreDesCavites.ParId(RegistreDesCavites.PASSAGE_DES_LOCHES);
            var inconnue = Avec(cavite.Creux + 1);
            Assert.That(MiniatureDuLieu.Lire(inconnue, NOUE, null).Cavites, Is.Empty);

            var decouverte = Avec(cavite.Creux + 1, dejaAccueillies: new[] { cavite.Tribu });
            var l = MiniatureDuLieu.Lire(decouverte, NOUE, null);
            Assert.That(l.Cavites.Single().Ouverte, Is.False);
            Assert.That(MiniatureDuLieu.Dessiner(l), Has.Some.EqualTo(0x6E5A3A), "la vase");

            var ouverte = decouverte with { Cycle = decouverte.Cycle with { CavitesOuvertes = new[] { cavite.Id } } };
            var lo = MiniatureDuLieu.Lire(ouverte, NOUE, null);
            Assert.That(lo.Cavites.Single().Ouverte, Is.True);
            Assert.That(MiniatureDuLieu.Dessiner(lo), Has.None.EqualTo(0x6E5A3A));
            Assert.That(lo.Cle, Is.Not.EqualTo(l.Cle), "la miniature se repeint");
        }

        [Test]
        public void La_miniature_recoit_la_position_du_heros_independamment_du_fond()
        {
            var etat = Avec(10);
            Assert.That(MiniatureDuLieu.Lire(etat, NOUE, 2, 1).BandeDuHeros, Is.EqualTo(1));
            Assert.That(MiniatureDuLieu.Lire(etat, "gour", 2, 1).BandeDuHeros, Is.Null);
            Assert.That(MiniatureDuLieu.Lire(etat, "gour", 2, 7).BandeDuHeros, Is.EqualTo(7));
            Assert.That(MiniatureDuLieu.Lire(etat, NOUE, 2, 7).BandeDuHeros, Is.Null);
        }

        [TestCase("noue")]
        [TestCase("gour")]
        [TestCase("aven")]
        [TestCase("fosse")]
        [TestCase("faille")]
        [TestCase("saumure")]
        public void Les_calques_changent_sans_repeindre_le_decor(string lieu)
        {
            var territoire = Assises.ParId(lieu);
            var tribu = Especes.Toutes.First(e => e.Assise == lieu).Id;
            var etat = Avec(territoire.IndexPremierPalier + territoire.NombreDePaliers,
                new Dictionary<string, int> { [tribu] = 1 });
            var avant = MiniatureDuLieu.Lire(etat, lieu, territoire.IndexPremierPalier, territoire.IndexPremierPalier);
            var grande = etat with
            {
                Cycle = etat.Cycle with
                {
                    Especes = new Dictionary<string, EtatEspece> { [tribu] = new EtatEspece(true, 200) },
                    NiveauDuHeros = 200,
                },
            };
            var apres = MiniatureDuLieu.Lire(grande, lieu, territoire.IndexPremierPalier + 1, territoire.IndexPremierPalier + 1);
            Assert.That(apres.Cle, Is.Not.EqualTo(avant.Cle), "le regard, le héros et la troupe doivent se rafraîchir");
            Assert.That(apres.CleDuDecor, Is.EqualTo(avant.CleDuDecor));
            Assert.That(MiniatureDuLieu.Dessiner(apres), Is.EqualTo(MiniatureDuLieu.Dessiner(avant)), "les pixels du décor sont identiques");
        }

        [Test]
        public void Chaque_changement_du_terrain_invalide_le_fond()
        {
            LectureDeLaMiniature Lire(EtatJeu e) => MiniatureDuLieu.Lire(e, NOUE, null);
            var six = Avec(6);
            var c = RegistreDesCavites.ParId(RegistreDesCavites.PASSAGE_DES_LOCHES);
            var decouverte = Avec(6, dejaAccueillies: new[] { c.Tribu });
            EtatJeu Refuge(int? vie) => six with
            {
                Permanent = six.Permanent with
                {
                    Amenagements = new Dictionary<string, EntreeDAmenagement> { [Amenagements.REFUGE] = new EntreeDAmenagement(0, vie) },
                },
            };
            var transitions = new[]
            {
                ("nouveau creux", Avec(1), Avec(2)),
                ("dernier creux à hauteur identique", Avec(5), six),
                ("bras élargi", six, Avec(6, bonus: new Dictionary<string, int> { [NoueElargie.VASE] = 5, [NoueElargie.HERBIER] = 5, [NoueElargie.RACINES] = 3 })),
                ("cavité découverte", six, decouverte),
                ("cavité ouverte", decouverte, decouverte with { Cycle = decouverte.Cycle with { CavitesOuvertes = new[] { c.Id } } }),
                ("arche découverte", six, Refuge(null)),
                ("arche tenue", Refuge(null), Refuge(0)),
                ("renaissance", decouverte, Avec(1, dejaAccueillies: new[] { c.Tribu })),
            };
            foreach (var (nom, etatAvant, etatApres) in transitions)
            {
                var avant = Lire(etatAvant);
                var apres = Lire(etatApres);
                Assert.That(apres.CleDuDecor, Is.Not.EqualTo(avant.CleDuDecor), nom);
                Assert.That(apres.Cle, Is.Not.EqualTo(avant.Cle), "la clé complète inclut aussi le terrain : " + nom);
                Assert.That(MiniatureDuLieu.Dessiner(apres), Is.Not.EqualTo(MiniatureDuLieu.Dessiner(avant)), nom);
            }
        }
    }
}
