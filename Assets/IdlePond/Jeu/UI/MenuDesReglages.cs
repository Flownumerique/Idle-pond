using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// Les six catégories des réglages (revue #66), et le sommaire qui les liste.
    public enum CategorieDeReglages { Sommaire, Son, Affichage, Experience, Accessibilite, Sauvegarde, APropos }

    /// <summary>
    /// Le tiroir des réglages (spec du 2026-10-08, six catégories de la revue #66) : un
    /// sommaire en liste — titre et description, lisible au doigt —, puis une page par
    /// catégorie, avec un retour. La catégorie ouverte reste ouverte d'une visite du tiroir à
    /// l'autre pendant la séance. Chaque geste passe par `MagasinDeReglages.Modifier` et
    /// s'applique tout de suite ; il n'y a pas de bouton Valider. Les préférences ne touchent
    /// jamais la partie : Rétablir les réglages n'efface rien, Effacer la partie est à part,
    /// dans Sauvegarde et données.
    ///
    /// Les contrôles sont faits maison, comme le reste de l'écran : le `Slider` et le
    /// `Toggle` d'Unity arrivent avec le style du thème par défaut, et un curseur à
    /// glisser se vise mal au doigt. Un volume se règle par crans (− et +), un choix par
    /// des puces, comme les filtres du Journal.
    ///
    /// Le menu ne lit pas l'écran lui-même : ce qu'il ne sait pas (le format reconnu, le
    /// plein écran courant, la plateforme) lui est donné par la racine.
    /// </summary>
    public sealed class MenuDesReglages
    {
        const double CRAN_DE_VOLUME = 0.1;
        const double CRAN_DE_TAILLE = 0.05;

        /// Les noms des entrées du sommaire gardent ceux des anciens onglets quand ils existaient.
        /// #66 (Q25) : chaque catégorie a son pictogramme, à gauche de son titre.
        static readonly (CategorieDeReglages Categorie, string Titre, string Detail, string Nom, string[] Picto)[] CATEGORIES =
        {
            (CategorieDeReglages.Son, E.CATEGORIE_SON, E.CATEGORIE_SON_DETAIL, "onglet-son", Icones.HAUT_PARLEUR),
            (CategorieDeReglages.Affichage, E.CATEGORIE_AFFICHAGE, E.CATEGORIE_AFFICHAGE_DETAIL, "onglet-affichage", Icones.ECRAN),
            (CategorieDeReglages.Experience, E.CATEGORIE_EXPERIENCE, E.CATEGORIE_EXPERIENCE_DETAIL, "onglet-jeu", Icones.MANETTE),
            (CategorieDeReglages.Accessibilite, E.CATEGORIE_ACCESSIBILITE, E.CATEGORIE_ACCESSIBILITE_DETAIL, "onglet-accessibilite", Icones.SILHOUETTE),
            (CategorieDeReglages.Sauvegarde, E.CATEGORIE_SAUVEGARDE, E.CATEGORIE_SAUVEGARDE_DETAIL, "onglet-sauvegarde", Icones.COFFRE),
            (CategorieDeReglages.APropos, E.CATEGORIE_A_PROPOS, E.CATEGORIE_A_PROPOS_DETAIL, "onglet-a-propos", Icones.INFO),
        };

        readonly MagasinDeReglages magasin;
        readonly Func<FormatDAffichage> formatReconnu;
        readonly Func<bool> pleinEcranCourant;
        readonly bool mobile;
        readonly List<Action<Reglages>> rafraichisseurs = new List<Action<Reglages>>();
        readonly Dictionary<CategorieDeReglages, VisualElement> pages = new Dictionary<CategorieDeReglages, VisualElement>();
        readonly List<Action> annulations = new List<Action>();
        readonly VisualElement sommaire;
        readonly VisualElement retour;
        readonly Label titreDeLaPage;

        /// La catégorie ouverte, ou le sommaire.
        public CategorieDeReglages Categorie { get; private set; } = CategorieDeReglages.Sommaire;

        /// Appelé quand une autre catégorie s'ouvre : la racine remonte le défilement.
        public Action<CategorieDeReglages> SurCategorie;

        /// Ce que la page Jeu demande à la partie pour l'emporter et la reprendre : le code de la
        /// partie, le presse-papiers, et l'import, qui rend son refus ou null s'il a réussi.
        public sealed class Transfert
        {
            public Func<string> Exporter;
            /// Pose le code dans le presse-papiers ; vrai seulement si on a pu le relire (#50).
            public Func<string, bool> Copier;
            public Func<string, string> Importer;
            /// Lit un code SANS rien écrire (#50, revue #66) : le refus, ou ce que la partie
            /// importée contient, pour le montrer avant de remplacer quoi que ce soit.
            public Func<string, (string Refus, ResumeDeLaPartie Resume)> Examiner;
            /// Envoyer le relevé (télémétrie, 2026-12-02) : reçoit le rappel qui pose le texte final.
            public Action<Action<string>> EnvoyerLeReleve;
            /// Sauvegarder maintenant (#50, #66) : faux si la demande est refusée (une autre attend).
            public Func<bool> SauvegarderMaintenant;
            /// #137 : enregistre la partie dans un fichier ; rend le texte que le bouton dit.
            public Func<string> EnregistrerUnFichier;
            /// #137, navigateur : ouvre le sélecteur ; le rappel reçoit le texte, ou null.
            public Action<Action<string>> ChoisirUnFichier;
            /// #137, ailleurs : le dossier et les fichiers qu'on peut ouvrir, et leur lecture.
            public Func<(string Dossier, IReadOnlyList<string> Fichiers)> FichiersProposes;
            public Func<string, string> LireUnFichier;
            /// #137 : comme `Examiner` et `Importer`, pour le texte d'un fichier.
            public Func<string, (string Refus, ResumeDeLaPartie Resume)> ExaminerUnFichier;
            public Func<string, string> ImporterUnFichier;
            /// #52 : lance ou arrête la mesure des performances ; rend vrai si elle tourne.
            public Func<bool> BasculerLaMesure;
            public Func<bool> MesureEnCours;
            /// 2026-12-23 : tout effacer, partie, secours, réglages et regard ; rien n'est gardé.
            public Action ToutEffacer;
        }

        /// Le temps où « Copié. » remplace le libellé du bouton.
        const long DUREE_DU_COPIE_MS = 2000;

        public MenuDesReglages(VisualElement racine, MagasinDeReglages magasin, Func<FormatDAffichage> formatReconnu,
            Func<bool> pleinEcranCourant, bool pleinEcranDisponible, bool mobile, Action effacerLaPartie, Transfert transfert)
        {
            this.magasin = magasin;
            this.formatReconnu = formatReconnu;
            this.pleinEcranCourant = pleinEcranCourant;
            this.mobile = mobile;
            racine.AddToClassList("reglages");

            sommaire = Elements.Conteneur("reglages-sommaire", "reglages-sommaire");
            foreach (var c in CATEGORIES) AjouterAuSommaire(c.Categorie, c.Titre, c.Detail, c.Nom, c.Picto);
            var pied = Ligne(sommaire, E.RETABLIR_LES_REGLAGES, E.RETABLIR_DETAIL);
            pied.Add(BoutonAConfirmer(E.RETABLIR_LES_REGLAGES, "retablir-reglages", "bouton-sobre",
                () => magasin.Modifier(_ => Reglages.ParDefaut)));
            racine.Add(sommaire);

            var tete = Elements.Conteneur("reglages-tete", "reglages-tete");
            retour = Elements.Conteneur("bouton bouton-sobre bouton-compact reglages-retour", "reglages-retour");
            retour.Add(Elements.Texte("sm", E.REGLAGES_RETOUR));
            retour.AddManipulator(new Clic(() => Ouvrir(CategorieDeReglages.Sommaire)));
            tete.Add(retour);
            titreDeLaPage = Elements.Texte("titre lg reglages-titre", "", "reglages-titre");
            tete.Add(titreDeLaPage);
            racine.Add(tete);

            ConstruireLeSon(Page(racine, CategorieDeReglages.Son));
            ConstruireLAffichage(Page(racine, CategorieDeReglages.Affichage), pleinEcranDisponible);
            ConstruireLExperience(Page(racine, CategorieDeReglages.Experience));
            ConstruireLAccessibilite(Page(racine, CategorieDeReglages.Accessibilite));
            ConstruireLaSauvegarde(Page(racine, CategorieDeReglages.Sauvegarde), effacerLaPartie, transfert);
            ConstruireLAPropos(Page(racine, CategorieDeReglages.APropos), transfert);

            Afficher(Categorie);
            Rafraichir(magasin.Courants);
        }

        public void Rafraichir(Reglages r)
        {
            foreach (var rafraichir in rafraichisseurs) rafraichir(r);
        }

        /// Le tiroir se ferme : une confirmation armée ne doit pas attendre son retour.
        public void Fermer()
        {
            foreach (var annuler in annulations) annuler();
        }

        /* ─── Le sommaire et les pages ──────────────────────────────────────────────── */

        /// Une entrée du sommaire : une carte, son titre et ce qu'on y trouve.
        void AjouterAuSommaire(CategorieDeReglages categorie, string titre, string detail, string nom, string[] picto)
        {
            var carte = Elements.Conteneur("carte reglages-categorie", nom);
            if (picto != null)
            {
                var icone = new Icone(picto);
                icone.AddToClassList("reglages-picto");
                carte.Add(icone);
            }
            var textes = Elements.Conteneur("reglages-categorie-textes");
            textes.Add(Elements.Texte("titre base", titre));
            textes.Add(Elements.Texte("doux sm", detail));
            carte.Add(textes);
            carte.Add(Elements.Texte("titre lg doux", "›"));
            carte.AddManipulator(new Clic(() => Ouvrir(categorie)));
            sommaire.Add(carte);
        }

        VisualElement Page(VisualElement racine, CategorieDeReglages categorie)
        {
            var page = Elements.Conteneur("reglages-page", "reglages-page-" + Nom(categorie));
            racine.Add(page);
            pages[categorie] = page;
            return page;
        }

        static string Nom(CategorieDeReglages categorie)
        {
            foreach (var c in CATEGORIES) if (c.Categorie == categorie) return c.Nom.Substring("onglet-".Length);
            return "sommaire";
        }

        static string TitreDe(CategorieDeReglages categorie)
        {
            foreach (var c in CATEGORIES) if (c.Categorie == categorie) return c.Titre;
            return "";
        }

        /// Ouvre une catégorie (ou revient au sommaire) : une confirmation armée se désarme.
        public void Ouvrir(CategorieDeReglages categorie)
        {
            var autre = categorie != Categorie;
            Afficher(categorie);
            Fermer();
            if (autre) SurCategorie?.Invoke(categorie);
        }

        void Afficher(CategorieDeReglages categorie)
        {
            Categorie = categorie;
            var auSommaire = categorie == CategorieDeReglages.Sommaire;
            Elements.Montrer(sommaire, auSommaire);
            Elements.Montrer(retour.parent, !auSommaire);
            Elements.Poser(titreDeLaPage, TitreDe(categorie));
            foreach (var paire in pages) Elements.Montrer(paire.Value, paire.Key == categorie);
        }

        /* ─── Les pages ───────────────────────────────────────────────────────────── */

        void ConstruireLeSon(VisualElement page)
        {
            PasAPas(page, E.VOLUME_GENERAL, "volume-general", r => r.VolumeGeneral, (r, v) => r with { VolumeGeneral = v }, CRAN_DE_VOLUME);
            PasAPas(page, E.VOLUME_MUSIQUE, "volume-musique", r => r.VolumeMusique, (r, v) => r with { VolumeMusique = v }, CRAN_DE_VOLUME);
            PasAPas(page, E.VOLUME_EFFETS, "volume-effets", r => r.VolumeEffets, (r, v) => r with { VolumeEffets = v }, CRAN_DE_VOLUME);
            OuiNon(page, E.COUPER_LE_SON, null, "muet", r => r.Muet, (r, v) => r with { Muet = v });
            OuiNon(page, E.SE_TAIRE_DERRIERE, null, "muet-derriere", r => r.MuetEnArrierePlan, (r, v) => r with { MuetEnArrierePlan = v });
            if (mobile)
                OuiNon(page, E.VIBRATIONS, E.VIBRATIONS_DETAIL, "vibrations", r => r.Vibrations, (r, v) => r with { Vibrations = v });
        }

        void ConstruireLAffichage(VisualElement page, bool pleinEcranDisponible)
        {
            var reconnu = Choix(page, E.FORMAT_D_AFFICHAGE, "", new[]
            {
                Option(E.FORMAT_AUTO, "format-auto", r => r.Affichage == FormatDAffichage.Auto, r => r with { Affichage = FormatDAffichage.Auto }),
                Option(E.FORMAT_TELEPHONE, "format-telephone", r => r.Affichage == FormatDAffichage.Telephone, r => r with { Affichage = FormatDAffichage.Telephone }),
                Option(E.FORMAT_TABLETTE, "format-tablette", r => r.Affichage == FormatDAffichage.Tablette, r => r with { Affichage = FormatDAffichage.Tablette }),
                Option(E.FORMAT_PC, "format-pc", r => r.Affichage == FormatDAffichage.Pc, r => r with { Affichage = FormatDAffichage.Pc }),
            });
            rafraichisseurs.Add(_ => Elements.Poser(reconnu, Format.Remplir(E.FORMAT_DETECTE, NomDu(formatReconnu()))));
            // La taille de l'interface est dans Accessibilité : une seule source (#66).

            if (pleinEcranDisponible)
                OuiNon(page, E.PLEIN_ECRAN, null, "plein-ecran", r => r.PleinEcran ?? pleinEcranCourant(), (r, v) => r with { PleinEcran = v });

            Choix(page, E.IMAGES_PAR_SECONDE, E.IMAGES_DETAIL, new[]
            {
                Option("30", "images-30", r => LimiteDe(r) == LimiteDImages.Trente, r => r with { Images = LimiteDImages.Trente }),
                Option("60", "images-60", r => LimiteDe(r) == LimiteDImages.Soixante, r => r with { Images = LimiteDImages.Soixante }),
                Option(E.IMAGES_SANS_LIMITE, "images-sans-limite", r => LimiteDe(r) == LimiteDImages.Illimitee, r => r with { Images = LimiteDImages.Illimitee }),
            });

            // L'énergie (2026-12-01) : moins d'images, et l'écran qui ne s'éteint pas.
            OuiNon(page, E.ECONOMIE_D_ENERGIE, E.ECONOMIE_DETAIL, "economie", r => r.EconomieDEnergie, (r, v) => r with { EconomieDEnergie = v });
            if (mobile)
                OuiNon(page, E.ECRAN_ALLUME, E.ECRAN_ALLUME_DETAIL, "ecran-allume", r => r.EcranAllume, (r, v) => r with { EcranAllume = v });
        }

        void ConstruireLExperience(VisualElement page)
        {
            Choix(page, E.NOTATION, null, new[]
            {
                Option("1.25 M", "notation-suffixes", r => r.Notation == Notation.Suffixes, r => r with { Notation = Notation.Suffixes }),
                Option("1.25e+6", "notation-scientifique", r => r.Notation == Notation.Scientifique, r => r with { Notation = Notation.Scientifique }),
                Option("12.5e+6", "notation-ingenieur", r => r.Notation == Notation.Ingenieur, r => r with { Notation = Notation.Ingenieur }),
            });
            OuiNon(page, E.ANNONCES_DE_SUCCES, E.ANNONCES_DETAIL, "annonces-affichees", r => r.AnnoncesAffichees, (r, v) => r with { AnnoncesAffichees = v });
            OuiNon(page, E.INDICATIONS, E.INDICATIONS_DETAIL, "indications", r => r.Indications, (r, v) => r with { Indications = v });
            OuiNon(page, E.OBJECTIF_AFFICHE, E.OBJECTIF_AFFICHE_DETAIL, "objectif-affiche", r => r.ObjectifAffiche, (r, v) => r with { ObjectifAffiche = v });
            OuiNon(page, E.CONFIRMER_LA_RENAISSANCE, E.CONFIRMER_LA_RENAISSANCE_DETAIL, "confirmer-renaissance",
                r => r.ConfirmerLaRenaissance, (r, v) => r with { ConfirmerLaRenaissance = v });
            if (!mobile) ConstruireLesRaccourcis(page);

            // Revue #66 : l'aide courte se relit ici, sans rejouer le guidage ni rien réinitialiser.
            var aide = Ligne(page, E.AIDE_COURTE, null);
            var liste = Elements.Conteneur("reglages-aide", "aide-courte");
            foreach (var phrase in new[] { E.AIDE_TOUCHER, E.AIDE_COMPAGNONS, E.AIDE_CREUSER, E.AIDE_MENU })
                liste.Add(Elements.Texte("sm reglages-detail", "· " + phrase));
            aide.Add(liste);
        }

        /// <summary>
        /// Sauvegarde et données (ticket #50, revue #66) : ce qu'on sait de la sauvegarde,
        /// sauvegarder sur demande, emporter et reprendre un code, puis, à part et en dernier,
        /// recommencer. Rien n'y annonce un succès que le pipeline n'a pas confirmé.
        /// </summary>
        void ConstruireLaSauvegarde(VisualElement page, Action effacerLaPartie, Transfert transfert)
        {
            var sauvegarde = Ligne(page, E.SAUVEGARDE, E.SAUVEGARDE_DETAIL);
            var etatDeLaSauvegarde = Elements.Texte("sm reglages-detail", "", "etat-de-la-sauvegarde");
            sauvegarde.Add(etatDeLaSauvegarde);
            VisualElement maintenant = null;
            Label libelleMaintenant = null;
            if (transfert?.SauvegarderMaintenant != null)
            {
                maintenant = Elements.Conteneur("bouton bouton-sobre reglages-action", "sauvegarder-maintenant");
                libelleMaintenant = Elements.Texte("base titre", E.SAUVEGARDER_MAINTENANT);
                maintenant.Add(libelleMaintenant);
                sauvegarde.Add(maintenant);
            }
            sauvegarde.Add(Elements.Texte("doux sm reglages-detail", E.SAUVEGARDE_STOCKAGE));

            // Relue chaque seconde tant que la page est là ; le bouton attend la réponse en cours.
            void LireLaSauvegarde()
            {
                var suivi = SuiviDeSauvegarde.DeLaSeance;
                Elements.Poser(etatDeLaSauvegarde, Format.EtatDeSauvegarde(suivi, Format.HeureLocale));
                if (maintenant == null) return;
                var enCours = suivi.Courant == SuiviDeSauvegarde.Etat.EnCoursDEnregistrement;
                maintenant.EnableInClassList("inactif", enCours);
                Elements.Poser(libelleMaintenant, enCours ? E.SAUVEGARDE_EN_COURS_BOUTON : E.SAUVEGARDER_MAINTENANT);
            }
            maintenant?.AddManipulator(new Clic(() =>
            {
                if (transfert.SauvegarderMaintenant()) LireLaSauvegarde();
            }));
            LireLaSauvegarde();
            etatDeLaSauvegarde.schedule.Execute(LireLaSauvegarde).Every(1000);

            ConstruireLeTransfert(page, transfert);

            // Recommencer, à part et en dernier : loin de tout geste courant.
            var danger = Elements.Conteneur("reglages-danger", "reglages-danger");
            page.Add(danger);
            danger.Add(Elements.Texte("titre base", E.RECOMMENCER));
            var ligne = Ligne(danger, E.EFFACER_LA_PARTIE, E.EFFACER_DETAIL);
            ligne.Add(Elements.Texte("doux sm reglages-detail", E.EFFACER_AVANT));
            ligne.Add(BoutonAConfirmer(E.EFFACER_LA_PARTIE, "reinitialiser", "bouton-danger", effacerLaPartie));
            if (transfert?.ToutEffacer != null)
            {
                var tout = Ligne(danger, E.TOUT_EFFACER, E.TOUT_EFFACER_DETAIL);
                tout.Add(Elements.Texte("doux sm reglages-detail", E.EFFACER_AVANT));
                tout.Add(BoutonAConfirmer(E.TOUT_EFFACER, "tout-effacer", "bouton-danger", transfert.ToutEffacer));
            }
        }

        /// À propos : quel build tourne (#48), et le relevé, envoyé seulement sur demande.
        void ConstruireLAPropos(VisualElement page, Transfert transfert)
        {
            var aPropos = Ligne(page, E.A_PROPOS, null);
            var identite = IdentiteDuBuild.DuJeu();
            aPropos.Add(Elements.Texte("chiffre doux sm reglages-detail", Format.Identite(identite), "a-propos-version"));
            // Revue #66 §10 : le format reconnu et celui choisi, le même qu'à Affichage.
            var format = Elements.Texte("doux sm reglages-detail", "", "a-propos-format");
            aPropos.Add(format);
            rafraichisseurs.Add(r => Elements.Poser(format, Format.Remplir(E.A_PROPOS_FORMAT,
                NomDu(formatReconnu()), r.Affichage == FormatDAffichage.Auto ? E.FORMAT_AUTO : NomDu(r.Affichage))));
            // #48 : le SHA complet, dans un champ où il se sélectionne (le presse-papiers n'est pas sûr partout).
            if (identite.Connue)
            {
                aPropos.Add(Elements.Texte("doux sm reglages-detail", E.A_PROPOS_COMMIT));
                var commit = new TextField { name = "a-propos-commit", isReadOnly = true, value = identite.commit };
                commit.AddToClassList("code-champ");
                aPropos.Add(commit);
            }
            if (transfert?.BasculerLaMesure != null) ConstruireLaMesure(page, transfert);
            if (transfert?.EnvoyerLeReleve != null) ConstruireLEnvoi(page, transfert.EnvoyerLeReleve);
        }

        /// <summary>
        /// #52 : mesurer les performances sur cet appareil. La mesure affiche une ligne en haut
        /// de l'écran ; le relevé envoyé ensuite l'emporte. Rien n'est gardé dans la partie.
        /// </summary>
        void ConstruireLaMesure(VisualElement page, Transfert transfert)
        {
            var ligne = Ligne(page, E.MESURER_LES_PERFORMANCES, E.MESURER_DETAIL);
            var bouton = Elements.Conteneur("bouton bouton-sobre reglages-action", "mesurer-les-performances");
            var libelle = Elements.Texte("base titre", "");
            bouton.Add(libelle);
            void Poser() => Elements.Poser(libelle, transfert.MesureEnCours?.Invoke() == true ? E.ARRETER_LA_MESURE : E.LANCER_LA_MESURE);
            bouton.AddManipulator(new Clic(() =>
            {
                transfert.BasculerLaMesure();
                Poser();
            }));
            Poser();
            ligne.Add(bouton);
        }

        /// <summary>
        /// Emporter et reprendre la partie (lot 6, 2026-11-30). Copier montre aussi le code
        /// dans un champ où il se sélectionne : le presse-papiers n'est pas sûr partout — dans
        /// un navigateur, Unity ne l'atteint pas toujours. Reprendre passe par une
        /// confirmation, comme Effacer : la partie en cours est remplacée.
        /// </summary>
        void ConstruireLeTransfert(VisualElement page, Transfert transfert)
        {
            if (transfert == null) return;

            var emporter = Ligne(page, E.EMPORTER_LA_PARTIE, E.EMPORTER_DETAIL);
            var code = new TextField { name = "code-emporte", isReadOnly = true };
            code.AddToClassList("code-champ");
            Elements.Montrer(code, false);
            var copier = Elements.Conteneur("bouton bouton-sobre", "copier-le-code");
            var libelle = Elements.Texte("base titre", E.COPIER_LE_CODE);
            copier.Add(libelle);
            IVisualElementScheduledItem minuterie = null;
            copier.AddManipulator(new Clic(() =>
            {
                var texte = transfert.Exporter();
                code.value = texte;
                Elements.Montrer(code, true);
                // « Copié. » seulement si le presse-papiers l'a confirmé ; sinon, le champ suffit.
                Elements.Poser(libelle, transfert.Copier(texte) ? E.CODE_COPIE : E.CODE_A_SELECTIONNER);
                minuterie?.Pause();
                minuterie = copier.schedule.Execute(() => Elements.Poser(libelle, E.COPIER_LE_CODE)).StartingIn(DUREE_DU_COPIE_MS);
            }));
            emporter.Add(copier);
            emporter.Add(code);
            if (transfert.EnregistrerUnFichier != null)
            {
                // #137 (Q24) : le fichier, à côté du code.
                var enregistrer = Elements.Conteneur("bouton bouton-sobre reglages-action", "enregistrer-un-fichier");
                enregistrer.Add(Elements.Texte("base titre", E.ENREGISTRER_UN_FICHIER));
                var issueDuFichier = Elements.Texte("doux sm reglages-detail", "", "issue-du-fichier");
                Elements.Montrer(issueDuFichier, false);
                enregistrer.AddManipulator(new Clic(() =>
                {
                    Elements.Poser(issueDuFichier, transfert.EnregistrerUnFichier());
                    Elements.Montrer(issueDuFichier, true);
                }));
                emporter.Add(enregistrer);
                emporter.Add(issueDuFichier);
                annulations.Add(() => Elements.Montrer(issueDuFichier, false));
            }
            // Le code d'une partie vieillit avec elle : le tiroir refermé, on le cache.
            annulations.Add(() => Elements.Montrer(code, false));

            var reprendre = Ligne(page, E.REPRENDRE_UN_CODE, E.REPRENDRE_DETAIL);
            var colle = new TextField { name = "code-colle" };
            colle.AddToClassList("code-champ");
            reprendre.Add(colle);
            var refus = Elements.Texte("doux sm reglages-detail code-refus", "", "code-refus");
            Elements.Montrer(refus, false);
            // Revue #66 : d'abord lire le code, sans rien écrire ; puis montrer ce qu'il contient,
            // et seulement alors proposer de remplacer la partie, avec une confirmation.
            var examen = Elements.Conteneur("carte reglages-examen", "code-examen");
            var resume = Elements.Texte("sm reglages-detail", "", "code-resume");
            // #137 : le texte d'un fichier en attente de confirmation ; null pour le code collé.
            string fichierLu = null;
            var titreDeLExamen = Elements.Texte("titre base", E.CODE_CONTIENT, "code-examen-titre");
            examen.Add(titreDeLExamen);
            examen.Add(resume);
            examen.Add(Elements.Texte("doux sm reglages-detail", E.CODE_AVANT_DE_REMPLACER));
            var remplacer = BoutonAConfirmer(E.REPRENDRE_CE_CODE, "reprendre-le-code", "bouton-danger", () =>
            {
                var raison = fichierLu != null && transfert.ImporterUnFichier != null
                    ? transfert.ImporterUnFichier(fichierLu)
                    : transfert.Importer(colle.value);
                fichierLu = null;
                Elements.Poser(refus, raison ?? "");
                Elements.Montrer(refus, raison != null);
                Elements.Montrer(examen, false);
                if (raison == null) colle.value = "";
            });
            examen.Add(remplacer);
            var annuler = Elements.Conteneur("bouton bouton-sobre reglages-action", "code-annuler");
            annuler.Add(Elements.Texte("base titre", E.ANNULER));
            annuler.AddManipulator(new Clic(() =>
            {
                Elements.Montrer(examen, false);
                Fermer();
            }));
            examen.Add(annuler);
            Elements.Montrer(examen, false);

            var lire = Elements.Conteneur("bouton bouton-sobre reglages-action", "lire-le-code");
            lire.Add(Elements.Texte("base titre", E.LIRE_CE_CODE));
            lire.AddManipulator(new Clic(() =>
            {
                Fermer();
                fichierLu = null;
                Elements.Poser(titreDeLExamen, E.CODE_CONTIENT);
                if (transfert.Examiner == null)
                {
                    Elements.Montrer(examen, true);
                    Elements.Poser(resume, "");
                    return;
                }
                var (raison, lu) = transfert.Examiner(colle.value);
                Elements.Poser(refus, raison ?? "");
                Elements.Montrer(refus, raison != null);
                Elements.Montrer(examen, raison == null);
                if (raison == null) Elements.Poser(resume, DecrireLImport(lu));
            }));
            reprendre.Add(lire);

            // #137 : ouvrir un fichier mène au même examen, puis à la même confirmation.
            VisualElement listeDesFichiers = null;
            if (transfert.ExaminerUnFichier != null && (transfert.ChoisirUnFichier != null || transfert.FichiersProposes != null))
            {
                void ExaminerLeTexte(string texte)
                {
                    Fermer();
                    if (listeDesFichiers != null) Elements.Montrer(listeDesFichiers, false);
                    var (raison, lu) = transfert.ExaminerUnFichier(texte ?? "");
                    fichierLu = raison == null ? texte : null;
                    Elements.Poser(titreDeLExamen, E.FICHIER_CONTIENT);
                    Elements.Poser(refus, raison ?? "");
                    Elements.Montrer(refus, raison != null);
                    Elements.Montrer(examen, raison == null);
                    if (raison == null) Elements.Poser(resume, DecrireLImport(lu));
                }

                var ouvrir = Elements.Conteneur("bouton bouton-sobre reglages-action", "ouvrir-un-fichier");
                ouvrir.Add(Elements.Texte("base titre", E.OUVRIR_UN_FICHIER));
                reprendre.Add(ouvrir);
                if (transfert.ChoisirUnFichier != null)
                {
                    ouvrir.AddManipulator(new Clic(() => transfert.ChoisirUnFichier(texte =>
                    {
                        // Annulé : rien ne change, rien ne se dit.
                        if (texte != null) ExaminerLeTexte(texte);
                    })));
                }
                else
                {
                    listeDesFichiers = Elements.Conteneur("reglages-fichiers", "fichiers-proposes");
                    Elements.Montrer(listeDesFichiers, false);
                    reprendre.Add(listeDesFichiers);
                    ouvrir.AddManipulator(new Clic(() =>
                    {
                        listeDesFichiers.Clear();
                        var (dossier, fichiers) = transfert.FichiersProposes();
                        if (fichiers.Count == 0)
                            listeDesFichiers.Add(Elements.Texte("doux sm reglages-detail", Format.Remplir(E.AUCUN_FICHIER, dossier)));
                        else
                        {
                            listeDesFichiers.Add(Elements.Texte("doux sm reglages-detail", Format.Remplir(E.FICHIERS_DU_DOSSIER, dossier)));
                            foreach (var chemin in fichiers)
                            {
                                var choix = Elements.Conteneur("bouton bouton-sobre bouton-compact reglages-action", "fichier-propose");
                                choix.Add(Elements.Texte("sm", System.IO.Path.GetFileName(chemin)));
                                var lu = chemin;
                                choix.AddManipulator(new Clic(() => ExaminerLeTexte(transfert.LireUnFichier?.Invoke(lu))));
                                listeDesFichiers.Add(choix);
                            }
                        }
                        Elements.Montrer(listeDesFichiers, true);
                    }));
                    annulations.Add(() => Elements.Montrer(listeDesFichiers, false));
                }
            }

            reprendre.Add(refus);
            reprendre.Add(examen);
            colle.RegisterValueChangedCallback(_ =>
            {
                fichierLu = null;
                Elements.Montrer(refus, false);
                Elements.Montrer(examen, false);
            });
            // Le tiroir refermé, un examen en attente ne survit pas : il faudra relire le code.
            annulations.Add(() =>
            {
                fichierLu = null;
                Elements.Montrer(examen, false);
            });
        }

        /// Ce que contient la partie d'un code : le lieu le plus bas, le mana, la vie s'il y en a eu plusieurs.
        public static string DecrireLImport(ResumeDeLaPartie r)
        {
            if (r == null) return "";
            var morceaux = new List<string>();
            if (r.Lieu != null) morceaux.Add(r.Lieu);
            if (r.Vie != null) morceaux.Add(r.Vie);
            if (r.Mana != null) morceaux.Add(r.Mana);
            return string.Join(" · ", morceaux);
        }

        /// <summary>
        /// Envoyer le relevé au PC, ou le télécharger (télémétrie, 2026-12-02). Le bouton dit
        /// « Envoi… » et ne répond plus tant que l'envoi court ; puis il dit ce qui s'est passé,
        /// et le libellé revient.
        /// </summary>
        void ConstruireLEnvoi(VisualElement page, Action<Action<string>> envoyer)
        {
            var ligne = Ligne(page, E.ENVOYER_LE_RELEVE, E.ENVOYER_DETAIL);
            ligne.Add(Elements.Texte("doux sm reglages-detail", E.ENVOYER_CONTENU));
            var bouton = Elements.Conteneur("bouton bouton-sobre", "envoyer-le-releve");
            var libelle = Elements.Texte("base titre", E.ENVOYER_LE_RELEVE);
            bouton.Add(libelle);
            var issue = Elements.Texte("doux sm reglages-detail", "", "issue-du-releve");
            Elements.Montrer(issue, false);
            var enCours = false;
            IVisualElementScheduledItem minuterie = null;
            bouton.AddManipulator(new Clic(() =>
            {
                if (enCours) return;
                enCours = true;
                Elements.Poser(libelle, E.ENVOI_EN_COURS);
                Elements.Montrer(issue, false);
                envoyer(texte =>
                {
                    enCours = false;
                    Elements.Poser(libelle, E.ENVOYER_LE_RELEVE);
                    Elements.Poser(issue, texte);
                    Elements.Montrer(issue, true);
                    minuterie?.Pause();
                    minuterie = bouton.schedule.Execute(() => Elements.Montrer(issue, false)).StartingIn(4 * DUREE_DU_COPIE_MS);
                });
            }));
            ligne.Add(bouton);
            ligne.Add(issue);
        }

        /// Le clavier, sur PC : oui ou non, et la liste de ce que fait chaque touche.
        void ConstruireLesRaccourcis(VisualElement page)
        {
            OuiNon(page, E.RACCOURCIS_CLAVIER, E.RACCOURCIS_DETAIL, "raccourcis", r => r.Raccourcis, (r, v) => r with { Raccourcis = v });
            var liste = Elements.Conteneur("raccourcis-liste", "raccourcis-liste");
            foreach (var (_, touche, libelle) in Raccourcis.Tous)
            {
                var ligne = Elements.Conteneur("rangee entre raccourci");
                ligne.Add(Elements.Texte("sm", libelle));
                ligne.Add(Elements.Texte("chiffre sm touche", touche));
                liste.Add(ligne);
            }
            page.Add(liste);
            rafraichisseurs.Add(r => liste.EnableInClassList("eteinte", !r.Raccourcis));
        }

        /// <summary>
        /// Accessibilité (#51, #66) : la taille de l'interface — sa seule place —, le contraste et
        /// le mouvement, puis un aperçu. L'aperçu montre des valeurs d'exemple, dites comme telles,
        /// avec la notation choisie ; il n'a aucune action. La taille et le contraste
        /// s'appliquent déjà à tout l'écran : l'aperçu les montre sur un chiffre et un texte.
        /// </summary>
        void ConstruireLAccessibilite(VisualElement page)
        {
            PasAPas(page, E.TAILLE_DE_L_INTERFACE, "taille-interface", r => r.TailleDInterface, (r, v) => r with { TailleDInterface = v },
                CRAN_DE_TAILLE, Reglages.TAILLE_MIN, Reglages.TAILLE_MAX);
            OuiNon(page, E.CONTRASTE_RENFORCE, null, "contraste-renforce", r => r.ContrasteRenforce, (r, v) => r with { ContrasteRenforce = v });
            OuiNon(page, E.MOUVEMENT_REDUIT, null, "mouvement-reduit", r => r.MouvementReduit, (r, v) => r with { MouvementReduit = v });

            var apercu = Elements.Conteneur("carte reglages-apercu", "apercu-accessibilite");
            apercu.Add(Elements.Texte("doux xs", E.APERCU_ACCESSIBILITE));
            var chiffre = Elements.Texte("chiffre mana xl", "", "apercu-accessibilite-chiffre");
            apercu.Add(chiffre);
            apercu.Add(Elements.Texte("base", E.APERCU_TEXTE));
            page.Add(apercu);
            // La notation vient des réglages : l'exemple suit le choix fait dans Expérience de jeu.
            rafraichisseurs.Add(_ => Elements.Poser(chiffre,
                Format.Remplir(E.ACCUEIL_MANA, Format.Montant(new IdlePond.Noyau.Decimal(1.25e6)))));
        }

        LimiteDImages LimiteDe(Reglages r) => Energie.Limite(r, mobile);

        static string NomDu(FormatDAffichage format)
        {
            switch (format)
            {
                case FormatDAffichage.Tablette: return E.FORMAT_TABLETTE;
                case FormatDAffichage.Pc: return E.FORMAT_PC;
                default: return E.FORMAT_TELEPHONE;
            }
        }

        /* ─── Les contrôles ───────────────────────────────────────────────────────── */

        /// Une ligne : son titre, une précision en dessous s'il y en a une, puis le contrôle.
        static VisualElement Ligne(VisualElement page, string titre, string detail)
        {
            var ligne = Elements.Conteneur("reglages-ligne");
            ligne.Add(Elements.Texte("titre base", titre));
            if (!string.IsNullOrEmpty(detail)) ligne.Add(Elements.Texte("doux sm reglages-detail", detail));
            page.Add(ligne);
            return ligne;
        }

        /// Un volume ou une taille : − [jauge] + et la valeur en pourcentage.
        void PasAPas(VisualElement page, string titre, string nom, Func<Reglages, double> lire,
            Func<Reglages, double, Reglages> ecrire, double cran, double min = 0, double max = 1)
        {
            var ligne = Ligne(page, titre, null);
            var rangee = Elements.Conteneur("pas-a-pas", nom);
            var moins = Elements.Conteneur("pas-bouton", nom + "-moins");
            moins.Add(Elements.Texte("xl titre", "−"));
            var rail = Elements.Conteneur("jauge pas-jauge");
            var remplissage = Elements.Conteneur("jauge-remplissage");
            rail.Add(remplissage);
            var plus = Elements.Conteneur("pas-bouton", nom + "-plus");
            plus.Add(Elements.Texte("xl titre", "+"));
            var valeur = Elements.Texte("chiffre base pas-valeur", "", nom + "-valeur");
            rangee.Add(moins);
            rangee.Add(rail);
            rangee.Add(plus);
            rangee.Add(valeur);
            ligne.Add(rangee);

            // Le cran se compte en entiers : 0,1 ajouté dix fois ne fait pas tout à fait 1.
            double Crans(Reglages r, int sens) => Math.Round(lire(r) / cran + sens) * cran;
            moins.AddManipulator(new Clic(() => magasin.Modifier(r => ecrire(r, Math.Max(min, Crans(r, -1))))));
            plus.AddManipulator(new Clic(() => magasin.Modifier(r => ecrire(r, Math.Min(max, Crans(r, +1))))));

            rafraichisseurs.Add(r =>
            {
                var v = lire(r);
                Elements.RegleLaLargeur(remplissage, (v - min) / (max - min));
                Elements.Poser(valeur, Format.Remplir(E.POURCENT_DU_REGLAGE, Math.Round(v * 100).ToString("0", CultureInfo.InvariantCulture)));
                moins.EnableInClassList("inactif", v <= min + 1e-9);
                plus.EnableInClassList("inactif", v >= max - 1e-9);
            });
        }

        void OuiNon(VisualElement page, string titre, string detail, string nom, Func<Reglages, bool> lire, Func<Reglages, bool, Reglages> ecrire)
        {
            Choix(page, titre, detail, new[]
            {
                Option(E.OUI, nom + "-oui", r => lire(r), r => ecrire(r, true)),
                Option(E.NON, nom + "-non", r => !lire(r), r => ecrire(r, false)),
            });
        }

        static (string Libelle, string Nom, Func<Reglages, bool> EstActive, Func<Reglages, Reglages> Choisir) Option(
            string libelle, string nom, Func<Reglages, bool> estActive, Func<Reglages, Reglages> choisir) =>
            (libelle, nom, estActive, choisir);

        /// Des puces, dont une seule est allumée. Rend l'étiquette de précision, que
        /// l'appelant peut réécrire (le format reconnu).
        Label Choix(VisualElement page, string titre, string detail,
            (string Libelle, string Nom, Func<Reglages, bool> EstActive, Func<Reglages, Reglages> Choisir)[] options)
        {
            var ligne = Elements.Conteneur("reglages-ligne");
            ligne.Add(Elements.Texte("titre base", titre));
            var precision = Elements.Texte("doux sm reglages-detail", detail ?? "");
            ligne.Add(precision);
            Elements.Montrer(precision, detail != null);
            var puces = Elements.Conteneur("filtres reglages-puces");
            foreach (var option in options)
            {
                var puce = Elements.Conteneur("filtre", option.Nom);
                puce.Add(Elements.Texte("sm", option.Libelle));
                var choisir = option.Choisir;
                puce.AddManipulator(new Clic(() => magasin.Modifier(choisir)));
                puces.Add(puce);
                var estActive = option.EstActive;
                rafraichisseurs.Add(r => Elements.Marquer(puce, "actif", estActive(r)));
            }
            ligne.Add(puces);
            page.Add(ligne);
            return precision;
        }

        /// Un bouton qui efface, et sa confirmation, désarmée quand le tiroir se ferme.
        VisualElement BoutonAConfirmer(string libelle, string nom, string classe, Action agir)
        {
            var bouton = new BoutonAConfirmer(libelle, nom, classe, agir);
            annulations.Add(bouton.Desarmer);
            return bouton.Racine;
        }
    }
}
