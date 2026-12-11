using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La carte verticale des profondeurs découvertes (ticket #41), ouverte depuis la vue
    /// d'ensemble (#29). Une ligne par creux ouvert, regroupés par lieu : sa profondeur, le banc
    /// qui y vit (nommé s'il est accueilli, sinon « banc inconnu »), où regarde la caméra et où
    /// est le fond. Toucher une ligne y va (le même état que la visite, #28) ; « Revenir au
    /// fond » ramène à l'alevin. Sous le fond, un seul lieu à venir, anonyme.
    ///
    /// Rien que la caméra : consulter ou choisir ne coûte rien, ne récolte rien, ne découvre rien.
    /// </summary>
    public static class LectureDeLaCarte
    {
        /// `Lieu` : l'id du lieu, posé sur la première ligne de chaque lieu (son en-tête) ;
        /// null sur les suivantes. `Espece` : l'id du banc du creux ; `Accueillie` : on peut le nommer.
        public sealed record Ligne(int Bande, string Lieu, string Espece, bool Accueillie, bool Fond, bool Observee);

        public static IReadOnlyList<Ligne> Lire(EtatJeu etat, int? observee)
        {
            var lignes = new List<Ligne>();
            var ouvertes = Math.Min(etat.Cycle.PaliersOuverts, Constantes.NOMBRE_DE_PALIERS);
            var fond = ouvertes - 1;
            var regardee = observee ?? fond;
            string lieuPrecedent = null;
            for (var b = 0; b < ouvertes; b++)
            {
                var lieu = Assises.DuPalier(b).Id;
                var espece = Paliers.EspeceDuPalier(b);
                var accueillie = espece != null && etat.Cycle.Especes.TryGetValue(espece.Id, out var v) && v.Debloquee;
                lignes.Add(new Ligne(b, lieu != lieuPrecedent ? lieu : null, espece?.Id, accueillie, b == fond, b == regardee));
                lieuPrecedent = lieu;
            }
            return lignes;
        }

        /// <summary>
        /// Où en est un lieu atteint (tickets #41, #32) : sa maîtrise dans cette vie, combien de
        /// ses bonus sont à prendre (ouverts, pas au maximum), et la maîtrise qui ouvre le
        /// prochain. Des comptes, pas des noms : la carte ne dit rien des bonus qu'on n'a pas vus.
        /// </summary>
        public sealed record EtatDuLieu(int Maitrise, int Creux, int BonusAPrendre, int? ProchaineMaitrise);

        public static EtatDuLieu DuLieu(EtatJeu etat, string lieu)
        {
            var assise = Assises.ParId(lieu);
            var bonus = RegistreDesBonus.DuLieu(lieu);
            var aPrendre = 0;
            int? prochaine = null;
            foreach (var b in bonus)
            {
                if (Economie.BonusOuvert(etat, b))
                {
                    if (!Economie.BonusAuMaximum(etat, b)) aPrendre++;
                }
                else
                {
                    var requise = Math.Max(1, b.MaitriseRequise);
                    if (!prochaine.HasValue || requise < prochaine.Value) prochaine = requise;
                }
            }
            return new EtatDuLieu(Economie.MaitriseDuLieu(etat, assise), assise.NombreDePaliers, aPrendre, prochaine);
        }

        /// Combien de bancs un lieu atteint accueille déjà, parmi ses creux ouverts (ticket #41 :
        /// « indiquer les espèces présentes »). Un compte : aucun nom, aucun banc non accueilli.
        public static int Accueillis(EtatJeu etat, string lieu)
        {
            var ouvertes = Math.Min(etat.Cycle.PaliersOuverts, Constantes.NOMBRE_DE_PALIERS);
            var n = 0;
            for (var b = 0; b < ouvertes; b++)
            {
                if (Assises.DuPalier(b).Id != lieu) continue;
                var espece = Paliers.EspeceDuPalier(b);
                if (espece != null && etat.Cycle.Especes.TryGetValue(espece.Id, out var v) && v.Debloquee) n++;
            }
            return n;
        }

        /// Reste-t-il de la roche sous le fond ? Elle se dit « ??? », sans nom ni faune.
        public static bool RocheAVenir(EtatJeu etat) => !Economie.ToutEstCreuse(etat);
    }

    public sealed class CarteDesProfondeurs
    {
        sealed class Rangee
        {
            public VisualElement Racine;
            public Label EnTete;
            public VisualElement Lieu;
            public Label Maitrise;
            public Label Bonus;
            public Label Accueillis;
            /// #41 : la tribu qui voyage vers ce lieu, et quand elle revient.
            public Label Voyage;
            public Label Profondeur;
            public Label Faune;
            public Label Marque;
            public int Bande;
            /// Le lieu de la rangée, posé à chaque rafraîchissement : le lien des bonus le vise.
            public string LieuId;
        }

        readonly VisualElement racine;
        readonly ScrollView liste;
        readonly VisualElement aVenir;
        readonly List<Rangee> rangees = new List<Rangee>();
        readonly Func<Scene.SceneDeLaMare> scene;
        readonly Action<string> surBonus;
        public bool Ouverte { get; private set; }

        /// `surBonus` : ouvre les bonus du lieu de la rangée (ticket #32 ; revue Exploration :
        /// le lien vise ce lieu-là, pas la liste en général), sans rien acheter.
        public CarteDesProfondeurs(VisualElement racine, Func<Scene.SceneDeLaMare> scene, Action<string> surBonus = null)
        {
            this.surBonus = surBonus;
            this.racine = racine;
            this.scene = scene;
            racine.AddToClassList("carte-des-profondeurs");
            var tete = Elements.Conteneur("carte-des-profondeurs-tete");
            tete.Add(Elements.Texte("titre base", E.CARTE_DES_PROFONDEURS));
            var fermer = Elements.Conteneur("carte-des-profondeurs-fermer", "carte-fermer");
            fermer.Add(new Icone(Icones.CROIX));
            fermer.AddManipulator(new Clic(() => Ouvrir(false)));
            tete.Add(fermer);
            racine.Add(tete);
            liste = new ScrollView(ScrollViewMode.Vertical) { name = "carte-liste" };
            liste.AddToClassList("carte-des-profondeurs-liste");
            liste.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            liste.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            racine.Add(liste);
            aVenir = Elements.Conteneur("carte-ligne carte-a-venir", "carte-a-venir");
            aVenir.Add(Elements.Texte("doux sm", E.INCONNU));
            var auFond = Elements.Conteneur("lien carte-au-fond", "carte-au-fond");
            auFond.Add(Elements.Texte("sm", E.VISITE_AU_FOND));
            auFond.AddManipulator(new Clic(() => Aller(null)));
            racine.Add(auFond);
            Elements.Montrer(racine, false);
        }

        public void Ouvrir(bool ouvrir)
        {
            Ouverte = ouvrir;
            Elements.Montrer(racine, ouvrir);
        }

        void Aller(int? bande)
        {
            var s = scene();
            if (s == null) return;
            s.Observer(bande);
            s.MontrerLEnsemble(false);
            Ouvrir(false);
        }

        Rangee Creer(int index)
        {
            var r = new Rangee { Bande = index };
            r.Racine = Elements.Conteneur("carte-ligne", "carte-bande-" + index);
            r.EnTete = Elements.Texte("titre sm carte-lieu");
            r.Profondeur = Elements.Texte("chiffre doux xs carte-profondeur");
            r.Faune = Elements.Texte("sm carte-faune");
            r.Marque = Elements.Texte("xs carte-marque");
            r.Racine.Add(r.EnTete);
            // Sous le nom du lieu : sa maîtrise, ses bonus à prendre, et le lien vers eux.
            r.Lieu = Elements.Conteneur("carte-etat-du-lieu");
            r.Maitrise = Elements.Texte("doux xs carte-maitrise", "", "carte-maitrise-" + index);
            r.Bonus = Elements.Texte("souffle-doux xs carte-bonus", "", "carte-bonus-" + index);
            r.Accueillis = Elements.Texte("doux xs carte-accueillis", "", "carte-accueillis-" + index);
            r.Voyage = Elements.Texte("mana xs carte-voyage", "", "carte-voyage-" + index);
            r.Lieu.Add(r.Maitrise);
            r.Lieu.Add(r.Accueillis);
            r.Lieu.Add(r.Voyage);
            r.Lieu.Add(r.Bonus);
            if (surBonus != null)
            {
                var lien = Elements.Conteneur("lien carte-vers-les-bonus", "carte-vers-les-bonus-" + index);
                lien.Add(Elements.Texte("xs", E.CARTE_BONUS_DU_LIEU));
                lien.AddManipulator(new Clickable(evt =>
                {
                    Ouvrir(false);
                    scene()?.MontrerLEnsemble(false);
                    if (r.LieuId != null) surBonus(r.LieuId);
                    evt.StopPropagation();
                }));
                r.Lieu.Add(lien);
            }
            r.Racine.Add(r.Lieu);
            var ligne = Elements.Conteneur("carte-ligne-corps");
            ligne.Add(r.Profondeur);
            ligne.Add(r.Faune);
            ligne.Add(r.Marque);
            r.Racine.Add(ligne);
            r.Racine.AddManipulator(new Clic(() => Aller(r.Bande)));
            return r;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var s = scene();
            // La carte vit avec la vue d'ensemble : la quitter la referme.
            if (Ouverte && (s == null || !s.VueDEnsemble || etat.Cycle.PaliersOuverts <= 1)) Ouvrir(false);
            if (!Ouverte) return;
            var lignes = LectureDeLaCarte.Lire(etat, s.BandeObservee);
            while (rangees.Count < lignes.Count)
            {
                var r = Creer(rangees.Count);
                rangees.Add(r);
                liste.Add(r.Racine);
            }
            for (var i = 0; i < rangees.Count; i++)
            {
                var r = rangees[i];
                var visible = i < lignes.Count;
                Elements.Montrer(r.Racine, visible);
                if (!visible) continue;
                var l = lignes[i];
                r.LieuId = l.Lieu;
                Elements.Montrer(r.EnTete, l.Lieu != null);
                Elements.Montrer(r.Lieu, l.Lieu != null);
                if (l.Lieu != null)
                {
                    Elements.Poser(r.EnTete, Format.NomDeLAssiseCapitale(l.Lieu));
                    var lieu = LectureDeLaCarte.DuLieu(etat, l.Lieu);
                    Elements.Poser(r.Maitrise, Format.Remplir(E.CARTE_MAITRISE, lieu.Maitrise, lieu.Creux));
                    var accueillis = LectureDeLaCarte.Accueillis(etat, l.Lieu);
                    Elements.Montrer(r.Accueillis, accueillis > 0);
                    if (accueillis > 0) Elements.Poser(r.Accueillis, accueillis == 1 ? E.CARTE_UNE_TRIBU_ACCUEILLIE : Format.Remplir(E.CARTE_TRIBUS_ACCUEILLIES, accueillis));
                    var bonus = lieu.BonusAPrendre > 1 ? Format.Remplir(E.CARTE_BONUS_A_PRENDRE, lieu.BonusAPrendre)
                        : lieu.BonusAPrendre == 1 ? E.CARTE_UN_BONUS_A_PRENDRE
                        : lieu.ProchaineMaitrise.HasValue ? Format.Remplir(E.CARTE_BONUS_S_OUVRE, lieu.ProchaineMaitrise.Value)
                        : null;
                    Elements.Montrer(r.Bonus, bonus != null);
                    if (bonus != null) Elements.Poser(r.Bonus, bonus);
                    // #41 (revue Expéditions) : le voyage en cours, symboliquement, sur son lieu de
                    // destination — sans position simulée, sans lien : la carte ne fait que le dire.
                    var voyage = etat.Cycle.Expedition;
                    var ici = voyage != null && voyage.Assise == l.Lieu;
                    Elements.Montrer(r.Voyage, ici);
                    if (ici) Elements.Poser(r.Voyage, Format.Remplir(E.CARTE_EN_VOYAGE,
                        Format.Capitale(Format.NomDeLEspece(voyage.Espece)), Format.Duree(voyage.SecondesRestantes)));
                }
                Elements.Poser(r.Profondeur, Format.Profondeur(l.Bande));
                Elements.Poser(r.Faune, l.Espece == null ? "" : l.Accueillie ? Format.Capitale(Format.NomDeLEspece(l.Espece)) : E.TRIBU_INCONNUE);
                Elements.Poser(r.Marque, l.Fond ? E.CARTE_FOND : l.Observee ? E.CARTE_ICI : "");
                Elements.Marquer(r.Racine, "carte-observee", l.Observee);
            }
            if (LectureDeLaCarte.RocheAVenir(etat))
            {
                if (aVenir.parent != liste) liste.Add(aVenir);
                aVenir.BringToFront();
            }
            else aVenir.RemoveFromHierarchy();
        }
    }
}
