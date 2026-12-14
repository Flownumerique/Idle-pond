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
    /// `Explicit`, il écrit `Logs/recette/parties-de-recette.md` et `.json` (non versionnés).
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

        sealed class Moment
        {
            public string Id, Titre, Pourquoi;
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
                new Moment { Id = "vie1-deux-tribus", Titre = "Vie 1 : deux tribus dans la Noue",
                    Pourquoi = "ligne et fiche d'espèce (#31), deux rythmes de production, achats et attente (#56)",
                    Atteint = e => e.Permanent.NombreDeRenaissances == 0 && Debloquees(e) >= 2 },
                new Moment { Id = "vie1-gour", Titre = "Vie 1 : la percée vers le Gour faite",
                    Pourquoi = "carte des profondeurs (#41), revisiter un étage (#28), cadrages (#29, #34)",
                    Atteint = e => e.Permanent.NombreDeRenaissances == 0 && e.Cycle.PaliersOuverts > premierDuGour },
                new Moment { Id = "vie1-prete-a-renaitre", Titre = "Vie 1 : bloquée, prête à renaître",
                    Pourquoi = "l'œuf, rester ou renaître, bilan (#44, #115), historique des vies ensuite (#45)",
                    Atteint = e => e.Permanent.NombreDeRenaissances == 0 && DoitRenaitre(e, politique) },
                new Moment { Id = "expedition-en-route", Titre = "Une expédition en route",
                    Pourquoi = "widget du voyage, retour et rendement 95–125 % (#43, #65), avertissement de l'œuf",
                    Atteint = e => e.Cycle.Expedition != null },
                new Moment { Id = "aven-echos", Titre = "L'Aven, quatre creux ouverts",
                    Pourquoi = "échos du récif (#85), tribus III (#131), éveils (#134), corps de l'alevin (#63)",
                    Atteint = e => e.Cycle.PaliersOuverts >= premierDeLAven + 4 },
                new Moment { Id = "refuge-propose", Titre = "Le refuge proposé, pas encore bâti",
                    Pourquoi = "l'arche affaissée, la fiche du refuge, Lobé (#73, #74, #133)",
                    Atteint = e => Refuges.EstDecouvert(e, refuge.Id) && !Refuges.EstRealise(e, refuge.Id) },
                new Moment { Id = "refuge-realise", Titre = "Le refuge bâti",
                    Pourquoi = "l'arche tenue, l'éclair de Sève, Feuille puis Bossu (#74, #133)",
                    Atteint = e => Refuges.EstRealise(e, refuge.Id) },
                new Moment { Id = "reveil-au-refuge", Titre = "Première vie réveillée au refuge",
                    Pourquoi = "premier retour à la Noue (#77), échos des automatismes (#99)",
                    Atteint = e => vieDuRefuge.HasValue && e.Permanent.NombreDeRenaissances > vieDuRefuge.Value },
                new Moment { Id = "saumure", Titre = "La Saumure atteinte",
                    Pourquoi = "tribus VI (#131), fin du récit proche",
                    Atteint = e => e.Cycle.PaliersOuverts > premierDeLaSaumure },
                new Moment { Id = "fond", Titre = "Le fond : tout est creusé",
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

            var maintenant = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var horloge = new HorlogeFigee(maintenant);
            var md = new StringBuilder();
            var json = new StringBuilder("[\n");
            md.AppendLine("# Parties de recette");
            md.AppendLine();
            md.AppendLine($"Graine {GRAINE}, joueur simulé présent sans toucher, refuge bâti dès que proposé. Générées le " +
                          $"{DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC. " +
                          "À importer par Réglages ▸ Jeu ▸ Code de partie, dans un profil de navigateur dédié.");
            md.AppendLine();

            var premier = true;
            foreach (var moment in moments)
            {
                if (moment.Etat == null)
                {
                    md.AppendLine($"## {moment.Titre}\n\nNon atteint en {CYCLES} vies.\n");
                    continue;
                }
                var etat = moment.Etat;
                var code = Persistance.Exporter(etat, maintenant);
                var relu = Persistance.Importer(code, horloge);
                Assert.That(relu.Reussi, Is.True, $"{moment.Id} : le code ne se relit pas ({relu.Refus})");
                Assert.That(relu.Etat.Cycle.PaliersOuverts, Is.EqualTo(etat.Cycle.PaliersOuverts), moment.Id);
                Assert.That(relu.Etat.Permanent.NombreDeRenaissances, Is.EqualTo(etat.Permanent.NombreDeRenaissances), moment.Id);

                var vie = etat.Permanent.NombreDeRenaissances + 1;
                var creux = etat.Cycle.PaliersOuverts;
                var souffle = etat.Permanent.Souffle;
                md.AppendLine($"## {moment.Titre}");
                md.AppendLine();
                md.AppendLine($"Vie {vie}, {creux} creux ouverts, Souffle {souffle}. Pour : {moment.Pourquoi}.");
                md.AppendLine();
                md.AppendLine("```");
                md.AppendLine(code);
                md.AppendLine("```");
                md.AppendLine();

                if (!premier) json.Append(",\n");
                premier = false;
                json.Append("  {")
                    .Append($"\"id\": \"{moment.Id}\", \"titre\": \"{moment.Titre}\", \"pourquoi\": \"{moment.Pourquoi}\", ")
                    .Append($"\"vie\": {vie}, \"creux\": {creux}, \"souffle\": \"{souffle}\", \"code\": \"{code}\"}}");
            }
            json.Append("\n]\n");

            var dossier = Path.Combine("Logs", "recette");
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier, "parties-de-recette.md"), md.ToString(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dossier, "parties-de-recette.json"), json.ToString(), new UTF8Encoding(false));
            TestContext.Out.WriteLine(md.ToString());
        }
    }
}
