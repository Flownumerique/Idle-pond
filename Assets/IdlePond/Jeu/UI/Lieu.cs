using System;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// L'étiquette posée sur la mare, en haut à gauche : le nom du lieu et jusqu'où l'on a
    /// creusé. Jamais « palier » (§3) : une profondeur en brasses.
    /// </summary>
    public sealed class Lieu
    {
        readonly Label nom;
        readonly Label profondeur;
        readonly Func<Scene.SceneDeLaMare> scene;

        /// `scene` : celle qu'on regarde (tickets #28, #55). Le HUD dit le lieu OBSERVÉ, pas le
        /// plus bas atteint : remonté voir la surface, on lit « à fleur d'eau ».
        public Lieu(VisualElement racine, Func<Scene.SceneDeLaMare> scene = null)
        {
            this.scene = scene;
            nom = Elements.Texte("titre base", "", "lieu-nom");
            profondeur = Elements.Texte("doux sm lieu-profondeur", "", "lieu-profondeur");
            racine.Add(nom);
            racine.Add(profondeur);
        }

        /// La profondeur que l'étiquette décrit : celle qu'on observe, bornée aux creux
        /// ouverts ; à défaut, le fond.
        public static int ProfondeurLue(EtatJeu etat, int? observee)
        {
            var fond = Math.Max(0, etat.Cycle.PaliersOuverts - 1);
            return observee.HasValue ? Math.Max(0, Math.Min(fond, observee.Value)) : fond;
        }

        public void Rafraichir(EtatJeu etat)
        {
            var lue = ProfondeurLue(etat, scene?.Invoke()?.BandeObservee);
            Elements.Poser(nom, Format.NomDeLAssiseCapitale(Assises.DuPalier(lue).Id));
            Elements.Poser(profondeur, Format.Profondeur(lue));
        }
    }

    /// <summary>
    /// La pierre (2026-12-02, spec « la fin ») : quand tout est creusé, « Dédier à la pierre »
    /// prend la place de « Creuser plus bas ». Sa jauge se remplit avec la mare ; il s'allume
    /// quand elle est pleine. En dessous, le compte des offrandes, qui ne redescend jamais.
    /// </summary>
    public sealed class OffrandeALaPierre
    {
        readonly VisualElement racine;
        readonly BoutonDAchat bouton;
        readonly Label compte;

        public OffrandeALaPierre(VisualElement racine, Action surOffrande)
        {
            this.racine = racine;
            bouton = new BoutonDAchat("bouton-dedier", E.DEDIER, surOffrande);
            bouton.Racine.name = "bouton-dedier";
            racine.Add(bouton.Racine);
            compte = Elements.Texte("doux sm pierre-compte");
            racine.Add(compte);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var atteinte = Pierre.Atteinte(etat);
            Elements.Montrer(racine, atteinte);
            if (!atteinte) return;
            var contenance = Economie.Contenance(etat);
            Elements.Poser(bouton.Cout, E.DEDIER_QUAND_PLEINE);
            bouton.Progresser(etat.Cycle.ManaCourant, contenance);
            bouton.Regler(Pierre.PeutDedier(etat));
            var offrandes = etat.Permanent.Offrandes;
            Elements.Montrer(compte, offrandes > 0);
            Elements.Poser(compte, Format.Offrandes(offrandes));
        }
    }

    /// <summary>
    /// Le bouton « Creuser plus bas », posé sur la mare au-dessus du dock : c'est le geste
    /// qui fait progresser, il se voit sans ouvrir de tiroir. Il suit la règle des achats —
    /// éteint quand on ne peut pas payer, jamais caché pour ça — et ne disparaît que quand
    /// il n'y a plus de roche à ouvrir.
    /// </summary>
    public sealed class Creusement
    {
        readonly VisualElement racine;
        readonly BoutonDAchat bouton;
        readonly Label apercu;
        readonly VisualElement autreAchat;
        readonly Label libelleDeLAutreAchat;

        /// Deux touchers plus rapprochés que ceci ne font qu'une descente (ticket #22) : un double
        /// toucher ne dépense qu'une fois. Au-delà, chaque toucher compte — « La file » en a besoin.
        public const double ECART_ENTRE_DEUX_DESCENTES_S = 0.6;
        readonly Func<double> horloge;
        double dernierToucher = double.NegativeInfinity;

        /// `surAutreAchat` : toucher l'autre achat proposé ouvre Espèces, où il se fait.
        /// `horloge` : le temps en secondes (par défaut, celui de Unity, sans échelle).
        readonly LienDeReduction moinsCher;

        /// `surReductions` (ticket #32) : ouvre le volet qui compare ce qui rend Creuser moins cher.
        public Creusement(VisualElement racine, Action surCreusement, Action surAutreAchat = null, Func<double> horloge = null,
            Action surReductions = null)
        {
            this.racine = racine;
            this.horloge = horloge ?? (() => UnityEngine.Time.unscaledTimeAsDouble);
            var creuser = surCreusement;
            surCreusement = () =>
            {
                var maintenant = this.horloge();
                if (maintenant - dernierToucher < ECART_ENTRE_DEUX_DESCENTES_S) return;
                dernierToucher = maintenant;
                creuser?.Invoke();
            };
            // Au-dessus du bouton, ce que les deux achats feraient (ticket #19, 2026-12-07) : la
            // descente (où, le débit avant/après, ce qu'il manque), puis le cran le moins cher.
            // Les lire ne dépense rien. Le bouton reste à sa place : le bloc pousse vers le haut.
            var apercus = Elements.Conteneur("creuser-apercus", "creuser-apercus");
            apercu = Elements.Texte("xs creuser-apercu", "", "creuser-apercu");
            apercus.Add(apercu);
            autreAchat = Elements.Conteneur("lien creuser-autre-achat", "creuser-autre-achat");
            libelleDeLAutreAchat = Elements.Texte("xs");
            autreAchat.Add(libelleDeLAutreAchat);
            autreAchat.AddManipulator(new Clickable(() => surAutreAchat?.Invoke()));
            apercus.Add(autreAchat);
            racine.Add(apercus);
            bouton = new BoutonDAchat("bouton-creuser", E.CREUSER, surCreusement);
            racine.Add(bouton.Racine);
            moinsCher = new LienDeReduction("creuser-moins-cher", E.POUR_CREUSER, Reductions.PourCreuser, surReductions);
            racine.Add(moinsCher.Racine);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var toutEstCreuse = Economie.ToutEstCreuse(etat);
            Elements.Montrer(racine, !toutEstCreuse);
            if (toutEstCreuse) return;
            var cout = Economie.CoutDeDescente(etat, etat.Cycle.PaliersOuverts);
            Elements.Poser(bouton.Cout, Format.Cout(cout));
            // La percée (2026-11-25) : le bouton dit vers quel lieu on perce, ou quelles tribus
            // il faut encore rallier pour qu'elles suivent.
            var cible = etat.Cycle.PaliersOuverts;
            var manquent = Economie.TribusARallierPourPercer(etat);
            // Ticket #56 : la cause, sous le bouton. Le libellé dit déjà les tribus à rallier.
            // Allumé quand le geste fait quelque chose : creuser, ou, avec « La file », demander
            // le creux d'avance. Le réducteur tranche, l'écran ne recopie pas sa règle.
            var disponibilite = manquent.Count > 0 ? Disponibilites.SousCondition(cout, null) : Disponibilites.EnMana(etat, cout);
            if (!ReferenceEquals(Reducteur.DemanderUnCreux(etat), etat)) disponibilite = disponibilite with { Cause = CauseDeBlocage.Aucune };
            bouton.Expliquer(disponibilite);
            var demandes = etat.Cycle.CreuxDemandes;
            string libelle;
            if (manquent.Count > 0)
                libelle = Format.Remplir(E.RALLIER_POUR_PERCER, string.Join(E.ET, manquent.Select(e => Format.NomDeLEspece(e.Id))));
            else if (Economie.EstUnePercee(cible))
                libelle = Format.Remplir(E.PERCER_VERS, Format.NomDeLAssise(Assises.DuPalier(cible).Id));
            else
                libelle = demandes > 0 ? Format.Remplir(E.CREUSER_EN_ATTENTE, demandes) : E.CREUSER;
            Elements.Poser(bouton.Libelle, libelle);
            Apercevoir(etat);
            moinsCher.Rafraichir(etat);
        }

        void Apercevoir(EtatJeu etat)
        {
            var descente = Apercus.DeLaDescente(etat);
            Elements.Montrer(apercu, descente != null);
            if (descente != null)
            {
                var texte = Format.Remplir(E.APERCU, Format.Profondeur(descente.Apres), Format.Debits(descente));
                // Ce qui manque est dit sous le bouton, avec l'attente (ticket #56) : pas deux fois.
                Elements.Poser(apercu, texte);
            }

            // L'autre achat : le cran (ou le banc à convaincre) le moins cher des lieux atteints.
            Espece choisie = null;
            Apercus.Apercu meilleur = null;
            foreach (var espece in Especes.Toutes)
            {
                if (espece.Palier >= etat.Cycle.PaliersOuverts) continue;
                var a = Apercus.DeLEspece(etat, espece, parLot: false);
                if (a == null || (meilleur != null && !a.Cout.Lt(meilleur.Cout))) continue;
                meilleur = a;
                choisie = espece;
            }
            Elements.Montrer(autreAchat, meilleur != null);
            if (meilleur == null) return;
            var achat = meilleur.Avant == 0
                ? Format.Remplir(E.APERCU_A_RALLIER, Format.Cout(meilleur.Cout))
                : Format.Remplir(E.APERCU_MONTER, Format.NomDeLEspece(choisie.Id), meilleur.Apres, Format.Cout(meilleur.Cout));
            if (descente != null) achat = Format.Remplir(E.APERCU_OU, achat);
            Elements.Poser(libelleDeLAutreAchat, Format.Remplir(E.APERCU, achat, Format.Debits(meilleur)));
        }
    }
}
