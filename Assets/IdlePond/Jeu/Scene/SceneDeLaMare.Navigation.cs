using System;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    public sealed partial class SceneDeLaMare
    {
        public NavigationLibre Navigation { get; } = new NavigationLibre();
        public PromenadeDuHeros Promenade { get; } = new PromenadeDuHeros();
        bool refaireLeCadre;
        int vieDeLaPromenade = -1;
        int bandesDeLaPromenade;
        double prochainePromenade;
        bool trajetDemande;
        int numeroDePromenade;
        int sensPromenade = -1;
        string ambianceObservee;
        PointDeNage? avantEnsemble;
        bool suiviAvantEnsemble;
        double zoomAvantEnsemble = 1;

        void QuitterLEnsembleEnLibre()
        {
            if (!VueDEnsemble) return;
            if (Rendu?.Dimensions != null && TailleDuCadre(out var largeur, out var hauteur))
            {
                var normal = Cadrage.Dimensions(largeur, hauteur);
                Navigation.ReglerLeZoom(Rendu.Dimensions.Facteur / (double)normal.Facteur);
            }
            avantEnsemble = null;
            Mode = ModeDeCadrage.Lieu;
        }

        public int BandeDuHeros => Promenade.Initialisee ? Math.Min(Math.Max(0, BandesOuvertes - 1), Promenade.Bande) : Math.Max(0, BandesOuvertes - 1);
        public bool HerosHorsChamp
        {
            get
            {
                var c = Rendu?.Champ;
                var p = Heros?.Centre;
                return c != null && p != null && (p.X < c.Gauche || p.X >= c.Gauche + c.Largeur || p.Y > c.Haut || p.Y < c.Bas);
            }
        }

        public void RecentrerSurLeHeros()
        {
            if (Heros == null) return;
            avantEnsemble = null;
            if (VueDEnsemble) Choisir(ModeDeCadrage.Lieu);
            Navigation.Poser(Heros.Centre.X, Heros.Centre.Y, true);
            BandeObservee = null;
        }

        void CibleDeVisite(int? bande)
        {
            avantEnsemble = null;
            if (!bande.HasValue) { RecentrerSurLeHeros(); return; }
            Navigation.Poser(Gabarits.X_DU_HEROS, -(bande.Value + 0.5) * Gabarits.HAUTEUR_DE_BANDE);
        }

        public void DeplacerLaCamera(double dx, double dy, bool immediat = true)
        {
            if (Rendu?.Champ == null) return;
            ArreterLeMouvementDeDecouverte();
            QuitterLEnsembleEnLibre();
            Navigation.Poser(Navigation.CibleX + dx, Navigation.CibleY + dy, false, immediat);
            LireLeRegard();
        }

        public void GlisserLaCamera(Vector2 deltaDuPanneau)
        {
            if (cadre?.panel == null || Rendu?.Dimensions == null) return;
            var pixels = Screen.width / cadre.panel.visualTree.worldBound.width / Rendu.Dimensions.Facteur;
            DeplacerLaCamera(-deltaDuPanneau.x * pixels, deltaDuPanneau.y * pixels);
        }

        public void ZoomerLaCamera(double rapport)
        {
            QuitterLEnsembleEnLibre();
            Navigation.Zoomer(rapport);
        }

        void LireLeRegard()
        {
            if (!Navigation.Initialisee) return;
            var bande = Mathf.Clamp((int)(-Navigation.CibleY / Gabarits.HAUTEUR_DE_BANDE), 0, Math.Max(0, BandesOuvertes - 1));
            // Le dernier creux, c'est le fond : null, comme l'entendent le lieu actuel, l'exploration
            // et les mises en scène.
            BandeObservee = bande >= BandesOuvertes - 1 ? (int?)null : bande;
            // Le décalage est celui que le joueur a choisi : suivre le héros (ou l'œuf qui sort sous
            // l'arche), c'est le cadrage ordinaire, sans décalage.
            DecalageDuLieu = Navigation.SuitLeHeros ? 0 : (int)Math.Round(Navigation.CibleX - CentreDuLieu);
        }

        /// Une cavité ouverte se visite ; une cavité fermée se consulte dans Explorer.
        public bool ObserverLaCavite(string id)
        {
            var cavite = RegistreDesCavites.ParId(id);
            if (!vueAJour || Vue == null || cavite == null || cavite.Creux >= BandesOuvertes
                || id != RegistreDesCavites.PASSAGE_DES_LOCHES || Vue.PassageDesLoches != EtatDeCavite.Ouverte) return false;
            Observer(cavite.Creux);
            QuitterLEnsembleEnLibre();
            var centre = PassageDesLoches.Centre;
            Navigation.Poser(centre.X, centre.Y);
            LireLeRegard();
            return true;
        }

        /// L'appel conserve le regard ; la cible est validée de nouveau contre la vue réelle.
        public bool FaireVenirLeHeros()
        {
            if (Vue == null || Heros == null || Heros.EnRenouveau || !Promenade.Initialisee) return false;
            var bande = Mathf.Clamp(BandeObservee ?? BandeDuHeros, 0, BandesOuvertes - 1);
            var x = Gabarits.X_DU_HEROS;
            var y = -(bande + 0.5) * Gabarits.HAUTEUR_DE_BANDE;
            // Seul le petit corps tient dans le goulet des loches ; les autres restent dans son creux.
            if (bande == PassageDesLoches.CREUX && Vue.PassageDesLoches == EtatDeCavite.Ouverte
                && Navigation.CibleX > Puits.BordDroit((int)y) && Vue.Heros.Stade == 0)
            {
                var centre = PassageDesLoches.Centre;
                x = centre.X;
                y = centre.Y - 2;
            }
            else if (bande < NoueElargie.Creux && ExtensionDeLaNoue > 0 && Navigation.CibleX < 0)
                x = 30 - ExtensionDeLaNoue / 2;
            // Détacher même si le suivi était actif : l'appel ne tire jamais la caméra.
            Navigation.Poser(Navigation.CibleX, Navigation.CibleY);
            trajetDemande = true;
            Promenade.Rejoindre(new PointDeNage(x, y), Gabarits.X_DU_HEROS);
            prochainePromenade = Time.timeAsDouble + 20;
            return true;
        }

        void AnimerLaPromenade(double horloge)
        {
            if (Vue == null || Heros == null || Vue.Paliers.Count == 0) return;
            var bandes = Vue.Paliers.Count;
            var vie = Vue.Heros.Renaissances;
            var fond = new PointDeNage(Gabarits.X_DU_HEROS, -(bandes - 0.5) * Gabarits.HAUTEUR_DE_BANDE);
            // Une descente ouvre un seul creux : un saut plus grand est une autre partie (une
            // sauvegarde rechargée), où le héros est déjà au fond, pas en route depuis le haut.
            if (!Promenade.Initialisee || vie != vieDeLaPromenade || bandes < bandesDeLaPromenade || bandes > bandesDeLaPromenade + 1)
            {
                if (vieDeLaPromenade >= 0)
                {
                    Mode = ModeDeCadrage.Lieu;
                    avantEnsemble = null;
                    Navigation.ReglerLeZoom(1);
                }
                Promenade.Replacer(fond);
                Navigation.Poser(fond.X, fond.Y, true, true);
                prochainePromenade = horloge + 12;
            }
            else if (bandes > bandesDeLaPromenade)
            {
                trajetDemande = true;
                Promenade.Rejoindre(fond, Gabarits.X_DU_HEROS);
            }
            vieDeLaPromenade = vie;
            bandesDeLaPromenade = bandes;
            if (Heros.EnRenouveau) return;
            if (MouvementReduitPermis() && !trajetDemande && Promenade.EnRoute) Promenade.Replacer(Promenade.Position);
            if (!Promenade.EnRoute && horloge >= prochainePromenade && !MouvementReduitPermis())
            {
                // Visites lentes des creux ouverts et de leurs habitants, déterministes et locales.
                trajetDemande = false;
                numeroDePromenade++;
                if (Promenade.Bande <= 0) sensPromenade = 1;
                else if (Promenade.Bande >= bandes - 1) sensPromenade = -1;
                var bande = Math.Max(0, Math.Min(bandes - 1, Promenade.Bande + sensPromenade));
                var x = numeroDePromenade % 2 == 0 ? 160 : Gabarits.X_DU_HEROS;
                var cible = new PointDeNage(x, -(bande + 0.5) * Gabarits.HAUTEUR_DE_BANDE);
                if (numeroDePromenade % 4 == 0 && Vue.PassageDesLoches == EtatDeCavite.Ouverte && Vue.Heros.Stade == 0)
                    cible = new PointDeNage(PassageDesLoches.Centre.X, PassageDesLoches.Centre.Y - 2);
                else if (numeroDePromenade % 3 == 0 && ExtensionDeLaNoue > 0 && bande < NoueElargie.Creux)
                    cible = new PointDeNage(30 - ExtensionDeLaNoue / 2, cible.Y);
                Promenade.Rejoindre(cible, Gabarits.X_DU_HEROS);
                prochainePromenade = horloge + 18 + Vue.Heros.Stade * 3;
            }
            var avant = Promenade.Position;
            var enRoute = Promenade.EnRoute;
            Promenade.Avancer(Time.unscaledDeltaTime);
            if (Promenade.Position.X != avant.X) Heros.VersLaDroite = Promenade.Position.X > avant.X;
            if (enRoute && !Promenade.EnRoute) prochainePromenade = Math.Max(prochainePromenade, horloge + 8);
            Heros.PositionLibre = Promenade.Position;
            Heros.EclairerLaBande(BandeDuHeros);
        }

        void Cadrer()
        {
            if (!TailleDuCadre(out var largeur, out var hauteur) || Vue == null) return;
            var bandes = BandesOuvertes;
            if (bandes <= 0) return;
            var extension = ExtensionDeLaNoue;
            var normal = Cadrage.Dimensions(largeur, hauteur);
            if (normal == null) return;
            DimensionsDuRendu dimensions;
            if (VueDEnsemble) dimensions = Cadrage.DimensionsDEnsemble(largeur, hauteur, bandes, Cadrage.LargeurDEnsemble(extension));
            else
            {
                // Facteur entier : le pixel art reste net. Le centre, lui, se déplace en continu.
                var k = Math.Max(1, (int)Math.Round(normal.Facteur * Navigation.Zoom));
                k = Math.Min(k, Math.Max(1, largeur / Cadrage.LARGEUR_DU_HEROS_DE_PRES));
                dimensions = new DimensionsDuRendu(k, Math.Max(1, largeur / k), Math.Max(1, hauteur / k), normal.Rapproche, Mode == ModeDeCadrage.Heros);
            }
            if (Rendu.Redimensionner(dimensions)) affichee = default;
            if (!Navigation.Initialisee)
            {
                var initial = Cadrage.CadrerSur(dimensions, BandeObservee, bandes, bandes + Vue.Roches.Count);
                Navigation.Poser(initial.Gauche + initial.Largeur / 2.0, initial.Haut - initial.Hauteur / 2.0, true, true);
            }
            if (refaireLeCadre)
            {
                refaireLeCadre = false;
                if (VueDEnsemble)
                {
                    avantEnsemble = new PointDeNage(Navigation.CibleX, Navigation.CibleY);
                    suiviAvantEnsemble = Navigation.SuitLeHeros;
                    Navigation.Poser(Cadrage.CentreDEnsemble(extension), -bandes * Gabarits.HAUTEUR_DE_BANDE / 2.0);
                }
                else if (avantEnsemble.HasValue)
                {
                    Navigation.Poser(avantEnsemble.Value.X, avantEnsemble.Value.Y, suiviAvantEnsemble);
                    avantEnsemble = null;
                }
            }
            if (Navigation.SuitLeHeros && Heros != null)
                Navigation.Poser(Heros.XDeLaSortie ?? Heros.Centre.X, Heros.Centre.Y, true);
            // La largeur de la Noue est permise seulement dans ses creux ouverts.
            var regardee = Mathf.Clamp((int)(-Navigation.CibleY / Gabarits.HAUTEUR_DE_BANDE), 0, Math.Max(0, bandes - 1));
            var bords = regardee < NoueElargie.Creux || VueDEnsemble ? NoueElargie.Bords(extension) : BordsDuDecor.ORDINAIRES;
            var champ = Navigation.Avancer(Time.unscaledDeltaTime, dimensions.Largeur, dimensions.Hauteur, bandes, bords, MouvementReduitPermis());
            if (decalageAuto != 0 && !MouvementReduitPermis())
                champ = champ with { Gauche = Cadrage.GaucheBornee(champ.Gauche + decalageAuto, champ.Largeur, bords) };
            Rendu.Cadrer(champ);
            LireLeRegard();
            var visibles = Cadrage.BandesVisibles(champ, bandes);
            if (visibles.Premiere != premiereVisible || visibles.Derniere != derniereVisible)
            {
                Nageurs.Animer(Time.timeAsDouble, visibles.Premiere, visibles.Derniere, EtatDesTribus, Reactions);
                FauneDAmbiance.Animer(Time.timeAsDouble, visibles.Premiere, visibles.Derniere, Reactions.EnCours);
            }
            (premiereVisible, derniereVisible) = visibles;
            Eclairage.Activer(premiereVisible, derniereVisible);
            Voile.Couvrir(champ);
            var observee = Mathf.Clamp((int)(-Navigation.Y / Gabarits.HAUTEUR_DE_BANDE), 0, Math.Max(0, bandes - 1));
            var lieu = Vue.Paliers[observee].Assise;
            if (lieu != ambianceObservee) { ambianceObservee = lieu; JoueurDeSons.Lieu(lieu, Time.timeAsDouble); }
            if (Rendu.Texture != null && cadre?.panel != null && affichee != (dimensions, largeur, hauteur)) Afficher(largeur, hauteur);
        }
    }
}
