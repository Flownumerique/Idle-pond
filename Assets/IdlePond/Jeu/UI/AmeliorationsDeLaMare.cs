using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Une liste de bonus payés en mana (ticket #32, arbitrage du 2026-12-09) : les bonus d'un
    /// lieu dans Mare → Améliorations, les techniques chez le héros. Chaque rangée dit le nom,
    /// la portée (le lieu, ou « Tous les lieux »), le niveau, le prix, et l'effet RÉEL d'un rang
    /// de plus sur le geste qu'il touche (`Reductions.De`, toutes les autres réductions
    /// comprises). Aucune règle ici : ouvert, prix, maximum, tout vient d'`Economie`.
    ///
    /// Les rangées sont créées une fois puis mises à jour, comme celles des espèces.
    /// </summary>
    public sealed class ListeDeBonus
    {
        sealed class Rangee
        {
            public Bonus Bonus;
            public VisualElement Racine;
            public Label Niveau;
            public VisualElement Remplissage;
            public Label Effet;
            /// #30 : ce que le prochain achat change dans la Noue (ses améliorations seulement).
            public Label DansLeLieu;
            public Label Indice;
            public Label Max;
            public BoutonDAchat Achat;
        }

        readonly List<Rangee> rangees = new List<Rangee>();

        public VisualElement Racine { get; }

        public ListeDeBonus(IEnumerable<Bonus> bonus, Action<string> surAchat)
        {
            Racine = Elements.Conteneur("liste");
            foreach (var b in bonus) Racine.Add(CreerRangee(b, surAchat));
        }

        static string[] IconeDu(GenreDeBonus genre)
        {
            switch (genre)
            {
                case GenreDeBonus.Production: return Icones.GOUTTE;
                case GenreDeBonus.Confort: return Icones.SABLIER;
                case GenreDeBonus.Verbe: return Icones.ENGRENAGE;
                default: return Icones.BAISSE;
            }
        }

        VisualElement CreerRangee(Bonus bonus, Action<string> surAchat)
        {
            var texte = Textes.DuBonus(bonus.Id);
            var rangee = new Rangee { Bonus = bonus };
            rangee.Racine = Elements.Conteneur("rangee-espece rangee-bonus", "bonus-" + bonus.Id);

            var vignette = Elements.Conteneur("vignette vignette-bonus");
            vignette.Add(new Icone(IconeDu(bonus.Genre)));
            rangee.Racine.Add(vignette);

            var infos = Elements.Conteneur("rangee-espece-infos");
            var tete = Elements.Conteneur("rangee-bonus-tete");
            tete.Add(Elements.Texte("titre base", texte.Nom));
            tete.Add(Elements.Texte("xs etiquette-de-genre", bonus.Assise == null
                ? E.PORTEE_PARTOUT : Format.NomDeLAssiseCapitale(bonus.Assise)));
            infos.Add(tete);
            infos.Add(Elements.Texte("doux sm", Format.Remplir(texte.Effet, Format.Pourcent(bonus.Part))));
            var rail = Elements.Conteneur("rail-de-seuil");
            rangee.Remplissage = Elements.Conteneur("rail-de-seuil-remplissage");
            rail.Add(rangee.Remplissage);
            infos.Add(rail);
            rangee.Niveau = Elements.Texte("chiffre doux xs", "", "bonus-niveau-" + bonus.Id);
            infos.Add(rangee.Niveau);
            rangee.Effet = Elements.Texte("chiffre mana sm bonus-effet", "", "bonus-effet-" + bonus.Id);
            infos.Add(rangee.Effet);
            rangee.DansLeLieu = Elements.Texte("souffle-doux xs bonus-dans-le-lieu", "", "dans-le-lieu-" + bonus.Id);
            Elements.Montrer(rangee.DansLeLieu, false);
            infos.Add(rangee.DansLeLieu);
            rangee.Indice = Elements.Texte("tu xs");
            infos.Add(rangee.Indice);
            rangee.Racine.Add(infos);

            var id = bonus.Id;
            rangee.Achat = new BoutonDAchat("bouton-compact", E.ACHETER, () => surAchat(id));
            rangee.Racine.Add(rangee.Achat.Racine);
            rangee.Achat.PoserLaRaisonDans(infos);
            rangee.Max = Elements.Texte("chiffre mana base bonus-max", E.AU_MAXIMUM);
            rangee.Racine.Add(rangee.Max);

            rangees.Add(rangee);
            return rangee.Racine;
        }

        /// L'effet d'un rang de plus, écrit : le geste touché, avant » après ; ou son coût
        /// actuel quand rien ne change (fermé, au maximum). Null : rien de chiffrable.
        static string EffetEcrit(Reductions.Reduction r)
        {
            if (r == null) return null;
            var change = r.Ouvert && !r.AuMaximum && (r.Apres.Lt(r.Avant) || r.Apres.Gt(r.Avant));
            var avant = Format.Cout(r.Avant);
            var apres = Format.Cout(r.Apres);
            var nom = r.Espece != null ? Format.NomDeLEspece(r.Espece.Id) : null;
            switch (r.Bonus.Terme)
            {
                case TermeDeFormule.CoutCreuser:
                    return change ? Format.Remplir(E.REDUCTION_CREUSER, avant, apres) : Format.Remplir(E.REDUCTION_CREUSER_ACTUEL, avant);
                case TermeDeFormule.CoutNiveau:
                    return change ? Format.Remplir(E.REDUCTION_AMELIORER, nom, avant, apres) : Format.Remplir(E.REDUCTION_AMELIORER_ACTUEL, nom, avant);
                case TermeDeFormule.CoutDeblocage:
                    return change ? Format.Remplir(E.REDUCTION_ACCUEILLIR, nom, avant, apres) : Format.Remplir(E.REDUCTION_ACCUEILLIR_ACTUEL, nom, avant);
                case TermeDeFormule.CoutCroissance:
                    return change ? Format.Remplir(E.REDUCTION_GRANDIR, avant, apres) : Format.Remplir(E.REDUCTION_GRANDIR_ACTUEL, avant);
                case TermeDeFormule.MultiplicateurDeLieu:
                    return change
                        ? Format.Remplir(E.REDUCTION_CAPTER, Format.Montant(r.Avant), Format.Montant(r.Apres))
                        : Format.Remplir(E.REDUCTION_CAPTER_ACTUEL, Format.Montant(r.Avant));
                default:
                    return null;
            }
        }

        /// <summary>
        /// #30 : l'aperçu, dans la Noue, du prochain rang d'une de ses améliorations — ce qu'il
        /// ajoute au lieu, et s'il franchit un pas d'élargissement (`NoueElargie.SEUILS_D_EXTENSION`,
        /// sur la somme des rangs des quatre) ou combien il en reste avant le prochain. Null hors de
        /// la Noue, ou au maximum. Rien ne s'achète ni ne change ici.
        /// </summary>
        public static string ApercuDansLeLieu(EtatJeu etat, Bonus bonus)
        {
            string ajout = bonus.Id switch
            {
                Scene.NoueElargie.VASE => E.DANS_LA_NOUE_VASE,
                Scene.NoueElargie.HERBIER => E.DANS_LA_NOUE_HERBIER,
                Scene.NoueElargie.RACINES => E.DANS_LA_NOUE_RACINES,
                Scene.NoueElargie.EAU_CALME => E.DANS_LA_NOUE_EAU_CALME,
                _ => null,
            };
            if (ajout == null || Economie.BonusAuMaximum(etat, bonus)) return null;
            var rangs = Scene.NoueElargie.Lire(etat.Cycle.Bonus).Rangs;
            var seuils = Scene.NoueElargie.SEUILS_D_EXTENSION;
            for (var pas = 0; pas < seuils.Count; pas++)
            {
                if (rangs + 1 == seuils[pas]) return ajout + " " + E.LA_NOUE_S_ELARGIT[pas];
                if (rangs + 1 < seuils[pas])
                {
                    var reste = seuils[pas] - rangs - 1;
                    return ajout + " " + (reste == 1 ? E.AVANT_D_ELARGIR_UN : Format.Remplir(E.AVANT_D_ELARGIR, reste));
                }
            }
            return ajout;
        }

        /// Un rang qu'on peut acheter là, maintenant : ouvert, pas au maximum, payable.
        public static bool Achetable(EtatJeu etat, Bonus bonus) =>
            Economie.BonusOuvert(etat, bonus) && !Economie.BonusAuMaximum(etat, bonus)
            && etat.Cycle.ManaCourant.Gte(Economie.CoutDeBonus(etat, bonus));

        public void Rafraichir(EtatJeu etat)
        {
            foreach (var rangee in rangees)
            {
                var bonus = rangee.Bonus;
                var rang = Economie.RangDeBonus(etat, bonus.Id);
                var ouvert = Economie.BonusOuvert(etat, bonus);
                var auMax = Economie.BonusAuMaximum(etat, bonus);

                Elements.Marquer(rangee.Racine, "verrouillee", !ouvert);
                Elements.Poser(rangee.Niveau, Format.Remplir(E.REDUCTION_NIVEAU, rang, bonus.RangMax));
                Elements.RegleLaLargeur(rangee.Remplissage, rang / (double)bonus.RangMax);
                var effet = ouvert ? EffetEcrit(Reductions.De(etat, bonus)) : null;
                Elements.Montrer(rangee.Effet, effet != null);
                if (effet != null) Elements.Poser(rangee.Effet, effet);
                Elements.Montrer(rangee.Indice, !ouvert);
                Elements.Montrer(rangee.Max, ouvert && auMax);
                var dansLeLieu = ouvert ? ApercuDansLeLieu(etat, bonus) : null;
                Elements.Montrer(rangee.DansLeLieu, dansLeLieu != null);
                if (dansLeLieu != null) Elements.Poser(rangee.DansLeLieu, dansLeLieu);
                Elements.Montrer(rangee.Achat.Racine, ouvert && !auMax);
                if (!ouvert)
                {
                    Elements.Poser(rangee.Indice, bonus.Assise == null
                        ? Format.Remplir(E.TECHNIQUE_S_OUVRE_A, bonus.MaitriseRequise)
                        : Format.Remplir(E.BONUS_S_OUVRE_A, bonus.MaitriseRequise));
                    continue;
                }
                if (auMax) continue;
                var cout = Economie.CoutDeBonus(etat, bonus);
                Elements.Poser(rangee.Achat.Cout, Format.Cout(cout));
                rangee.Achat.Expliquer(Disponibilites.EnMana(etat, cout));
            }
        }
    }

    /// <summary>
    /// Mare → Améliorations (ticket #32, arbitrage du 2026-12-09) : les bonus d'un lieu, là où
    /// l'on joue. L'onglet s'ouvre sur le lieu actuel — celui que la mare montre, comme
    /// l'étiquette du lieu ; un bonus vaut pour son lieu entier, quel que soit le creux observé.
    /// Des puces mènent aux autres lieux atteints ; un lien (la carte des profondeurs) peut
    /// viser un lieu par son identifiant. Consulter n'achète rien.
    /// </summary>
    public sealed class AmeliorationsDuLieu
    {
        sealed class Page
        {
            public Assise Lieu;
            public VisualElement Puce;
            public VisualElement Racine;
            public ListeDeBonus Liste;
        }

        readonly Func<int?> observee;
        readonly List<Page> pages = new List<Page>();
        readonly Label maitrise;
        readonly VisualElement choixDesLieux;
        public Func<string> TerritoireGere { get; set; }
        /// Le lieu visé par une puce ou un lien ; null : le lieu actuel.
        string vise;

        /// Le lieu dont les améliorations sont montrées (pour les tests et la pastille).
        public string LieuMontre { get; private set; }

        static IEnumerable<Assise> LieuxLivres() => Assises.Toutes.Where(a => a.IndexPremierPalier < Assises.PALIERS_LIVRES);

        /// `observee` : la profondeur que la mare montre (null : le fond), comme pour `Lieu`.
        public AmeliorationsDuLieu(VisualElement racine, Action<string> surAchat, Func<int?> observee = null)
        {
            this.observee = observee ?? (() => null);
            racine.AddToClassList("panneau");

            var puces = Elements.Conteneur("filtres filtres-mana", "ameliorations-lieux");
            choixDesLieux = puces;
            racine.Add(puces);
            racine.Add(Elements.Texte("doux sm debloquer-explique", E.BONUS_DU_LIEU_EXPLIQUE));
            maitrise = Elements.Texte("chiffre doux sm ameliorations-maitrise", "", "ameliorations-maitrise");
            racine.Add(maitrise);
            foreach (var lieu in LieuxLivres())
            {
                var page = new Page { Lieu = lieu };
                var id = lieu.Id;
                page.Puce = Elements.Conteneur("filtre", "ameliorations-lieu-" + id);
                page.Puce.Add(Elements.Texte("sm", Format.NomDeLAssiseCapitale(id)));
                page.Puce.AddManipulator(new Clic(() => Viser(id)));
                puces.Add(page.Puce);
                page.Liste = new ListeDeBonus(RegistreDesBonus.DuLieu(id), surAchat);
                page.Racine = page.Liste.Racine;
                page.Racine.name = "ameliorations-de-" + id;
                racine.Add(page.Racine);
                pages.Add(page);
            }
        }

        /// Le lieu actuel : celui de la profondeur que la mare montre.
        public static string LieuActuel(EtatJeu etat, int? observee) =>
            Assises.DuPalier(Lieu.ProfondeurLue(etat, observee)).Id;

        static bool Atteint(EtatJeu etat, Assise lieu) => lieu.IndexPremierPalier < etat.Cycle.PaliersOuverts;

        /// Vise un lieu (null : revenir au lieu actuel). Rien n'est acheté.
        public void Viser(string lieu)
        {
            vise = lieu;
            if (dernier != null) Rafraichir(dernier);
        }

        string LieuAMontrer(EtatJeu etat)
        {
            var souhaite = TerritoireGere != null ? TerritoireGere() : vise;
            var page = souhaite != null ? pages.FirstOrDefault(p => p.Lieu.Id == souhaite) : null;
            if (page != null && Atteint(etat, page.Lieu)) return souhaite;
            return LieuActuel(etat, observee());
        }

        /// Un bonus du lieu montré qu'on peut payer : le point de l'onglet.
        public bool UneAchetable(EtatJeu etat)
        {
            var lieu = LieuAMontrer(etat);
            return RegistreDesBonus.DuLieu(lieu).Any(b => ListeDeBonus.Achetable(etat, b));
        }

        EtatJeu dernier;

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;
            LieuMontre = LieuAMontrer(etat);
            Elements.Montrer(choixDesLieux, TerritoireGere == null && pages.Count(p => Atteint(etat, p.Lieu)) > 1);
            foreach (var page in pages)
            {
                var montre = page.Lieu.Id == LieuMontre;
                Elements.Montrer(page.Puce, Atteint(etat, page.Lieu));
                Elements.Marquer(page.Puce, "actif", montre);
                Elements.Montrer(page.Racine, montre);
                if (!montre) continue;
                page.Liste.Rafraichir(etat);
                Elements.Poser(maitrise, Format.Remplir(E.CARTE_MAITRISE, Economie.MaitriseDuLieu(etat, page.Lieu), page.Lieu.NombreDePaliers));
            }
        }
    }

    /// <summary>
    /// Le tiroir Mare en deux onglets (ticket #32, arbitrage du 2026-12-09) : les tribus, et les
    /// améliorations du lieu. Un choix d'écran, gardé le temps de la séance, comme les pages de
    /// l'œuf. Un point couleur mana sur « Améliorations » dit qu'un bonus du lieu est payable :
    /// l'indication liée à l'action, à la place d'une pastille au dock.
    /// </summary>
    public sealed class PagesDeLaMare
    {
        readonly Dictionary<PageDeLaMare, VisualElement> puces = new Dictionary<PageDeLaMare, VisualElement>();
        readonly Dictionary<PageDeLaMare, VisualElement> pages = new Dictionary<PageDeLaMare, VisualElement>();
        readonly Func<EtatJeu, bool> achetable;
        readonly VisualElement point;

        public PageDeLaMare Ouverte { get; private set; } = PageDeLaMare.Tribus;
        public Action<PageDeLaMare> SurChoix { get; set; }

        public PagesDeLaMare(VisualElement tiroir, VisualElement tribus, VisualElement ameliorations, Func<EtatJeu, bool> achetable)
        {
            this.achetable = achetable;
            if (tiroir == null) return;
            var barre = Elements.Conteneur("filtres pages-de-la-mare", "pages-de-la-mare");
            Puce(barre, PageDeLaMare.Tribus, E.PAGE_DE_LA_MARE_TRIBUS, "mare-tribus");
            var puce = Puce(barre, PageDeLaMare.Ameliorations, E.PAGE_DE_LA_MARE_AMELIORATIONS, "mare-ameliorations");
            point = Elements.Conteneur("point-achetable", "mare-ameliorations-point");
            puce.Add(point);
            Elements.Montrer(point, false);
            tiroir.Insert(0, barre);
            pages[PageDeLaMare.Tribus] = tribus;
            pages[PageDeLaMare.Ameliorations] = ameliorations;
            Ouvrir(Ouverte);
        }

        VisualElement Puce(VisualElement barre, PageDeLaMare page, string libelle, string nom)
        {
            var puce = Elements.Conteneur("filtre", nom);
            puce.Add(Elements.Texte("sm", libelle));
            puce.AddManipulator(new Clic(() => { if (SurChoix != null) SurChoix(page); else Ouvrir(page); }));
            barre.Add(puce);
            puces[page] = puce;
            return puce;
        }

        public void Ouvrir(PageDeLaMare page)
        {
            Ouverte = page;
            foreach (var paire in pages)
                if (paire.Value != null) Elements.Montrer(paire.Value, paire.Key == page);
            foreach (var paire in puces) Elements.Marquer(paire.Value, "actif", paire.Key == page);
        }

        public void Rafraichir(EtatJeu etat)
        {
            if (point != null) Elements.Montrer(point, achetable != null && achetable(etat));
        }
    }

    /// <summary>
    /// Les techniques, chez le héros (ticket #32, arbitrage du 2026-12-09) : elles valent pour
    /// tous les lieux, c'est un savoir-faire de l'alevin. Le panneau paraît dès la première
    /// technique ouverte (ou dès qu'un rang en est acquis) et les montre toutes, celles au
    /// maximum comprises, pour comparer et retrouver.
    /// </summary>
    public sealed class TechniquesDuHeros
    {
        readonly VisualElement racine;
        readonly ListeDeBonus liste;

        public TechniquesDuHeros(VisualElement racine, Action<string> surAchat)
        {
            this.racine = racine;
            racine.AddToClassList("panneau");
            racine.Add(Elements.Texte("titre base techniques-titre", E.TECHNIQUES));
            racine.Add(Elements.Texte("doux sm debloquer-explique", E.TECHNIQUES_EXPLIQUE));
            liste = new ListeDeBonus(RegistreDesBonus.Techniques(), surAchat);
            racine.Add(liste.Racine);
            Elements.Montrer(racine, false);
        }

        /// Une technique est-elle ouverte, ou déjà acquise ?
        public static bool Montrees(EtatJeu etat) =>
            RegistreDesBonus.Techniques().Any(b => Economie.BonusOuvert(etat, b) || Economie.RangDeBonus(etat, b.Id) > 0);

        public void Rafraichir(EtatJeu etat)
        {
            var montrees = Montrees(etat);
            Elements.Montrer(racine, montrees);
            if (montrees) liste.Rafraichir(etat);
        }
    }
}
