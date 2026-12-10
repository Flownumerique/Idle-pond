using System.Collections.Generic;
using System.Linq;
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
                Is.EquivalentTo(new[] { Faune.EGARE_LOBE, Faune.EGARE_FEUILLE, Faune.EGARE_BOSSU }));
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

        [Test, Description("réalisé : le Lobé est dans la cavité, à droite de la bouche")]
        public void Realise_le_lobe_est_dans_la_cavite()
        {
            var lobe = HabitantsDuRefuge.Lobe(4, true, false);
            Assert.That(lobe.X, Is.GreaterThan(Puits.BordDroit(lobe.Y)));
        }
    }
}
