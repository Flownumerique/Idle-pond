using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le premier refuge permanent dans le noyau (2026-12-09, spec du premier refuge permanent,
    /// 7.2 ; décisions D1 à D14) : le registre, la découverte à l'ouverture d'« Un endroit »,
    /// Aménager payé une seule fois, la renaissance qui réveille au refuge, la sauvegarde
    /// optionnelle, la mise en scène consignée, le chapitre de la réalisation — et, sans refuge
    /// réalisé, rien qui change.
    /// </summary>
    public class RefugeTests
    {
        static Amenagement Refuge => Amenagements.ParId(Amenagements.REFUGE);

        static EtatJeu Depart() => Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);

        /// Une vie à `profondeur` creux ouverts, la plus basse jamais atteinte aussi, après
        /// `renaissances` vies, et un pas pour que le récit et les aménagements se lisent.
        static EtatJeu Vie(int profondeur, int renaissances = 4)
        {
            var e = Depart();
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = profondeur },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = profondeur, NombreDeRenaissances = renaissances },
            };
            return Reducteur.Tick(e, 0.1);
        }

        /// La proposition connue, la Noue rouverte dans cette vie, et `mana` en poche (par défaut,
        /// deux fois le prix). Aucun pas ensuite : la contenance ne rabote rien.
        static EtatJeu Propose(Decimal? mana = null, int profondeur = 38)
        {
            var e = Vie(Constantes.CREUX_D_ANCRAGE_DU_REFUGE + 1);
            if (profondeur != e.Cycle.PaliersOuverts) e = e with { Cycle = e.Cycle with { PaliersOuverts = profondeur } };
            return e with { Cycle = e.Cycle with { ManaCourant = mana ?? Refuges.Prix(Refuge).Mul(2) } };
        }

        static EtatJeu Realise() => Reducteur.Amenager(Propose(), Amenagements.REFUGE);

        /// Une fin de vie bien remplie : des tribus montées, un bonus de lieu, une expédition en
        /// route, des creux demandés — tout ce que la renaissance doit oublier.
        static EtatJeu FinDeVie(EtatJeu e)
        {
            var tribu = Especes.Toutes[0].Id;
            var bonus = RegistreDesBonus.Tous[0].Id;
            return e with
            {
                Cycle = e.Cycle with
                {
                    Especes = new Dictionary<string, EtatEspece> { [tribu] = new EtatEspece(true, 40) },
                    Bonus = new Dictionary<string, int> { [bonus] = 1 },
                    NiveauDuHeros = e.Cycle.NiveauDuHeros + 3,
                    CreuxDemandes = 1,
                    Expedition = new EtatExpedition(tribu, "noue", 600, new Decimal(1000)),
                    ProductionPicParSeconde = new Decimal(1e9),
                    DureeSecondes = 3600,
                    AcquisDeSejour = 0.5,
                },
            };
        }

        static string Ecrit(EtatJeu e) => Persistance.Serialiser(e).Contenu.ToString(Newtonsoft.Json.Formatting.None);

        /* ─── Le registre ──────────────────────────────────────────────────────────── */

        [Test, Description("le registre : un seul refuge, au dernier creux de la Noue, qui tient six creux")]
        public void Le_registre_place_le_refuge_au_dernier_creux_de_la_noue()
        {
            Assert.That(Amenagements.Tous.Select(a => a.Id), Is.Unique);
            Assert.That(Amenagements.Tous.Count, Is.EqualTo(1), "une seule exception dans cette tranche");
            var noue = Assises.ParId("noue");
            Assert.That(Refuge.Id, Is.EqualTo("refuge-sous-les-racines"), "l'identifiant entre dans les saves");
            Assert.That(Refuge.Acte, Is.EqualTo(4));
            Assert.That(Refuge.Lieu, Is.EqualTo("noue"));
            Assert.That(Refuge.Creux, Is.EqualTo(noue.IndexPremierPalier + noue.NombreDePaliers - 1), "le dernier creux de la Noue");
            Assert.That(Assises.DuPalier(Refuge.Creux).Id, Is.EqualTo(Refuge.Lieu));
            Assert.That(Refuge.CreuxTenus, Is.EqualTo(Refuge.Creux + 1));
            Assert.That(Refuge.CreuxTenus, Is.EqualTo(6));
            Assert.That(Refuge.Prix.Monnaie, Is.EqualTo(MonnaieDAmenagement.Mana));
        }

        [Test, Description("D2 : la découverte suit le chapitre « Un endroit », un seuil qui ne redescend pas ; aucun succès ne l'emploie")]
        public void La_decouverte_suit_le_chapitre_un_endroit()
        {
            Assert.That(Refuge.Decouverte.Quoi, Is.EqualTo(QuoiDeclencheur.Chapitre));
            Assert.That(Refuge.Decouverte.Espece, Is.EqualTo("chapitre-un-endroit"));
            Assert.That(Chapitres.ParId(Refuge.Decouverte.Espece), Is.Not.Null);
            Assert.That(Chapitres.ParId(Refuge.Decouverte.Espece).Acte, Is.EqualTo(4));
            foreach (var succes in RegistreDesSucces.Tous)
                Assert.That(succes.Declencheur.Quoi, Is.Not.EqualTo(QuoiDeclencheur.Chapitre).And.Not.EqualTo(QuoiDeclencheur.AmenagementsRealises), succes.Id);
        }

        [Test, Description("D3 : le prix provisoire, et rien ne le baisse — ni technique, ni succès, ni bonus")]
        public void Le_prix_est_fixe()
        {
            Assert.That(Refuges.Prix(Refuge), Is.EqualTo(Economie.CoutBaseDuPalier(Constantes.CREUX_D_ANCRAGE_DU_REFUGE).Mul(Constantes.FACTEUR_DE_PRIX_DU_REFUGE)));
            var avant = Propose();
            var savant = avant with
            {
                Permanent = avant.Permanent with { NoeudsTechnique = NoeudsTechnique.Tous.Select(n => n.Id).ToArray() },
                Cycle = avant.Cycle with { Bonus = RegistreDesBonus.Tous.ToDictionary(b => b.Id, b => b.RangMax) },
            };
            var apres = Reducteur.Amenager(savant, Amenagements.REFUGE);
            Assert.That(apres, Is.Not.SameAs(savant));
            Assert.That(apres.Cycle.ManaCourant, Is.EqualTo(savant.Cycle.ManaCourant.Sub(Refuges.Prix(Refuge))), "le même prix, tous leviers achetés");
        }

        /* ─── La découverte ────────────────────────────────────────────────────────── */

        [Test, Description("rien avant « Un endroit » : aucune proposition, aucun indice")]
        public void Rien_avant_le_chapitre()
        {
            var e = Vie(Constantes.CREUX_D_ANCRAGE_DU_REFUGE - 1);
            Assert.That(Recit.EstOuvert(e, "chapitre-un-endroit"), Is.False);
            Assert.That(e.Permanent.Amenagements, Is.Empty);
            Assert.That(Refuges.Verifier(e), Is.SameAs(e), "rien de neuf : le même état");
        }

        [Test, Description("la proposition devient connue dans le pas même où « Un endroit » s'ouvre, datée de la vie")]
        public void La_proposition_vient_avec_le_chapitre()
        {
            var e = Vie(37, renaissances: 5);
            Assert.That(Recit.EstOuvert(e, "chapitre-un-endroit"), Is.True);
            Assert.That(Refuges.EstDecouvert(e, Amenagements.REFUGE), Is.True);
            Assert.That(e.Permanent.Amenagements[Amenagements.REFUGE], Is.EqualTo(new EntreeDAmenagement(5, null)));
            Assert.That(Refuges.EstRealise(e, Amenagements.REFUGE), Is.False, "jamais de réalisation implicite");
            Assert.That(Refuges.Verifier(e), Is.SameAs(e), "déjà connue : le même état");
            var plusTard = Reducteur.Tick(e, 3600);
            Assert.That(Refuges.EstRealise(plusTard, Amenagements.REFUGE), Is.False, "le temps ne réalise rien");
        }

        [Test, Description("la découverte ne dépend pas du pas : un pas de 8 h ou 480 pas de 60 s")]
        public void La_decouverte_ne_depend_pas_du_pas()
        {
            var e = Depart();
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 37 },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = 37, NombreDeRenaissances = 3 },
            };
            var dUnCoup = Reducteur.Tick(e, 8 * 3600);
            var parPas = e;
            for (var i = 0; i < 480; i++) parPas = Reducteur.Tick(parPas, 60);
            Assert.That(parPas.Permanent.Amenagements, Is.EqualTo(dUnCoup.Permanent.Amenagements));
            Assert.That(dUnCoup.Permanent.Amenagements.Keys, Is.EqualTo(new[] { Amenagements.REFUGE }));
        }

        /* ─── Aménager ─────────────────────────────────────────────────────────────── */

        [Test, Description("Aménager refuse, la même référence : inconnu, non découvert, site fermé, prix non payable")]
        public void Amenager_refuse_sans_rien_changer()
        {
            var e = Propose();
            Assert.That(Reducteur.Amenager(e, "rien-de-tel"), Is.SameAs(e), "inconnu");
            Assert.That(Reducteur.Amenager(e, null), Is.SameAs(e), "null");

            var avantLeChapitre = Vie(20) with { Cycle = e.Cycle };
            Assert.That(avantLeChapitre.Permanent.Amenagements, Is.Empty);
            Assert.That(Reducteur.Amenager(avantLeChapitre, Amenagements.REFUGE), Is.SameAs(avantLeChapitre), "non découvert");

            var siteFerme = Propose(profondeur: Refuge.Creux);
            Assert.That(Refuges.SiteOuvert(siteFerme, Refuge), Is.False);
            Assert.That(Reducteur.Amenager(siteFerme, Amenagements.REFUGE), Is.SameAs(siteFerme), "la Noue n'est pas rouverte jusqu'à l'arche");

            var pauvre = Propose(Refuges.Prix(Refuge).Mul(0.999));
            Assert.That(Reducteur.Amenager(pauvre, Amenagements.REFUGE), Is.SameAs(pauvre), "prix non payable");
        }

        [Test, Description("Aménager débite le prix exact, une seule fois, dans une seule transition ; rien d'autre ne bouge")]
        public void Amenager_debite_une_seule_fois()
        {
            var e = Propose();
            var fait = Reducteur.Amenager(e, Amenagements.REFUGE);
            Assert.That(fait, Is.Not.SameAs(e));
            Assert.That(fait.Cycle.ManaCourant, Is.EqualTo(e.Cycle.ManaCourant.Sub(Refuges.Prix(Refuge))));
            Assert.That(fait.Permanent.Amenagements[Amenagements.REFUGE],
                Is.EqualTo(new EntreeDAmenagement(e.Permanent.Amenagements[Amenagements.REFUGE].DecouvertAuCycle, e.Permanent.NombreDeRenaissances)));
            Assert.That(fait.Permanent.Souffle, Is.EqualTo(e.Permanent.Souffle), "le Souffle intact (D10)");
            Assert.That(fait.Permanent.CompteursTechnique, Is.SameAs(e.Permanent.CompteursTechnique), "aucun compteur de technique");
            Assert.That(fait.Permanent.NoeudsTechnique, Is.SameAs(e.Permanent.NoeudsTechnique));
            Assert.That(Economie.ProductionTotaleParSeconde(fait), Is.EqualTo(Economie.ProductionTotaleParSeconde(e)), "aucun effet de production");
            Assert.That(fait.Cycle.PaliersOuverts, Is.EqualTo(e.Cycle.PaliersOuverts));
            // Seuls le mana et la table changent.
            var remis = fait with
            {
                Cycle = fait.Cycle with { ManaCourant = e.Cycle.ManaCourant },
                Permanent = fait.Permanent with { Amenagements = e.Permanent.Amenagements },
            };
            Assert.That(remis, Is.EqualTo(e));

            Assert.That(Reducteur.Amenager(fait, Amenagements.REFUGE), Is.SameAs(fait), "déjà réalisé : rien n'est payé deux fois");
            var rafale = e;
            for (var i = 0; i < 5; i++) rafale = Reducteur.Amenager(rafale, Amenagements.REFUGE);
            Assert.That(rafale.Cycle.ManaCourant, Is.EqualTo(fait.Cycle.ManaCourant), "cinq appuis, un seul débit");
        }

        [Test, Description("D8 : « L'arche tient » s'ouvre au pas qui suit la réalisation, une fois, à sa place dans l'acte IV")]
        public void Le_chapitre_de_la_realisation()
        {
            var chapitre = Chapitres.ParId(Chapitres.L_ARCHE_TIENT);
            Assert.That(chapitre, Is.Not.Null);
            Assert.That(chapitre.Acte, Is.EqualTo(4));
            Assert.That(chapitre.Declencheur.Quoi, Is.EqualTo(QuoiDeclencheur.AmenagementsRealises));
            var ids = Chapitres.Tous.Select(c => c.Id).ToList();
            Assert.That(ids.IndexOf(Chapitres.L_ARCHE_TIENT), Is.EqualTo(ids.IndexOf("chapitre-un-endroit") + 1), "après « Un endroit »");

            var propose = Propose();
            Assert.That(Recit.EstOuvert(Reducteur.Tick(propose, 1), Chapitres.L_ARCHE_TIENT), Is.False, "pas avant la réalisation");
            var fait = Realise();
            Assert.That(Recit.EstOuvert(fait, Chapitres.L_ARCHE_TIENT), Is.False, "le geste ne lit pas le récit");
            var apres = Reducteur.Tick(fait, 0.1);
            Assert.That(Recit.EstOuvert(apres, Chapitres.L_ARCHE_TIENT), Is.True, "au pas suivant");
            Assert.That(apres.Permanent.Chapitres[Chapitres.L_ARCHE_TIENT].ObtenuAuCycle, Is.EqualTo(fait.Permanent.NombreDeRenaissances));
            var ouverts = apres.Permanent.Chapitres.Keys.ToList();
            Assert.That(ouverts, Is.EqualTo(Chapitres.Tous.Select(c => c.Id).Where(ouverts.Contains).ToList()), "dans l'ordre du registre");
            var encore = Reducteur.Tick(apres, 0.1);
            Assert.That(encore.Permanent.Chapitres, Is.SameAs(apres.Permanent.Chapitres), "une seule fois");
        }

        /* ─── La renaissance ───────────────────────────────────────────────────────── */

        [Test, Description("sans refuge réalisé, la renaissance est celle d'avant : un creux ouvert, rien d'écrit en plus")]
        public void Sans_refuge_la_renaissance_ne_change_pas()
        {
            var vierge = FinDeVie(Vie(12));
            var rene = Renaissance.Renaitre(vierge);
            Assert.That(rene.Cycle.PaliersOuverts, Is.EqualTo(Constantes.PALIERS_OUVERTS_AU_DEPART));
            Assert.That(Refuges.PointDeReveil(vierge), Is.EqualTo(Constantes.PALIERS_OUVERTS_AU_DEPART));
            var texte = Ecrit(rene);
            Assert.That(texte, Does.Not.Contain("amenagements").And.Not.Contain("scenesJouees"), "les clés optionnelles ne s'écrivent pas vides");

            // Seulement proposé, le refuge ne change rien non plus : la même renaissance, octet pour
            // octet, que la partie qui ne l'a jamais vu — à sa table près.
            var propose = FinDeVie(Propose());
            var jamaisVu = propose with { Permanent = propose.Permanent with { Amenagements = new Dictionary<string, EntreeDAmenagement>() } };
            var renePropose = Renaissance.Renaitre(propose);
            Assert.That(renePropose.Cycle.PaliersOuverts, Is.EqualTo(Constantes.PALIERS_OUVERTS_AU_DEPART));
            var sansTable = Persistance.Serialiser(renePropose).Contenu;
            ((JObject)sansTable["permanent"]).Remove("amenagements");
            Assert.That(sansTable.ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo(Ecrit(Renaissance.Renaitre(jamaisVu))));
        }

        [Test, Description("D4, D5 : avec le refuge, réveil au refuge ; tribus, crans, bonus, expédition oubliés ; Souffle, densité, contenance, marques comme sans refuge")]
        public void Avec_refuge_la_renaissance_reveille_au_refuge()
        {
            var fait = FinDeVie(Realise());
            var sans = fait with { Permanent = fait.Permanent with { Amenagements = new Dictionary<string, EntreeDAmenagement>() } };
            var avec = Renaissance.Renaitre(fait);
            var temoin = Renaissance.Renaitre(sans);

            Assert.That(avec.Cycle.PaliersOuverts, Is.EqualTo(6), "la Noue entière ; plus bas, tout se referme");
            Assert.That(avec.Cycle.Especes, Is.Empty, "les tribus sont à reconvaincre");
            Assert.That(avec.Cycle.Bonus, Is.Empty, "les bonus de lieu et techniques payés en mana se perdent");
            Assert.That(avec.Cycle.NiveauDuHeros, Is.EqualTo(Constantes.NIVEAU_DU_HEROS_AU_DEPART));
            Assert.That(avec.Cycle.ManaCourant, Is.EqualTo(new Decimal(Constantes.MANA_A_LA_SORTIE_DE_L_OEUF)), "l'expédition ne verse rien, rien n'est débité");
            Assert.That(avec.Cycle.Expedition, Is.Null);
            Assert.That(avec.Cycle.CreuxDemandes, Is.EqualTo(0));
            Assert.That(avec.Cycle.DureeSecondes, Is.EqualTo(0));
            Assert.That(avec.Permanent.Amenagements, Is.EqualTo(fait.Permanent.Amenagements), "le refuge reste, jamais débité de nouveau");

            Assert.That(avec.Permanent.Souffle, Is.EqualTo(temoin.Permanent.Souffle));
            Assert.That(avec.Permanent.Densites, Is.EqualTo(temoin.Permanent.Densites));
            Assert.That(avec.Permanent.ContenanceMana, Is.EqualTo(temoin.Permanent.ContenanceMana));
            Assert.That(avec.Permanent.Couches, Is.EqualTo(temoin.Permanent.Couches));
            Assert.That(avec.Permanent.ProfondeurMaxAtteinte, Is.EqualTo(temoin.Permanent.ProfondeurMaxAtteinte));
            Assert.That(avec.Permanent.NombreDeRenaissances, Is.EqualTo(temoin.Permanent.NombreDeRenaissances));
            Assert.That(avec.Telemetrie.Cycles.Count, Is.EqualTo(temoin.Telemetrie.Cycles.Count));

            // Une seule ligne diffère : les creux ouverts (et la table du refuge, qui reste). Le débit
            // de départ (Souffle de la vie, 2026-12-21) les suit : c'est la production au réveil.
            Assert.That(avec.Cycle.ProductionDeDepartParSeconde, Is.EqualTo(Economie.ProductionTotaleParSeconde(avec)));
            var ramene = avec with
            {
                Cycle = avec.Cycle with { PaliersOuverts = temoin.Cycle.PaliersOuverts, ProductionDeDepartParSeconde = temoin.Cycle.ProductionDeDepartParSeconde },
                Permanent = avec.Permanent with { Amenagements = temoin.Permanent.Amenagements },
            };
            Assert.That(Ecrit(ramene), Is.EqualTo(Ecrit(temoin)), "rien d'autre ne change");
        }

        [Test, Description("deuxième renaissance : toujours six creux, la table intacte, aucun débit")]
        public void Deuxieme_renaissance()
        {
            var une = Renaissance.Renaitre(FinDeVie(Realise()));
            var deux = Renaissance.Renaitre(FinDeVie(une));
            Assert.That(deux.Cycle.PaliersOuverts, Is.EqualTo(6));
            Assert.That(deux.Permanent.Amenagements, Is.EqualTo(une.Permanent.Amenagements));
            Assert.That(deux.Cycle.ManaCourant, Is.EqualTo(new Decimal(Constantes.MANA_A_LA_SORTIE_DE_L_OEUF)));
            Assert.That(Reducteur.Amenager(deux with { Cycle = deux.Cycle with { ManaCourant = Refuges.Prix(Refuge).Mul(3) } }, Amenagements.REFUGE).Cycle.ManaCourant,
                Is.EqualTo(Refuges.Prix(Refuge).Mul(3)), "réalisé pour toujours");
        }

        [Test, Description("D5 : une vie moins profonde que le refuge se réveille quand même au refuge")]
        public void Vie_moins_profonde_que_le_refuge()
        {
            var fait = Realise();
            var courte = fait with { Cycle = fait.Cycle with { PaliersOuverts = 3 } };
            Assert.That(Renaissance.Renaitre(courte).Cycle.PaliersOuverts, Is.EqualTo(6));
        }

        [Test, Description("le point de réveil est borné par le contenu livré")]
        public void Le_point_de_reveil_est_borne()
        {
            var fait = Realise();
            Assert.That(Refuges.PointDeReveil(fait), Is.EqualTo(6));
            var borne = fait with { LimiteDeContenu = 4 };
            Assert.That(Refuges.PointDeReveil(borne), Is.EqualTo(4));
            Assert.That(Renaissance.Renaitre(borne).Cycle.PaliersOuverts, Is.EqualTo(4));
        }

        /* ─── La mise en scène (D7) ────────────────────────────────────────────────── */

        [Test, Description("D7 : consigner une scène est idempotent ; un id inconnu est refusé ; aucun effet économique")]
        public void Consigner_une_scene_est_idempotent()
        {
            var e = Realise();
            Assert.That(Reducteur.ConsignerUneScene(e, "inconnue"), Is.SameAs(e));
            Assert.That(Reducteur.ConsignerUneScene(e, null), Is.SameAs(e));
            var une = Reducteur.ConsignerUneScene(e, MisesEnScene.PREMIER_RETOUR_A_LA_NOUE);
            Assert.That(une.Permanent.ScenesJouees, Is.EqualTo(new[] { MisesEnScene.PREMIER_RETOUR_A_LA_NOUE }));
            Assert.That(Reducteur.ConsignerUneScene(une, MisesEnScene.PREMIER_RETOUR_A_LA_NOUE), Is.SameAs(une), "déjà consignée");
            Assert.That(une with { Permanent = une.Permanent with { ScenesJouees = e.Permanent.ScenesJouees } }, Is.EqualTo(e), "rien d'autre ne bouge");
            Assert.That(Renaissance.Renaitre(une).Permanent.ScenesJouees, Is.EqualTo(une.Permanent.ScenesJouees), "la renaissance la garde");
        }

        /* ─── La sauvegarde (D12) ──────────────────────────────────────────────────── */

        [Test, Description("D12 : les aménagements et les scènes font l'aller-retour ; VERSION_SAVE reste 2")]
        public void Aller_retour_de_la_save()
        {
            var propose = Propose();
            var relu = Persistance.Deserialiser(Persistance.Serialiser(propose), Depart());
            Assert.That(relu.Permanent.Amenagements, Is.EqualTo(propose.Permanent.Amenagements));
            var json = (JObject)Persistance.Serialiser(propose).Contenu["permanent"]["amenagements"][Amenagements.REFUGE];
            Assert.That(json["realiseAuCycle"], Is.Null, "absent tant que la proposition est ouverte");

            var joue = Reducteur.ConsignerUneScene(Renaissance.Renaitre(Realise()), MisesEnScene.PREMIER_RETOUR_A_LA_NOUE);
            var save = Persistance.Serialiser(joue);
            Assert.That(save.VersionSave, Is.EqualTo(3));
            Assert.That(Constantes.VERSION_SAVE, Is.EqualTo(3));
            var relue = Persistance.Deserialiser(save, Depart());
            Assert.That(relue.Permanent.Amenagements, Is.EqualTo(joue.Permanent.Amenagements));
            Assert.That(relue.Permanent.ScenesJouees, Is.EqualTo(joue.Permanent.ScenesJouees));
            Assert.That(Ecrit(relue), Is.EqualTo(Ecrit(joue)), "aller-retour exact");
        }

        [Test, Description("une save d'avant le refuge se lit sans migration, tables vides ; le premier pas découvre ce qu'elle a mérité")]
        public void Une_save_d_avant_se_lit_vide_puis_decouvre()
        {
            var propose = Propose();
            var save = Persistance.Serialiser(propose);
            var permanent = (JObject)save.Contenu["permanent"];
            permanent.Remove("amenagements");
            permanent.Remove("scenesJouees");
            var lue = Persistance.Deserialiser(save, Depart());
            Assert.That(lue.Permanent.Amenagements, Is.Empty);
            Assert.That(lue.Permanent.ScenesJouees, Is.Empty);
            Assert.That(Recit.EstOuvert(lue, "chapitre-un-endroit"), Is.True);
            var premierPas = Reducteur.Tick(lue, 0.1);
            Assert.That(Refuges.EstDecouvert(premierPas, Amenagements.REFUGE), Is.True, "la proposition se voit dès le chargement");
            Assert.That(Refuges.EstRealise(premierPas, Amenagements.REFUGE), Is.False, "rien n'est réalisé par migration");

            // Une save d'avant le refuge, et sans chapitre : rien du tout.
            var ancienne = Persistance.Serialiser(Vie(12));
            Assert.That(Persistance.Deserialiser(ancienne, Depart()).Permanent.Amenagements, Is.Empty);
        }

        [Test, Description("lecture défensive : id inconnu ignoré, réalisé sans découverte normalisé, dates illisibles ignorées, scènes sans doublon")]
        public void La_lecture_est_defensive()
        {
            var save = Persistance.Serialiser(Propose());
            var permanent = (JObject)save.Contenu["permanent"];
            permanent["amenagements"] = new JObject
            {
                ["halte-inconnue"] = new JObject { ["decouvertAuCycle"] = 1 },
                [Amenagements.REFUGE] = new JObject { ["realiseAuCycle"] = 3 },
            };
            permanent["scenesJouees"] = new JArray("inconnue", MisesEnScene.PREMIER_RETOUR_A_LA_NOUE, MisesEnScene.PREMIER_RETOUR_A_LA_NOUE, 7);
            var lue = Persistance.Deserialiser(save, Depart());
            Assert.That(lue.Permanent.Amenagements.Keys, Is.EqualTo(new[] { Amenagements.REFUGE }));
            Assert.That(lue.Permanent.Amenagements[Amenagements.REFUGE], Is.EqualTo(new EntreeDAmenagement(3, 3)));
            Assert.That(lue.Permanent.ScenesJouees, Is.EqualTo(new[] { MisesEnScene.PREMIER_RETOUR_A_LA_NOUE }));

            permanent["amenagements"] = new JObject
            {
                [Amenagements.REFUGE] = new JObject { ["decouvertAuCycle"] = 2, ["realiseAuCycle"] = -4 },
            };
            Assert.That(Persistance.Deserialiser(save, Depart()).Permanent.Amenagements[Amenagements.REFUGE],
                Is.EqualTo(new EntreeDAmenagement(2, null)), "une date négative n'est pas une réalisation");
            permanent["amenagements"] = new JObject
            {
                [Amenagements.REFUGE] = new JObject { ["decouvertAuCycle"] = 2, ["realiseAuCycle"] = "beaucoup" },
            };
            Assert.That(Persistance.Deserialiser(save, Depart()).Permanent.Amenagements[Amenagements.REFUGE].RealiseAuCycle, Is.Null);
        }

        [Test, Description("l'export et l'import transportent le refuge et la scène, sans changement de format")]
        public void L_export_transporte_le_refuge()
        {
            var joue = Reducteur.ConsignerUneScene(Renaissance.Renaitre(Realise()), MisesEnScene.PREMIER_RETOUR_A_LA_NOUE);
            var code = Persistance.Exporter(joue, 42);
            var import = Persistance.Importer(code, new HorlogeFigee(42));
            Assert.That(import.Reussi, Is.True, import.Refus);
            Assert.That(import.Etat.Permanent.Amenagements, Is.EqualTo(joue.Permanent.Amenagements));
            Assert.That(import.Etat.Permanent.ScenesJouees, Is.EqualTo(joue.Permanent.ScenesJouees));
        }

        /* ─── La partie et le simulateur ───────────────────────────────────────────── */

        [Test, Description("la partie : un double appui ne paie qu'une fois ; découverte et réalisation s'annoncent une fois chacune")]
        public void La_partie_amenage_une_fois_et_l_annonce()
        {
            var partie = new Partie(new HorlogeFigee(1_790_000_000_000L), Vie(36));
            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { PaliersOuverts = 37 }, Permanent = partie.Etat.Permanent with { ProfondeurMaxAtteinte = 37 } });
            partie.Avancer(0.1);
            Assert.That(partie.AAnnoncer, Does.Contain(Partie.ANNONCE_DE_PROPOSITION + Amenagements.REFUGE));
            partie.Avancer(0.1);
            Assert.That(partie.AAnnoncer.Count(a => a == Partie.ANNONCE_DE_PROPOSITION + Amenagements.REFUGE), Is.EqualTo(1));

            var prix = Refuges.Prix(Refuge);
            partie.Remplacer(partie.Etat with { Cycle = partie.Etat.Cycle with { ManaCourant = prix.Mul(2) } });
            IReadOnlyList<EvenementDeJeu> recus = null;
            partie.EvenementsDeJeu += e => recus = e;
            partie.Amenager(Amenagements.REFUGE);
            partie.Amenager(Amenagements.REFUGE);
            Assert.That(partie.Etat.Cycle.ManaCourant, Is.EqualTo(prix.Mul(2).Sub(prix)), "deux appuis, un seul débit");
            Assert.That(Refuges.EstRealise(partie.Etat, Amenagements.REFUGE), Is.True);
            Assert.That(recus?.Select(e => e.Genre), Does.Contain(GenreDEvenement.AmenagementRealise));
            Assert.That(partie.AAnnoncer.Count(a => a == Partie.ANNONCE_D_AMENAGEMENT + Amenagements.REFUGE), Is.EqualTo(1));
            partie.Avancer(0.1);
            Assert.That(partie.AAnnoncer, Does.Contain(Partie.ANNONCE_DE_CHAPITRE + Chapitres.L_ARCHE_TIENT));

            partie.ConsignerUneScene(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE);
            partie.ConsignerUneScene(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE);
            Assert.That(partie.AAnnoncer.Count(a => a == Partie.ANNONCE_DE_SCENE + MisesEnScene.PREMIER_RETOUR_A_LA_NOUE), Is.EqualTo(1));
        }

        [Test, Description("D11 : la politique par défaut n'aménage jamais ; même avec le refuge proposé, le simulateur par défaut ne paie rien")]
        public void Le_simulateur_par_defaut_n_amenage_jamais()
        {
            Assert.That(POLITIQUE_PAR_DEFAUT.PartDuManaPourAmenager, Is.EqualTo(0));
            Assert.That(POLITIQUE_PAR_DEFAUT.EpargnerPourAmenager, Is.False);
            Assert.That(POLITIQUE_PAR_DEFAUT.FacteurDePrixDAmenagement, Is.Null);
            var propose = Propose();
            var joue = JouerUnePresence(propose, POLITIQUE_PAR_DEFAUT, 60);
            Assert.That(Refuges.EstRealise(joue, Amenagements.REFUGE), Is.False);
            var amenageur = JouerUnePresence(propose, POLITIQUE_PAR_DEFAUT with { PartDuManaPourAmenager = 1 }, 60);
            Assert.That(Refuges.EstRealise(amenageur, Amenagements.REFUGE), Is.True, "la mesure, elle, l'active à la demande");
        }
    }
}
