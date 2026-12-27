using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Les rayons de la Bibliothèque (ticket #39) : le sommaire, puis un rayon par accès.
    public enum RayonDeLaBibliotheque { Sommaire, Recit, Tribus, Faune, Reliques, Savoir }

    /// <summary>
    /// La Bibliothèque (GDD §14.8 ; tiroir « Journal » jusqu'au 2026-11-24, renommé au choix de
    /// l'auteur — le journal qui raconte viendra avec le récit). Deux parties :
    ///
    /// - **Ceux qu'il a rencontrés** : les tribus des lieux atteints (Codex v1.4). Connue, une
    ///   tribu montre son représentant, son nom, ses mœurs et son texte ; seulement aperçue, sa
    ///   silhouette. Rien d'un lieu qu'on n'a pas atteint.
    /// - **Ce qui vit autour** : la faune d'ambiance des lieux atteints (Codex v1.3) — en
    ///   silhouette tant qu'on ne l'a pas vue, puis son nom et ce qu'on en sait.
    /// - **Ce qu'il a rapporté** : les reliques (spec du 2026-11-27) des lieux atteints. Trouvée
    ///   au moins une fois, dans n'importe quelle vie : son nom, son texte, son effet chiffré ;
    ///   sinon sa silhouette et d'où elle viendra. Une relique d'exploit dit toujours sa
    ///   condition : c'est un but, pas un secret.
    /// - **Ce qu'il sait** : les succès (§8.3), en grille (maquette du 2026-10-07, révision 2).
    ///   Toucher un succès arrivé ou en chemin ouvre son détail : la condition, l'effet exact,
    ///   chiffré (§14.3, le lieu de l'audit), et la vie où il a été noté.
    ///
    ///
    /// | État    | Ce que le joueur voit                    |
    /// |---------|------------------------------------------|
    /// | Arrivé  | Nom + ce qui s'est passé, en or          |
    /// | Ouvert  | Nom + condition + barre de progression   |
    /// | Fermé   | Nom seul, condition masquée              |
    /// | Secret  | Emplacement vide, rien d'autre           |
    ///
    /// Écran seulement : un succès n'a ni rang ni geste à faire pour le toucher, son effet
    /// s'applique quand il tombe (choix de l'utilisateur, 2026-10-07). Le haut dit combien
    /// sont arrivés dans ce lieu ; les filtres trient par famille.
    ///
    /// Verrouillage par lieu : un succès n'est listé, quel que soit son état, que lorsque son
    /// lieu est atteint. Ce qui est ARRIVÉ passe devant : la narration est une récompense
    /// distribuée à la cadence idle (§4.2), pas une liste de courses.
    ///
    /// La grille ne se reconstruit que lorsqu'un succès tombe ou qu'on change de filtre ; entre
    /// deux, seules les barres de progression bougent.
    /// </summary>
    public sealed class Succes
    {
        static readonly (FamilleDeSucces? Famille, string Libelle)[] FILTRES =
        {
            (null, E.FAMILLE_TOUS),
            (FamilleDeSucces.Franchissement, E.FAMILLE_FRANCHISSEMENT),
            (FamilleDeSucces.Seuil, E.FAMILLE_SEUIL),
            (FamilleDeSucces.Acte, E.FAMILLE_ACTE),
        };

        readonly VisualElement grille;
        readonly Label compte;
        readonly VisualElement remplissageDuCompte;
        readonly List<VisualElement> puces = new List<VisualElement>();
        readonly List<(SuccesAffichable Entree, VisualElement Barre)> enCours =
            new List<(SuccesAffichable, VisualElement)>();
        readonly Dictionary<VisualElement, float> largeurs = new Dictionary<VisualElement, float>();
        readonly Label nomDuLieu;
        readonly Dictionary<RayonDeLaBibliotheque, VisualElement> rayons = new Dictionary<RayonDeLaBibliotheque, VisualElement>();
        readonly Dictionary<RayonDeLaBibliotheque, Label> comptesDuSommaire = new Dictionary<RayonDeLaBibliotheque, Label>();
        readonly VisualElement retourAuSommaire;
        /// L'accueil du Carnet : la carte du dernier chapitre ouvert, qui l'ouvre d'un geste.
        readonly VisualElement accueilDuDernierChapitre;
        string signatureDeLAccueil;

        /// Le rayon ouvert ; il le reste d'une ouverture du tiroir à l'autre (le contexte).
        public RayonDeLaBibliotheque Rayon { get; private set; } = RayonDeLaBibliotheque.Sommaire;

        object signature;
        int filtre;
        EtatJeu dernier;

        readonly System.Func<string, UnityEngine.Sprite> portraitDe;
        readonly System.Func<string, int, UnityEngine.Sprite> imageDeFaune;
        readonly VisualElement tribus;
        readonly VisualElement faune;
        readonly JournalDuRecit recit;
        string signatureDesTribus;
        string signatureDeLaFaune;
        readonly Label compteDesReliques;
        readonly Dictionary<string, VisualElement> niches = new Dictionary<string, VisualElement>();
        readonly VisualElement ficheDeRelique;
        string signatureDesReliques;
        readonly Dictionary<string, Label> titres = new();
        readonly Dictionary<string, VisualElement> groupesDeReliques = new();
        /// La relique dont la fiche est ouverte : elle le reste quand la vitrine se rafraîchit.
        string choisie;
        /// Le succès dont le détail est ouvert : il le reste quand la grille se reconstruit.
        string ouvert;

        /// Une silhouette : le portrait du représentant, teint de l'ombre de l'eau.
        static readonly UnityEngine.Color SILHOUETTE = new UnityEngine.Color(0.06f, 0.11f, 0.12f, 1f);

        /// `portraitDe` : le portrait du représentant d'une tribu, pris au catalogue d'art ;
        /// null sans scène dessinée (la carte garde alors son icône).
        public Succes(VisualElement racine, System.Func<string, UnityEngine.Sprite> portraitDe = null,
            System.Func<string, int, UnityEngine.Sprite> imageDeFaune = null)
        {
            racine.AddToClassList("panneau");
            this.portraitDe = portraitDe;
            this.imageDeFaune = imageDeFaune;

            // Ticket #39 : un sommaire de cinq rayons, chacun ouvert seul, avec son retour.
            var sommaire = Elements.Conteneur("bibliotheque-sommaire", "bibliotheque-sommaire");
            racine.Add(sommaire);
            rayons[RayonDeLaBibliotheque.Sommaire] = sommaire;
            retourAuSommaire = Elements.Conteneur("lien bibliotheque-retour", "bibliotheque-retour");
            retourAuSommaire.Add(Elements.Texte("sm", E.BIBLIOTHEQUE_RETOUR));
            retourAuSommaire.AddManipulator(new Clic(() => Ouvrir(RayonDeLaBibliotheque.Sommaire)));
            racine.Add(retourAuSommaire);
            accueilDuDernierChapitre = Elements.Conteneur("bibliotheque-dernier", "bibliotheque-dernier");
            Elements.Montrer(accueilDuDernierChapitre, false);
            sommaire.Add(accueilDuDernierChapitre);
            Acces(sommaire, RayonDeLaBibliotheque.Recit, E.JOURNAL_RECIT, "rayon-recit");
            Acces(sommaire, RayonDeLaBibliotheque.Tribus, E.BIBLIOTHEQUE_TRIBUS, "rayon-tribus");
            Acces(sommaire, RayonDeLaBibliotheque.Faune, E.BIBLIOTHEQUE_FAUNE, "rayon-faune");
            Acces(sommaire, RayonDeLaBibliotheque.Reliques, E.BIBLIOTHEQUE_RELIQUES, "rayon-reliques");
            Acces(sommaire, RayonDeLaBibliotheque.Savoir, E.BIBLIOTHEQUE_SAVOIR, "rayon-savoir");

            // Le journal qui raconte (2026-12-01) ; puis ce que la Bibliothèque inventorie.
            recit = new JournalDuRecit(CreerLeRayon(racine, RayonDeLaBibliotheque.Recit));
            var rayonDesTribus = CreerLeRayon(racine, RayonDeLaBibliotheque.Tribus);
            rayonDesTribus.Add(Elements.Texte("titre base bibliotheque-titre", E.BIBLIOTHEQUE_TRIBUS));
            tribus = Elements.Conteneur("liste bibliotheque-tribus");
            rayonDesTribus.Add(tribus);
            var rayonDeLaFaune = CreerLeRayon(racine, RayonDeLaBibliotheque.Faune);
            rayonDeLaFaune.Add(Elements.Texte("titre base bibliotheque-titre", E.BIBLIOTHEQUE_FAUNE));
            faune = Elements.Conteneur("liste bibliotheque-faune");
            rayonDeLaFaune.Add(faune);
            var rayonDesReliques = CreerLeRayon(racine, RayonDeLaBibliotheque.Reliques);
            var enteteDesReliques = Elements.Conteneur("vitrine-entete");
            enteteDesReliques.Add(Elements.Texte("titre base bibliotheque-titre", E.BIBLIOTHEQUE_RELIQUES));
            compteDesReliques = Elements.Texte("chiffre souffle sm", "", "vitrine-compte");
            enteteDesReliques.Add(compteDesReliques);
            rayonDesReliques.Add(enteteDesReliques);
            rayonDesReliques.Add(CreerLaVitrine(out ficheDeRelique));
            var rayonDuSavoir = CreerLeRayon(racine, RayonDeLaBibliotheque.Savoir);
            racine = rayonDuSavoir;
            racine.Add(Elements.Texte("titre base bibliotheque-titre", E.BIBLIOTHEQUE_SAVOIR));

            var resume = Elements.Conteneur("carte carte-souffle journal-resume");
            var gauche = Elements.Conteneur("journal-resume-texte");
            nomDuLieu = Elements.Texte("souffle-doux xs");
            gauche.Add(nomDuLieu);
            compte = Elements.Texte("chiffre souffle xl", "", "journal-compte");
            gauche.Add(compte);
            gauche.Add(Elements.Texte("souffle-doux xs", E.JOURNAL_ARRIVES));
            resume.Add(gauche);
            var rail = Elements.Conteneur("rail-de-seuil journal-rail");
            remplissageDuCompte = Elements.Conteneur("rail-de-seuil-remplissage journal-rail-remplissage");
            rail.Add(remplissageDuCompte);
            resume.Add(rail);
            racine.Add(resume);

            var filtres = Elements.Conteneur("filtres");
            for (var i = 0; i < FILTRES.Length; i++)
            {
                var indice = i;
                var puce = Elements.Conteneur("filtre");
                puce.Add(Elements.Texte("sm", FILTRES[i].Libelle));
                puce.AddManipulator(new Clic(() => Filtrer(indice)));
                filtres.Add(puce);
                puces.Add(puce);
            }
            racine.Add(filtres);

            grille = Elements.Conteneur("grille-de-succes");
            racine.Add(grille);
            MarquerLeFiltre();
            Ouvrir(RayonDeLaBibliotheque.Sommaire);
        }

        VisualElement CreerLeRayon(VisualElement racine, RayonDeLaBibliotheque rayon)
        {
            var conteneur = Elements.Conteneur("bibliotheque-rayon", "rayon-" + rayon.ToString().ToLowerInvariant() + "-contenu");
            racine.Add(conteneur);
            rayons[rayon] = conteneur;
            return conteneur;
        }

        void Acces(VisualElement sommaire, RayonDeLaBibliotheque rayon, string titre, string nom)
        {
            var tuile = Elements.Conteneur("carte bibliotheque-acces", nom);
            tuile.Add(Elements.Texte("titre base", titre));
            var compte = Elements.Texte("doux xs bibliotheque-acces-compte");
            Elements.Montrer(compte, false);
            tuile.Add(compte);
            tuile.AddManipulator(new Clic(() => Ouvrir(rayon)));
            sommaire.Add(tuile);
            comptesDuSommaire[rayon] = compte;
        }

        /// Ouvre un rayon (ou le sommaire) ; les autres se cachent. Le rayon reste choisi.
        public void Ouvrir(RayonDeLaBibliotheque rayon)
        {
            var change = Rayon != rayon;
            Rayon = rayon;
            foreach (var paire in rayons) Elements.Montrer(paire.Value, paire.Key == rayon);
            Elements.Montrer(retourAuSommaire, rayon != RayonDeLaBibliotheque.Sommaire);
            if (change) SurRayon?.Invoke(rayon);
        }

        /// Prévenu quand le rayon change : la racine remonte alors le tiroir en haut.
        public System.Action<RayonDeLaBibliotheque> SurRayon;

        /// <summary>
        /// Les comptes du sommaire : seulement ceux que les règles laissent lire — les chapitres
        /// ouverts et ceux à lire, les reliques et les succès des lieux atteints, déjà comptés
        /// dans leurs rayons. Tribus et faune n'ont pas de compte : un total trahirait ce qui reste.
        /// </summary>
        void RafraichirLeSommaire()
        {
            var chapitres = recit.Ouverts == 1 ? E.RAYON_CHAPITRES_UN : Format.Remplir(E.RAYON_CHAPITRES, recit.Ouverts);
            PoserLeCompte(RayonDeLaBibliotheque.Recit, recit.Ouverts == 0 ? null
                : recit.Nouveaux > 0 ? Format.Remplir(E.RAYON_NOUVEAUX, chapitres, recit.Nouveaux) : chapitres);
            Elements.Marquer(comptesDuSommaire[RayonDeLaBibliotheque.Recit].parent, "bibliotheque-acces-nouveau", recit.Nouveaux > 0);
            RafraichirLAccueil();
            PoserLeCompte(RayonDeLaBibliotheque.Reliques, compteDesReliques.text);
            PoserLeCompte(RayonDeLaBibliotheque.Savoir, compte.text);
        }

        /// La carte du dernier chapitre ouvert (revue Carnet) : titre et acte exacts, « nouveau » tant
        /// qu'il n'est pas lu ; la toucher l'ouvre dans le lecteur. Sans chapitre ouvert, rien.
        /// Elle ne se refait que si le chapitre ou son état de lecture change.
        void RafraichirLAccueil()
        {
            var chapitre = recit.Dernier;
            var cle = chapitre == null ? "" : chapitre.Id + "|" + recit.EstNouveau(chapitre.Id);
            if (cle == signatureDeLAccueil) return;
            signatureDeLAccueil = cle;
            accueilDuDernierChapitre.Clear();
            Elements.Montrer(accueilDuDernierChapitre, chapitre != null);
            if (chapitre == null) return;
            var nouveau = recit.EstNouveau(chapitre.Id);
            var (titre, _) = Textes.DuChapitre(chapitre.Id);
            var carte = Elements.Conteneur("carte bibliotheque-dernier-carte", "bibliotheque-dernier-carte");
            Elements.Marquer(carte, "journal-chapitre-nouveau", nouveau);
            if (nouveau) carte.Add(Elements.Texte("mana xs gras journal-nouveau", E.JOURNAL_NOUVEAU));
            carte.Add(Elements.Texte("doux xs", E.JOURNAL_DERNIER));
            carte.Add(Elements.Texte("doux xs journal-acte",
                Format.Remplir(E.ACTE, Format.Romain(chapitre.Acte), Textes.TitreDeLActe(chapitre.Acte))));
            carte.Add(Elements.Texte("titre base", titre));
            var id = chapitre.Id;
            carte.AddManipulator(new Clic(() => LireLeChapitre(id)));
            accueilDuDernierChapitre.Add(carte);
        }

        void PoserLeCompte(RayonDeLaBibliotheque rayon, string texte)
        {
            var label = comptesDuSommaire[rayon];
            Elements.Montrer(label, !string.IsNullOrEmpty(texte));
            if (!string.IsNullOrEmpty(texte)) Elements.Poser(label, texte);
        }

        void Filtrer(int indice)
        {
            filtre = indice;
            MarquerLeFiltre();
            if (dernier != null) Reconstruire(dernier);
        }

        void MarquerLeFiltre()
        {
            for (var i = 0; i < puces.Count; i++) Elements.Marquer(puces[i], "actif", i == filtre);
        }

        /// La Bibliothèque se referme : les chapitres qu'elle montrait sont lus (ticket #25).
        /// Revue Carnet : ouvre un chapitre dans le lecteur du rayon Récit (le marque lu).
        public void LireLeChapitre(string chapitre)
        {
            if (dernier != null) recit.Rafraichir(dernier);
            Ouvrir(RayonDeLaBibliotheque.Recit);
            recit.Lire(chapitre);
        }

        /// Le chapitre ouvert dans le lecteur ; null sur le sommaire du récit.
        public string ChapitreEnLecture => recit.EnLecture;

        public JournalDuRecit Recit => recit;

        public void Rafraichir(EtatJeu etat)
        {
            dernier = etat;
            recit.Rafraichir(etat);
            RafraichirLesTribus(etat);
            RafraichirLaFaune(etat);
            RafraichirLesReliques(etat);
            if (!ReferenceEquals(signature, etat.Permanent.Succes))
            {
                signature = etat.Permanent.Succes;
                Reconstruire(etat);
            }
            RafraichirLeSommaire();
            foreach (var (entree, barre) in enCours)
            {
                var progression = RegleDesSucces.ProgressionVersLeSucces(etat, entree.Succes);
                if (progression == null) continue;
                // Un centième de pourcent ne se voit pas : on n'écrit pas à chaque tick.
                var part = (float)System.Math.Round(progression.Value * 100, 1);
                if (largeurs.TryGetValue(barre, out var avant) && avant == part) continue;
                largeurs[barre] = part;
                Elements.RegleLaLargeur(barre, part / 100.0);
            }
        }

        // Arrivé et en chemin se déplient : ils ne peuvent plus être statiques.
        void Reconstruire(EtatJeu etat)
        {
            grille.Clear();
            enCours.Clear();
            largeurs.Clear();

            // Tous les lieux atteints : `SuccesListables` ne rend rien d'un lieu qu'on n'a pas
            // atteint (§14.6). Le nom en tête est celui du lieu où l'on est.
            var tous = Assises.Toutes.SelectMany(a => RegleDesSucces.SuccesListables(etat, a.Id)).ToList();
            Elements.Poser(nomDuLieu, Format.NomDeLAssiseCapitale(Assises.DuPalier(System.Math.Max(0, etat.Cycle.PaliersOuverts - 1)).Id));
            var arrives = tous.Count(e => e.Acquis);
            Elements.Poser(compte, Format.Remplir(E.JOURNAL_COMPTE, arrives, tous.Count));
            Elements.RegleLaLargeur(remplissageDuCompte, tous.Count == 0 ? 0 : arrives / (double)tous.Count);

            var famille = FILTRES[filtre].Famille;
            var liste = tous.Where(e => famille == null || e.Succes.Famille == famille).ToList();
            if (liste.Count == 0)
            {
                grille.Add(Elements.Texte("tu sm", E.SUCCES_RIEN_ENCORE));
                return;
            }
            // Le plus récent des arrivés d'abord, puis ce qui est en chemin, puis le reste.
            foreach (var entree in liste.Where(e => e.Acquis).Reverse()) grille.Add(Arrive(entree));
            foreach (var entree in liste.Where(e => !e.Acquis && e.Visibilite == VisibiliteDeSucces.Ouvert)) grille.Add(EnChemin(etat, entree));
            foreach (var entree in liste.Where(e => !e.Acquis && e.Visibilite == VisibiliteDeSucces.Ferme)) grille.Add(Ferme(entree));
            // Un emplacement vide dit qu'il y a quelque chose là, pas quoi.
            foreach (var _ in liste.Where(e => !e.Acquis && e.Visibilite == VisibiliteDeSucces.Secret)) grille.Add(Secret());
        }

        static VisualElement Carte(string classe, string[] icone)
        {
            var carte = Elements.Conteneur("carte-de-succes " + classe);
            carte.Add(new Icone(icone));
            return carte;
        }

        /* ─── Ceux qu'il a rencontrés ─────────────────────────────────────────────── */

        /// Les tribus ne se redessinent que lorsque l'une change d'état ou qu'un lieu s'ouvre.
        void RafraichirLesTribus(EtatJeu etat)
        {
            var liste = Bibliotheque.Tribus(etat);
            var cle = string.Join(",", liste.Select(t => t.Espece.Id + ":" + (int)t.Etat));
            if (cle == signatureDesTribus) return;
            signatureDesTribus = cle;
            tribus.Clear();
            foreach (var entree in liste) tribus.Add(Tribu(entree));
        }

        /// Une fiche : la vignette (le portrait, ou sa silhouette), puis ses lignes.
        static VisualElement Fiche(string classes, string nom, UnityEngine.Sprite portrait, bool connue)
        {
            var carte = Elements.Conteneur("carte-de-tribu " + classes + " " + (connue ? "connue" : "apercue"), nom);
            var vignette = Elements.Conteneur("vignette vignette-portrait");
            if (portrait != null)
            {
                vignette.style.backgroundImage = new StyleBackground(portrait);
                if (!connue) vignette.style.unityBackgroundImageTintColor = SILHOUETTE;
            }
            else vignette.Add(new Icone(connue ? Icones.ESPECES : Icones.CADENAS));
            carte.Add(vignette);
            return carte;
        }

        /* ─── Ce qu'il a rapporté ─────────────────────────────────────────────────── */

        /// La vitrine : un groupe par lieu, une niche par relique, la fiche dessous. Construite
        /// une fois, toutes les niches visibles dès le départ ; seules leurs classes changent.
        VisualElement CreerLaVitrine(out VisualElement fiche)
        {
            var vitrine = Elements.Conteneur("vitrine");
            foreach (var assise in Assises.Toutes)
            {
                // Celles des voyages (boucle des reliques, 2026-12-27) à la suite ; cachées hors de la boucle.
                var duLieu = Reliques.DuLieu(assise.Id).Concat(Reliques.DeVoyage.Where(r => r.Assise == assise.Id)).ToList();
                if (duLieu.Count == 0) continue;
                var groupe = Elements.Conteneur("vitrine-lieu", "vitrine-groupe-" + assise.Id);
                groupesDeReliques[assise.Id] = groupe;
                var titre = Elements.Texte("doux xs", Format.NomDeLAssiseCapitale(assise.Id), "vitrine-lieu-" + assise.Id);
                titres[assise.Id] = titre;
                groupe.Add(titre);
                var rangee = Elements.Conteneur("vitrine-rangee");
                foreach (var relique in duLieu)
                {
                    var id = relique.Id;
                    var niche = Elements.Conteneur("niche manquante", "niche-" + id);
                    niche.Add(new Icone(Icones.DeLaRelique(id)));
                    niche.AddManipulator(new Clic(() =>
                    {
                        choisie = choisie == id ? null : id;
                        signatureDesReliques = null;
                        if (dernier != null) RafraichirLesReliques(dernier);
                    }));
                    niches[id] = niche;
                    rangee.Add(niche);
                }
                groupe.Add(rangee);
                vitrine.Add(groupe);
            }
            fiche = Elements.Conteneur("carte vitrine-fiche", "vitrine-fiche");
            Elements.Montrer(fiche, false);
            vitrine.Add(fiche);
            return vitrine;
        }

        /// Ne se refait que lorsqu'une relique est trouvée, qu'un lieu s'atteint ou qu'on choisit.
        void RafraichirLesReliques(EtatJeu etat)
        {
            var trouvees = etat.Permanent.ReliquesTrouvees;
            var boucle = BoucleDesReliques.Active(etat);
            var montrees = boucle ? Reliques.Toutes.Concat(Reliques.DeVoyage).ToList() : Reliques.Toutes.ToList();
            foreach (var relique in Reliques.DeVoyage) if (niches.TryGetValue(relique.Id, out var n)) Elements.Montrer(n, boucle);
            var profondeur = System.Math.Max(etat.Permanent.ProfondeurMaxAtteinte, etat.Cycle.PaliersOuverts);
            // Revue Carnet : les reliques tenues entrent dans la clé — une perte ou une garde se
            // voit même quand la liste des découvertes ne bouge pas.
            var cle = string.Join(",", montrees.Where(r => trouvees.Contains(r.Id)).Select(r => r.Id)) + "|"
                + string.Join(",", etat.Cycle.Reliques) + "|" + profondeur + "|" + Expeditions.Debloquees(etat) + "|" + choisie
                + (boucle ? "|" + string.Join(",", BoucleDesReliques.Acquis(etat).Eveils) + BoucleDesReliques.Acquis(etat).DansLaGlace : "");
            if (cle == signatureDesReliques) return;
            signatureDesReliques = cle;

            var compteTrouvees = montrees.Count(r => trouvees.Contains(r.Id));
            Elements.Poser(compteDesReliques, compteTrouvees == 0 ? E.VITRINE_TROUVEES_AUCUNE
                : compteTrouvees == 1 ? E.VITRINE_TROUVEES_UNE : Format.Remplir(E.VITRINE_TROUVEES, compteTrouvees));
            // Un lieu jamais atteint n'a pas de rangée : ni niches, ni nombre de places.
            foreach (var assise in Assises.Toutes)
                if (groupesDeReliques.TryGetValue(assise.Id, out var groupe))
                {
                    var atteint = Expeditions.LieuAtteint(etat, assise);
                    Elements.Montrer(groupe, atteint);
                    Elements.Poser(titres[assise.Id], atteint ? Format.NomDeLAssiseCapitale(assise.Id) : E.INCONNU);
                }
            if (choisie != null && !Expeditions.LieuAtteint(etat, Assises.ParId(Reliques.ParId(choisie).Assise))) choisie = null;
            foreach (var relique in montrees)
            {
                var niche = niches[relique.Id];
                var trouvee = trouvees.Contains(relique.Id);
                Elements.Marquer(niche, "trouvee", trouvee);
                Elements.Marquer(niche, "manquante", !trouvee);
                Elements.Marquer(niche, "choisie", relique.Id == choisie);
                Elements.Marquer(niche, "tenue", etat.Cycle.Reliques.Contains(relique.Id));
            }

            ficheDeRelique.Clear();
            var ouverte = choisie == null ? null : Reliques.ParId(choisie);
            Elements.Montrer(ficheDeRelique, ouverte != null);
            if (ouverte == null) return;
            var exploit = ouverte.Source == SourceDeRelique.Exploit;
            var condition = Format.Remplir(E.RELIQUE_D_EXPLOIT_CONDITION, Format.DuLieu(ouverte.Assise), Constantes.SEUIL_DU_DRAPEAU_PERMANENT);
            if (trouvees.Contains(ouverte.Id))
            {
                ficheDeRelique.Add(Elements.Texte("titre sm", Format.NomDeLaRelique(ouverte.Id)));
                if (Textes.NOM_DES_RELIQUES.TryGetValue(ouverte.Id, out var texte))
                    ficheDeRelique.Add(Elements.Texte("doux xs", texte.Texte));
                if (boucle) foreach (var ligne in PhrasesDeLaBoucle.FicheDeRelique(etat, ouverte.Id)) ficheDeRelique.Add(Elements.Texte("souffle-doux xs", ligne));
                else ficheDeRelique.Add(Elements.Texte("souffle-doux xs", Format.EffetDeRelique(ouverte)));
                // Découverte ne veut pas dire effet actif : seule la relique tenue agit.
                ficheDeRelique.Add(Elements.Texte("tu xs vitrine-etat", etat.Cycle.Reliques.Contains(ouverte.Id) ? E.RELIQUE_TENUE : E.RELIQUE_PAS_TENUE));
                if (boucle) ficheDeRelique.Add(Elements.Texte("tu xs", PhrasesDeLaBoucle.DOuVientLaRelique(ouverte)));
                else if (exploit) ficheDeRelique.Add(Elements.Texte("tu xs", condition));
                return;
            }
            ficheDeRelique.Add(Elements.Texte("titre tu sm", E.INCONNU));
            // Rien d'un lieu qu'on n'a jamais atteint : pas même d'où elle viendra.
            if (!Expeditions.LieuAtteint(etat, Assises.ParId(ouverte.Assise)))
            {
                ficheDeRelique.Add(Elements.Texte("tu xs", E.RELIQUE_LIEU_INCONNU));
                return;
            }
            if (boucle)
            {
                ficheDeRelique.Add(Elements.Texte("tu xs", PhrasesDeLaBoucle.DOuVientLaRelique(ouverte)));
                return;
            }
            if (exploit)
            {
                ficheDeRelique.Add(Elements.Texte("tu xs", condition));
                return;
            }
            if (!Expeditions.Debloquees(etat))
            {
                ficheDeRelique.Add(Elements.Texte("tu xs", Format.Remplir(E.RELIQUE_ENCORE_CACHEE, Format.DuLieu(ouverte.Assise))));
                return;
            }
            ficheDeRelique.Add(Elements.Texte("tu xs", Format.Remplir(E.RELIQUE_A_RAPPORTER, Format.NomDeLAssise(ouverte.Assise))));
            // Seules les tribus connues se nomment (`Bibliotheque.EstConnue`).
            var tribus = ouverte.Tribus.Select(t => Bibliotheque.EstConnue(etat, t) ? Format.NomDeLEspece(t) : E.RELIQUE_TRIBU_INCONNUE).Distinct();
            ficheDeRelique.Add(Elements.Texte("tu xs", Format.Remplir(E.RELIQUE_TRIBUS, string.Join(", ", tribus))));
        }

        /* ─── Ce qui vit autour ───────────────────────────────────────────────────── */

        void RafraichirLaFaune(EtatJeu etat)
        {
            var liste = Bibliotheque.Faune(etat);
            var cle = string.Join(",", liste.Select(f => f.Id + ":" + (f.Rencontree ? 1 : 0) + (Observations.EstObservee(etat, f.Id) ? "o" : "")));
            if (cle == signatureDeLaFaune) return;
            signatureDeLaFaune = cle;
            faune.Clear();
            foreach (var entree in liste)
            {
                var carte = Fiche("carte-de-faune", "faune-" + entree.Id, imageDeFaune?.Invoke(entree.Dessin, entree.Image), entree.Rencontree);
                var infos = Elements.Conteneur("carte-de-tribu-infos");
                var texte = Textes.TEXTES_DE_LA_FAUNE.First(f => f.Id == entree.Id).Texte;
                if (entree.Rencontree && Observations.EstObservable(entree.Id))
                {
                    // #88 : une bête du pilote se lit entière une fois observée ; avant, comment faire.
                    infos.Add(Elements.Texte("titre sm", Format.Capitale(texte.Nom)));
                    if (Observations.EstObservee(etat, entree.Id))
                    {
                        infos.Add(Elements.Texte("doux xs", texte.Description));
                        if (Textes.OBSERVATIONS_DE_LA_FAUNE.TryGetValue(entree.Id, out var observation))
                            infos.Add(Elements.Texte("tu xs italique", observation, "observation-" + entree.Id));
                    }
                    else infos.Add(Elements.Texte("tu xs", E.FAUNE_A_OBSERVER, "a-observer-" + entree.Id));
                }
                else if (entree.Rencontree)
                {
                    infos.Add(Elements.Texte("titre sm", Format.Capitale(texte.Nom)));
                    infos.Add(Elements.Texte("doux xs", texte.Description));
                }
                else
                {
                    infos.Add(Elements.Texte("titre tu sm", E.INCONNU));
                    infos.Add(Elements.Texte("tu xs", E.FAUNE_APERCUE));
                }
                carte.Add(infos);
                faune.Add(carte);
            }
        }

        VisualElement Tribu(EntreeDeTribu entree)
        {
            var connue = entree.Etat == EtatDeTribu.Connue;
            var carte = Fiche("", "tribu-" + entree.Espece.Id, portraitDe?.Invoke(entree.Espece.Id), connue);

            var infos = Elements.Conteneur("carte-de-tribu-infos");
            var texte = Textes.DeLaTribu(entree.Espece.Id);
            if (connue)
            {
                infos.Add(Elements.Texte("titre sm", Format.Capitale(texte.Tribu)));
                infos.Add(Elements.Texte("souffle-doux xs", Format.Capitale(texte.Representant)));
                infos.Add(Elements.Texte("doux xs", texte.Moeurs));
                infos.Add(Elements.Texte("tu xs italique", "« " + texte.Citation + " »"));
                // Son texte long (#131), ouvert à son seuil de 25 : une récompense du Carnet.
                if (entree.Histoire != null) infos.Add(Elements.Texte("doux xs histoire-de-tribu", entree.Histoire));
            }
            else
            {
                infos.Add(Elements.Texte("titre tu sm", E.INCONNU));
                infos.Add(Elements.Texte("tu xs", E.TRIBU_APERCUE));
            }
            carte.Add(infos);
            return carte;
        }

        /* ─── Ce qu'il sait : le détail d'un succès ───────────────────────────────── */

        /// Toucher une carte ouvre son détail, toucher encore le referme ; un seul ouvert.
        void RendreDepliable(VisualElement carte, SuccesAffichable entree)
        {
            var detail = Elements.Conteneur("detail-de-succes");
            carte.Add(detail);
            carte.Add(Elements.Texte("tu xs indice-de-detail", E.DETAIL_TOUCHER));
            void Montrer(bool visible)
            {
                detail.Clear();
                Elements.Montrer(detail, visible);
                if (!visible || dernier == null) return;
                var d = Bibliotheque.Detail(dernier, entree.Succes);
                detail.Add(Elements.Texte("doux xs", Format.Remplir(E.DETAIL_QUAND, d.Condition)));
                if (d.Effet != null) detail.Add(Elements.Texte("souffle-doux xs", Format.Remplir(E.DETAIL_EFFET, d.Effet)));
                if (d.NoteDansLaVie.HasValue) detail.Add(Elements.Texte("tu xs", Format.Remplir(E.DETAIL_NOTE, d.NoteDansLaVie.Value)));
            }
            Montrer(ouvert == entree.Succes.Id);
            carte.AddManipulator(new Clic(() =>
            {
                ouvert = ouvert == entree.Succes.Id ? null : entree.Succes.Id;
                if (dernier != null) Reconstruire(dernier);
            }));
        }

        VisualElement Arrive(SuccesAffichable entree)
        {
            var texte = Textes.DuSucces(entree.Succes.Id);
            var carte = Carte("arrive", Icones.JOURNAL);
            carte.Add(Elements.Texte("titre sm", texte.Nom));
            carte.Add(Elements.Texte("tu xs italique", texte.Rapport));
            carte.Add(Elements.Texte("souffle-doux xs", E.ARRIVE));
            RendreDepliable(carte, entree);
            return carte;
        }

        VisualElement EnChemin(EtatJeu etat, SuccesAffichable entree)
        {
            var texte = Textes.DuSucces(entree.Succes.Id);
            var carte = Carte("en-chemin", Icones.JOURNAL);
            carte.Add(Elements.Texte("titre sm", texte.Nom));
            carte.Add(Elements.Texte("tu xs", texte.Condition));
            // Sans seuil mesurable (creux au complet), pas de barre : une barre fixe à zéro
            // dirait une progression qui n'existe pas.
            if (RegleDesSucces.ProgressionVersLeSucces(etat, entree.Succes) != null)
            {
                var rail = Elements.Conteneur("succes-rail");
                var barre = Elements.Conteneur("succes-barre");
                rail.Add(barre);
                carte.Add(rail);
                enCours.Add((entree, barre));
            }
            RendreDepliable(carte, entree);
            return carte;
        }

        static VisualElement Ferme(SuccesAffichable entree)
        {
            var carte = Carte("ferme", Icones.CADENAS);
            carte.Add(Elements.Texte("titre tu sm", Textes.DuSucces(entree.Succes.Id).Nom));
            return carte;
        }

        static VisualElement Secret()
        {
            var carte = Carte("secret", Icones.CADENAS);
            carte.Add(Elements.Texte("tu sm", E.INCONNU));
            return carte;
        }
    }
}
