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
            /// Le panneau Mare refait (2026-12-21) : la jauge « niveau / prochain seuil », sur la
            /// ligne même, et l'icône du lieu à côté du nom.
            public VisualElement Jauge;
            public Label Palier;
            /// Maquette validée : la ligne reste compacte ; toucher le nom ouvre le détail.
            public bool DetailOuvert;
            public Label Indice;
            /// Ce que le prochain achat ferait (ticket #19) : le cran atteint, le débit total
            /// avant/après, ce qu'il manque.
            public Label Apercu;
            /// L'achat fait, dans la carte (ticket #25) : le cran atteint et le débit. Quelques
            /// secondes, à la place de l'aperçu.
            public Label Confirmation;
            public IVisualElementScheduledItem FinDeLaConfirmation;
            /// Le seul bouton de la tribu : l'accueillir, puis monter de la quantité choisie.
            public BoutonDAchat Achat;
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
        /// La boucle des reliques : une tribu part (espèce, lieu, but, traversée).
        public Action<string, string, ButDeVoyage, bool> SurVoyage { get; set; }
        readonly VisualElement plusLoin;
        readonly Dictionary<QuantiteDAchat, VisualElement> pucesDeQuantite = new Dictionary<QuantiteDAchat, VisualElement>();

        /// Le panneau Mare refait (2026-12-21) : la quantité que le bouton de chaque tribu achète,
        /// choisie en haut de l'onglet. Un réglage du joueur : la racine la pose et la garde.
        public QuantiteDAchat Quantite { get; private set; } = QuantiteDAchat.Un;
        /// Le joueur touche une puce ; la racine écrit le réglage, qui revient par `Regler`.
        public Action<QuantiteDAchat> SurQuantite { get; set; }

        public ComparaisonDesEspeces Comparaison { get; }

        sealed class Groupe
        {
            public Assise Lieu;
            public VisualElement Liste;
            public readonly List<Carte> Cartes = new List<Carte>();
        }

        readonly List<Carte> cartes = new List<Carte>();
        readonly List<Groupe> groupes = new List<Groupe>();

        // Le clic lit l'état d'AU MOMENT du clic : le niveau de l'espèce décide si l'on
        // débloque ou si l'on monte, et il a pu changer depuis le dernier tick.
        EtatJeu dernier;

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

            // Le panneau Mare refait (2026-12-21) : ×1, ×5, ×10, Max, une fois pour toute la liste.
            var barre = Elements.Conteneur("quantite-achat", "quantite-achat");
            barre.Add(Elements.Texte("doux sm gras quantite-achat-titre", E.QUANTITE_ACHETER));
            var puces = Elements.Conteneur("quantite-achat-puces");
            foreach (var (quantite, nom) in new[] { (QuantiteDAchat.Un, "quantite-un"), (QuantiteDAchat.Cinq, "quantite-cinq"), (QuantiteDAchat.Dix, "quantite-dix"), (QuantiteDAchat.Max, "quantite-max") })
            {
                var puce = Elements.Conteneur("filtre quantite-puce", nom);
                puce.Add(Elements.Texte("pixel", QuantitesDAchat.Libelle(quantite)));
                var q = quantite;
                puce.AddManipulator(new Clic(() =>
                {
                    if (SurQuantite != null) SurQuantite(q);
                    else Regler(q);
                }));
                puces.Add(puce);
                pucesDeQuantite[quantite] = puce;
            }
            barre.Add(puces);
            racine.Add(barre);
            Regler(Quantite);
            // Ticket #57 : la comparaison, repliée ; la liste simple reste dans son ordre.
            Comparaison = new ComparaisonDesEspeces(racine);

            // Une seule liste (2026-12-21) : les lieux livrés, l'un après l'autre, sans en-tête ;
            // l'icône de chaque tribu dit son lieu. Au-delà de ce qui est livré, « ??? ».
            foreach (var lieu in Assises.Toutes.Where(a => a.IndexPremierPalier < Assises.PALIERS_LIVRES))
            {
                var groupe = new Groupe { Lieu = lieu, Liste = Elements.Conteneur("liste") };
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

        /// La quantité choisie : la puce allumée, et les boutons au prochain rafraîchissement.
        public void Regler(QuantiteDAchat quantite)
        {
            var change = quantite != Quantite;
            Quantite = quantite;
            foreach (var paire in pucesDeQuantite) Elements.Marquer(paire.Value, "actif", paire.Key == quantite);
            if (change && dernier != null) Rafraichir(dernier);
        }

        /// Ticket #57 : un lot payable qui s'arrête avant le seuil visé (faute de mana).
        public static bool LotEnDeca(int niveau, int crans) =>
            niveau > 0 && crans > 0 && niveau + crans < Economie.ProchainSeuilDeNiveau(niveau);

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;

            // Ticket #35 : des espèces encore hors d'atteinte, une seule se montre, l'indice de
            // la prochaine rencontre. Le catalogue complet reste dans la Bibliothèque. La
            // comparaison paraît à la deuxième tribu accueillie.
            var tribusAccueillies = cartes.Count(c => NiveauDe(etat, c.Espece.Id) > 0);
            Elements.Montrer(Comparaison.Racine, tribusAccueillies >= 2);
            Comparaison.Rafraichir(etat);
            var prochaine = ProchaineRencontre(etat);

            foreach (var carte in cartes)
            {
                var espece = carte.Espece;
                var atteinte = espece.Palier < etat.Cycle.PaliersOuverts;
                var niveau = NiveauDe(etat, espece.Id);
                Elements.Montrer(carte.Racine, atteinte || ReferenceEquals(carte, prochaine));

                Elements.Marquer(carte.Racine, "verrouillee", !atteinte);
                // Inatteinte, sa vignette est grise (celle du .uss) : sa couleur la trahirait.
                carte.Icone.style.color = atteinte ? new StyleColor(carte.Couleur) : new StyleColor(StyleKeyword.Null);
                Elements.Montrer(carte.Achat.Racine, atteinte);
                Elements.Montrer(carte.Detail, atteinte && niveau > 0 && carte.DetailOuvert);
                Elements.Montrer(carte.Jauge, atteinte && niveau > 0);
                PoserLePortrait(carte, atteinte && niveau > 0 ? portraitDe?.Invoke(espece.Id) : null);
                Elements.Montrer(carte.Indice, !(atteinte && niveau > 0));
                Elements.Marquer(carte.Racine, "avec-expedition", carte.Expedition.Rafraichir(etat, atteinte && niveau > 0));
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
                    Elements.Poser(carte.Palier, prochain == null ? niveau.ToString(CultureInfo.InvariantCulture) : niveau + "/" + prochain.Seuil);
                    texteDuSeuil = prochain == null
                        ? E.TOUS_LES_SEUILS
                        : Format.Remplir(E.PROCHAIN_SEUIL, prochain.MultiplicateurCumule.ToString("0", CultureInfo.InvariantCulture), prochain.Seuil);
                    // Le seuil qui change aussi le dessin de la troupe (stades, option D) le dit.
                    var changement = prochain == null || !StadesDesTribus.EstUnSeuilDeStade(etat, espece.Id, prochain.Seuil) ? null : StadesDesTribus.ChangementAuSeuil(espece.Id, niveau, prochain.Seuil);
                    if (changement != null) texteDuSeuil = Format.Remplir(E.SEUIL_ET_STADE, texteDuSeuil, changement);
                }
                var libelle = E.VERBE_DEBLOQUER;
                if (niveau > 0)
                {
                    // Le lot de la quantité choisie : « +N » et son prix entier, payable ou non.
                    var lot = QuantitesDAchat.Lot(etat, espece, Quantite);
                    cout = lot.Cout;
                    libelle = "+" + lot.Crans;
                    // Ticket #57 : un lot que le mana arrête avant le seuil le dit.
                    if (Quantite == QuantiteDAchat.Max && LotEnDeca(niveau, lot.Crans) && texteDuSeuil != null)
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

            // Un lieu se montre s'il est atteint, ou s'il garde la prochaine rencontre ; « ??? »
            // au-delà de ce qui est livré, seulement quand tout le reste est atteint.
            var toutAtteint = true;
            foreach (var groupe in groupes)
            {
                var atteint = groupe.Lieu.IndexPremierPalier < etat.Cycle.PaliersOuverts;
                if (!atteint) toutAtteint = false;
                Elements.Montrer(groupe.Liste, atteint || (prochaine != null && groupe.Cartes.Contains(prochaine)));
            }
            if (plusLoin != null) Elements.Montrer(plusLoin, toutAtteint);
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
            // L'aperçu dit un niveau de plus : il vit avec le détail, ouvert d'un toucher.
            // Il dit un seul niveau : hors de ×1, il contredirait le bouton (revue finale), il se tait.
            var apercu = carte.DetailOuvert && Quantite == QuantiteDAchat.Un ? Apercus.DeLEspece(etat, carte.Espece, false) : null;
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
            var tete = Elements.Conteneur("rangee-espece-tete");
            var iconeDuLieu = new Icone(Icones.DuLieu(espece.Assise));
            iconeDuLieu.AddToClassList("icone-du-lieu");
            iconeDuLieu.style.color = Icones.CouleurDuLieu(espece.Assise);
            tete.Add(iconeDuLieu);
            carte.Nom = Elements.Texte("titre base");
            tete.Add(carte.Nom);
            tete.AddManipulator(new Clic(() =>
            {
                carte.DetailOuvert = !carte.DetailOuvert;
                if (dernier != null) Rafraichir(dernier);
            }));
            infos.Add(tete);
            // La jauge du prochain seuil, sur la ligne : « 12/25 » se lit sans rien ouvrir.
            carte.Jauge = Elements.Conteneur("rangee-espece-jauge");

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
            carte.Jauge.Add(rail);
            carte.Palier = Elements.Texte("pixel doux rangee-espece-jauge-texte", "", "jauge-" + espece.Id);
            carte.Jauge.Add(carte.Palier);
            infos.Add(carte.Jauge);
            carte.Seuil = Elements.Texte("souffle-doux xs");
            carte.Detail.Add(carte.Seuil);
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
                else Acheter(espece.Id);
                // L'achat a rafraîchi la carte (`dernier`) dans le même appel.
                Confirmer(carte, avant, dernier);
            });
            carte.Achat.Racine.name = "achat-" + espece.Id;
            carte.Racine.Add(carte.Achat.Racine);
            carte.Achat.PoserLaRaisonDans(infos);
            groupe.Liste.Add(carte.Racine);

            carte.Expedition = new Expedition(espece, (tribu, lieu) => surExpedition(tribu, lieu),
                (tribu, lieu, but, traverse) => SurVoyage?.Invoke(tribu, lieu, but, traverse));
            groupe.Liste.Add(carte.Expedition.Racine);

            cartes.Add(carte);
        }

        /// Monter de la quantité choisie, par les gestes de la partie (un niveau, un lot, le max).
        void Acheter(string espece)
        {
            switch (Quantite)
            {
                case QuantiteDAchat.Un: surNiveau(espece); break;
                case QuantiteDAchat.Max: (surMaximum ?? surNiveau)(espece); break;
                default:
                    if (surLotDe != null) surLotDe(espece, QuantitesDAchat.Crans(Quantite));
                    else surNiveau(espece);
                    break;
            }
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
