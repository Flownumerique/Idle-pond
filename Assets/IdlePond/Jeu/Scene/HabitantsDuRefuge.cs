using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;

namespace IdlePond.Jeu.Scene
{
    /// Qui habite la cavité sous les racines, d'après l'état réel du refuge (#133).
    public enum PresenceDesEgares { Aucun, Lobe, LobeEtFeuille, Tous }

    /// L'arche de la cavité (#74, spec du refuge §6.1) : sans indice avant la découverte,
    /// affaissée une fois découverte, tenue une fois l'aménagement réalisé.
    public enum EtatDeLArche { Cachee, Affaissee, Tenue }

    /// <summary>
    /// IdlePond — les égarés du refuge (#133 ; Codex v1.8 §4, décision de l'auteur du
    /// 2026-12-10). Trois habitants d'ambiance, sous des noms de travail jamais affichés : ils ne
    /// produisent rien, ne coûtent rien, ne parlent pas et ne se gèrent pas.
    ///
    /// L'ordre est celui de l'auteur : le Lobé découvre la cavité (la proposition est connue) ;
    /// la Feuille le rejoint peu à peu ; le joueur aménage ; le Bossu vient alors s'installer ; les
    /// renaissances gardent le refuge et ses habitants. Tout se DÉDUIT de l'état — aucune donnée
    /// nouvelle n'est sauvegardée (Q13) :
    ///   - la Feuille vient dès la vie suivant la découverte, ou, dans la vie même, quand le héros
    ///     a creusé deux creux plus bas que le refuge (détail réversible, PROVISOIRE) ;
    ///   - le Bossu n'est là qu'une fois l'aménagement réalisé.
    ///
    /// Les places sont prédéfinies, dans la cavité de `RegistreDArt.CAVITE_DU_REFUGE`. Pur et
    /// déterministe comme `Faune` : même instant, même pose. Au mouvement réduit, chacun garde sa
    /// pose de repos.
    /// </summary>
    public static class HabitantsDuRefuge
    {
        /// La Feuille, dans la vie de la découverte : deux creux sous celui du refuge.
        public const int CREUX_SOUS_LE_REFUGE_POUR_LA_FEUILLE = 2;

        public static PresenceDesEgares Presence(EtatJeu etat)
        {
            var refuge = Amenagements.ParId(Amenagements.REFUGE);
            if (refuge == null || !etat.Permanent.Amenagements.TryGetValue(refuge.Id, out var entree))
                return PresenceDesEgares.Aucun;
            if (entree.RealiseAuCycle.HasValue) return PresenceDesEgares.Tous;
            var vieSuivante = etat.Permanent.NombreDeRenaissances > entree.DecouvertAuCycle;
            var plusBas = etat.Cycle.PaliersOuverts > refuge.Creux + CREUX_SOUS_LE_REFUGE_POUR_LA_FEUILLE;
            return vieSuivante || plusBas ? PresenceDesEgares.LobeEtFeuille : PresenceDesEgares.Lobe;
        }

        /// L'arche suit le refuge comme ses habitants : rien avant la découverte, affaissée tant
        /// qu'il n'est pas réalisé, tenue ensuite.
        public static EtatDeLArche Arche(PresenceDesEgares presence) =>
            presence == PresenceDesEgares.Aucun ? EtatDeLArche.Cachee
            : presence == PresenceDesEgares.Tous ? EtatDeLArche.Tenue
            : EtatDeLArche.Affaissee;

        /// Le bas de la bande de la cavité, et son centre (le repère de `NoueElargie.Cavite`).
        static int CentreY => -(RegistreDArt.CAVITE_DU_REFUGE.Bande + 1) * Gabarits.HAUTEUR_DE_BANDE + RegistreDArt.CAVITE_DU_REFUGE.Hauteur;

        public static int Bande => RegistreDArt.CAVITE_DU_REFUGE.Bande;

        /// Les égarés à cet instant. Rien tant que le creux de la cavité n'est pas ouvert.
        public static IReadOnlyList<PoseDeFaune> Poses(PresenceDesEgares presence, int bandesOuvertes, double secondes, bool mouvementReduit)
        {
            var poses = new List<PoseDeFaune>();
            if (presence == PresenceDesEgares.Aucun || bandesOuvertes <= Bande) return poses;
            var realise = presence == PresenceDesEgares.Tous;
            poses.Add(Lobe(secondes, realise, mouvementReduit));
            if (presence != PresenceDesEgares.Lobe) poses.Add(Feuille(secondes, realise, mouvementReduit));
            if (realise) poses.Add(Bossu(secondes, mouvementReduit));
            // Le refuge aménagé : ils retrouvent un peu de leurs couleurs (images « restauré »).
            if (realise)
                for (var i = 0; i < poses.Count; i++)
                    poses[i] = poses[i] with { Nom = Faune.Restaure(poses[i].Nom) };
            return poses;
        }

        /* ─── Le Lobé : il va et vient sur le fond, devant la racine fendue ; réalisé, il se
         *     pose au fond de la cavité. Sa marche : deux images, et parfois il pique du nez. ─── */

        public const double PERIODE_DU_LOBE = 14.0;
        public const double PERIODE_DU_REPOS_DU_LOBE = 16.0;

        public static PoseDeFaune Lobe(double secondes, bool realise, bool mouvementReduit)
        {
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var cadre = Faune.DESSINS[Faune.EGARE_LOBE].Cadre;
            var y = CentreY - c.DemiHauteur / 2 - cadre.Hauteur / 2;
            var gauche = Puits.BordDroit(y) - 10;
            var droite = c.X + 4 - cadre.Largeur;
            if (mouvementReduit) return new PoseDeFaune(Faune.EGARE_LOBE, 0, realise ? droite : gauche + 6, y, true);
            if (realise)
            {
                // Posé au fond, nageoires à plat ; serein : il ne pique du nez que rarement et
                // lentement (toutes les 16 s, 1,4 s), au lieu de sursauter toutes les 9 s.
                var piquer = Modulo(secondes, PERIODE_DU_REPOS_DU_LOBE) < 1.4;
                return new PoseDeFaune(Faune.EGARE_LOBE, piquer ? 2 : 0, droite, y, true);
            }
            var t = Modulo(secondes, PERIODE_DU_LOBE) / PERIODE_DU_LOBE;
            var aller = t < 0.5;
            var u = aller ? t * 2 : (1 - t) * 2;
            var x = gauche + (int)Math.Round(u * (droite - gauche));
            // Arrivé devant la racine fendue, il s'arrête et pique du nez.
            var devant = u > 0.92;
            var image = devant ? 2 : (int)Math.Floor(secondes * 4) % 2;
            return new PoseDeFaune(Faune.EGARE_LOBE, image, x, y, aller);
        }

        /* ─── La Feuille : craintive, à la lisière de la bouche avant l'aménagement ; après,
         *     calée contre les racines, portée par le courant sans le suivre. ─── */

        public static PoseDeFaune Feuille(double secondes, bool realise, bool mouvementReduit)
        {
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var cadre = Faune.DESSINS[Faune.EGARE_FEUILLE].Cadre;
            var y0 = realise ? CentreY - 3 : CentreY + 2;
            var x0 = realise ? c.X + 10 : Puits.BordDroit(y0) - cadre.Largeur - 14;
            if (mouvementReduit) return new PoseDeFaune(Faune.EGARE_FEUILLE, 0, x0, y0);
            // Avant l'aménagement elle craint et frémit ; après, elle se laisse bercer : plus lente
            // et plus ample, ses deux images changent deux fois moins vite.
            var vitesse = realise ? 0.6 : 1.0;
            var ampleur = realise ? 1.5 : 1.0;
            var x = x0 + (int)Math.Round(2 * ampleur * Math.Sin(secondes * 0.35 * vitesse));
            var y = y0 + (int)Math.Round(1.5 * ampleur * Math.Sin(secondes * 0.6 * vitesse + 1.3));
            return new PoseDeFaune(Faune.EGARE_FEUILLE, (int)Math.Floor(secondes * 1.5 * vitesse) % 2, x, y);
        }

        /* ─── Le Bossu : accroché sous une racine du linteau ; sa vessie le tire vers le haut,
         *     il remonte un peu malgré lui, puis redescend en battant des nageoires ; il cligne. ─── */

        public const double PERIODE_DU_BOSSU = 12.0;

        public static PoseDeFaune Bossu(double secondes, bool mouvementReduit)
        {
            var c = RegistreDArt.CAVITE_DU_REFUGE;
            var cadre = Faune.DESSINS[Faune.EGARE_BOSSU].Cadre;
            // Sous le linteau, avec la marge de sa remontée (3 px) : agrandi, il ne doit pas
            // chevaucher la voûte de l'arche tenue (revue de l'auteur du 16 décembre).
            var accroche = CentreY + c.DemiHauteur - cadre.Hauteur - 6;
            // Dans la voûte, à gauche du pilier droit : il ne le recouvre pas.
            var x = c.X - 13;
            if (mouvementReduit) return new PoseDeFaune(Faune.EGARE_BOSSU, 0, x, accroche);
            var t = Modulo(secondes, PERIODE_DU_BOSSU) / PERIODE_DU_BOSSU;
            // Serein (2026-12-16) : il remonte doucement (3 px, en douze secondes au lieu de huit)
            // sans s'agiter, ses nageoires battent lentement, il cligne plus rarement.
            var monte = (int)Math.Round(3 * Math.Sin(t * Math.PI));
            var cligne = Modulo(secondes, 7.1) < 0.25;
            var image = cligne ? 2 : (int)Math.Floor(secondes * (monte > 0 ? 3 : 1.2)) % 2;
            return new PoseDeFaune(Faune.EGARE_BOSSU, image, x, accroche + monte, true);
        }

        static double Modulo(double a, double b)
        {
            var r = a % b;
            return r < 0 ? r + b : r;
        }
    }
}
