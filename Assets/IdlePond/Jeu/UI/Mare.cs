using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IdlePond.Jeu.Scene;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Ce que la liste des espèces montre (ticket #35).
    public enum FiltreDEspeces { Toutes, LieuActuel, Disponibles }

    /// <summary>
    /// Le tiroir « Espèces » : ceux qui vivent ici, lieu par lieu (maquette du 2026-10-07,
    /// révision 2).
    ///
    /// L'écran ne dit jamais « palier » ni « assise » (§3) : il dit le nom propre du lieu
    /// et une profondeur en brasses. Le joueur ne choisit jamais quelle espèce va où — le
    /// placement est fixé par l'auteur (§4.2). Il convainc, il monte des crans, il creuse.
    ///
    /// Trois états par espèce :
    ///   - atteinte et accueillie : son nom, son niveau, sa production en mana/s (ticket #31 ;
    ///     elle ouvre la table de captation à qui sait compter les siens), la barre vers le
    ///     prochain bonus de production, et « Améliorer » ;
    ///   - atteinte, pas encore accueillie : « un banc s'attarde », et « Accueillir » ;
    ///   - plus bas : grisée, sans nom, avec la profondeur où on la trouvera.
    /// Sous le lieu, le suivant, verrouillé : on voit qu'il y a de la suite, pas ce qu'elle est.
    ///
    /// Une carte par espèce, créée une fois puis mise à jour : c'est le nombre de creux ouverts
    /// qui décide de son état, pas une liste reconstruite.
    /// </summary>
    public sealed class Mare
    {
        sealed class Carte
        {
            public Espece Espece;
            public VisualElement Racine;
            public Icone Icone;
            public VisualElement Vignette;
            /// Le portrait posé dans la vignette (le représentant de la tribu), ou null.
            public UnityEngine.Sprite Portrait;
            public UnityEngine.Color Couleur;
            public Label Nom;
            public VisualElement Detail;
            public Label Crans;
            public Label Production;
            public VisualElement Lien;
            public VisualElement Remplissage;
            public Label Seuil;
            public Label Indice;
            /// Ce que le prochain achat ferait (ticket #19) : le cran atteint, le débit total
            /// avant/après, ce qu'il manque.
            public Label Apercu;
            /// L'achat fait, dans la carte (ticket #25) : le cran atteint et le débit. Quelques
            /// secondes, à la place de l'aperçu.
            public Label Confirmation;
            public IVisualElementScheduledItem FinDeLaConfirmation;
            public BoutonDAchat Achat;
            /// Dans le détail de la tribu (ticket #35) : monter d'un coup jusqu'au prochain bonus.
            public BoutonDAchat AchatAuSeuil;
            /// Ticket #57 : dix niveaux d'un coup, ou autant que le mana en paie.
            public BoutonDAchat AchatDix;
            public BoutonDAchat AchatMax;
            /// Sous la fiche : où elle peut partir, ce qu'elle peut rapporter (spec du 2026-11-27).
            public Expedition Expedition;
            /// Ticket #31 : les liens vers la mare (Observer) et le Carnet (son histoire).
            public VisualElement Liens;
        }

        /// <summary>
        /// Ticket #31 (revue Espèces, §2) : depuis la fiche d'une tribu ralliée, aller voir son
        /// banc dans la mare, ou son entrée du Carnet. Posés par la racine ; sans eux, pas de lien.
        /// Ni l'un ni l'autre ne récolte ni ne dépense.
        /// </summary>
        public Action<string> SurObserver { get; set; }
        public Action<string> SurHistoire { get; set; }

        readonly Action<string> surDeblocage;
        readonly Action<string> surNiveau;
        readonly Action<string> surLot;
        readonly Action<string, int> surLotDe;
        readonly Action<string> surMaximum;
        readonly Action<string> surCaptation;
        readonly Func<string, UnityEngine.Sprite> portraitDe;
        readonly Action<string, string> surExpedition;
        readonly VisualElement plusLoin;
        readonly VisualElement filtres;
        readonly Dictionary<FiltreDEspeces, VisualElement> pucesDeFiltre = new Dictionary<FiltreDEspeces, VisualElement>();
        readonly Label aucune;
        /// Les lieux repliés d'un toucher sur leur en-tête (ticket #35) : le temps de la séance.
        readonly HashSet<string> lieuxReplies = new HashSet<string>();

        /// Ticket #35 : les filtres paraissent quand un second lieu est atteint. Recette du
        /// 18 décembre : la liste s'ouvre entière, sinon la percée effaçait d'un coup, tiroir
        /// ouvert, toutes les tribus ralliées au profit d'un lieu encore vide.
        public FiltreDEspeces Filtre { get; private set; } = FiltreDEspeces.Toutes;

        public ComparaisonDesEspeces Comparaison { get; }
        public Func<string> TerritoireGere { get; set; }

        sealed class Groupe
        {
            public Assise Lieu;
            public VisualElement Tete;
            public VisualElement Liste;
            public Icone Ouvert;
            public Icone Ferme;
            public Label SousTitre;
            public Label Compte;
            public readonly List<Carte> Cartes = new List<Carte>();
        }

        readonly List<Carte> cartes = new List<Carte>();
        readonly List<Groupe> groupes = new List<Groupe>();

        // Le clic lit l'état d'AU MOMENT du clic : le niveau de l'espèce décide si l'on
        // débloque ou si l'on monte, et il a pu changer depuis le dernier tick.
        EtatJeu dernier;
        string territoireAffiche;

        /// Creuser n'est plus ici : c'est un bouton posé sur la mare (`Creusement`, spec du
        /// 2026-10-07), visible sans ouvrir ce tiroir.
        /// `portraitDe` : le portrait du représentant d'une tribu (Codex v1.4), pris au
        /// catalogue d'art ; null tant qu'il n'est pas dessiné — la vignette garde son icône.
        /// `surExpedition` : une tribu part (espèce, lieu).
        public Mare(VisualElement racine, Action<string> surDeblocage, Action<string> surNiveau,
            Action<string> surCaptation, Action<string> surLot = null, Func<string, UnityEngine.Sprite> portraitDe = null,
            Action<string, string> surExpedition = null, Action<string, int> surLotDe = null, Action<string> surMaximum = null)
        {
            this.surLotDe = surLotDe;
            this.surMaximum = surMaximum;
            this.surExpedition = surExpedition ?? ((_, __) => { });
            this.portraitDe = portraitDe;
            this.surDeblocage = surDeblocage;
            this.surNiveau = surNiveau;
            this.surLot = surLot ?? surNiveau;
            this.surCaptation = surCaptation;
            racine.AddToClassList("panneau");

            // Ticket #35 : toutes, celles du lieu où l'on est, celles qu'on peut payer. Les
            // filtres ne paraissent qu'au deuxième lieu atteint ; l'achat se fait d'un niveau, et
            // « jusqu'au prochain bonus » vit dans le détail de chaque tribu.
            filtres = Elements.Conteneur("filtres filtres-especes", "filtres-especes");
            PuceDeFiltre(FiltreDEspeces.Toutes, E.FILTRE_TOUTES, "filtre-toutes");
            PuceDeFiltre(FiltreDEspeces.LieuActuel, E.FILTRE_LIEU_ACTUEL, "filtre-lieu-actuel");
            PuceDeFiltre(FiltreDEspeces.Disponibles, E.FILTRE_DISPONIBLES, "filtre-disponibles");
            racine.Add(filtres);
            Filtrer(Filtre);
            // Ticket #57 : la comparaison, repliée ; la liste simple reste dans son ordre.
            Comparaison = new ComparaisonDesEspeces(racine);
            aucune = Elements.Texte("doux sm aucune-disponible", E.AUCUNE_DISPONIBLE, "aucune-disponible");
            Elements.Montrer(aucune, false);
            racine.Add(aucune);

            // Un groupe par lieu que le jeu livre. Seuls les lieux atteints, et le premier
            // qu'on n'atteint pas encore, se montrent ; au-delà de ce qui est livré, « ??? ».
            foreach (var lieu in Assises.Toutes.Where(a => a.IndexPremierPalier < Assises.PALIERS_LIVRES))
            {
                var groupe = EnTeteDeLieu(lieu);
                var id = lieu.Id;
                groupe.Tete.AddManipulator(new Clic(() =>
                {
                    if (!lieuxReplies.Remove(id)) lieuxReplies.Add(id);
                    if (dernier != null) Rafraichir(dernier);
                }));
                racine.Add(groupe.Tete);
                foreach (var espece in Especes.DeLAssise(lieu.Id)) Creer(espece, groupe);
                racine.Add(groupe.Liste);
                groupes.Add(groupe);
            }
            if (Assises.Toutes.Any(a => a.IndexPremierPalier >= Assises.PALIERS_LIVRES))
            {
                plusLoin = Elements.Conteneur("lieu-a-venir", "lieu-a-venir");
                plusLoin.Add(new Icone(Icones.CADENAS));
                plusLoin.Add(Elements.Texte("doux base", E.INCONNU));
                racine.Add(plusLoin);
            }
        }

        void PuceDeFiltre(FiltreDEspeces filtre, string libelle, string nom)
        {
            var puce = Elements.Conteneur("filtre", nom);
            puce.Add(Elements.Texte("sm", libelle));
            puce.AddManipulator(new Clic(() =>
            {
                Filtrer(filtre);
                if (dernier != null) Rafraichir(dernier);
            }));
            filtres.Add(puce);
            pucesDeFiltre[filtre] = puce;
        }

        public void Filtrer(FiltreDEspeces filtre)
        {
            Filtre = filtre;
            foreach (var paire in pucesDeFiltre) Elements.Marquer(paire.Value, "actif", paire.Key == filtre);
        }

        /// <summary>
        /// Une espèce passe-t-elle le filtre (ticket #35) ? Le lieu actuel est celui du fond
        /// ouvert ; « disponible », une espèce atteinte dont le prochain achat — l'accueillir,
        /// ou un niveau — est payable à l'instant (`Disponibilites`). Le filtre ne révèle rien :
        /// les règles de visibilité de la liste s'appliquent en plus.
        /// </summary>
        public static bool Retenue(FiltreDEspeces filtre, EtatJeu etat, Espece espece, string lieuGere = null)
        {
            if (lieuGere != null && (!ContexteDeLaMare.Accessible(etat, lieuGere) || espece.Assise != lieuGere)) return false;
            switch (filtre)
            {
                case FiltreDEspeces.LieuActuel:
                    if (lieuGere != null) return true;
                    var fond = Math.Max(0, etat.Cycle.PaliersOuverts - 1);
                    return Assises.DuPalier(espece.Palier).Id == Assises.DuPalier(fond).Id;
                case FiltreDEspeces.Disponibles:
                    if (espece.Palier >= etat.Cycle.PaliersOuverts) return false;
                    var niveau = NiveauDe(etat, espece.Id);
                    var cout = niveau == 0 ? Economie.CoutDeDeblocage(etat, espece) : Economie.CoutDeNiveau(etat, espece, niveau);
                    return Disponibilites.EnMana(etat, cout).Payable;
                default:
                    return true;
            }
        }

        /// Ticket #57 : un lot payable qui s'arrête avant le seuil visé (faute de mana).
        public static bool LotEnDeca(int niveau, int crans) =>
            niveau > 0 && crans > 0 && niveau + crans < Economie.ProchainSeuilDeNiveau(niveau);

        static Groupe EnTeteDeLieu(Assise lieu)
        {
            var groupe = new Groupe { Lieu = lieu };
            groupe.Tete = Elements.Conteneur("entete-de-lieu");
            groupe.Ouvert = new Icone(Icones.ESPECES);
            groupe.Ferme = new Icone(Icones.CADENAS);
            groupe.Tete.Add(groupe.Ouvert);
            groupe.Tete.Add(groupe.Ferme);
            var noms = Elements.Conteneur("entete-de-lieu-noms");
            noms.Add(Elements.Texte("titre base", Format.NomDeLAssiseCapitale(lieu.Id)));
            groupe.SousTitre = Elements.Texte("doux xs");
            noms.Add(groupe.SousTitre);
            groupe.Tete.Add(noms);
            groupe.Compte = Elements.Texte("chiffre sm");
            groupe.Tete.Add(groupe.Compte);
            groupe.Liste = Elements.Conteneur("liste");
            return groupe;
        }

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;

            // Ticket #35 : des espèces encore hors d'atteinte, une seule se montre, l'indice de
            // la prochaine rencontre. Le catalogue complet reste dans la Bibliothèque.
            // Le rythme de l'exploration : le choix du lieu paraît au deuxième lieu atteint, la
            // comparaison à la deuxième tribu accueillie. Avant, la carte du premier vairon est
            // seule en tête, avec son niveau et son action Améliorer.
            var lieuxAtteints = groupes.Count(g => g.Lieu.IndexPremierPalier < etat.Cycle.PaliersOuverts);
            var lieuGere = TerritoireGere?.Invoke();
            if (lieuGere != null && Filtre == FiltreDEspeces.LieuActuel) Filtrer(FiltreDEspeces.Toutes);
            if (lieuGere != territoireAffiche)
            {
                Comparaison.Ouvrir(false);
                territoireAffiche = lieuGere;
            }
            var tribusAccueillies = cartes.Count(c => NiveauDe(etat, c.Espece.Id) > 0 && (lieuGere == null || c.Espece.Assise == lieuGere));
            // Ticket #35 : même dans un territoire géré, pas de filtres avant le deuxième lieu atteint.
            Elements.Montrer(filtres, tribusAccueillies > 0 && lieuxAtteints >= 2);
            Elements.Montrer(pucesDeFiltre[FiltreDEspeces.LieuActuel], lieuGere == null);
            Comparaison.TerritoireGere = lieuGere;
            Elements.Montrer(Comparaison.Racine, tribusAccueillies >= 2);
            Comparaison.Rafraichir(etat);
            // Un seul lieu atteint : le filtre choisi ne trie rien, la liste se montre entière.
            var filtre = lieuGere != null ? (Filtre == FiltreDEspeces.LieuActuel ? FiltreDEspeces.Toutes : Filtre)
                : lieuxAtteints >= 2 ? Filtre : FiltreDEspeces.Toutes;
            var prochaine = ProchaineRencontre(etat);
            var retenues = new HashSet<Carte>(cartes.Where(c => Retenue(filtre, etat, c.Espece, lieuGere)));

            foreach (var carte in cartes)
            {
                var espece = carte.Espece;
                var atteinte = espece.Palier < etat.Cycle.PaliersOuverts;
                var niveau = NiveauDe(etat, espece.Id);
                Elements.Montrer(carte.Racine, (atteinte || ReferenceEquals(carte, prochaine)) && retenues.Contains(carte));

                Elements.Marquer(carte.Racine, "verrouillee", !atteinte);
                // Inatteinte, sa vignette est grise (celle du .uss) : sa couleur la trahirait.
                carte.Icone.style.color = atteinte ? new StyleColor(carte.Couleur) : new StyleColor(StyleKeyword.Null);
                Elements.Montrer(carte.Achat.Racine, atteinte);
                Elements.Montrer(carte.Detail, atteinte && niveau > 0);
                Elements.Montrer(carte.AchatAuSeuil.Racine, atteinte && niveau > 0);
                Elements.Montrer(carte.AchatDix.Racine, atteinte && niveau > 0 && surLotDe != null);
                Elements.Montrer(carte.AchatMax.Racine, atteinte && niveau > 0 && surMaximum != null);
                PoserLePortrait(carte, atteinte && niveau > 0 ? portraitDe?.Invoke(espece.Id) : null);
                Elements.Montrer(carte.Indice, !(atteinte && niveau > 0));
                Elements.Marquer(carte.Racine, "avec-expedition", carte.Expedition.Rafraichir(etat, atteinte && niveau > 0 && retenues.Contains(carte)));
                if (!atteinte)
                {
                    Elements.Poser(carte.Nom, E.INCONNU);
                    Elements.Marquer(carte.Nom, "tu", true);
                    Elements.Poser(carte.Indice, Format.ALaProfondeur(espece.Palier));
                    continue;
                }

                var cout = niveau == 0 ? Economie.CoutDeDeblocage(etat, espece) : Economie.CoutDeNiveau(etat, espece, niveau);
                Elements.Poser(carte.Nom, niveau == 0 ? E.ESPECE_QUI_S_ATTARDE : Format.NomDeLEspece(espece.Id));
                Elements.Marquer(carte.Nom, "tu", niveau == 0);
                string texteDuSeuil = null;
                if (niveau == 0) Elements.Poser(carte.Indice, Format.ALaProfondeur(espece.Palier));
                else
                {
                    Elements.Poser(carte.Crans, Format.CransDeLaCarte(niveau));
                    // Toujours chiffrée (ticket #31) : sa contribution à elle, pas le débit de la
                    // mare. « Compter les siens » ouvre toujours la table de captation au toucher.
                    var compte = Economie.LitLesDebits(etat);
                    Elements.Poser(carte.Production, Format.ProductionDeLEspece(Economie.ProductionDeLEspece(etat, espece)));
                    Elements.Marquer(carte.Lien, "lien-muet", !compte);
                    var prochain = Constantes.SEUILS_DE_JALON.FirstOrDefault(s => s.Seuil > niveau);
                    Elements.RegleLaLargeur(carte.Remplissage, prochain == null ? 1 : niveau / (double)prochain.Seuil);
                    texteDuSeuil = prochain == null
                        ? E.TOUS_LES_SEUILS
                        : Format.Remplir(E.PROCHAIN_SEUIL, prochain.MultiplicateurCumule.ToString("0", CultureInfo.InvariantCulture), prochain.Seuil);
                    // Le seuil qui change aussi le dessin de la troupe (stades, option D) le dit.
                    var changement = prochain == null ? null : StadesDesTribus.ChangementAuSeuil(espece.Id, niveau, prochain.Seuil);
                    if (changement != null) texteDuSeuil = Format.Remplir(E.SEUIL_ET_STADE, texteDuSeuil, changement);
                }
                var libelle = niveau == 0 ? E.VERBE_DEBLOQUER : E.MONTER;
                if (niveau > 0)
                {
                    // Le lot payable à l'instant, dans le détail : son nombre de crans et son prix
                    // entier. S'il n'y en a aucun, le bouton garde le prix d'un cran, celui qu'on
                    // attend.
                    var lot = Economie.LotDeNiveaux(etat, espece);
                    Elements.Poser(carte.AchatAuSeuil.Libelle, lot.Crans > 1 ? Format.Remplir(E.MONTER_PLUSIEURS, lot.Crans) : E.MONTER_JUSQU_AU_SEUIL);
                    Elements.Poser(carte.AchatAuSeuil.Cout, Format.Cout(lot.Cout));
                    carte.AchatAuSeuil.Expliquer(Disponibilites.EnMana(etat, lot.Cout));
                    // Ticket #57 : ×10 et Max. Le niveau visé et le prix entier se lisent avant de
                    // payer, sur les prix du noyau ; ×10 impayable garde le prix des dix et sa raison.
                    var dix = Economie.LotDeNiveauxExact(etat, espece, CRANS_DU_LOT_DE_DIX);
                    Elements.Poser(carte.AchatDix.Libelle, Format.Remplir(E.MONTER_X10, niveau, niveau + dix.Crans));
                    Elements.Poser(carte.AchatDix.Cout, Format.Cout(dix.Cout));
                    carte.AchatDix.Expliquer(Disponibilites.EnMana(etat, dix.Cout));
                    var maximum = Economie.LotMaximalDeNiveaux(etat, espece);
                    Elements.Poser(carte.AchatMax.Libelle, Format.Remplir(E.MONTER_MAX, niveau, niveau + Math.Max(1, maximum.Crans)));
                    Elements.Poser(carte.AchatMax.Cout, Format.Cout(maximum.Cout));
                    carte.AchatMax.Expliquer(Disponibilites.EnMana(etat, maximum.Cout));
                    // Ticket #57 : un lot que le mana arrête avant le seuil le dit.
                    if (LotEnDeca(niveau, lot.Crans) && texteDuSeuil != null)
                        texteDuSeuil = Format.Remplir(E.LOT_EN_DECA, texteDuSeuil, niveau + lot.Crans);
                }
                if (texteDuSeuil != null) Elements.Poser(carte.Seuil, texteDuSeuil);
                Elements.Montrer(carte.Liens, niveau > 0 && (SurObserver != null || SurHistoire != null));
                Elements.Poser(carte.Achat.Libelle, libelle);
                Elements.Poser(carte.Achat.Cout, Format.Cout(cout));
                // Ticket #56 : payable, ou pourquoi pas — manque et attente, contenance.
                carte.Achat.Expliquer(Disponibilites.EnMana(etat, cout));
                Apercevoir(carte, etat);
            }

            Assise precedent = null;
            var toutAtteint = true;
            var unLieuVisible = false;
            foreach (var groupe in groupes)
            {
                var lieu = groupe.Lieu;
                var atteint = lieu.IndexPremierPalier < etat.Cycle.PaliersOuverts;
                if (!atteint) toutAtteint = false;
                // Un lieu qu'on n'atteint pas reste replié, sauf s'il garde la prochaine
                // rencontre (ticket #35) : alors son en-tête la situe, verrouillé.
                var visible = atteint || (prochaine != null && groupe.Cartes.Contains(prochaine));
                // Filtrée, la liste ne garde que les lieux où une carte reste à voir.
                if (filtre != FiltreDEspeces.Toutes)
                    visible &= groupe.Cartes.Any(c => retenues.Contains(c) && (c.Espece.Palier < etat.Cycle.PaliersOuverts || ReferenceEquals(c, prochaine)));
                if (lieuGere != null) visible &= lieu.Id == lieuGere;
                if (visible) unLieuVisible = true;
                var replie = lieuxReplies.Contains(lieu.Id);
                Elements.Montrer(groupe.Tete, visible);
                Elements.Montrer(groupe.Liste, visible && !replie);
                Elements.Marquer(groupe.Tete, "replie", replie);
                Elements.Marquer(groupe.Tete, "verrouillee", !atteint);
                Elements.Montrer(groupe.Ouvert, atteint);
                Elements.Montrer(groupe.Ferme, !atteint);
                var convaincues = groupe.Cartes.Count(c => NiveauDe(etat, c.Espece.Id) > 0);
                Elements.Poser(groupe.Compte, Format.Remplir(E.CONVAINCUS_SUR, convaincues, groupe.Cartes.Count));
                if (atteint)
                {
                    var finDuLieu = lieu.IndexPremierPalier + lieu.NombreDePaliers;
                    var plusBas = Math.Max(0, Math.Min(etat.Cycle.PaliersOuverts, finDuLieu) - 1);
                    Elements.Poser(groupe.SousTitre, Format.JusquA(plusBas));
                }
                else if (precedent != null)
                    Elements.Poser(groupe.SousTitre, Format.Remplir(E.PLUS_BAS_QUE, Format.NomDeLAssise(precedent.Id)));
                precedent = lieu;
            }
            // « ??? » au-delà de ce qui est livré : seulement quand tout le reste est atteint.
            if (plusLoin != null) Elements.Montrer(plusLoin, toutAtteint && filtre == FiltreDEspeces.Toutes && lieuGere == null);
            Elements.Montrer(aucune, !unLieuVisible && filtre != FiltreDEspeces.Toutes);
        }

        /// La prochaine rencontre (ticket #35) : la carte de l'espèce la moins profonde qu'on
        /// n'atteint pas encore ; null quand tout est atteint.
        Carte ProchaineRencontre(EtatJeu etat) =>
            cartes.Where(c => c.Espece.Palier >= etat.Cycle.PaliersOuverts)
                .OrderBy(c => c.Espece.Palier).FirstOrDefault();

        /// Convaincue, une tribu montre son représentant dans la vignette ; sinon, l'icône à sa
        /// couleur (ou grise). On ne retouche le style que s'il change.
        static void PoserLePortrait(Carte carte, UnityEngine.Sprite portrait)
        {
            if (carte.Portrait == portrait) return;
            carte.Portrait = portrait;
            carte.Vignette.style.backgroundImage = portrait != null ? new StyleBackground(portrait) : new StyleBackground(StyleKeyword.Null);
            Elements.Marquer(carte.Vignette, "vignette-portrait", portrait != null);
            Elements.Montrer(carte.Icone, portrait == null);
        }

        /// L'aperçu du prochain achat, dans la façon de monter choisie : les mêmes calculs que
        /// l'achat (`Apercus`). Caché tant que la confirmation d'un achat est montrée.
        void Apercevoir(Carte carte, EtatJeu etat)
        {
            var apercu = Apercus.DeLEspece(etat, carte.Espece, false);
            var confirme = carte.Confirmation.style.display == DisplayStyle.Flex;
            Elements.Montrer(carte.Apercu, apercu != null && !confirme);
            if (apercu == null) return;
            var texte = Format.UniteInsecable(Format.Remplir(E.APERCU, Format.Remplir(E.APERCU_CRAN, apercu.Apres), Format.ProductionsDeLApercu(apercu)));
            // Ce qui manque est dit sous le bouton, avec l'attente (ticket #56) : pas deux fois.
            Elements.Poser(carte.Apercu, texte);
        }

        /// Après un geste d'achat : si le cran a changé, la carte le dit, avec le débit total
        /// d'avant et d'après, quatre secondes (ticket #25). Lu sur les états, pas sur le geste.
        void Confirmer(Carte carte, EtatJeu avant, EtatJeu apres)
        {
            if (avant == null || apres == null || ReferenceEquals(avant, apres)) return;
            var niveau = NiveauDe(apres, carte.Espece.Id);
            if (niveau == NiveauDe(avant, carte.Espece.Id)) return;
            Elements.Poser(carte.Confirmation, Format.Remplir(E.ACHAT_CONFIRME, niveau,
                Format.Production(Economie.ProductionDeLEspece(avant, carte.Espece)), Format.Production(Economie.ProductionDeLEspece(apres, carte.Espece))));
            Elements.Montrer(carte.Confirmation, true);
            Elements.Montrer(carte.Apercu, false);
            carte.FinDeLaConfirmation?.Pause();
            carte.FinDeLaConfirmation = carte.Confirmation.schedule.Execute(() =>
            {
                Elements.Montrer(carte.Confirmation, false);
                if (dernier != null) Apercevoir(carte, dernier);
            }).StartingIn(DUREE_DE_LA_CONFIRMATION_MS);
        }

        public const long DUREE_DE_LA_CONFIRMATION_MS = 4000;

        /// Ticket #57 : la taille du lot « ×10 ». Un choix d'affichage, pas une règle du noyau.
        public const int CRANS_DU_LOT_DE_DIX = 10;

        static int NiveauDe(EtatJeu etat, string espece) =>
            etat.Cycle.Especes.TryGetValue(espece, out var vivante) && vivante.Debloquee ? vivante.Niveau : 0;

        /// La fiche, puis son expédition juste dessous, dans la liste du lieu.
        void Creer(Espece espece, Groupe groupe)
        {
            var carte = new Carte { Espece = espece };
            groupe.Cartes.Add(carte);
            carte.Racine = Elements.Conteneur("rangee-espece", "espece-" + espece.Id);

            // La vignette porte la couleur de l'espèce, celle de ses nageurs dans la scène.
            var vignette = Elements.Conteneur("vignette");
            carte.Vignette = vignette;
            carte.Icone = new Icone(Icones.TOI);
            carte.Couleur = Briques.Couleur(RegistreDArt.CouleursDEspece(espece.Rang).Corps);
            vignette.Add(carte.Icone);
            carte.Racine.Add(vignette);

            var infos = Elements.Conteneur("rangee-espece-infos");
            carte.Nom = Elements.Texte("titre base");
            infos.Add(carte.Nom);

            carte.Detail = Elements.Conteneur("rangee-espece-detail");
            var ligne = Elements.Conteneur("rangee-espece-ligne");
            carte.Crans = Elements.Texte("chiffre doux sm");
            carte.Production = Elements.Texte("chiffre mana sm");
            var captation = Elements.Conteneur("lien");
            captation.Add(carte.Production);
            // Le détail de captation ne s'ouvre qu'à qui sait compter les siens.
            captation.AddManipulator(new Clic(() =>
            {
                if (dernier != null && Economie.LitLesDebits(dernier)) surCaptation(espece.Id);
            }));
            carte.Lien = captation;
            ligne.Add(carte.Crans);
            ligne.Add(captation);
            carte.Detail.Add(ligne);
            var rail = Elements.Conteneur("rail-de-seuil");
            carte.Remplissage = Elements.Conteneur("rail-de-seuil-remplissage");
            rail.Add(carte.Remplissage);
            carte.Detail.Add(rail);
            carte.Seuil = Elements.Texte("souffle-doux xs");
            carte.Detail.Add(carte.Seuil);
            // Refonte du 18 décembre : les achats en lot (jusqu'au palier, ×10, Max) sur une
            // ligne de petits boutons, sous les infos ; leurs raisons, dessous.
            var lots = Elements.Conteneur("rangee-espece-lots");
            carte.Detail.Add(lots);
            carte.AchatAuSeuil = new BoutonDAchat("bouton-compact bouton-au-seuil", E.MONTER_JUSQU_AU_SEUIL, () =>
            {
                if (dernier == null || NiveauDe(dernier, espece.Id) == 0) return;
                var avant = dernier;
                surLot(espece.Id);
                Confirmer(carte, avant, dernier);
            }) { TaireLeManque = true };
            carte.AchatAuSeuil.Racine.name = "au-seuil-" + espece.Id;
            lots.Add(carte.AchatAuSeuil.Racine);
            carte.AchatAuSeuil.PoserLaRaisonDans(carte.Detail);
            carte.AchatDix = new BoutonDAchat("bouton-compact bouton-lot", E.MONTER_X10, () =>
            {
                if (dernier == null || NiveauDe(dernier, espece.Id) == 0 || surLotDe == null) return;
                var avant = dernier;
                surLotDe(espece.Id, CRANS_DU_LOT_DE_DIX);
                Confirmer(carte, avant, dernier);
            });
            carte.AchatDix.Racine.name = "lot-dix-" + espece.Id;
            lots.Add(carte.AchatDix.Racine);
            carte.AchatDix.PoserLaRaisonDans(carte.Detail);
            // Max ne bloque que faute d'un seul niveau : la raison est celle du bouton d'un cran.
            carte.AchatMax = new BoutonDAchat("bouton-compact bouton-lot", E.MONTER_MAX, () =>
            {
                if (dernier == null || NiveauDe(dernier, espece.Id) == 0 || surMaximum == null) return;
                var avant = dernier;
                surMaximum(espece.Id);
                Confirmer(carte, avant, dernier);
            }) { TaireLeManque = true };
            carte.AchatMax.Racine.name = "lot-max-" + espece.Id;
            lots.Add(carte.AchatMax.Racine);
            carte.AchatMax.PoserLaRaisonDans(carte.Detail);
            carte.Liens = Elements.Conteneur("rangee-espece-liens");
            carte.Liens.Add(Lien(E.OBSERVER_LA_TRIBU, "observer-" + espece.Id, () => SurObserver?.Invoke(espece.Id)));
            carte.Liens.Add(Lien(E.DECOUVRIR_SON_HISTOIRE, "histoire-" + espece.Id, () => SurHistoire?.Invoke(espece.Id)));
            carte.Detail.Add(carte.Liens);
            infos.Add(carte.Detail);

            carte.Indice = Elements.Texte("doux xs");
            infos.Add(carte.Indice);
            carte.Apercu = Elements.Texte("doux xs carte-apercu", "", "apercu-" + espece.Id);
            Elements.Montrer(carte.Apercu, false);
            infos.Add(carte.Apercu);
            carte.Confirmation = Elements.Texte("mana sm gras carte-confirmation", "", "confirmation-" + espece.Id);
            Elements.Montrer(carte.Confirmation, false);
            infos.Add(carte.Confirmation);
            carte.Racine.Add(infos);

            carte.Achat = new BoutonDAchat("bouton-compact", E.VERBE_DEBLOQUER, () =>
            {
                if (dernier == null) return;
                var avant = dernier;
                if (NiveauDe(dernier, espece.Id) == 0) surDeblocage(espece.Id);
                else surNiveau(espece.Id);
                // L'achat a rafraîchi la carte (`dernier`) dans le même appel.
                Confirmer(carte, avant, dernier);
            });
            carte.Racine.Add(carte.Achat.Racine);
            carte.Achat.PoserLaRaisonDans(infos);
            groupe.Liste.Add(carte.Racine);

            carte.Expedition = new Expedition(espece, (tribu, lieu) => surExpedition(tribu, lieu));
            groupe.Liste.Add(carte.Expedition.Racine);

            cartes.Add(carte);
        }

        static VisualElement Lien(string texte, string nom, Action surClic)
        {
            var lien = Elements.Conteneur("lien", nom);
            lien.Add(Elements.Texte("sm", texte));
            lien.AddManipulator(new Clic(surClic));
            return lien;
        }
    }
}
