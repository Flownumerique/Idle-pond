using System;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;
using NoyauRenaissance = IdlePond.Noyau.Renaissance;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// La barre du haut (spec du 2026-10-07, §1) : ce que l'écran garde toujours sous les
    /// yeux. Le mana et son débit, le Souffle, la jauge de contenance — et, une fois « Lire
    /// l'eau » appris, ce que rentrer vaudrait.
    ///
    /// La jauge porte en fantôme, à sa droite, la part de la contenance que l'acquis de séjour
    /// ajoute — `Contenance = ContenanceMana × (1 + AcquisDeSejour)` : ce que rester a déjà
    /// gagné, et que la renaissance fixera. Comme dans `Contenance`, l'eau trouble éteint la
    /// jauge sans rien écrire (GDD §2.4) ; à saturation le débit dit zéro, et pourquoi.
    /// </summary>
    public sealed class Barre
    {
        readonly Label mana;
        readonly Label debit;
        readonly Label toucher;
        readonly Label souffle;
        readonly Label enRentrant;
        readonly VisualElement remplissage;
        readonly VisualElement fantome;
        readonly VisualElement pastilleDuSouffle;
        readonly Label libelleDeLaJauge;
        readonly Revelation.Memoire revelees = new Revelation.Memoire();

        /// `surReglages` : la roue, à droite du Souffle, ouvre et referme le menu pause (2026-12-01) ;
        /// les réglages sont un de ses gestes.
        public Barre(VisualElement racine, Action surReglages)
        {
            var haut = Elements.Conteneur("barre-haut");
            var gauche = Elements.Conteneur("barre-mana");
            var goutte = new Icone(Icones.GOUTTE);
            goutte.AddToClassList("barre-goutte");
            gauche.Add(goutte);
            mana = Elements.Texte("chiffre mana barre-valeur", "", "mana-valeur");
            debit = Elements.Texte("doux sm barre-debit");
            // Ce que rapporte un toucher (guide UI/UX V2 §3, ticket #55), sous le débit : les
            // deux revenus du joueur, lus ensemble, sans ouvrir de fiche.
            toucher = Elements.Texte("doux xs barre-toucher", "", "toucher-valeur");
            var revenus = Elements.Conteneur("barre-revenus");
            revenus.Add(debit);
            revenus.Add(toucher);
            gauche.Add(mana);
            gauche.Add(revenus);
            haut.Add(gauche);

            var pastille = Elements.Conteneur("pastille-souffle", "pastille-souffle");
            pastilleDuSouffle = pastille;
            var etincelle = new Icone(Icones.ETINCELLE);
            etincelle.AddToClassList("pastille-etincelle");
            pastille.Add(etincelle);
            souffle =Elements.Texte("chiffre souffle base", "", "souffle-valeur");
            pastille.Add(souffle);
            pastille.Add(Elements.Texte("souffle-doux xs", E.SOUFFLE));

            // Refonte du 18 décembre : une seule ligne. La réserve (la jauge et son nom) entre
            // le mana et le Souffle ; au téléphone en portrait, le .uss la couche en filet au
            // pied de la barre.
            var reserve = Elements.Conteneur("barre-reserve", "barre-reserve");
            var rail = Elements.Conteneur("jauge barre-jauge");
            fantome = Elements.Conteneur("jauge-fantome");
            remplissage = Elements.Conteneur("jauge-remplissage");
            rail.Add(fantome);
            rail.Add(remplissage);
            reserve.Add(rail);
            // La jauge a un nom (ticket #23) : sans lui, un rail presque vide ne disait rien.
            libelleDeLaJauge = Elements.Texte("doux xs barre-jauge-libelle", "", "jauge-libelle");
            reserve.Add(libelleDeLaJauge);
            haut.Add(reserve);
            // Capacité éteinte (2026-12-21) : plus de réserve à montrer.
            Elements.Montrer(reserve, Constantes.CONTENANCE_ACTIVE);

            var droite = Elements.Conteneur("barre-droite");
            // « Lire l'eau » : ce que rentrer vaudrait, à côté du Souffle, toujours sous les yeux
            // une fois le nœud appris. Hors de la pastille : elle n'apparaît qu'à l'approche
            // d'une renaissance.
            enRentrant = Elements.Texte("souffle xs barre-en-rentrant", "", "souffle-en-rentrant");
            Elements.Montrer(enRentrant, false);
            droite.Add(enRentrant);
            droite.Add(pastille);
            var roue = Elements.Conteneur("barre-reglages", "roue-reglages");
            roue.Add(new Icone(Icones.ENGRENAGE));
            roue.AddManipulator(new Clic(surReglages));
            droite.Add(roue);
            haut.Add(droite);
            racine.Add(haut);
        }

        /// Le solde, au dixième tant qu'un toucher rapporte une fraction de mana (ticket #18) :
        /// chaque toucher doit faire bouger le chiffre.
        public static string TexteDuMana(EtatJeu etat) =>
            Format.ToucherFractionnaire(Economie.ValeurDuToucher(etat))
                ? Format.MontantAuDixieme(etat.Cycle.ManaCourant)
                : Format.Montant(etat.Cycle.ManaCourant);

        /// « +0,1 par toucher » : avec la précision des petits gains (`Format.Production`), pour
        /// qu'un toucher de 0,05 ne s'écrive pas zéro.
        public static string TexteDuToucher(EtatJeu etat) =>
            Format.Remplir(E.PAR_TOUCHER, Format.Production(Economie.ValeurDuToucher(etat)));

        public void Rafraichir(EtatJeu etat)
        {
            var plein = Economie.EstSature(etat);
            var trouble = Economie.EauTroublee(etat);

            Elements.Poser(mana, TexteDuMana(etat));
            Elements.Poser(debit, plein
                ? E.CAPTATION_ARRETEE
                : Format.Remplir(E.DEBIT, Format.Montant(Economie.ProductionTotaleParSeconde(etat))));
            Elements.Marquer(debit, "trouble", plein);
            Elements.Poser(toucher, TexteDuToucher(etat));
            Elements.Poser(souffle, Format.Montant(etat.Permanent.Souffle));
            var lisible = NoyauRenaissance.GainLisible(etat);
            Elements.Montrer(enRentrant, lisible.HasValue);
            if (lisible.HasValue) Elements.Poser(enRentrant, Format.Remplir(E.SOUFFLE_EN_RENTRANT, Format.Montant(lisible.Value)));

            // Le Souffle, à l'approche d'une renaissance seulement (ticket #23) : un zéro à la
            // surface ne disait que ce qu'on n'a pas.
            Elements.Montrer(pastilleDuSouffle, revelees.SouffleUtile(etat));
            if (!Constantes.CONTENANCE_ACTIVE) return;
            Elements.RegleLaLargeur(remplissage, Economie.PartDeContenance(etat));
            Elements.Poser(libelleDeLaJauge, Format.Remplir(E.JAUGE_DE_CONTENANCE, Format.Montant(Economie.Contenance(etat))));
            Elements.Marquer(remplissage, "eau-trouble", trouble);
            var acquis = etat.Cycle.AcquisDeSejour;
            Elements.RegleLaLargeur(fantome, acquis > 0 ? acquis / (1 + acquis) : 0);
        }
    }
}
