using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>Les quatre autres eaux (2026-12-29) : leurs conditions cachées, leur demande, leur service, leur récit.</summary>
    public class EauxTests
    {
        static readonly Reglage BOUCLE = Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true };

        static EtatJeu Avec(EtatJeu e, Func<BouclePermanente, BouclePermanente> f) => BoucleDesReliques.Avec(e, f(BoucleDesReliques.Acquis(e)));
        static EtatJeu Tenant(EtatJeu e, IEnumerable<string> reliques) => e with { Cycle = e.Cycle with { Reliques = reliques.ToList() } };
        static List<string> Du(string lieu, int n) => Reliques.DuLieu(lieu).Take(n).Select(r => r.Id).ToList();
        static IEnumerable<string> DesCinq(int n) => Assises.Toutes.Take(5).SelectMany(a => Du(a.Id, n));

        /// Une mare avancée. `avancees` : les eaux déjà rencontrées, et leur compte.
        static EtatJeu Partie(params (string Eau, int N)[] avancees)
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, BOUCLE);
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 60, DureeSecondes = 7200, Especes = Especes.Toutes.Where(x => x.Palier < 60).ToDictionary(x => x.Id, _ => new EtatEspece(true, 60)) },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = 60 },
            };
            return avancees.Length == 0 ? e : Avec(e, a => a with { Eaux = new EtatDesEaux(avancees.ToDictionary(x => x.Eau, x => x.N)) });
        }

        static EtatJeu Accueillant(string eau) => Partie((eau, Eaux.Demande(eau)));
        static EtatJeu ALHeure(EtatJeu e, double secondes) => e with { TempsJeuSecondes = secondes };
        static EtatJeu Rentrer(EtatJeu e) => Reducteur.Tick(Voyages.Partir(e, "epinoche", "gour"), 3600);

        static string Tribu(string lieu, int rang) => Especes.DeLAssise(lieu).ElementAt(rang).Id;

        /// Tout ce qui attire cette eau, et elle seule ; puis chaque condition retirée.
        static IEnumerable<(string Eau, EtatJeu Complet, EtatJeu[] Manques)> Attirants()
        {
            EtatJeu Fait(string lieu, string[] savoirs, IEnumerable<string> trouvees, int brisees = 0, bool eveil = false, IEnumerable<string> tenues = null)
            {
                var e = Avec(Partie(), a => a with
                {
                    LieuxVisites = lieu == null ? new string[0] : new[] { lieu }, Savoirs = savoirs,
                    Brisees = Reliques.Toutes.Take(brisees).Select(r => r.Id).ToList(),
                    Eveils = eveil ? new Dictionary<string, int> { ["relique-noue-1"] = 1 } : new Dictionary<string, int>(),
                });
                e = Tenant(e, tenues ?? new string[0]);
                return e with { Permanent = e.Permanent with { ReliquesTrouvees = trouvees.ToList() } };
            }
            string S(int stade, string lieu, int rang = 0) => $"savoir-stade-{stade}-{Tribu(lieu, rang)}";
            var aven = new[] { S(3, "aven"), S(4, "aven") };
            yield return (Eaux.ORAGE, Fait("aven", aven, Du("aven", 3)), new[] { Fait(null, aven, Du("aven", 3)), Fait("aven", aven.Take(1).ToArray(), Du("aven", 3)), Fait("aven", aven, Du("aven", 2)) });
            var fosse = new[] { S(3, "fosse"), S(3, "fosse", 1) };
            yield return (Eaux.PRISE, Fait("fosse", fosse, Du("fosse", 2), eveil: true), new[] { Fait(null, fosse, Du("fosse", 2), eveil: true), Fait("fosse", fosse.Take(1).ToArray(), Du("fosse", 2), eveil: true), Fait("fosse", fosse, Du("fosse", 1), eveil: true), Fait("fosse", fosse, Du("fosse", 2)) });
            var faille = new[] { S(3, "faille") };
            yield return (Eaux.ROUGE, Fait("faille", faille, new string[0], 8), new[] { Fait(null, faille, new string[0], 8), Fait("faille", new string[0], new string[0], 8), Fait("faille", faille, new string[0], 7) });
            var saumure = new[] { S(3, "saumure") };
            yield return (Eaux.CLOSE, Fait("saumure", saumure, new string[0], tenues: DesCinq(1)), new[] { Fait(null, saumure, new string[0], tenues: DesCinq(1)), Fait("saumure", new string[0], new string[0], tenues: DesCinq(1)), Fait("saumure", saumure, new string[0], tenues: DesCinq(1).Skip(1)) });
        }

        [Test]
        public void Une_expedition_les_ramene_quand_tout_est_reuni_et_pas_avant()
        {
            foreach (var (eau, complet, manques) in Attirants())
            {
                Assert.IsTrue(Eaux.Rencontree(Rentrer(complet), eau), eau);
                Assert.AreEqual(1, Eaux.Toutes.Count(x => Eaux.Rencontree(Rentrer(complet), x)), eau);
                Assert.IsFalse(Eaux.Rencontree(Reducteur.Tick(complet, 3600), eau), eau + " sans expédition");
                Assert.IsEmpty(PhrasesDesRepresentants.Lire(complet), "aucun indice avant lui");
                for (var i = 0; i < manques.Length; i++) Assert.IsFalse(Eaux.Rencontree(Rentrer(manques[i]), eau), eau + " manque " + i);
            }
        }

        [Test]
        public void Un_geste_refuse_rend_le_meme_etat()
        {
            var e = Tenant(Partie(), DesCinq(2));
            Assert.AreSame(e, Eaux.Promettre(e, "relique-noue-1"));
            Assert.AreSame(e, Eaux.Sacrifier(e, "relique-noue-1"));
            Assert.AreSame(e, Eaux.Montrer(e));
            Assert.AreSame(e, Eaux.Porter(e, "vairon"));
            Assert.AreSame(e, Eaux.Partie(e));
            var prise = Partie((Eaux.PRISE, 0));
            Assert.AreSame(prise, Eaux.Promettre(prise, "relique-noue-1"), "il ne la tient pas");
            var close = Tenant(Partie((Eaux.CLOSE, 0)), DesCinq(2).Skip(1));
            Assert.AreSame(close, Eaux.Montrer(close));
            var hors = Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, Constantes.REGLAGE_CANONIQUE);
            Assert.AreSame(hors, Eaux.Rencontrer(hors));
        }

        [Test]
        public void L_eau_d_orage_ne_compte_que_les_departs_sous_l_orage()
        {
            var e = Partie((Eaux.ORAGE, 0));
            var orage = Constantes.ENTRE_DEUX_ORAGES_SECONDES * 3;
            Assert.AreEqual(1, Eaux.Avancee(Voyages.Partir(ALHeure(e, orage + 599), "epinoche", "gour"), Eaux.ORAGE));
            Assert.AreEqual(0, Eaux.Avancee(Voyages.Partir(ALHeure(e, orage + 600), "epinoche", "gour"), Eaux.ORAGE));
            Assert.AreEqual(1200, Eaux.SecondesDeLOrage(ALHeure(e, orage + 600)), 1e-9);
            var quatre = ALHeure(Partie((Eaux.ORAGE, 4)), orage);
            var parti = Voyages.Partir(quatre, "epinoche", "gour");
            Assert.IsTrue(Eaux.Accueillie(parti, Eaux.ORAGE));
            // Le service : un savoir de plus, celui qui rentre compris.
            Assert.AreEqual(BoucleDesReliques.Acquis(Rentrer(Partie())).Savoir + 1, BoucleDesReliques.Acquis(Reducteur.Tick(parti, 3600)).Savoir);
        }

        [Test]
        public void L_eau_prise_compte_les_vies_ou_la_meme_relique_est_gardee()
        {
            var e = Eaux.Promettre(Tenant(Partie((Eaux.PRISE, 0)), new[] { "relique-noue-1", "relique-gour-1" }), "relique-noue-1");
            EtatJeu Vie(EtatJeu x, string garde, string glace = null) => Renaissance.Renaitre(x, new ChoixDansLOeuf(garde == null ? new string[0] : new[] { garde }, glace));
            var trois = e;
            for (var i = 1; i <= 3; i++) { trois = Vie(trois, "relique-noue-1"); Assert.AreEqual(i, Eaux.Avancee(trois, Eaux.PRISE)); }
            Assert.IsTrue(Eaux.Accueillie(trois, Eaux.PRISE));
            var rompue = Vie(Tenant(Vie(e, "relique-noue-1"), new[] { "relique-noue-1", "relique-gour-1" }), "relique-gour-1");
            Assert.AreEqual(0, Eaux.Avancee(rompue, Eaux.PRISE));
            Assert.IsNull(Eaux.Promise(rompue));
            var changee = Eaux.Promettre(Tenant(Vie(e, "relique-noue-1"), new[] { "relique-gour-1" }), "relique-gour-1");
            Assert.AreEqual(0, Eaux.Avancee(changee, Eaux.PRISE));
            // Dans la glace : ni tenue ni rompue, à l'aller comme au retour.
            var glacee = Avec(Vie(e, "relique-noue-1"), a => a with { Savoirs = RegistreDesSavoirs.Tous.Select(s => s.Id).ToList() });
            var dort = Vie(glacee, null, "relique-noue-1");
            Assert.AreEqual("relique-noue-1", BoucleDesReliques.Acquis(dort).DansLaGlace);
            Assert.AreEqual(1, Eaux.Avancee(dort, Eaux.PRISE));
            var revient = Vie(dort, null);
            Assert.IsTrue(BoucleDesReliques.Tient(revient, "relique-noue-1"));
            Assert.AreEqual("relique-noue-1", Eaux.Promise(revient));
        }

        [Test]
        public void L_eau_prise_porte_une_tribu_par_vie_et_le_detail_le_dit()
        {
            var e = Accueillant(Eaux.PRISE);
            var t = Especes.ParId("vairon");
            var porte = Eaux.Porter(e, "vairon");
            Assert.AreEqual(Constantes.FORCE_DE_L_EAU_PRISE, Economie.ProductionDeLEspece(porte, t).Div(Economie.ProductionDeLEspece(e, t)).ToNumber(), 1e-9);
            Assert.AreSame(porte, Eaux.Porter(porte, "loche"), "une fois par vie");
            var produit = Economie.DetailDeCaptation(porte, t).Aggregate(new Decimal(1), (p, l) => p.Mul(l.Valeur));
            Assert.AreEqual(1, produit.Div(Economie.ProductionDeLEspece(porte, t)).ToNumber(), 1e-9);
            var relu = Persistance.Deserialiser(Persistance.Serialiser(porte), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE));
            Assert.AreEqual("vairon", Eaux.TribuPorteeParLaPrise(relu));
            Assert.IsNull(Eaux.TribuPorteeParLaPrise(Renaissance.Renaitre(porte)));
        }

        [Test]
        public void L_eau_rouge_prend_la_relique_sans_rien_rendre_et_rompt_la_promesse()
        {
            var e = Eaux.Promettre(Tenant(Partie((Eaux.ROUGE, 4), (Eaux.PRISE, 0)), new[] { "relique-noue-1", "relique-gour-1" }), "relique-noue-1");
            var avant = Oeuf.FragmentsDe(e, "relique-gour-1");
            var apres = Eaux.Sacrifier(e, "relique-noue-1");
            Assert.IsFalse(BoucleDesReliques.Tient(apres, "relique-noue-1"));
            Assert.AreEqual(BoucleDesReliques.Acquis(e).Fragments, BoucleDesReliques.Acquis(apres).Fragments);
            Assert.IsNull(Eaux.Promise(apres));
            Assert.IsTrue(Eaux.Accueillie(apres, Eaux.ROUGE));
            Assert.AreEqual(Math.Ceiling(avant * 1.5), Oeuf.FragmentsDe(apres, "relique-gour-1"));
        }

        [Test]
        public void L_eau_close_demande_deux_reliques_de_chaque_lieu_et_les_laisse()
        {
            var e = Tenant(Partie((Eaux.CLOSE, 0)), DesCinq(2));
            var montre = Eaux.Montrer(e);
            Assert.IsTrue(Eaux.Accueillie(montre, Eaux.CLOSE));
            Assert.AreEqual(e.Cycle.Reliques, montre.Cycle.Reliques);
            Assert.AreEqual(Oeuf.ReliquesGardables(e) + 1, Oeuf.ReliquesGardables(montre));
        }

        [Test]
        public void Chaque_peuple_accueilli_augmente_le_Souffle()
        {
            EtatJeu Riche(EtatJeu e) => e with { Cycle = e.Cycle with { ProductionPicParSeconde = new Decimal(1e30) } };
            var sans = Renaissance.GainDeSoufflePrevu(Riche(Partie()));
            Assert.AreEqual(1.25, Renaissance.GainDeSoufflePrevu(Riche(Accueillant(Eaux.CLOSE))).Div(sans).ToNumber(), 1e-6);
            Assert.AreEqual(1.5, Renaissance.GainDeSoufflePrevu(Riche(Partie((Eaux.CLOSE, 1), (Eaux.ORAGE, 5)))).Div(sans).ToNumber(), 1e-6);
        }

        static EtatJeu LesCinq() => Avec(Partie(Eaux.DeGestes.Select(x => (x, Eaux.Demande(x))).ToArray()),
            a => a with { EauBasse = new EtatRepresentant(Constantes.DON_A_L_EAU_BASSE_SECONDES, 0) });

        [Test, Description("une rencontre et un geste par eau ; ce qu'elles ont en commun, à la pierre et avec les cinq seulement")]
        public void Le_recit_suit_les_cinq_eaux()
        {
            bool Ouvert(EtatJeu e, string id) => Recit.EstOuvert(Recit.Verifier(e), "chapitre-" + id);
            Assert.IsTrue(Ouvert(Partie((Eaux.PRISE, 1)), "une-eau-immobile"));
            Assert.IsFalse(Ouvert(Partie((Eaux.PRISE, 1)), "tenir-parole"));
            Assert.IsTrue(Ouvert(Partie((Eaux.PRISE, 3)), "tenir-parole"));
            EtatJeu Fond(EtatJeu e, int offrandes) => e with { Permanent = e.Permanent with { ProfondeurMaxAtteinte = Constantes.NOMBRE_DE_PALIERS, Offrandes = offrandes } };
            Assert.IsFalse(Ouvert(LesCinq(), "cinq-eaux"), "pas avant la pierre");
            Assert.IsTrue(Ouvert(Fond(LesCinq(), 0), "cinq-eaux"));
            Assert.IsFalse(Ouvert(Fond(LesCinq(), 0), "cinq-gestes"));
            Assert.IsTrue(Ouvert(Fond(LesCinq(), 1), "cinq-gestes"));
            Assert.IsFalse(Ouvert(Fond(Accueillant(Eaux.ORAGE), 8), "cinq-eaux"), "sans les cinq");
            Assert.IsTrue(Ouvert(Fond(Accueillant(Eaux.ORAGE), 8), "franchir"), "et la fin s'ouvre quand même");
            foreach (var c in Chapitres.Tous.Where(c => c.Declencheur.Quoi == QuoiDeclencheur.EauRencontree || c.Declencheur.Quoi == QuoiDeclencheur.EauAccueillie))
                Assert.That(Textes.DuChapitre(c.Id).Texte, Does.Not.Match("pierre|source|marraine|esprit|continent"), c.Id);
        }

        [Test]
        public void Tout_passe_la_sauvegarde_et_la_renaissance()
        {
            var e = Eaux.Promettre(Tenant(Partie((Eaux.ORAGE, 2), (Eaux.PRISE, 0), (Eaux.ROUGE, 0)), new[] { "relique-noue-1" }), "relique-noue-1");
            var relu = Persistance.Deserialiser(Persistance.Serialiser(e), Reducteur.EtatInitial(1, Constantes.NOMBRE_DE_PALIERS, BOUCLE));
            foreach (var x in new[] { relu, Renaissance.Renaitre(e) })
            {
                Assert.AreEqual(2, Eaux.Avancee(x, Eaux.ORAGE));
                Assert.IsTrue(Eaux.Attend(x, Eaux.ROUGE), "rencontrée, même à zéro");
                Assert.IsFalse(Eaux.Rencontree(x, Eaux.CLOSE));
            }
            Assert.AreEqual("relique-noue-1", Eaux.Promise(relu));
        }

        [Test]
        public void Les_cinq_peuples_prennent_une_tache_et_leurs_cartes_se_lisent()
        {
            var e = LesCinq();
            Assert.AreEqual(5, Royaume.Peuples(e).Count(Eaux.Toutes.Contains));
            Assert.AreEqual(5, PhrasesDesRepresentants.Lire(e).Count);
            // Celui qui attend passe devant.
            var melange = Partie((Eaux.ORAGE, 5), (Eaux.ROUGE, 0));
            Assert.AreEqual(Eaux.ROUGE, PhrasesDesRepresentants.Lire(melange).First().Eau);
            var rouge = PhrasesDesRepresentants.Lire(Tenant(melange, new[] { "relique-noue-1" })).First();
            Assert.IsNotNull(rouge.Choix.Single().Confirmation, "un don sans retour se confirme");
        }
    }
}
