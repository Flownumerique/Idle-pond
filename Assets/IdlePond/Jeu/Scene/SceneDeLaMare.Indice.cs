using IdlePond.Noyau.Donnees;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// La mise en scène de l'indice du refuge (`IndiceDuRefuge`, pur) : le mouvement de caméra de
    /// la première découverte, la lueur et la Sève au bord droit, la visite voulue consignée.
    public sealed partial class SceneDeLaMare
    {
        /// Le décalage que la mise en scène ajoute à celui du joueur, le temps du mouvement.
        int decalageAuto;
        double debutDuMouvement = -1;
        int decalageDuDepart;
        int cibleDuMouvement;
        double prochainIndice;
        int bordDeLIndice = int.MinValue;

        /// La lueur de l'indice est allumée (pour les tests).
        public bool IndiceAllume { get; private set; }

        /// Ce que le mouvement ajoute au cadrage du joueur à cet instant, en pixels (pour les tests).
        public int DecalageAutomatique => decalageAuto;

        /// Le mouvement de caméra de la découverte est en cours (pour les tests).
        public bool MouvementDeDecouverte => debutDuMouvement >= 0;

        void AnimerLIndice(double horloge)
        {
            // Une vue à rafraîchir (l'état vient de changer) : on attend qu'elle soit à jour.
            if (partie == null || Vue == null || !vueAJour || Rendu?.Dimensions == null) return;
            var etat = partie.Etat;
            var decouvert = Vue.Egares != PresenceDesEgares.Aucun;
            // La caméra suit d'abord l'éclosion (le réveil au refuge) : l'indice vient après.
            if (!decouvert || !Explorable(out var bords) || Heros?.EnRenouveau == true)
            {
                ArreterLeMouvementDeDecouverte();
                IndiceAllume = false;
                return;
            }
            var d = Rendu.Dimensions;
            var cavite = RegistreDArt.CAVITE_DU_REFUGE;
            // Le cadrage du joueur, sans le mouvement automatique : c'est lui qui compte pour la visite.
            var gaucheDuJoueur = CentreDuLieu - d.Largeur / 2 + Cadrage.DecalageBorne(CentreDuLieu, d.Largeur, bords, DecalageDuLieu, d.Rapproche);
            var vu = IndiceDuRefuge.EnVue(gaucheDuJoueur, d.Largeur, cavite.X, cavite.DemiLargeur);
            if (IndiceDuRefuge.VisiteVoulue(etat, decouvert, vu)) partie.ConsignerUneScene(MisesEnScene.PREMIERE_VISITE_DU_REFUGE);

            if (debutDuMouvement >= 0)
            {
                // Le joueur reprend la main : la caméra s'arrête, il n'est jamais contrarié.
                if (DecalageDuLieu != decalageDuDepart || horloge - debutDuMouvement >= IndiceDuRefuge.DureeDuMouvement) ArreterLeMouvementDeDecouverte();
                else decalageAuto = IndiceDuRefuge.Decalage(horloge - debutDuMouvement, cibleDuMouvement);
            }
            else if (IndiceDuRefuge.MontrerLeRefuge(etat, decouvert, vu, MouvementReduitPermis()))
            {
                var versLaDroite = Cadrage.DecalageBorne(CentreDuLieu, d.Largeur, bords, 1 << 20, d.Rapproche)
                    - Cadrage.DecalageBorne(CentreDuLieu, d.Largeur, bords, DecalageDuLieu, d.Rapproche);
                if (versLaDroite > 0)
                {
                    debutDuMouvement = horloge;
                    decalageDuDepart = DecalageDuLieu;
                    cibleDuMouvement = versLaDroite;
                    partie.ConsignerUneScene(MisesEnScene.DECOUVERTE_DU_REFUGE_MONTREE);
                }
            }

            // La lueur : tant que l'arche n'est pas dans le champ montré.
            var champ = Rendu.Champ;
            var horsChamp = !IndiceDuRefuge.EnVue(champ.Gauche, champ.Largeur, cavite.X, cavite.DemiLargeur);
            IndiceAllume = IndiceDuRefuge.Visible(partie.Etat, decouvert, !horsChamp);
            if (!IndiceAllume)
            {
                // L'arche est en vue (ou visitée) : ce qui restait de la lueur s'éteint avec elle.
                RetoursVisuels?.Retirer(GenreDeGerbe.IndiceDuRefuge, GenreDeGerbe.IndiceFixe);
                bordDeLIndice = int.MinValue;
                return;
            }
            var bord = champ.Gauche + champ.Largeur;
            if (bord != bordDeLIndice)
            {
                // Le champ a glissé : la lueur suit le bord tout de suite, sans traîner derrière.
                RetoursVisuels?.Retirer(GenreDeGerbe.IndiceDuRefuge, GenreDeGerbe.IndiceFixe);
                bordDeLIndice = bord;
                prochainIndice = 0;
            }
            if (horloge < prochainIndice) return;
            prochainIndice = horloge + IndiceDuRefuge.PERIODE_S;
            var arche = NoueElargie.MesureDeLArcheTenue;
            var genre = MouvementReduitPermis() ? GenreDeGerbe.IndiceFixe : GenreDeGerbe.IndiceDuRefuge;
            RetoursVisuels?.Ajouter(new Gerbe(genre, new Pixel(bord - 2, arche.Seuil.Y + arche.Hauteur / 2), horloge));
        }

        void ArreterLeMouvementDeDecouverte()
        {
            debutDuMouvement = -1;
            decalageAuto = 0;
        }
    }
}
