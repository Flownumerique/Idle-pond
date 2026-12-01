using System.IO;
using System.Linq;
using IdlePond.Jeu;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// Les lieux IV à VI (spec du 2026-12-01) : la Fosse, la Faille, la Saumure — tout le monde livré.
    public class LieuxProfondsTests
    {
        static readonly (string Lieu, string Nom, string Magie, int Premier, string[] Especes)[] LIEUX =
        {
            ("fosse", "la Fosse", "gel", 30, new[] { "givrin", "aveugle", "silure", "esturgeon" }),
            ("faille", "la Faille", "braise", 42, new[] { "cyprin", "salamandre", "dormeur", "bichir" }),
            ("saumure", "la Saumure", "sel", 54, new[] { "myxine", "chimere", "coelacanthe" }),
        };

        [Test, Description("tout le monde est livré : six lieux, 62 paliers, 21 espèces nommées")]
        public void Tout_le_monde_est_livre()
        {
            Assert.That(Assises.ASSISES_LIVREES, Is.EqualTo(6));
            Assert.That(Assises.PALIERS_LIVRES, Is.EqualTo(Constantes.NOMBRE_DE_PALIERS));
            Assert.That(Especes.Toutes.Any(e => e.Id.StartsWith("espece-")), Is.False, "plus aucun nom engendré");
            Assert.That(Assises.Toutes.Any(a => a.Id.StartsWith("assise-")), Is.False);
        }

        [Test, Description("chaque lieu profond : son nom, sa magie, ses tribus à leurs paliers, ses textes")]
        public void Chaque_lieu_profond_a_ses_tribus_et_ses_textes()
        {
            foreach (var (lieu, nom, magie, premier, especes) in LIEUX)
            {
                var assise = Assises.ParId(lieu);
                Assert.That(assise.TypeMana, Is.EqualTo(magie), lieu);
                Assert.That(assise.IndexPremierPalier, Is.EqualTo(premier), lieu);
                Assert.That(Textes.NOM_DES_ASSISES[lieu], Is.EqualTo(nom));
                Assert.That(Textes.DU_LIEU.ContainsKey(lieu), Is.True, lieu);
                Assert.That(Textes.ARRIVEE_DANS_LE_LIEU.ContainsKey(lieu), Is.True, lieu);
                Assert.That(Especes.DeLAssise(lieu).Select(e => e.Id), Is.EqualTo(especes), lieu);
                Assert.That(Especes.DeLAssise(lieu).Select(e => e.Palier), Is.EqualTo(especes.Select((_, i) => premier + 3 * i)), lieu);
                foreach (var e in especes)
                {
                    Assert.That(Textes.NOM_DES_ESPECES.ContainsKey(e), Is.True, e);
                    Assert.That(Textes.TEXTES_DES_TRIBUS.ContainsKey(e), Is.True, e);
                    foreach (var seuil in new[] { 10, 25, 50, 100 })
                        Assert.That(Textes.DuSucces($"seuil-{e}-{seuil}"), Is.Not.SameAs(Textes.SUCCES_INCONNU), $"seuil-{e}-{seuil}");
                }
                Assert.That(RegistreDesBonus.DuLieu(lieu).Count, Is.EqualTo(4), lieu);
                foreach (var b in RegistreDesBonus.DuLieu(lieu))
                    Assert.That(Textes.DuBonus(b.Id), Is.Not.SameAs(Textes.BONUS_INCONNU), b.Id);
                Assert.That(Reliques.DuLieu(lieu).Count, Is.EqualTo(3), lieu);
                foreach (var r in Reliques.DuLieu(lieu))
                    Assert.That(Textes.NOM_DES_RELIQUES.ContainsKey(r.Id), Is.True, r.Id);
            }
        }

        [Test, Description("le fond de chaque lieu est un succès, au dernier de ses paliers")]
        public void Le_fond_de_chaque_lieu()
        {
            foreach (var (id, seuil) in new[] { ("franchissement-fond-de-la-fosse", 42), ("franchissement-fond-de-la-faille", 54),
                         ("franchissement-fond-de-la-saumure", 62) })
            {
                var s = RegistreDesSucces.Tous.Single(x => x.Id == id);
                Assert.That(s.Declencheur.Seuil, Is.EqualTo(seuil), id);
                Assert.That(Textes.DuSucces(id), Is.Not.SameAs(Textes.SUCCES_INCONNU), id);
            }
        }

        [Test, Description("une sauvegarde d'avant se charge avec tout le monde ouvert")]
        public void Une_sauvegarde_d_avant_se_charge_avec_tout_le_monde()
        {
            var dossier = Path.Combine(Path.GetTempPath(), "idlepond-profonds-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dossier);
            try
            {
                var horloge = new HorlogeFigee(1_700_000_000_000L);
                Persistance.Sauvegarder(dossier, Partie.NouvelEtat(horloge) with { LimiteDeContenu = 30 }, horloge.MaintenantMs());
                Assert.That(Persistance.Charger(dossier, horloge).Etat.LimiteDeContenu, Is.EqualTo(62));
            }
            finally { Directory.Delete(dossier, true); }
        }
    }
}
