using System;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// L'identité du build (ticket #48) : écrite une fois par le constructeur, relue à
    /// l'identique par l'écran ; sans elle, l'écran dit « build local ».
    /// </summary>
    public class IdentiteDuBuildTests
    {
        const string SHA = "4a8efc31106b5066aa8603b98a83ac1b540314ce";

        [Test]
        public void Le_json_ecrit_se_relit_a_l_identique()
        {
            var ecrite = IdentiteDuBuild.Creer("1.0", SHA, new DateTime(2026, 12, 8, 14, 3, 27, DateTimeKind.Utc), false);
            var json = ecrite.EnJson();
            StringAssert.Contains("\"commit\": \"" + SHA + "\"", json, "le script de publication cherche cette forme");
            StringAssert.Contains("\"date_utc\": \"2026-12-08T14:03:27Z\"", json);
            var lue = IdentiteDuBuild.Lire(json, "9.9");
            Assert.That(lue.Connue, Is.True);
            Assert.That(lue.commit, Is.EqualTo(SHA));
            Assert.That(lue.CommitCourt, Is.EqualTo("4a8efc3"));
            Assert.That(lue.version, Is.EqualTo("1.0"));
            Assert.That(Format.Identite(lue), Is.EqualTo("version 1.0 · 4a8efc3 · 2026-12-08 14:03 UTC"));
        }

        [Test]
        public void Rien_ne_fuit_que_la_version_le_commit_et_la_date()
        {
            var json = IdentiteDuBuild.Creer("1.0", SHA, DateTime.UtcNow, false).EnJson();
            foreach (var interdit in new[] { "vercel", "token", "/home", "C:\\\\", "projet" })
                StringAssert.DoesNotContain(interdit, json.ToLowerInvariant());
        }

        [Test]
        public void Sans_identite_l_ecran_dit_build_local()
        {
            foreach (var json in new[] { null, "", "pas du json", "{}" })
            {
                var lue = IdentiteDuBuild.Lire(json, "1.0");
                Assert.That(lue.Connue, Is.False, json ?? "null");
                Assert.That(Format.Identite(lue), Does.Contain("build local"));
                Assert.That(Format.Identite(lue), Does.Contain("1.0"));
            }
        }

        [Test]
        public void Un_arbre_modifie_le_dit()
        {
            var lue = IdentiteDuBuild.Creer("1.0", SHA, DateTime.UtcNow, true);
            Assert.That(Format.Identite(lue), Does.EndWith("non commité"));
        }
    }
}
