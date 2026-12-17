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
        int numeroDePromenade;
        string ambianceObservee;
        PointDeNage? avantEnsemble;
        bool suiviAvantEnsemble;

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
            if (VueDEnsemble) { avantEnsemble = null; Mode = ModeDeCadrage.Lieu; }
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
            if (VueDEnsemble) { Mode = ModeDeCadrage.Lieu; avantEnsemble = null; }
            Navigation.Zoomer(rapport);
        }

        void LireLeRegard()
        {
            if (!Navigation.Initialisee) return;
            var bande = Mathf.Clamp((int)(-Navigation.CibleY / Gabarits.HAUTEUR_DE_BANDE), 0, Math.Max(0, BandesOuvertes - 1));
            BandeObservee = Navigation.SuitLeHeros && BandeDuHeros == BandesOuvertes - 1 ? (int?)null : bande;
            DecalageDuLieu = (int)Math.Round(Navigation.CibleX - CentreDuLieu);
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
                y = centre.Y;
            }
            else if (bande < NoueElargie.Creux && ExtensionDeLaNoue > 0 && Navigation.CibleX < 0)
                x = 30 - ExtensionDeLaNoue / 2;
            // Détacher même si le suivi était actif : l'appel ne tire jamais la caméra.
            Navigation.Poser(Navigation.CibleX, Navigation.CibleY);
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
            if (!Promenade.Initialisee || vie != vieDeLaPromenade || bandes < bandesDeLaPromenade)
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
            else if (bandes > bandesDeLaPromenade) Promenade.Rejoindre(fond, Gabarits.X_DU_HEROS);
            vieDeLaPromenade = vie;
            bandesDeLaPromenade = bandes;
            if (Heros.EnRenouveau) return;
            if (!Promenade.EnRoute && horloge >= prochainePromenade && !MouvementReduitPermis())
            {
                // Visites lentes des creux ouverts et de leurs habitants, déterministes et locales.
                numeroDePromenade++;
                var bande = Math.Max(0, Math.Min(bandes - 1, Promenade.Bande + (numeroDePromenade % 2 == 0 ? 1 : -1)));
                var x = numeroDePromenade % 2 == 0 ? 160 : Gabarits.X_DU_HEROS;
                var cible = new PointDeNage(x, -(bande + 0.5) * Gabarits.HAUTEUR_DE_BANDE);
                if (numeroDePromenade % 4 == 0 && Vue.PassageDesLoches == EtatDeCavite.Ouverte && Vue.Heros.Stade == 0)
                    cible = new PointDeNage(PassageDesLoches.Centre.X, PassageDesLoches.Centre.Y);
                else if (numeroDePromenade % 3 == 0 && ExtensionDeLaNoue > 0 && bande < NoueElargie.Creux)
                    cible = new PointDeNage(30 - ExtensionDeLaNoue / 2, cible.Y);
                Promenade.Rejoindre(cible, Gabarits.X_DU_HEROS);
                prochainePromenade = horloge + 18 + Vue.Heros.Stade * 3;
            }
            Promenade.Avancer(Time.unscaledDeltaTime);
            Heros.PositionLibre = Promenade.Position;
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
                Navigation.Poser(Heros.Centre.X, Heros.Centre.Y, true);
            // La largeur de la Noue est permise seulement dans ses creux ouverts.
            var regardee = Mathf.Clamp((int)(-Navigation.CibleY / Gabarits.HAUTEUR_DE_BANDE), 0, Math.Max(0, bandes - 1));
            var bords = regardee < NoueElargie.Creux || VueDEnsemble ? NoueElargie.Bords(extension) : BordsDuDecor.ORDINAIRES;
            var champ = Navigation.Avancer(Time.unscaledDeltaTime, dimensions.Largeur, dimensions.Hauteur, bandes, bords, MouvementReduitPermis());
            Rendu.Cadrer(champ);
            LireLeRegard();
            (premiereVisible, derniereVisible) = Cadrage.BandesVisibles(champ, bandes);
            Eclairage.Activer(premiereVisible, derniereVisible);
            Voile.Couvrir(champ);
            var observee = Mathf.Clamp((int)(-Navigation.Y / Gabarits.HAUTEUR_DE_BANDE), 0, Math.Max(0, bandes - 1));
            var lieu = Vue.Paliers[observee].Assise;
            if (lieu != ambianceObservee) { ambianceObservee = lieu; JoueurDeSons.Lieu(lieu, Time.timeAsDouble); }
            if (Rendu.Texture != null && cadre?.panel != null && affichee != (dimensions, largeur, hauteur)) Afficher(largeur, hauteur);
        }
    }
}
