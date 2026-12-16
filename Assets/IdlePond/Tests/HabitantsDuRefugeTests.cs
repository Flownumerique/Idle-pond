using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Tests.Outils;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Les égarés du refuge (#133, décision de l'auteur du 2026-12-10) : leur ordre d'arrivée se
    /// déduit de l'état, ils restent dans la cavité, et rien n'est sauvegardé pour eux.
    public class HabitantsDuRefugeTests
    {
        static readonly Amenagement REFUGE = Amenagements.ParId(Amenagements.REFUGE);

        static EtatJeu Avec(EntreeDAmenagement entree, int renaissances, int paliers)
        {
            var e = EtatDeTravail.Creer();
            var table = new Dictionary<string, EntreeDAmenagement>();
            if (entree != null) table[REFUGE.Id] = entree;
            return e with
            {
                Cycle = e.Cycle with { PaliersOuverts = paliers },
                Permanent = e.Permanent with { Amenagements = table, NombreDeRenaissances = renaissances },
            };
        }

        [Test, Description("l'ordre : personne, le Lobé, puis la Feuille, puis tous une fois l'aménagement réalisé")]
        public void L_ordre_d_arrivee()
        {
            var site = REFUGE.Creux + 1;
            Assert.That(HabitantsDuRefuge.Presence(Avec(null, 0, site)), Is.EqualTo(PresenceDesEgares.Aucun));
            Assert.That(HabitantsDuRefuge.Presence(Avec(new EntreeDAmenagement(1, null), 1, site)), Is.EqualTo(PresenceDesEgares.Lobe));
            Assert.That(HabitantsDuRefuge.Presence(Avec(new EntreeDAmenagement(1, null), 1, site + HabitantsDuRefuge.CREUX_SOUS_LE_REFUGE_POUR_LA_FEUILLE)),
                Is.EqualTo(PresenceDesEgares.LobeEtFeuille), "plus bas dans la même vie");
            Assert.That(HabitantsDuRefuge.Presence(Avec(new EntreeDAmenagement(1, null), 2, 3)), Is.EqualTo(PresenceDesEgares.LobeEtFeuille), "la vie suivante");
            Assert.That(HabitantsDuRefuge.Presence(Avec(new EntreeDAmenagement(1, 2), 2, 3)), Is.EqualTo(PresenceDesEgares.Tous));
            Assert.That(HabitantsDuRefuge.Presence(Avec(new EntreeDAmenagement(1, 2), 5, 3)), Is.EqualTo(PresenceDesEgares.Tous), "les renaissances les gardent");
        }

        [Test, Description("le Bossu n'arrive qu'après la réalisation ; rien tant que la cavité n'est pas ouverte")]
        public void Le_bossu_apres_la_realisation()
        {
            var ouvert = HabitantsDuRefuge.Bande + 1;
            Assert.That(HabitantsDuRefuge.Poses(PresenceDesEgares.LobeEtFeuille, ouvert, 3, false).Select(p => p.Nom),
                Is.EquivalentTo(new[] { Faune.EGARE_LOBE, Faune.EGARE_FEUILLE }));
            Assert.That(HabitantsDuRefuge.Poses(PresenceDesEgares.Tous, ouvert, 3, false).Select(p => p.Nom),
                Is.EquivalentTo(new[] { Faune.Restaure(Faune.EGARE_LOBE), Faune.Restaure(Faune.EGARE_FEUILLE), Faune.Restaure(Faune.EGARE_BOSSU) }),
                "réalisé : les images « restauré »");
            Assert.That(HabitantsDuRefuge.Poses(PresenceDesEgares.Tous, HabitantsDuRefuge.Bande, 3, false), Is.Empty);
        }

        [Test, Description("toujours dans la bande de la cavité, dans le décor, à une image dessinée")]
        public void Ils_restent_a_leur_place()
        {
            var bas = -(HabitantsDuRefuge.Bande + 1) * Gabarits.HAUTEUR_DE_BANDE;
            foreach (var presence in new[] { PresenceDesEgares.Lobe, PresenceDesEgares.LobeEtFeuille, PresenceDesEgares.Tous })
            foreach (var reduit in new[] { false, true })
                for (var i = 0; i < 300; i++)
                    foreach (var p in HabitantsDuRefuge.Poses(presence, 9, i * 0.173, reduit))
                    {
                        var cadre = Faune.DESSINS[p.Nom].Cadre;
                        Assert.That(p.Image, Is.InRange(0, Faune.DESSINS[p.Nom].Images - 1), p.Nom);
                        Assert.That(p.Y, Is.GreaterThanOrEqualTo(bas), p.Nom);
                        Assert.That(p.Y + cadre.Hauteur, Is.LessThanOrEqualTo(bas + Gabarits.HAUTEUR_DE_BANDE), p.Nom);
                        Assert.That(p.X + cadre.Largeur, Is.LessThanOrEqualTo(RegistreDArt.CAVITE_DU_REFUGE.X + RegistreDArt.CAVITE_DU_REFUGE.DemiLargeur), p.Nom);
                        Assert.That(p.X, Is.GreaterThan(0), p.Nom);
                    }
        }

        [Test, Description("au mouvement réduit, chacun garde une seule pose")]
        public void Le_mouvement_reduit_fige()
        {
            var a = HabitantsDuRefuge.Poses(PresenceDesEgares.Tous, 9, 1.0, true);
            var b = HabitantsDuRefuge.Poses(PresenceDesEgares.Tous, 9, 7.7, true);
            Assert.That(a, Is.EqualTo(b));
        }

        [Test, Description("2026-12-16 : plus visibles (15 à 20 % plus grands) et, aménagé, des couleurs retrouvées")]
        public void Plus_visibles_et_restaures()
        {
            var avant = new Dictionary<string, (int L, int H)> { [Faune.EGARE_LOBE] = (18, 9), [Faune.EGARE_FEUILLE] = (18, 7), [Faune.EGARE_BOSSU] = (17, 10) };
            foreach (var (nom, ancien) in avant.Select(a => (a.Key, a.Value)))
            {
                var cadre = Faune.DESSINS[nom].Cadre;
                Assert.That((double)cadre.Largeur / ancien.L, Is.InRange(1.15, 1.2), nom + " : largeur");
                Assert.That((double)cadre.Hauteur / ancien.H, Is.InRange(1.14, 1.23), nom + " : hauteur");
                Assert.That(Faune.DESSINS[Faune.Restaure(nom)], Is.EqualTo(Faune.DESSINS[nom]), nom + " : la série restaurée a le même cadre");
            }
            Assert.That(HabitantsDuRefuge.Poses(PresenceDesEgares.LobeEtFeuille, 9, 3, false).Select(p => p.Nom),
                Has.None.Matches<string>(n => n.EndsWith(Faune.SUFFIXE_RESTAURE)), "pas encore aménagé : couleurs éteintes");
        }

        [Test, Description("serein : aménagé, le Lobé ne pique du nez que rarement et la Feuille dérive plus lentement")]
        public void Amenage_ils_sont_plus_sereins()
        {
            // Combien de fois il se met à piquer du nez en 200 s (le début d'un piqué, pas sa durée).
            int Piques(bool realise) { var n = 0; var avant = false; for (var i = 0; i < 4000; i++) { var p = HabitantsDuRefuge.Lobe(i * 0.05, realise, false).Image == 2; if (p && !avant) n++; avant = p; } return n; }
            Assert.That(Piques(true), Is.LessThan(Piques(false)).And.GreaterThan(0));
            int Deplacements(bool realise) { var n = 0; var x = HabitantsDuRefuge.Feuille(0, realise, false).X; for (var i = 1; i < 2000; i++) { var p = HabitantsDuRefuge.Feuille(i * 0.1, realise, false).X; if (p != x) n++; x = p; } return n; }
            Assert.That(Deplacements(true), Is.LessThan(Deplacements(false)));
        }

        [Test, Description("réalisé : le Lobé est dans la cavité, à droite de la bouche")]
        public void Realise_le_lobe_est_dans_la_cavite()
        {
            var lobe = HabitantsDuRefuge.Lobe(4, true, false);
            Assert.That(lobe.X, Is.GreaterThan(Puits.BordDroit(lobe.Y)));
        }
    
        [Test, Description("#74 : toucher l'arche, découverte ou tenue, ouvre sa fiche ; la cavité cachée n'est qu'une cavité")]
        public void On_touche_l_arche()
        {
            var bandes = RegistreDArt.CAVITE_DU_REFUGE.Bande + 2;
            foreach (var etat in new[] { EtatDeLArche.Affaissee, EtatDeLArche.Tenue })
            {
                var pixels = NoueElargie.Arche(bandes, etat);
                Assert.That(pixels.All(p => NoueElargie.SurLArche(new Pixel(p.X, p.Y), etat, bandes)), Is.True,
                    etat + " : tout ce qui est dessiné se touche");
                Assert.That(NoueElargie.SurLArche(new Pixel(0, -8), etat, bandes), Is.False, "la berge n'est pas l'arche");
                Assert.That(NoueElargie.SurLArche(new Pixel(pixels[0].X, pixels[0].Y), etat, RegistreDArt.CAVITE_DU_REFUGE.Bande), Is.False,
                    "pas encore creusée : rien à toucher");
            }
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var centre = new Pixel(c.X - 10, -(c.Bande + 1) * Gabarits.HAUTEUR_DE_BANDE + c.Hauteur);
            Assert.That(NoueElargie.SurLArche(centre, EtatDeLArche.Cachee, bandes), Is.False);
            Assert.That(NoueElargie.SurLArche(centre, EtatDeLArche.Tenue, bandes), Is.True);
        }

        [Test, Description("#74 : l'arche suit le refuge — rien avant la découverte, affaissée puis tenue, d'un coup d'œil")]
        public void L_arche_a_deux_etats()
        {
            Assert.That(HabitantsDuRefuge.Arche(PresenceDesEgares.Aucun), Is.EqualTo(EtatDeLArche.Cachee));
            Assert.That(HabitantsDuRefuge.Arche(PresenceDesEgares.Lobe), Is.EqualTo(EtatDeLArche.Affaissee));
            Assert.That(HabitantsDuRefuge.Arche(PresenceDesEgares.LobeEtFeuille), Is.EqualTo(EtatDeLArche.Affaissee));
            Assert.That(HabitantsDuRefuge.Arche(PresenceDesEgares.Tous), Is.EqualTo(EtatDeLArche.Tenue));
            var bande = RegistreDArt.CAVITE_DU_REFUGE.Bande;
            Assert.That(NoueElargie.Arche(9, EtatDeLArche.Cachee), Is.Empty, "aucun indice avant la découverte");
            Assert.That(NoueElargie.Arche(bande, EtatDeLArche.Tenue), Is.Empty, "pas avant que le creux soit ouvert");
            var affaissee = NoueElargie.Arche(bande + 1, EtatDeLArche.Affaissee);
            var tenue = NoueElargie.Arche(bande + 1, EtatDeLArche.Tenue);
            Assert.That(affaissee, Is.Not.Empty);
            Assert.That(tenue, Is.Not.Empty);
            Assert.That(affaissee.Select(p => (p.X, p.Y)).ToHashSet().SetEquals(tenue.Select(p => (p.X, p.Y))), Is.False,
                "les deux états se distinguent sur une image fixe");
            var palette = RegistreDArt.PaletteDuDecor(NoueElargie.LIEU);
            foreach (var p in affaissee.Concat(tenue))
            {
                Assert.That(palette, Does.Contain(p.Couleur), "les couleurs du décor de la Noue");
                Assert.That(p.Y, Is.LessThanOrEqualTo(-bande * Gabarits.HAUTEUR_DE_BANDE).And.GreaterThan(-(bande + 1) * Gabarits.HAUTEUR_DE_BANDE),
                    "dans la bande de la cavité");
            }
            // Auteur, 2026-12-10 : la différence se voit sur un petit écran. Tenue, l'arche monte
            // au-dessus de la cavité et en dégage l'ouverture ; affaissée, la bouche est basse,
            // comblée par l'éboulis.
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var plafondDeLaCavite = -(c.Bande + 1) * Gabarits.HAUTEUR_DE_BANDE + c.Hauteur + c.DemiHauteur;
            Assert.That(tenue.Max(p => p.Y), Is.GreaterThan(plafondDeLaCavite + 4), "l'arche tenue est plus haute que la cavité");
            // Auteur, 2026-12-16 : l'arche affaissée garde un pied et un départ de voûte debout,
            // mais rompue — elle ne remonte pas jusqu'au sommet de l'arche tenue.
            Assert.That(affaissee.Max(p => p.Y), Is.LessThan(tenue.Max(p => p.Y) - 2), "la voûte affaissée est rompue, plus basse que l'arche tenue");
            var terre = RegistreDArt.DecorDe(NoueElargie.LIEU).Roche;
            Assert.That(affaissee.Count(p => terre.Contains(p.Couleur)), Is.GreaterThan(200), "l'éboulis comble le haut de la bouche");
            Assert.That(tenue.Count(p => RegistreDArt.DecorDe(NoueElargie.LIEU).Eau.Contains(p.Couleur) && p.Y > plafondDeLaCavite), Is.GreaterThan(10),
                "l'ouverture dégagée jusque sous l'arche");
        }
            [Test, Description("#74 : la construction du refuge s'éclaire — la Sève court le long de l'arche, en éclair")]
        public void La_seve_court_le_long_de_l_arche_a_la_realisation()
        {
            var bande = RegistreDArt.CAVITE_DU_REFUGE.Bande;
            var e = new EvenementDeJeu(GenreDEvenement.AmenagementRealise, Amenagements.REFUGE);
            var gerbe = Gerbes.De(e, 10.0, bande + 1, null);
            Assert.That(gerbe, Is.Not.Null);
            Assert.That(gerbe.Genre, Is.EqualTo(GenreDeGerbe.Refuge));
            Assert.That(gerbe.Origine, Is.EqualTo(NoueElargie.MesureDeLArcheTenue.Seuil));
            Assert.That(Gerbes.De(e, 10.0, bande, null), Is.Null, "pas sans le creux du refuge à l'écran");
            Assert.That(Gerbes.De(new EvenementDeJeu(GenreDEvenement.AmenagementRealise, "autre"), 10.0, bande + 1, null), Is.Null);
            Assert.That(Gerbes.Brille(GenreDeGerbe.Refuge, 0), Is.True, "de la lumière");
            // Elle monte : au début près des pieds, plus tard près du sommet ; puis elle s'éteint.
            var arche = NoueElargie.MesureDeLArcheTenue;
            double HauteurMoyenne(double t) => Gerbes.Points(gerbe, t).Average(p => p.Y - arche.Seuil.Y);
            Assert.That(HauteurMoyenne(10.6), Is.GreaterThan(HauteurMoyenne(10.05) + 8));
            Assert.That(Gerbes.Points(gerbe, 10.05).All(p => System.Math.Abs(p.X - arche.Seuil.X) <= arche.DemiLargeur + 2), Is.True, "le long de l'arche");
            Assert.That(Gerbes.Points(gerbe, 10.0 + Gerbes.DureeDe(GenreDeGerbe.Refuge)), Is.Empty, "un éclair, jamais en continu");
        }
}
}
