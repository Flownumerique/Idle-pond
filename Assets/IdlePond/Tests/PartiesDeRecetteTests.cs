using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;
using static IdlePond.Simulateur.Simulateur;

namespace IdlePond.Tests
{
    /// <summary>
    /// Les parties de recette (2026-12-14, #53) : des codes de partie à importer pour recetter un
    /// moment avancé (refuge, Aven, fond…) sans le jouer pendant des jours. Un OUTIL, pas une garde :
    /// `Explicit`, il écrit dans `outils/recette/parties/` (VERSIONNÉ, 2026-12-16, pour la recette J1 sur
    /// iPhone) : `parties-de-recette.md` et `.json` (lus par la grille), un code `<id>.txt` et un fichier de partie
    /// `<id>.json` par partie. Rien n'y dépend de l'heure : relancer l'outil ne change rien tant que le jeu ne change pas.
    ///
    /// Une partie simulée (graine 7, présente en continu, sans toucher, le séjour d'abord, les bonus
    /// de lieu jusqu'à la moitié du mana, les expéditions, et le refuge bâti dès qu'il est proposé) est
    /// relevée la PREMIÈRE fois qu'elle atteint chaque moment. Chaque état est exporté par le vrai
    /// `Persistance.Exporter`, puis relu par `Persistance.Importer` : un code qui ne se relit pas fait
    /// tomber l'outil. Ces états sont ceux d'un joueur simulé : ils servent à VOIR un moment, jamais à
    /// mesurer le rythme (étude équilibrage 01, §6).
    /// </summary>
    [Explicit("outil de recette, à la demande")]
    public class PartiesDeRecetteTests
    {
        const int CYCLES = 20;
        const long GRAINE = 7;

        /// Un instant fixe : les codes ne changent pas d'une génération à l'autre.
        const long INSTANT = 1_800_000_000_000L;

        sealed class Moment
        {
            public string Id, Titre, Pourquoi, Lignes;
            public Func<EtatJeu, bool> Atteint;
            public EtatJeu Etat;
        }

        [Test]
        public void Generer_les_parties_de_recette()
        {
            var refuge = Amenagements.ParId(Amenagements.REFUGE);
            var premierDuGour = Assises.ParId("gour").IndexPremierPalier;
            var premierDeLAven = Assises.ParId("aven").IndexPremierPalier;
            var premierDeLaSaumure = Assises.ParId("saumure").IndexPremierPalier;

            var politique = POLITIQUE_PAR_DEFAUT with
            {
                AcheterLesAmeliorations = AcheterLeSejourDAbord,
                PartDuManaPourUnBonus = 0.5,
                PartirEnExpedition = true,
                PartDuManaPourAmenager = 1,
                EpargnerPourAmenager = true,
            };

            int Debloquees(EtatJeu e)
            {
                var n = 0;
                foreach (var espece in e.Cycle.Especes.Values) if (espece.Debloquee) n += 1;
                return n;
            }

            int? vieDuRefuge = null;
            var moments = new List<Moment>
            {
                new Moment { Id = "vie1-deux-tribus", Lignes = "21, 39, 63, 89, 112", Titre = "Vie 1 : deux tribus dans la Noue",
                    Pourquoi = "ligne et fiche d'espèce (#31), deux rythmes de production, achats et attente (#56)",
                    Atteint = e => e.Permanent.NombreDeRenaissances == 0 && Debloquees(e) >= 2 },
                new Moment { Id = "vie1-gour", Lignes = "25, 41, 43, 50, 62, 64, 65, 80, 92, 93, 94, 96, 99, 100, 102, 103, 104, 105, 106, 108, 113, 114, 115, 116, 117, 118, 119, 122, 123, 127, 128", Titre = "Vie 1 : la percée vers le Gour faite",
                    Pourquoi = "carte des profondeurs (#41), revisiter un étage (#28), cadrages (#29, #34)",
                    Atteint = e => e.Permanent.NombreDeRenaissances == 0 && e.Cycle.PaliersOuverts > premierDuGour },
                new Moment { Id = "vie1-prete-a-renaitre", Lignes = "23, 40, 47, 48, 67, 78, 90, 120, 125, 126", Titre = "Vie 1 : bloquée, prête à renaître",
                    Pourquoi = "l'œuf, rester ou renaître, bilan (#44, #115), historique des vies ensuite (#45)",
                    Atteint = e => e.Permanent.NombreDeRenaissances == 0 && DoitRenaitre(e, politique) },
                new Moment { Id = "expedition-en-route", Lignes = "22, 42, 49, 66, 72, 74, 97", Titre = "Une expédition en route",
                    Pourquoi = "widget du voyage, retour et rendement 95–125 % (#43, #65), avertissement de l'œuf",
                    Atteint = e => e.Cycle.Expedition != null },
                new Moment { Id = "aven-echos", Lignes = "35, 45, 55, 57, 58, 75, 76, 77, 98, 101", Titre = "L'Aven, quatre creux ouverts",
                    Pourquoi = "échos du récif (#85), tribus III (#131), éveils (#134), corps de l'alevin (#63)",
                    Atteint = e => e.Cycle.PaliersOuverts >= premierDeLAven + 4 },
                new Moment { Id = "refuge-propose", Lignes = "59, 60, 82, 83, 84, 85", Titre = "Le refuge proposé, pas encore bâti",
                    Pourquoi = "l'arche affaissée, la fiche du refuge, Lobé (#73, #74, #133)",
                    Atteint = e => Refuges.EstDecouvert(e, refuge.Id) && !Refuges.EstRealise(e, refuge.Id) },
                new Moment { Id = "refuge-realise", Lignes = "79, 86, 87, 124", Titre = "Le refuge bâti",
                    Pourquoi = "l'arche tenue, l'éclair de Sève, Feuille puis Bossu (#74, #133)",
                    Atteint = e => Refuges.EstRealise(e, refuge.Id) },
                new Moment { Id = "reveil-au-refuge", Lignes = "44, 61, 68, 69, 70, 88, 110", Titre = "Première vie réveillée au refuge",
                    Pourquoi = "premier retour à la Noue (#77), échos des automatismes (#99)",
                    Atteint = e => vieDuRefuge.HasValue && e.Permanent.NombreDeRenaissances > vieDuRefuge.Value },
                new Moment { Id = "saumure", Lignes = "56", Titre = "La Saumure atteinte",
                    Pourquoi = "tribus VI (#131), fin du récit proche",
                    Atteint = e => e.Cycle.PaliersOuverts > premierDeLaSaumure },
                new Moment { Id = "fond", Lignes = "24, 91, 95, 107, 121", Titre = "Le fond : tout est creusé",
                    Pourquoi = "offrandes, générique, retour à la mare (recette §3.4 n° 24)",
                    Atteint = e => Economie.ToutEstCreuse(e) },
            };

            void Observer(EtatJeu etat)
            {
                if (vieDuRefuge == null && Refuges.EstRealise(etat, refuge.Id))
                    vieDuRefuge = etat.Permanent.NombreDeRenaissances;
                foreach (var moment in moments)
                    if (moment.Etat == null && moment.Atteint(etat)) moment.Etat = etat;
            }

            Simuler(CYCLES, politique, GRAINE, Observer, Assises.PALIERS_LIVRES);

            var maintenant = INSTANT;
            var horloge = new HorlogeFigee(maintenant);

            // Les parties qui ne sortent pas du joueur simulé : une partie neuve, et le fond avec ses dons.
            var parties = new List<Moment>
            {
                new Moment { Id = "neuve", Lignes = "9, 10, 11, 12, 13, 14, 15, 19, 46, 81, 109, 111", Titre = "Partie neuve",
                    Pourquoi = "premiers gestes chronométrés (#21, #22), sauvegarde et reprise (#50) ; vider IndexedDB suffit aussi",
                    Etat = Reducteur.EtatInitial(GRAINE, Assises.PALIERS_LIVRES) },
            };
            foreach (var moment in moments) parties.Add(moment);

            var fond = moments.Find(m => m.Id == "fond")?.Etat;
            if (fond != null)
            {
                var plein = fond with { Cycle = fond.Cycle with { ManaCourant = Economie.Contenance(fond) } };
                EtatJeu AvecDons(int dons) => Recit.Verifier(plein with { Permanent = plein.Permanent with { Offrandes = dons } });

                var six = AvecDons(6);
                var sept = AvecDons(7);
                Assert.That(Pierre.PeutDedier(six), Is.True, "dons-6 : la pierre doit pouvoir recevoir le septième don");
                Assert.That(Pierre.PeutDedier(sept), Is.True, "dons-7 : la pierre doit pouvoir recevoir le huitième don");
                var huit = Recit.Verifier(Reducteur.Dedier(sept));
                Assert.That(huit.Permanent.Offrandes, Is.EqualTo(8));
                Assert.That(Recit.EstOuvert(huit, Chapitres.FRANCHIR), Is.True, "8 dons : le dernier chapitre est ouvert");
                Assert.That(Recit.EstOuvert(sept, Chapitres.FRANCHIR), Is.False, "7 dons : Franchir n'est pas encore ouvert");

                parties.Add(new Moment { Id = "dons-6-faits", Lignes = "24", Titre = "Fond : 6 dons faits, le septième à donner",
                    Pourquoi = "offrandes, chapitres de la pierre (#132) ; mana plein : « Dédier » est offert", Etat = six });
                parties.Add(new Moment { Id = "dons-7-faits", Lignes = "24", Titre = "Fond : 7 dons faits, le huitième ouvre le générique",
                    Pourquoi = "la veille de Franchir : donner une fois pour voir le générique et revenir à la mare", Etat = sept });
                parties.Add(new Moment { Id = "dons-8-generique", Lignes = "24", Titre = "Fond : 8 dons faits, après le générique",
                    Pourquoi = "retour à la mare après « Il a franchi », état conservé", Etat = huit });
            }

            var md = new StringBuilder();
            var json = new StringBuilder("[\n");
            var dossier = Path.GetFullPath(Path.Combine("outils", "recette", "parties"));
            Directory.CreateDirectory(dossier);
            var utf8 = new UTF8Encoding(false);
            md.AppendLine("# Parties de recette");
            md.AppendLine();
            md.AppendLine($"Graine {GRAINE}, joueur simulé présent sans toucher, refuge bâti dès que proposé (outil : " +
                          "`bash outils/unity.sh tests EditMode IdlePond.Tests.PartiesDeRecetteTests`). Chaque partie existe en " +
                          "code (`<id>.txt`, Réglages ▸ Jeu ▸ Reprendre une partie) et en fichier (`<id>.json`, " +
                          "Réglages ▸ Jeu ▸ Ouvrir un fichier, via Fichiers sur iPhone). Profil de navigateur dédié, jamais la partie personnelle.");
            md.AppendLine();
            md.AppendLine("| Partie | Lignes de la grille | Vie | Creux | Dons |");
            md.AppendLine("|---|---|---|---|---|");
            var corps = new StringBuilder();

            var premier = true;
            foreach (var moment in parties)
            {
                if (moment.Etat == null)
                {
                    corps.AppendLine($"## {moment.Titre}\n\nNon atteint en {CYCLES} vies.\n");
                    md.AppendLine($"| `{moment.Id}` (non atteint) | {moment.Lignes} | | | |");
                    continue;
                }
                var etat = moment.Etat;
                var code = Persistance.Exporter(etat, maintenant);
                var relu = Persistance.Importer(code, horloge);
                Assert.That(relu.Reussi, Is.True, $"{moment.Id} : le code ne se relit pas ({relu.Refus})");
                Assert.That(relu.Etat.Cycle.PaliersOuverts, Is.EqualTo(etat.Cycle.PaliersOuverts), moment.Id);
                Assert.That(relu.Etat.Permanent.NombreDeRenaissances, Is.EqualTo(etat.Permanent.NombreDeRenaissances), moment.Id);
                Assert.That(relu.Etat.Permanent.Offrandes, Is.EqualTo(etat.Permanent.Offrandes), moment.Id);
                var fichier = Persistance.ExporterEnFichier(etat, maintenant);
                var relu2 = Persistance.ImporterUnFichier(fichier, horloge);
                Assert.That(relu2.Reussi, Is.True, $"{moment.Id} : le fichier ne se relit pas ({relu2.Refus})");
                Assert.That(relu2.Etat.Cycle.PaliersOuverts, Is.EqualTo(etat.Cycle.PaliersOuverts), moment.Id);

                var vie = etat.Permanent.NombreDeRenaissances + 1;
                var creux = etat.Cycle.PaliersOuverts;
                var souffle = etat.Permanent.Souffle;
                var dons = etat.Permanent.Offrandes;
                File.WriteAllText(Path.Combine(dossier, moment.Id + ".txt"), code + "\n", utf8);
                File.WriteAllText(Path.Combine(dossier, moment.Id + ".json"), fichier, utf8);

                md.AppendLine($"| `{moment.Id}` | {moment.Lignes} | {vie} | {creux} | {dons} |");
                corps.AppendLine($"## {moment.Titre}");
                corps.AppendLine();
                corps.AppendLine($"`{moment.Id}` : vie {vie}, {creux} creux ouverts, Souffle {souffle}, {dons} dons. Lignes {moment.Lignes}. Pour : {moment.Pourquoi}.");
                corps.AppendLine();
                corps.AppendLine("```");
                corps.AppendLine(code);
                corps.AppendLine("```");
                corps.AppendLine();

                if (!premier) json.Append(",\n");
                premier = false;
                json.Append("  {")
                    .Append($"\"id\": \"{moment.Id}\", \"titre\": \"{moment.Titre}\", \"pourquoi\": \"{moment.Pourquoi}\", ")
                    .Append($"\"lignes\": \"{moment.Lignes}\", ")
                    .Append($"\"vie\": {vie}, \"creux\": {creux}, \"souffle\": \"{souffle}\", \"dons\": {dons}, \"code\": \"{code}\"}}");
            }
            json.Append("\n]\n");

            // Le code altéré (ligne 20) : un code de la partie neuve dont la fin est coupée.
            var neuf = Persistance.Exporter(parties[0].Etat, maintenant);
            var altere = neuf.Substring(0, neuf.Length / 2);
            Assert.That(Persistance.Importer(altere, horloge).Reussi, Is.False, "le code altéré doit être refusé");
            File.WriteAllText(Path.Combine(dossier, "code-altere.txt"), altere + "\n", utf8);
            md.AppendLine("| `code-altere` (refus attendu) | 20 | | | |");

            md.AppendLine();
            md.Append(corps);
            File.WriteAllText(Path.Combine(dossier, "parties-de-recette.md"), md.ToString(), utf8);
            File.WriteAllText(Path.Combine(dossier, "parties-de-recette.json"), json.ToString(), utf8);
            TestContext.Out.WriteLine(md.ToString());
        }
    }
}
