using System;
using System.IO;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using IdlePond.Simulateur;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>Les quatre phases (2026-12-28) : creuser, explorer, voyager, fonder.</summary>
    public class PhasesTests
    {
        static readonly Reglage BOUCLE = Constantes.REGLAGE_CANONIQUE with { BoucleDesReliques = true };

        static EtatJeu A(int creux, int record = 0, bool boucle = true)
        {
            var e = Reducteur.EtatInitial(7, Constantes.NOMBRE_DE_PALIERS, boucle ? BOUCLE : Constantes.REGLAGE_CANONIQUE);
            return e with { Cycle = e.Cycle with { PaliersOuverts = creux }, Permanent = e.Permanent with { ProfondeurMaxAtteinte = record } };
        }

        [TestCase(1, PhaseDeJeu.Creuser), TestCase(17, PhaseDeJeu.Creuser), TestCase(18, PhaseDeJeu.Explorer), TestCase(29, PhaseDeJeu.Explorer)]
        [TestCase(30, PhaseDeJeu.Voyager), TestCase(61, PhaseDeJeu.Voyager), TestCase(62, PhaseDeJeu.Fonder)]
        public void Une_phase_s_ouvre_devant_le_mur_de_la_precedente(int creux, PhaseDeJeu attendue)
        {
            Assert.AreEqual(attendue, Phases.De(A(creux)));
            Assert.AreEqual(attendue >= PhaseDeJeu.Explorer, Fouilles.Visibles(A(creux)), "les cavités");
            Assert.AreEqual(attendue >= PhaseDeJeu.Voyager, Expeditions.Debloquees(A(creux)), "les voyages");
        }

        [Test]
        public void Une_phase_ouverte_le_reste_apres_une_renaissance()
        {
            Assert.AreEqual(PhaseDeJeu.Voyager, Phases.De(A(1, record: 30)));
            Assert.AreEqual(PhaseDeJeu.Fonder, Phases.De(Renaissance.Renaitre(A(62, record: 62))));
        }

        [Test]
        public void Hors_de_la_boucle_rien_ne_change() => Assert.AreEqual(PhaseDeJeu.Creuser, Phases.De(A(62, record: 62, boucle: false)));

        /// Le mur de l'Aven regarde la Noue : un lieu dont on peut se passer quand on en a deux.
        [Test]
        public void Le_mur_de_l_Aven_demande_deux_cavites_de_la_Noue()
        {
            var e = A(18, record: 18);
            Assert.AreEqual("noue", BoucleDesReliques.LieuAFouiller(e).Id);
            Assert.AreEqual(2, BoucleDesReliques.CavitesManquantes(e));
        }

        /// Un outil, pas une garde : les parties d'essai que lisent les boutons « Phase 2 » à « Phase 4 » de
        /// l'atelier. `dotnet test outils/dotnet/IdlePond.Pur.csproj --filter Name=Generer_les_parties_des_phases`
        [Test, Explicit("outil de recette, à la demande")]
        public void Generer_les_parties_des_phases()
        {
            var horloge = new HorlogeFigee(1_800_000_000_000L);
            for (var phase = PhaseDeJeu.Explorer; phase <= PhaseDeJeu.Fonder; phase++)
            {
                var p = PartieSimulee.Jouer(new JoueurDeLaBoucle(ArretAuCreux: Phases.CreuxQuiOuvre(phase)));
                Assert.AreEqual(phase, Phases.De(p.Etat));
                var texte = Persistance.ExporterEnFichier(p.Etat, horloge.MaintenantMs());
                File.WriteAllText(Path.GetFullPath($"outils/recette/parties/phase-{(int)phase}.json"), texte);
                TestContext.WriteLine(FormattableString.Invariant($"phase {phase} : {p.Heures:0.0} h, {p.Vies.Count} vies"));
            }
        }

        [TestCase(PhaseDeJeu.Explorer), TestCase(PhaseDeJeu.Voyager), TestCase(PhaseDeJeu.Fonder)]
        public void Une_partie_d_essai_ouvre_sa_phase(PhaseDeJeu phase)
        {
            var texte = File.ReadAllText(Path.GetFullPath($"outils/recette/parties/phase-{(int)phase}.json"));
            var lue = Persistance.ImporterUnFichier(texte, new HorlogeFigee(1_800_000_000_000L), A(1));
            Assert.IsTrue(lue.Reussi, lue.Refus);
            Assert.AreEqual(phase, Phases.De(lue.Etat));
        }
    }
}
