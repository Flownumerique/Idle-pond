using System;
using IdlePond.Jeu;
using IdlePond.Jeu.UI;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// <summary>
    /// L'état de la sauvegarde (ticket #50) : l'écran ne dit « enregistrée » que ce qui est
    /// confirmé ; dans un navigateur, l'écriture locale ne suffit pas.
    /// </summary>
    public class SuiviDeSauvegardeTests
    {
        static readonly DateTime T1 = new DateTime(2026, 12, 8, 14, 3, 27, DateTimeKind.Utc);
        static readonly DateTime T2 = T1.AddSeconds(10);
        static string Heure(DateTime utc) => utc.ToString("HH:mm:ss");

        [Test]
        public void Hors_navigateur_l_ecriture_est_durable()
        {
            var s = new SuiviDeSauvegarde(durableApresEcriture: true);
            Assert.That(Format.EtatDeSauvegarde(s, Heure), Does.Contain("Pas encore"));
            s.Ecrite(T1);
            Assert.That(s.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.Enregistree));
            Assert.That(Format.EtatDeSauvegarde(s, Heure), Is.EqualTo("Enregistrée à 14:03:27."));
        }

        [Test]
        public void Dans_le_navigateur_pas_de_succes_sans_confirmation()
        {
            var s = new SuiviDeSauvegarde(durableApresEcriture: false);
            s.Ecrite(T1);
            Assert.That(s.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.EnCoursDEnregistrement));
            Assert.That(s.DerniereConfirmee, Is.Null);
            Assert.That(Format.EtatDeSauvegarde(s, Heure), Does.Contain("en cours").And.Not.Contain("Enregistrée"));
            s.Enregistrement(true, T1.AddMilliseconds(80));
            Assert.That(s.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.Enregistree));
            Assert.That(Format.EtatDeSauvegarde(s, Heure), Does.StartWith("Enregistrée à 14:03:27"));
        }

        [Test]
        public void Un_echec_du_navigateur_se_dit_et_garde_la_derniere_sure()
        {
            var s = new SuiviDeSauvegarde(durableApresEcriture: false);
            s.Ecrite(T1);
            s.Enregistrement(true, T1);
            s.Ecrite(T2);
            s.Enregistrement(false, T2);
            Assert.That(s.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.EchecDEnregistrement));
            var texte = Format.EtatDeSauvegarde(s, Heure);
            Assert.That(texte, Does.Contain("pas confirmée"));
            Assert.That(texte, Does.Contain("Dernière confirmée à 14:03:27"));
        }

        [Test]
        public void Une_ecriture_ratee_se_dit_et_une_reponse_tardive_ne_la_masque_pas()
        {
            var s = new SuiviDeSauvegarde(durableApresEcriture: false);
            s.EcritureRatee(T1);
            s.Enregistrement(true, T2);
            Assert.That(s.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.EchecDEcriture));
            Assert.That(Format.EtatDeSauvegarde(s, Heure), Does.Contain("précédente est intacte"));
            Assert.That(s.DerniereConfirmee, Is.Null);
        }

        [Test]
        public void Une_reponse_tardive_d_une_ecriture_plus_ancienne_ne_confirme_pas_la_recente()
        {
            var s = new SuiviDeSauvegarde(durableApresEcriture: false);
            s.Ecrite(T1);
            var premiere = s.Numero;
            s.Ecrite(T2);
            s.Enregistrement(true, T2, premiere);
            Assert.That(s.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.EnCoursDEnregistrement));
            Assert.That(s.DerniereConfirmee, Is.Null);
            s.Enregistrement(true, T2, s.Numero);
            Assert.That(s.Courant, Is.EqualTo(SuiviDeSauvegarde.Etat.Enregistree));
            Assert.That(s.DerniereConfirmee, Is.EqualTo(T2));
        }
    }
}
