using System.Collections.Generic;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine.UIElements;
using static IdlePond.Simulateur.Simulateur;
using Decimal = IdlePond.Noyau.Decimal;
using Renaissance = IdlePond.Noyau.Renaissance;

namespace IdlePond.Tests
{
    /// <summary>
    /// Le passage des loches (#190, fiche N-4, Q1 et Q2 décidées le 2026-12-16) : le registre, la
    /// découverte relue sur l'état, l'ouverture payée une fois par vie et sans effet, la
    /// renaissance qui la referme et garde la découverte, la sauvegarde optionnelle, le prédicat
    /// d'Explorer, la fiche d'Explorer, et la parité du simulateur, qui ne l'ouvre jamais.
    /// Q4 rendue le 23 décembre (×1). Q3 : l'ouverture elle-même reste sans effet, mais elle propose
    /// « Galeries des loches », une amélioration de la Noue (chiffres [P], à valider).
    /// </summary>
    public class PassageDesLochesTests
    {
        const string ID = RegistreDesCavites.PASSAGE_DES_LOCHES;
        static Cavite Passage => RegistreDesCavites.ParId(ID);
        static Decimal Prix => Cavites.Prix(Passage);

        static EtatJeu Depart() => Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);

        /// Une vie à `creux` creux ouverts (la plus basse jamais atteinte aussi), les loches
        /// accueillies ou non, et `mana` en poche (par défaut, deux fois le prix).
        static EtatJeu Vie(int creux, bool loches = true, Decimal? mana = null)
        {
            var e = Depart();
            return e with
            {
                Cycle = e.Cycle with { PaliersOuverts = creux, ManaCourant = mana ?? Prix.Mul(2) },
                Permanent = e.Permanent with
                {
                    ProfondeurMaxAtteinte = System.Math.Max(creux, e.Permanent.ProfondeurMaxAtteinte),
                    TribusAccueillies = loches ? new[] { "vairon", "loche" } : new[] { "vairon" },
                    ContenanceMana = new Decimal(1e12),
                },
            };
        }

        static EtatJeu Ouvert() => Reducteur.OuvrirUneCavite(Vie(4), ID);

        static string Ecrit(EtatJeu e) => Persistance.Serialiser(e).Contenu.ToString(Newtonsoft.Json.Formatting.None);

        static bool Montre(VisualElement e) => e.style.display != DisplayStyle.None;

        /* ─── Le registre ──────────────────────────────────────────────────────────── */

        [Test, Description("le registre : une cavité, paroi droite, creux 3 de la Noue, connue par les loches ; prix [P] 1 × CoutBaseDuPalier(5)")]
        public void Le_registre_place_le_passage_au_creux_des_loches()
        {
            Assert.That(RegistreDesCavites.Toutes.Select(c => c.Id), Is.Unique);
            Assert.That(RegistreDesCavites.Toutes.Count, Is.EqualTo(1));
            Assert.That(Passage.Id, Is.EqualTo("noue-passage-des-loches"), "l'identifiant entre dans les saves");
            Assert.That(Passage.Lieu, Is.EqualTo("noue"));
            Assert.That(Passage.Creux, Is.EqualTo(3));
            Assert.That(Passage.Creux, Is.EqualTo(Especes.ParId("loche").Palier), "sous leurs terriers");
            Assert.That(Assises.DuPalier(Passage.Creux).Id, Is.EqualTo(Passage.Lieu));
            Assert.That(Passage.Cote, Is.EqualTo(CoteDeCavite.Droite));
            Assert.That(Passage.Tribu, Is.EqualTo("loche"));
            Assert.That(Prix, Is.EqualTo(Economie.CoutBaseDuPalier(5)));
            Assert.That(Prix.ToNumber(), Is.EqualTo(1990.65).Within(0.1));
            Assert.That(RegistreDesCavites.DuLieu("noue").Single(), Is.SameAs(Passage));
            Assert.That(RegistreDesCavites.DuLieu("gour"), Is.Empty);
        }

        /* ─── La découverte ────────────────────────────────────────────────────────── */

        [Test, Description("découverte : les loches accueillies ET le creux 3 ouvert ; ni l'un sans l'autre")]
        public void La_decouverte_se_relit_sur_l_etat()
        {
            Assert.That(Cavites.Lire(Depart(), ID), Is.EqualTo(EtatDeCavite.Inconnue), "partie neuve");
            Assert.That(Cavites.Lire(Vie(4, loches: false), ID), Is.EqualTo(EtatDeCavite.Inconnue), "creux 3 ouvert, loches jamais accueillies");
            Assert.That(Cavites.Lire(Vie(3), ID), Is.EqualTo(EtatDeCavite.Inconnue), "loches connues, creux 3 pas encore ouvert");
            Assert.That(Cavites.Lire(Vie(4), ID), Is.EqualTo(EtatDeCavite.Decouverte));
            Assert.That(Cavites.Lire(Vie(12), ID), Is.EqualTo(EtatDeCavite.Decouverte), "plus bas aussi");
            Assert.That(Cavites.Lire(Vie(4), "cavite-inconnue"), Is.EqualTo(EtatDeCavite.Inconnue));
        }

        [Test, Description("découverte en jeu : accueillir les loches au creux 3 la rend achetable, sans rien écrire de plus")]
        public void Accueillir_les_loches_decouvre_le_passage()
        {
            var e = Depart();
            e = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 4, ManaCourant = new Decimal(1e9) },
                Permanent = e.Permanent with { ContenanceMana = new Decimal(1e12) },
            };
            Assert.That(Cavites.Lire(e, ID), Is.EqualTo(EtatDeCavite.Inconnue));
            var accueillies = Reducteur.Debloquer(e, "loche");
            Assert.That(accueillies, Is.Not.SameAs(e), "la fixture : les loches sont accueillies");
            Assert.That(accueillies.Permanent.TribusAccueillies, Does.Contain("loche"));
            Assert.That(Cavites.Lire(accueillies, ID), Is.EqualTo(EtatDeCavite.Decouverte));
            Assert.That(accueillies.Cycle.CavitesOuvertes, Is.Empty, "découvrir n'ouvre rien");
        }

        /* ─── L'ouverture ──────────────────────────────────────────────────────────── */

        [Test, Description("ouvrir : refusé (la même référence) si non découverte, si le mana manque ; accepté sinon, le prix exact débité")]
        public void Ouvrir_refuse_puis_accepte()
        {
            var inconnue = Vie(3);
            Assert.That(Reducteur.OuvrirUneCavite(inconnue, ID), Is.SameAs(inconnue), "non découverte");
            var sansLoches = Vie(4, loches: false);
            Assert.That(Reducteur.OuvrirUneCavite(sansLoches, ID), Is.SameAs(sansLoches), "les loches jamais accueillies");
            var pauvre = Vie(4, mana: Prix.Sub(new Decimal(1)));
            Assert.That(Reducteur.OuvrirUneCavite(pauvre, ID), Is.SameAs(pauvre), "le prix n'est pas payable");
            var e = Vie(4);
            Assert.That(Reducteur.OuvrirUneCavite(e, "cavite-inconnue"), Is.SameAs(e), "inconnue du registre");
            Assert.That(Reducteur.OuvrirUneCavite(e, null), Is.SameAs(e));

            var juste = Vie(4, mana: Prix);
            var ouvert = Reducteur.OuvrirUneCavite(juste, ID);
            Assert.That(ouvert, Is.Not.SameAs(juste));
            Assert.That(ouvert.Cycle.ManaCourant, Is.EqualTo(Decimal.Zero), "le prix juste");
            var riche = Vie(4);
            Assert.That(Reducteur.OuvrirUneCavite(riche, ID).Cycle.ManaCourant, Is.EqualTo(riche.Cycle.ManaCourant.Sub(Prix)), "exactement le prix");
            Assert.That(ouvert.Cycle.CavitesOuvertes, Is.EqualTo(new[] { ID }));
            Assert.That(Cavites.Lire(ouvert, ID), Is.EqualTo(EtatDeCavite.Ouverte));
        }

        [Test, Description("un double achat est refusé : rien n'est payé deux fois")]
        public void Un_double_achat_est_refuse()
        {
            var ouvert = Ouvert();
            Assert.That(Reducteur.OuvrirUneCavite(ouvert, ID), Is.SameAs(ouvert));
        }

        [Test, Description("le prix ne bouge pas : ni technique, ni succès, ni bonus ne le baissent")]
        public void Le_prix_est_sans_levier()
        {
            var e = Vie(4);
            var savant = e with
            {
                Permanent = e.Permanent with { NoeudsTechnique = NoeudsTechnique.Tous.Select(n => n.Id).ToArray() },
                Cycle = e.Cycle with { Bonus = RegistreDesBonus.Tous.ToDictionary(b => b.Id, b => b.RangMax) },
            };
            var apres = Reducteur.OuvrirUneCavite(savant, ID);
            Assert.That(apres.Cycle.ManaCourant, Is.EqualTo(savant.Cycle.ManaCourant.Sub(Prix)));
        }

        [Test, Description("aucun effet : ni production, ni coût, ni compteur de technique, ni Souffle, ni rien d'autre que le mana")]
        public void Ouvrir_n_a_aucun_effet()
        {
            var avant = Vie(4);
            var apres = Reducteur.OuvrirUneCavite(avant, ID);
            var memeMana = apres with { Cycle = apres.Cycle with { ManaCourant = avant.Cycle.ManaCourant } };
            Assert.That(Economie.ProductionTotaleParSeconde(memeMana), Is.EqualTo(Economie.ProductionTotaleParSeconde(avant)), "aucune production");
            Assert.That(Economie.CoutDeDescente(memeMana, 4), Is.EqualTo(Economie.CoutDeDescente(avant, 4)), "aucune baisse de coût");
            var loche = Especes.ParId("loche");
            Assert.That(Economie.CoutDeDeblocage(memeMana, loche), Is.EqualTo(Economie.CoutDeDeblocage(avant, loche)));
            Assert.That(Economie.Contenance(memeMana), Is.EqualTo(Economie.Contenance(avant)));
            Assert.That(apres.Permanent, Is.SameAs(avant.Permanent), "rien de permanent : ni compteur, ni Souffle, ni découverte écrite");
            Assert.That(apres.Cycle with { ManaCourant = avant.Cycle.ManaCourant, CavitesOuvertes = avant.Cycle.CavitesOuvertes },
                Is.EqualTo(avant.Cycle), "seuls le mana et l'ouverture changent");
            var unPas = Reducteur.Tick(memeMana, 1);
            var unPasSans = Reducteur.Tick(avant, 1);
            Assert.That(unPas.Cycle.ManaCourant, Is.EqualTo(unPasSans.Cycle.ManaCourant), "une seconde plus tard, le même mana récolté");
        }

        /* ─── La renaissance ───────────────────────────────────────────────────────── */

        [Test, Description("renaissance : l'ouverture repart de zéro, la découverte se relit dès que le creux 3 est rouvert")]
        public void La_renaissance_referme_et_garde_la_decouverte()
        {
            var rene = Renaissance.Renaitre(Ouvert());
            Assert.That(rene.Cycle.CavitesOuvertes, Is.Empty, "la vase revient");
            Assert.That(Cavites.Lire(rene, ID), Is.EqualTo(EtatDeCavite.Inconnue), "le creux 3 est refermé");
            Assert.That(Cavites.AEteDecouverte(rene, Passage), Is.True, "la découverte n'est pas perdue");
            var rouvert = rene with { Cycle = rene.Cycle with { PaliersOuverts = 4 } };
            Assert.That(Cavites.Lire(rouvert, ID), Is.EqualTo(EtatDeCavite.Decouverte), "la fente se revoit au creux 3");
            var paye = rouvert with { Cycle = rouvert.Cycle with { ManaCourant = Prix } };
            Assert.That(Reducteur.OuvrirUneCavite(paye, ID), Is.Not.SameAs(paye), "et se rachète");
        }

        [Test, Description("avec le refuge réalisé, les creux tenus rouvrent la Noue : redécouverte immédiate, ouverture à refaire")]
        public void Avec_le_refuge_la_redecouverte_est_immediate()
        {
            var ouvert = Ouvert();
            var avecRefuge = ouvert with
            {
                Permanent = ouvert.Permanent with
                {
                    Amenagements = new Dictionary<string, EntreeDAmenagement> { [Amenagements.REFUGE] = new EntreeDAmenagement(0, 0) },
                },
            };
            var rene = Renaissance.Renaitre(avecRefuge);
            Assert.That(rene.Cycle.PaliersOuverts, Is.EqualTo(6), "la fixture : le refuge tient la Noue");
            Assert.That(Cavites.Lire(rene, ID), Is.EqualTo(EtatDeCavite.Decouverte), "découverte au réveil");
            Assert.That(rene.Cycle.CavitesOuvertes, Is.Empty, "mais refermée");
        }

        /* ─── La sauvegarde ────────────────────────────────────────────────────────── */

        [Test, Description("la sauvegarde : rien d'écrit sans ouverture, aller-retour exact avec, VERSION_SAVE inchangée")]
        public void Aller_retour_de_la_save()
        {
            var ferme = Vie(4);
            Assert.That(Persistance.Serialiser(ferme).Contenu["cycle"]["cavitesOuvertes"], Is.Null, "une partie sans cavité s'écrit comme avant");
            var ouvert = Ouvert();
            var save = Persistance.Serialiser(ouvert);
            Assert.That(save.VersionSave, Is.EqualTo(4));
            Assert.That((JArray)save.Contenu["cycle"]["cavitesOuvertes"], Is.EqualTo(new JArray(ID)));
            var relue = Persistance.Deserialiser(save, Depart());
            Assert.That(relue.Cycle.CavitesOuvertes, Is.EqualTo(new[] { ID }));
            Assert.That(Cavites.Lire(relue, ID), Is.EqualTo(EtatDeCavite.Ouverte));
            Assert.That(Ecrit(relue), Is.EqualTo(Ecrit(ouvert)), "aller-retour exact");
        }

        [Test, Description("une ancienne save (sans la clé) se charge, fermée ; la découverte se relit ; un id inconnu tombe")]
        public void Une_ancienne_save_se_charge()
        {
            var save = Persistance.Serialiser(Ouvert());
            ((JObject)save.Contenu["cycle"]).Remove("cavitesOuvertes");
            var lue = Persistance.Deserialiser(save, Depart());
            Assert.That(lue.Cycle.CavitesOuvertes, Is.Empty);
            Assert.That(Cavites.Lire(lue, ID), Is.EqualTo(EtatDeCavite.Decouverte), "rien n'est ouvert par la lecture");

            ((JObject)save.Contenu["cycle"])["cavitesOuvertes"] = new JArray("cavite-oubliee", ID, ID, 7);
            Assert.That(Persistance.Deserialiser(save, Depart()).Cycle.CavitesOuvertes, Is.EqualTo(new[] { ID }), "lecture défensive");
        }

        /* ─── Le prédicat d'Explorer (Q1) ──────────────────────────────────────────── */

        [Test, Description("Q1 : Explorer à la découverte du passage des loches, ou à six creux atteints ; ni avant, ni autrement")]
        public void Explorer_se_revele_aux_deux_termes()
        {
            Assert.That(Cavites.ProfondeurQuiReveleExplorer, Is.EqualTo(6));
            Assert.That(Cavites.ExplorerEstRevele(Depart()), Is.False, "partie neuve");
            Assert.That(Cavites.ExplorerEstRevele(Vie(3)), Is.False, "loches connues, creux 3 fermé");
            Assert.That(Cavites.ExplorerEstRevele(Vie(5, loches: false)), Is.False, "cinq creux, sans loches");
            Assert.That(Cavites.ExplorerEstRevele(Vie(4)), Is.True, "premier terme : la découverte");
            Assert.That(Cavites.ExplorerEstRevele(Vie(6, loches: false)), Is.True, "second terme : toute la Noue");
            foreach (var e in new[] { Depart(), Vie(3), Vie(4), Vie(6, loches: false) })
                Assert.That(Revelation.Montre(e, Tiroir.Debloquer), Is.EqualTo(Cavites.ExplorerEstRevele(e)), "le dock lit le prédicat");
        }

        [Test, Description("Q1 : le prédicat ne redescend pas — après la renaissance, et pour une save passée par le Gour sans tribus connues")]
        public void Explorer_ne_redescend_pas()
        {
            var rene = Renaissance.Renaitre(Vie(4));
            Assert.That(rene.Cycle.PaliersOuverts, Is.LessThan(4), "la fixture : le creux 3 est refermé");
            Assert.That(Cavites.ExplorerEstRevele(rene), Is.True, "découverte une fois, révélé pour toujours");
            var renePlusBas = Renaissance.Renaitre(Vie(6, loches: false));
            Assert.That(Cavites.ExplorerEstRevele(renePlusBas), Is.True);

            // Une save d'avant #164 (aucune tribu accueillie notée), passée par le Gour.
            var e = Depart();
            var ancienne = e with
            {
                Cycle = e.Cycle with { PaliersOuverts = 8, ManaCourant = Decimal.Zero },
                Permanent = e.Permanent with { ProfondeurMaxAtteinte = 8 },
            };
            var lue = Persistance.Deserialiser(Persistance.Serialiser(ancienne), Depart());
            Assert.That(lue.Permanent.TribusAccueillies, Is.Empty);
            Assert.That(Cavites.ExplorerEstRevele(lue), Is.True);
            Assert.That(Revelation.Montre(lue, Tiroir.Debloquer), Is.True, "elle garde Explorer");
        }

        /* ─── La fiche d'Explorer ──────────────────────────────────────────────────── */

        [Test, Description("le bouton Ouvrir : la disponibilité commune ; payable il s'allume, le manque se dit")]
        public void Le_bouton_dit_pourquoi_il_attend()
        {
            var payable = FicheDeCavite.DisponibiliteDuBouton(Vie(4), ID);
            Assert.That(payable.Payable, Is.True);
            Assert.That(payable.Prix, Is.EqualTo(Prix));
            var pauvre = FicheDeCavite.DisponibiliteDuBouton(Vie(4, mana: Prix.Mul(0.5)), ID);
            Assert.That(pauvre.Payable, Is.False);
            Assert.That(pauvre.Manque, Is.EqualTo(Prix.Sub(Prix.Mul(0.5))));
        }

        [Test, Description("la fiche : cachée tant qu'inconnue, « Découvert » et « Ouvrir » ensuite, un rappel sans bouton une fois ouverte")]
        public void La_fiche_suit_l_etat_de_la_cavite()
        {
            var recus = new List<string>();
            var fiche = new FicheDeCavite(ID, recus.Add);
            var parent = new VisualElement();
            parent.Add(fiche.Racine);

            fiche.Rafraichir(Vie(3));
            Assert.That(Montre(fiche.Racine), Is.False, "aucun indice avant la découverte");

            fiche.Rafraichir(Vie(4));
            Assert.That(Montre(fiche.Racine), Is.True);
            var textes = fiche.Racine.Query<Label>().ToList().Select(l => l.text).ToList();
            Assert.That(textes, Does.Contain(Textes.Ecran.PASSAGE_DES_LOCHES_NOM));
            Assert.That(textes, Does.Contain(Textes.Ecran.CAVITE_DECOUVERTE));
            Assert.That(textes, Does.Contain(Textes.Ecran.OUVRIR));
            var bouton = fiche.Racine.Q("bouton-ouvrir-" + ID);
            Assert.That(bouton, Is.Not.Null);
            Assert.That(Montre(bouton), Is.True);
            Assert.That(bouton.enabledSelf, Is.True, "payable : allumé");
            Assert.That(Montre(fiche.Racine.Q("cavite-ouverte-" + ID)), Is.False);

            fiche.Rafraichir(Vie(4, mana: Prix.Mul(0.5)));
            Assert.That(bouton.enabledSelf, Is.False, "le mana manque : éteint, jamais caché");
            Assert.That(Montre(bouton), Is.True);

            fiche.Rafraichir(Ouvert());
            Assert.That(Montre(fiche.Racine), Is.True);
            Assert.That(Montre(bouton), Is.False, "ouverte : plus de bouton");
            Assert.That(Montre(fiche.Racine.Q("cavite-ouverte-" + ID)), Is.True);
            Assert.That(((Label)fiche.Racine.Q("cavite-etat-" + ID)).text, Is.EqualTo(Textes.Ecran.CAVITE_OUVERTE));
        }

        [Test]
        public void La_tuile_garde_le_prix_et_la_raison_lisibles_hors_du_bouton_eteint()
        {
            var fiche = new FicheDeCavite(ID, _ => { });
            var etat = Vie(4, mana: Prix.Mul(0.5));
            var avant = Ecrit(etat);
            fiche.Rafraichir(etat);
            var bouton = fiche.Racine.Q("bouton-ouvrir-" + ID);
            var prix = fiche.Racine.Q<Label>("cavite-prix-" + ID);
            Assert.That(fiche.Racine.ClassListContains("tuile"), Is.True);
            Assert.That(bouton.ClassListContains("bouton-compact"), Is.True);
            Assert.That(bouton.enabledSelf, Is.False);
            Assert.That(prix.text, Is.EqualTo(Format.Cout(Prix)));
            Assert.That(prix.parent, Is.Not.SameAs(bouton), "le prix ne prend pas l'état éteint du bouton");
            Assert.That(prix.parent.parent, Is.SameAs(bouton.parent), "une seule ligne d'achat");
            var raison = prix.parent.Q<Label>(className: "raison-d-achat");
            Assert.That(raison, Is.Not.Null);
            Assert.That(Montre(raison), Is.True);
            Assert.That(raison.text, Is.Not.Empty);
            Assert.That(Ecrit(etat), Is.EqualTo(avant), "rafraîchir la présentation ne joue pas la partie");
            fiche.Rafraichir(Ouvert());
            Assert.That(Montre(fiche.Racine.Q("cavite-achat-" + ID)), Is.False, "plus de prix à payer après ouverture");
        }

        [Test]
        public void Le_format_replie_la_miniature_sans_effacer_le_choix_de_seance()
        {
            var root = new VisualElement();
            var explorer = new Debloquer(root);
            var apercu = root.Q("apercu-noue");
            var libelle = root.Q("apercu-repli-noue").Q<Label>();
            explorer.AdapterLeFormat(FormatDAffichage.Pc);
            Assert.That(explorer.ApercuReplie, Is.False);
            explorer.AdapterLeFormat(FormatDAffichage.Telephone);
            Assert.That(apercu.ClassListContains("apercu-du-lieu-replie"), Is.True);
            Assert.That(libelle.text, Is.EqualTo(Textes.Ecran.LIEU_VOIR_LA_CARTE));
            explorer.Replier(false);
            explorer.AdapterLeFormat(FormatDAffichage.Pc);
            explorer.AdapterLeFormat(FormatDAffichage.Telephone);
            Assert.That(apercu.ClassListContains("apercu-du-lieu-replie"), Is.False, "le choix explicite prime au retour sur téléphone");
            explorer.Replier(true);
            explorer.AdapterLeFormat(FormatDAffichage.Tablette);
            Assert.That(explorer.ApercuReplie, Is.True);
            var nouveau = new Debloquer(new VisualElement());
            nouveau.AdapterLeFormat(FormatDAffichage.Tablette);
            Assert.That(nouveau.ApercuReplie, Is.False, "pas de nouvelle persistance entre séances");
        }

        [Test, Description("l'ouverture s'annonce une fois, avec son texte")]
        public void L_ouverture_s_annonce()
        {
            Assert.That(Annonces.TexteDe(Partie.ANNONCE_DE_CAVITE + ID), Is.EqualTo(Textes.Ecran.PASSAGE_DES_LOCHES_OUVERT));
        }

        /* ─── Les galeries des loches (Q3 du 23 décembre) ──────────────────────────── */

        static Bonus Galeries => RegistreDesBonus.ParId("noue-galeries");

        [Test, Description("Q3 : les galeries ne s'ouvrent qu'avec le passage ouvert dans cette vie, et la renaissance les referme")]
        public void Les_galeries_attendent_le_passage()
        {
            Assert.That(Galeries, Is.Not.Null);
            Assert.That(Galeries.Assise, Is.EqualTo("noue"));
            Assert.That(Galeries.Cavite, Is.EqualTo(ID));
            Assert.That(Economie.BonusOuvert(Vie(6), Galeries), Is.False, "passage découvert, pas ouvert : fermé, même la Noue entière");
            var ferme = Vie(6);
            Assert.That(Reducteur.AcheterUnBonus(ferme, Galeries.Id), Is.SameAs(ferme), "le réducteur refuse");
            var ouvert = Ouvert();
            Assert.That(Economie.BonusOuvert(ouvert, Galeries), Is.True);
            var achete = Reducteur.AcheterUnBonus(ouvert, Galeries.Id);
            Assert.That(Economie.RangDeBonus(achete, Galeries.Id), Is.EqualTo(1));
            var rene = Renaissance.Renaitre(achete);
            Assert.That(Economie.RangDeBonus(rene, Galeries.Id), Is.EqualTo(0), "rang de la vie");
            Assert.That(Economie.BonusOuvert(rene with { Cycle = rene.Cycle with { PaliersOuverts = 4 } }, Galeries), Is.False,
                "le passage refermé referme les galeries");
        }

        [Test, Description("Q3 : un rang des galeries monte la production de la Noue, additif comme les autres améliorations du lieu")]
        public void Un_rang_des_galeries_monte_la_noue()
        {
            var ouvert = Ouvert();
            var loche = Especes.ParId("loche");
            var avant = Economie.MultiplicateurDeLieu(ouvert, loche);
            var apres = Economie.MultiplicateurDeLieu(Reducteur.AcheterUnBonus(ouvert, Galeries.Id), loche);
            Assert.That(apres - avant, Is.EqualTo(Galeries.Part).Within(1e-9));
            var gour = Especes.Toutes.First(e => e.Assise == "gour");
            Assert.That(Economie.MultiplicateurDeLieu(Reducteur.AcheterUnBonus(ouvert, Galeries.Id), gour), Is.EqualTo(1).Within(1e-9), "le Gour n'y gagne rien");
        }

        [Test, Description("Q3 : la rangée des galeries se tait tant que le passage est inconnu, puis nomme sa condition, puis s'achète")]
        public void La_rangee_des_galeries_suit_le_passage()
        {
            Assert.That(ListeDeBonus.Visible(Vie(6, loches: false), Galeries), Is.False, "passage inconnu : rien");
            Assert.That(ListeDeBonus.Visible(Vie(4), Galeries), Is.True, "passage découvert : la rangée, verrouillée");
            Assert.That(ListeDeBonus.Visible(Ouvert(), Galeries), Is.True);
            Assert.That(ListeDeBonus.Visible(Vie(4), RegistreDesBonus.ParId("noue-vase")), Is.True, "les autres toujours");

            var liste = new ListeDeBonus(RegistreDesBonus.DuLieu("noue"), _ => { }, effetEnTete: true);
            liste.Rafraichir(Vie(6, loches: false));
            Assert.That(Montre(liste.Racine.Q("bonus-noue-galeries")), Is.False);
            liste.Rafraichir(Vie(4));
            Assert.That(Montre(liste.Racine.Q("bonus-noue-galeries")), Is.True);
            Assert.That(liste.Racine.Q("bonus-noue-galeries").Query<Label>().ToList().Any(l => l.text == Textes.Ecran.BONUS_S_OUVRE_AVEC_LE_PASSAGE));
        }

        /* ─── La parité ────────────────────────────────────────────────────────────── */

        [Test, Description("parité : la politique par défaut n'ouvre jamais le passage, même découvert")]
        public void Le_simulateur_n_ouvre_jamais_le_passage()
        {
            var decouvert = false;
            Simuler(1, POLITIQUE_PAR_DEFAUT, 7, etat =>
            {
                Assert.That(etat.Cycle.CavitesOuvertes, Is.Empty);
                decouvert |= Cavites.Lire(etat, ID) == EtatDeCavite.Decouverte;
            }, Assises.PALIERS_LIVRES);
            Assert.That(decouvert, Is.True, "la fixture : la vie passe par la découverte");
        }
    }
}
