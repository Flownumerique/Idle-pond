using IdlePond.Jeu;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace IdlePond.Tests
{
    /// L'indice du glissement vers le refuge (2026-12-16, arbitrage de l'auteur, point 5) : la
    /// logique pure — hors champ, lueur, mouvement de découverte, visite voulue, sauvegarde.
    public class IndiceDuRefugeTests
    {
        const int X = 376, DEMI = 34;

        static EtatJeu Depart() => Reducteur.EtatInitial(1, Assises.PALIERS_LIVRES);

        static EtatJeu Joue(params string[] scenes)
        {
            var e = Depart();
            foreach (var s in scenes) e = Reducteur.ConsignerUneScene(e, s);
            return e;
        }

        [Test, Description("l'arche est en vue quand elle tient entière dans le champ, pas avant")]
        public void L_arche_est_en_vue_quand_elle_tient_entiere()
        {
            Assert.That(IndiceDuRefuge.EnVue(0, 144, X, DEMI), Is.False, "cadrage d'arrivée en portrait : hors champ à droite");
            Assert.That(IndiceDuRefuge.EnVue(260, 144, X, DEMI), Is.False, "la moitié seulement");
            Assert.That(IndiceDuRefuge.EnVue(X - DEMI, 144, X, DEMI), Is.True);
            Assert.That(IndiceDuRefuge.EnVue(300, 144, X, DEMI), Is.True);
            Assert.That(IndiceDuRefuge.EnVue(X + DEMI - 144, 144, X, DEMI), Is.True, "tout contre le bord droit");
            Assert.That(IndiceDuRefuge.EnVue(0, 500, X, DEMI), Is.True, "un champ large la contient");
        }

        [Test, Description("la lueur : refuge découvert, hors champ, visite voulue pas encore faite")]
        public void La_lueur_suit_le_champ_et_la_visite()
        {
            Assert.That(IndiceDuRefuge.Visible(Depart(), true, false), Is.True);
            Assert.That(IndiceDuRefuge.Visible(Depart(), false, false), Is.False, "refuge pas découvert : aucun indice");
            Assert.That(IndiceDuRefuge.Visible(Depart(), true, true), Is.False, "arche dans le champ : plus de lueur");
            Assert.That(IndiceDuRefuge.Visible(Joue(MisesEnScene.PREMIERE_VISITE_DU_REFUGE), true, false), Is.False, "après la visite voulue, pour de bon");
            Assert.That(IndiceDuRefuge.Visible(Joue(MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE), true, false), Is.True, "le mouvement de caméra ne l'éteint pas");
        }

        [Test, Description("la visite voulue se consigne quand l'arche est dans le cadrage du joueur, une fois")]
        public void La_visite_voulue()
        {
            Assert.That(IndiceDuRefuge.VisiteVoulue(Depart(), true, true), Is.True);
            Assert.That(IndiceDuRefuge.VisiteVoulue(Depart(), true, false), Is.False);
            Assert.That(IndiceDuRefuge.VisiteVoulue(Depart(), false, true), Is.False, "pas découvert");
            Assert.That(IndiceDuRefuge.VisiteVoulue(Joue(MisesEnScene.PREMIERE_VISITE_DU_REFUGE), true, true), Is.False, "déjà consignée");
        }

        [Test, Description("le mouvement de caméra : une seule fois, hors champ, jamais en mouvement réduit")]
        public void Le_mouvement_de_decouverte()
        {
            Assert.That(IndiceDuRefuge.MontrerLeRefuge(Depart(), true, false, false), Is.True);
            Assert.That(IndiceDuRefuge.MontrerLeRefuge(Depart(), true, false, true), Is.False, "mouvement réduit : pas de caméra automatique");
            Assert.That(IndiceDuRefuge.MontrerLeRefuge(Depart(), true, true, false), Is.False, "déjà en vue");
            Assert.That(IndiceDuRefuge.MontrerLeRefuge(Depart(), false, false, false), Is.False, "pas découvert");
            Assert.That(IndiceDuRefuge.MontrerLeRefuge(Joue(MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE), true, false, false), Is.False, "une seule fois");
            Assert.That(IndiceDuRefuge.MontrerLeRefuge(Joue(MisesEnScene.PREMIERE_VISITE_DU_REFUGE), true, false, false), Is.False, "déjà visité");
        }

        [Test, Description("le mouvement va jusqu'à l'arche, s'y tient, revient ; doux au départ et à l'arrivée")]
        public void Le_profil_du_mouvement()
        {
            Assert.That(IndiceDuRefuge.Avancement(0), Is.EqualTo(0));
            Assert.That(IndiceDuRefuge.Avancement(IndiceDuRefuge.ALLER_S), Is.EqualTo(1).Within(1e-9));
            Assert.That(IndiceDuRefuge.Avancement(IndiceDuRefuge.ALLER_S + IndiceDuRefuge.TENIR_S / 2), Is.EqualTo(1));
            Assert.That(IndiceDuRefuge.Avancement(IndiceDuRefuge.DureeDuMouvement), Is.EqualTo(0), "revenu");
            Assert.That(IndiceDuRefuge.Avancement(IndiceDuRefuge.DureeDuMouvement + 5), Is.EqualTo(0));
            Assert.That(IndiceDuRefuge.Avancement(0.1), Is.LessThan(0.02), "démarre doucement");
            var precedent = 0.0;
            for (var t = 0.0; t <= IndiceDuRefuge.ALLER_S; t += 0.05)
            {
                var a = IndiceDuRefuge.Avancement(t);
                Assert.That(a, Is.GreaterThanOrEqualTo(precedent), "monte sans reculer");
                precedent = a;
            }
            Assert.That(IndiceDuRefuge.Decalage(IndiceDuRefuge.ALLER_S, 200), Is.EqualTo(200));
            Assert.That(IndiceDuRefuge.Decalage(IndiceDuRefuge.ALLER_S / 2, 200), Is.EqualTo(100));
        }

        [Test, Description("les deux scènes sont silencieuses, se consignent dans l'ordre du registre et font l'aller-retour de la save ; une ancienne save se lit")]
        public void Consignation_et_sauvegarde()
        {
            Assert.That(MisesEnScene.EstAnnoncee(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE), Is.True);
            Assert.That(MisesEnScene.EstAnnoncee(MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE), Is.False);
            Assert.That(MisesEnScene.EstAnnoncee(MisesEnScene.PREMIERE_VISITE_DU_REFUGE), Is.False);

            var joue = Joue(MisesEnScene.PREMIERE_VISITE_DU_REFUGE, MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE);
            Assert.That(joue.Permanent.ScenesJouees, Is.EqualTo(new[] { MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE, MisesEnScene.PREMIERE_VISITE_DU_REFUGE }));
            var relue = Persistance.Deserialiser(Persistance.Serialiser(joue), Depart());
            Assert.That(relue.Permanent.ScenesJouees, Is.EqualTo(joue.Permanent.ScenesJouees));

            // Une save d'avant : seule la première scène, ou aucune ; les nouvelles ne sont pas jouées.
            var ancienne = Persistance.Serialiser(Joue(MisesEnScene.PREMIER_RETOUR_A_LA_NOUE));
            var lue = Persistance.Deserialiser(ancienne, Depart());
            Assert.That(lue.Permanent.ScenesJouees, Is.EqualTo(new[] { MisesEnScene.PREMIER_RETOUR_A_LA_NOUE }));
            Assert.That(IndiceDuRefuge.DejaMontre(lue) || IndiceDuRefuge.DejaVisite(lue), Is.False);
            var sans = Persistance.Serialiser(Depart());
            ((JObject)sans.Contenu["permanent"]).Remove("scenesJouees");
            Assert.That(Persistance.Deserialiser(sans, Depart()).Permanent.ScenesJouees, Is.Empty);
        }
    }
}
