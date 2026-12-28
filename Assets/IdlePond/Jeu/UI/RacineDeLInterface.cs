using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// IdlePond — le contrôleur racine de l'interface. Posé sur le GameObject de
    /// l'`UIDocument` de `Mare.unity` par le générateur de scènes.
    ///
    /// Il ne contient AUCUNE règle du jeu (§5.3) : il lit `Partie`, câble un contrôleur par
    /// panneau, et renvoie chaque geste du joueur à la partie. Tout ce que le joueur lit
    /// vient d'un état immuable, relu à chaque changement.
    ///
    /// Il possède quatre choses, et quatre seulement : l'abonnement aux événements de la
    /// partie (pris à l'activation, rendu à la désactivation, sans quoi une scène rechargée
    /// laisserait des fantômes qui écrivent dans un arbre détruit), l'adaptation au
    /// portrait et au paysage, au téléphone, à la tablette et au PC, l'application des
    /// réglages du joueur, et l'élément `#scene` que la scène dessinée emprunte.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class RacineDeLInterface : MonoBehaviour
    {
        UIDocument document;
        Partie partie;
        VisualElement racine;
        VisualElement voile;
        VisualElement tiroir;
        /// La mare : tiroir ouvert, elle se range à côté de lui (ticket #26) au lieu de passer dessous.
        VisualElement centre;
        ScrollView defilement;
        Label titreDuTiroir;
        Label sousTitreDuTiroir;
        readonly System.Collections.Generic.Dictionary<Tiroir, VisualElement> contenus =
            new System.Collections.Generic.Dictionary<Tiroir, VisualElement>();
        bool paysage;
        string classeDeFormat;
        MagasinDeReglages reglages;
        MenuDesReglages menu;
        VisualElement versLaCarte;
        Notation notationPosee = Notation.Suffixes;
        Reglages reglagesAppliques;
        PanelSettings panneau;
        Vector2Int resolutionDeBase;

        Barre barre;
        PagesDeLOeuf pagesDeLOeuf;
        VuesDeLaMare vues;

        /// La page ouverte dans le tiroir de l'œuf (ticket #58) ; pour les tests de jeu.
        public PageDeLOeuf PageDeLOeufOuverte => pagesDeLOeuf?.Ouverte ?? PageDeLOeuf.Rentrer;
        Lieu lieu;
        Creusement creusement;
        OffrandeALaPierre pierre;
        Generique generique;
        Preambule preambule;
        /// Le préambule attend l'entrée : l'accueil d'une première partie s'est ouvert.
        bool preambuleAttendu;
        Dock dock;
        Retour retour;
        FicheDuHeros fiche;
        Heros heros;
        Captation captation;
        Mare mare;
        Renaissance renaissance;
        Succes succes;
        AmeliorationsDeRenaissance ameliorations;
        Debloquer debloquer;
        PremierRetourALaNoue premierRetour;
        /// Ticket #32 (arbitrage du 2026-12-09) : Mare → Améliorations, et les techniques du héros.
        AmeliorationsDuLieu ameliorationsDuLieu;
        PagesDeLaMare pagesDeLaMare;
        PageDuRoyaume royaume;
        CarteDuRepresentant representant;
        Annonces annonces;
        Accueil accueil;
        Pause pause;
        /// Les réglages ont été ouverts depuis la pause : les refermer y ramène.
        bool reglagesDepuisLaPause;
        Action<EtatJeu>[] rafraichisseurs = Array.Empty<Action<EtatJeu>>();

        /// <summary>
        /// L'élément `#scene` : le rectangle que la scène dessinée remplit (elle le retrouve
        /// aussi seule, par son nom). Null avant
        /// `OnEnable` et après `OnDisable`. L'élément est transparent exprès : la caméra
        /// dessine DERRIÈRE l'interface, et tout fond opaque posé derrière lui la cacherait.
        /// </summary>
        public VisualElement CadreDeScene { get; private set; }

        void OnEnable() => Brancher();

        // `UIDocument` construit son arbre dans son propre `OnEnable`. L'ordre d'exécution
        // ci-dessus le place avant nous, mais si un autre ordre s'était glissé, la racine
        // serait vide ici : on réessaie une fois, au démarrage, au lieu de s'éteindre sans rien dire.
        void Start()
        {
            if (racine != null || !isActiveAndEnabled) return;
            Brancher();
            if (racine == null)
                Debug.LogError("RacineDeLInterface : l'UIDocument n'a pas d'arbre (Mare.uxml et PanelSettings.asset reliés ?).", this);
        }

        void OnDisable() => Debrancher();

        void Brancher()
        {
            if (racine != null) return;
            document = GetComponent<UIDocument>();
            var cible = document != null ? document.rootVisualElement : null;
            var trouvee = cible?.Q<VisualElement>("racine");
            if (trouvee == null) return;

            // Le seul chemin de création de la partie : Mare.unity lancée seule, sans
            // Amorce, la crée elle-même (§2) pour rester jouable.
            partie = Boucle.ObtenirOuCreerLaPartie();
            reglages = Boucle.ObtenirOuCreerLesReglages();

            racine = trouvee;
            CadreDeScene = racine.Q<VisualElement>("scene");

            // Le `TemplateContainer` que l'UIDocument glisse entre le panneau et notre
            // racine ne remplit pas l'écran de lui-même : sans cela, `height: 100%` se
            // mesure sur un parent de hauteur nulle.
            for (var parent = racine.parent; parent != null; parent = parent.parent)
                parent.style.flexGrow = 1;

            ConstruirePanneaux();

            racine.RegisterCallback<GeometryChangedEvent>(SurGeometrie);
            // #136 : un bouton indisponible qu'on touche le dit d'un son sourd, sans rien faire.
            racine.RegisterCallback<PointerUpEvent>(SurToucherDUnBouton, TrickleDown.TrickleDown);
            partie.EtatChange += SurEtat;
            partie.SuccesDeclenches += SurSucces;
            partie.RetourAffiche += SurRetour;
            reglages.Change += SurReglages;

            // Le panneau est un ASSET : dans l'éditeur, ce qu'on y change survit au Play. On
            // relève sa résolution pour la lui rendre au débranchement.
            panneau = document.panelSettings;
            if (panneau != null) resolutionDeBase = panneau.referenceResolution;

            // Ce qui est arrivé AVANT que l'interface existe : le crédit hors ligne du
            // démarrage, les succès déjà déclenchés. Les événements, eux, sont passés.
            // Les réglages d'abord : la notation décide de l'écriture des nombres.
            AppliquerLesReglages(reglages.Courants);
            SurEtat(partie.Etat);
            retour.Afficher(partie.Retour, partie.Rapport);
            AfficherLesAnnonces();
            Adapter(racine.layout.width, racine.layout.height);

            // L'accueil n'est montré que si l'amorce l'a demandé, et une seule fois.
            if (ServicesDePartie.AccueilDemande)
            {
                ServicesDePartie.ConsommerLAccueil();
                preambuleAttendu = ServicesDePartie.PremiereFois;
                accueil.Ouvrir(ResumeDeLaPartie.De(partie.Etat, partie.Retour, ServicesDePartie.PremiereFois, partie.Lecture));
            }
        }

        void Debrancher()
        {
            Boucle.AvantDeSauvegarder -= EcrireLeRegard;
            if (partie != null)
            {
                partie.EtatChange -= SurEtat;
                partie.SuccesDeclenches -= SurSucces;
                partie.RetourAffiche -= SurRetour;
            }
            if (reglages != null) reglages.Change -= SurReglages;
            menu?.Fermer();
            if (panneau != null) panneau.referenceResolution = resolutionDeBase;
            panneau = null;
            reglages = null;
            menu = null;
            pause = null;
            reglagesDepuisLaPause = false;
            paliersVus = -1;
            tiroirPrecedent = Tiroir.Aucun;
            classeDeFormat = null;
            reglagesAppliques = null;
            racine?.UnregisterCallback<GeometryChangedEvent>(SurGeometrie);
            racine?.UnregisterCallback<PointerUpEvent>(SurToucherDUnBouton, TrickleDown.TrickleDown);
            racine = null;
            CadreDeScene = null;
            partie = null;
            rafraichisseurs = Array.Empty<Action<EtatJeu>>();
        }

        void ConstruirePanneaux()
        {
            var p = partie;
            // #124 : le dernier regard sur la mare part avec chaque sauvegarde.
            Boucle.AvantDeSauvegarder -= EcrireLeRegard;
            Boucle.AvantDeSauvegarder += EcrireLeRegard;

            defilement = racine.Q<ScrollView>("defilement");
            ConfigurerLeDefilement(defilement);
            voile = racine.Q<VisualElement>("voile-du-tiroir");
            tiroir = racine.Q<VisualElement>("tiroir");
            centre = racine.Q<VisualElement>("centre");
            contenus.Clear();
            contenus[Tiroir.Toi] = racine.Q<VisualElement>("tiroir-toi");
            contenus[Tiroir.Especes] = racine.Q<VisualElement>("tiroir-especes");
            contenus[Tiroir.Debloquer] = racine.Q<VisualElement>("tiroir-debloquer");
            contenus[Tiroir.Journal] = racine.Q<VisualElement>("tiroir-journal");
            contenus[Tiroir.Oeuf] = racine.Q<VisualElement>("tiroir-oeuf");
            contenus[Tiroir.Reglages] = racine.Q<VisualElement>("tiroir-reglages");

            // La roue ouvre la pause (2026-12-01) ; les réglages sont un geste de la pause.
            barre = new Barre(racine.Q<VisualElement>("barre"), BasculerLaPause);
            lieu = new Lieu(racine.Q<VisualElement>("lieu"), SceneDessinee);
            creusement = new Creusement(racine.Q<VisualElement>("creuser"), () => p.Creuser());
            pierre = new OffrandeALaPierre(racine.Q<VisualElement>("pierre"), () => p.Dedier());
            generique = new Generique(racine.Q<VisualElement>("generique"),
                () => reglages != null && reglages.Courants.MouvementReduit, AfficherLesAnnonces);
            preambule = new Preambule(racine.Q<VisualElement>("preambule"),
                () => reglages != null && reglages.Courants.MouvementReduit, AfficherLesAnnonces);
            // Rien à rafraîchir : la couche ne fait que rendre le toucher à la partie.
            carteDesProfondeurs = new CarteDesProfondeurs(racine.Q<VisualElement>("carte-des-profondeurs"), SceneDessinee,
                OuvrirLesAmeliorations, OuvrirLaFicheDeLaCavite)
            { SpriteDeLEspece = id => CatalogueDeLaScene()?.EspeceDe(id, 0) };
            visite = new Visite(racine.Q<VisualElement>("visite"), SceneDessinee, () =>
            {
                carteDesProfondeurs.Ouvrir(true);
                carteDesProfondeurs.Rafraichir(p.Etat);
            });
            // Navigation du 2026-12-08 : Explorer mène à la carte, dès deux profondeurs ouvertes.
            versLaCarte = Elements.Conteneur("bouton bouton-sobre explorer-carte", "explorer-carte");
            versLaCarte.Add(Elements.Texte("sm", E.EXPLORER_LA_CARTE));
            versLaCarte.AddManipulator(new Clic(OuvrirLaCarte));
            racine.Q<VisualElement>("tiroir-debloquer")?.Insert(0, versLaCarte);
            var carteDuRepresentant = Elements.Conteneur("carte", "representant-eau-basse");
            racine.Q<VisualElement>("tiroir-debloquer")?.Insert(1, carteDuRepresentant);
            representant = new CarteDuRepresentant(carteDuRepresentant, part => p.CederALEauBasse(part));

            // Ticket #43 : le voyage en cours, sous l'objectif ; il mène à la fiche de la tribu.
            voyage = new VoyageSurLaMare(racine.Q<VisualElement>("voyage"), OuvrirLaFicheDeLEspece);
            objectif = new ObjectifDeLaMare(racine.Q<VisualElement>("objectif"),
                () => reglages != null && reglages.Courants.Indications && Scene.Guidage.TaitLObjectif(Scene.Guidage.Lire(p.Etat)),
                () => reglages != null && reglages.Courants.ObjectifAffiche,
                () => reglages != null && reglages.Courants.ObjectifReplie,
                replie =>
                {
                    reglages?.Modifier(r => r with { ObjectifReplie = replie });
                    objectif.Rafraichir(p.Etat);
                },
                quel =>
                {
                    // L'objectif parle des tribus : Mare s'ouvre sur elles, pas sur les améliorations.
                    // À la pierre, il parle du royaume : la page des tâches.
                    if (quel == Tiroir.Especes) OuvrirLaMare(Royaume.AuTravail(p.Etat) ? PageDeLaMare.Royaume : PageDeLaMare.Tribus);
                    else
                    {
                        // « Il te manque un savoir » mène à la page des savoirs.
                        if (quel == Tiroir.Oeuf && PhrasesDeLaBoucle.Mur(p.Etat) != null) pagesDeLOeuf.Ouvrir(PageDeLOeuf.Savoirs);
                        dock?.Choisir(quel);
                    }
                });
            // #74 : toucher l'arche du refuge ouvre sa fiche, dans la carte de la Noue (Explorer).
            _ = new CoucheDuToucher(racine.Q<VisualElement>("toucher"), () => p.Toucher(),
                point => visite.Intercepter(point) || OuvrirLeRefugeSiTouche(point) || ObserverSiTouche(point), SceneDessinee);
            retour = new Retour(racine.Q<VisualElement>("retour"), () => p.OublierRetour(),
                () => OuvrirLaBibliotheque(RayonDeLaBibliotheque.Sommaire));
            fiche = new FicheDuHeros(racine.Q<VisualElement>("fiche-du-heros"), CatalogueDeLaScene,
                () => reglages != null && reglages.Courants.MouvementReduit, p.MettreLesAutomatismesEnPause);
            heros = new Heros(racine.Q<VisualElement>("heros"), () => p.Grandir());
            captation = new Captation(racine.Q<VisualElement>("captation"), () =>
            {
                captation.Fermer();
            });
            mare = new Mare(racine.Q<VisualElement>("mare"),
                id => { if (TribuAccessible(id)) p.Convaincre(id); },
                id => { if (TribuAccessible(id)) p.Monter(id); },
                id =>
                {
                    if (!TribuAccessible(id)) return;
                    captation.Ouvrir(id);
                    captation.Rafraichir(p.Etat);
                    // La table s'ouvre en haut du tiroir : on y remonte pour la voir.
                    defilement.scrollOffset = Vector2.zero;
                },
                id => { if (TribuAccessible(id)) p.MonterJusquAuSeuil(id); },
                id => CatalogueDeLaScene()?.PortraitDe(id),
                (espece, lieu) => { if (TribuAccessible(espece)) p.PartirEnExpedition(espece, lieu); },
                (id, crans) => { if (TribuAccessible(id)) p.MonterDe(id, crans); },
                id => { if (TribuAccessible(id)) p.MonterAuMaximum(id); });
            mare.SurVoyage = (espece, lieu, but, traverse) => { if (TribuAccessible(espece)) p.PartirEnVoyage(espece, lieu, but, traverse); };
            mare.SurObserver = ObserverLaTribu;
            // La quantité achetée (2026-12-21) : un réglage du joueur, gardé dans son fichier.
            mare.SurQuantite = q => { if (reglages != null) reglages.Modifier(r => r with { QuantiteDAchat = q }); else mare.Regler(q); };
            if (reglages != null) mare.Regler(reglages.Courants.QuantiteDAchat);
            mare.SurHistoire = OuvrirLHistoireDeLaTribu;
            // Le gain prévu ne se calcule que tiroir de l'œuf ouvert : voir `Renaissance`.
            renaissance = new Renaissance(racine.Q<VisualElement>("renaissance"), gardees => p.Renaitre(gardees),
                () => dock != null && dock.Actif == Tiroir.Oeuf,
                () => reglages == null || reglages.Courants.ConfirmerLaRenaissance)
            { SurChoix = choix => p.Renaitre(choix) };
            succes = new Succes(racine.Q<VisualElement>("succes"), id => CatalogueDeLaScene()?.PortraitDe(id),
                (nom, image) =>
                {
                    var images = CatalogueDeLaScene()?.ImagesDeLaFaune(nom);
                    return images != null && image < images.Length ? images[image] : null;
                });
            // Un autre rayon se lit depuis son début.
            succes.SurRayon = _ => { if (defilement != null) defilement.scrollOffset = Vector2.zero; };
            succes.Recit.SurLecture = () => { if (defilement != null) defilement.scrollOffset = Vector2.zero; };
            ameliorations = new AmeliorationsDeRenaissance(racine.Q<VisualElement>("ameliorations"), id => p.AcheterUneAmelioration(id), () => p.ToutAmeliorer());
            // Ticket #58 : préparer la renaissance d'un côté, dépenser le Souffle de l'autre.
            // La boucle des reliques (2026-12-27) y ajoute les savoirs et le corail.
            var tiroirDeLOeuf = racine.Q<VisualElement>("tiroir-oeuf");
            var pageDesSavoirs = Elements.Conteneur("", "savoirs");
            var pageDuCorail = Elements.Conteneur("", "corail");
            tiroirDeLOeuf?.Add(pageDesSavoirs);
            tiroirDeLOeuf?.Add(pageDuCorail);
            var savoirs = PageDAcquis.DesSavoirs(pageDesSavoirs, id => p.ApprendreUnSavoir(id), () => dock != null && dock.Actif == Tiroir.Oeuf);
            var corail = PageDAcquis.DuCorail(pageDuCorail, id => p.NourrirLeCorail(id), () => dock != null && dock.Actif == Tiroir.Oeuf);
            pagesDeLOeuf = new PagesDeLOeuf(tiroirDeLOeuf,
                racine.Q<VisualElement>("renaissance"), racine.Q<VisualElement>("ameliorations"), pageDesSavoirs, pageDuCorail);
            // Le refuge (2026-12-09, #74) : sa fiche, dans la carte de la Noue.
            // Le passage des loches (2026-12-16, #190) : sa fiche aussi, l'ouverture s'achète là.
            debloquer = new Debloquer(racine.Q<VisualElement>("debloquer"), id => p.Amenager(id), id => p.OuvrirUneCavite(id),
                new GestesDeFouille { Travailler = id => p.Travailler(id), Commencer = (id, tribu) => p.Fouiller(id, tribu), Arreter = id => p.ArreterLaFouille(id), Ensuite = id => p.ChoisirLaFouilleSuivante(id) })
            {
                SurVisiter = VisiterLeLieu,
                SurAmeliorations = lieu => OuvrirLesAmeliorations(lieu),
                SurCarnet = OuvrirLeCarnetDuLieu,
                SpriteDeLEspece = id => CatalogueDeLaScene()?.EspeceDe(id, 0),
                SpriteDuHeros = stade => CatalogueDeLaScene()?.CorpsDe(stade, 0),
                BandeObservee = () => SceneDessinee()?.BandeObservee,
                BandeDuHeros = () => SceneDessinee()?.BandeDuHeros,
                SurCreux = AllerAuCreux,
            };
            debloquer.AdapterLeFormat(Adaptation.Resoudre(reglages.Courants.Affichage, FormatReconnu()));
            // #77 : le premier retour à la berge après un réveil au refuge, joué une fois.
            premierRetour = new PremierRetourALaNoue(racine, SceneDessinee, id => p.ConsignerUneScene(id));
            // Ticket #32 (arbitrage du 2026-12-09) : la gestion locale dans Mare, en deux onglets ;
            // le lieu actuel est celui que la mare montre, comme l'étiquette du lieu.
            ameliorationsDuLieu = new AmeliorationsDuLieu(racine.Q<VisualElement>("ameliorations-du-lieu"),
                id => { if (BonusAccessible(id)) p.AcheterUnBonus(id); }, () => SceneDessinee()?.BandeObservee);
            var pageDuRoyaume = Elements.Conteneur("", "page-royaume");
            racine.Q<VisualElement>("tiroir-especes")?.Add(pageDuRoyaume);
            royaume = new PageDuRoyaume(pageDuRoyaume, (lieu, tache) => p.ConfierUneTache(lieu, tache),
                () => PageDeLaMareOuverte == PageDeLaMare.Royaume && dock?.Actif == Tiroir.Especes);
            pagesDeLaMare = new PagesDeLaMare(racine.Q<VisualElement>("tiroir-especes"),
                racine.Q<VisualElement>("page-tribus"), racine.Q<VisualElement>("ameliorations-du-lieu"),
                ameliorationsDuLieu.UneAchetable, pageDuRoyaume);
            annonces = new Annonces(racine.Q<VisualElement>("annonces"), id => p.OublierAnnonce(id), OuvrirLeChapitre);
            dock = new Dock(racine.Q<VisualElement>("dock"), AppliquerLeTiroir);
            menu = new MenuDesReglages(racine.Q<VisualElement>("menu-reglages"), reglages, FormatReconnu,
                () => Screen.fullScreen, AffichageDeLApplication.PleinEcranReglable, AffichageDeLApplication.Mobile,
                () =>
                {
                    EffacerLaPartie();
                    // Effacée depuis les réglages ouverts sur l'accueil : l'accueil qui revient
                    // parle de la nouvelle partie, pas de celle qui vient de partir.
                    if (accueil.Ouvert)
                    {
                        preambuleAttendu = true;
                        accueil.Ouvrir(ResumeDeLaPartie.De(partie.Etat, null, premiereFois: true));
                    }
                    dock.Fermer();
                },
                new MenuDesReglages.Transfert
                {
                    Exporter = () => partie.Exporter(),
                    Copier = code =>
                    {
                        // Relire, c'est la seule confirmation dont on dispose : dans un navigateur,
                        // Unity ne joint pas toujours le vrai presse-papiers.
                        try
                        {
                            GUIUtility.systemCopyBuffer = code;
                            return Application.platform != RuntimePlatform.WebGLPlayer && GUIUtility.systemCopyBuffer == code;
                        }
                        catch (Exception) { return false; }
                    },
                    Importer = ImporterLaPartie,
                    Examiner = code =>
                    {
                        var lu = partie.Examiner(code);
                        if (!lu.Reussi) return (lu.Refus, null);
                        return (null, ResumeDeLaPartie.De(lu.Etat, null, premiereFois: false));
                    },
                    EnvoyerLeReleve = EnvoyerLeReleve,
                    // #137 (Q24) : la partie en fichier, à côté du code.
                    EnregistrerUnFichier = () =>
                    {
                        var (texte, nom) = partie.ExporterEnFichier();
                        return FichierDePartie.Enregistrer(texte, nom, Boucle.DossierDeSauvegarde());
                    },
                    ChoisirUnFichier = FichierDePartie.ParLeNavigateur ? recu => FichierDePartie.Obtenir().Choisir(recu) : (Action<Action<string>>)null,
                    FichiersProposes = FichierDePartie.ParLeNavigateur ? null
                        : (Func<(string, IReadOnlyList<string>)>)(() => (FichierDePartie.Dossier(Boucle.DossierDeSauvegarde()),
                            FichierDePartie.Proposes(Boucle.DossierDeSauvegarde()))),
                    LireUnFichier = FichierDePartie.Lire,
                    ExaminerUnFichier = texte =>
                    {
                        var lu = partie.ExaminerUnFichier(texte);
                        if (!lu.Reussi) return (lu.Refus, null);
                        return (null, ResumeDeLaPartie.De(lu.Etat, null, premiereFois: false));
                    },
                    ImporterUnFichier = ImporterLaPartieDUnFichier,
                    // #52 : la mesure des performances, à la demande.
                    BasculerLaMesure = () => MesureDePerformance.Basculer(cle => cle switch
                    {
                        "energie" => reglages.Courants.EconomieDEnergie ? "oui" : "non",
                        "cadence" => Application.targetFrameRate.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        "creux" => partie.Etat.Cycle.PaliersOuverts.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        _ => null,
                    }),
                    MesureEnCours = () => MesureDePerformance.EnCours,
                    SauvegarderMaintenant = Boucle.SauvegarderMaintenant,
                    ToutEffacer = () =>
                    {
                        ToutEffacer();
                        if (accueil.Ouvert)
                        {
                            preambuleAttendu = true;
                            accueil.Ouvrir(ResumeDeLaPartie.De(partie.Etat, null, premiereFois: true));
                        }
                        dock.Fermer();
                    },
                });
            // Une autre catégorie se lit depuis son début.
            menu.SurCategorie = _ => { if (defilement != null) defilement.scrollOffset = Vector2.zero; };
            // Revue #66 : depuis l'accueil, la gestion de la partie ouvre Sauvegarde et données ;
            // Réglages ouvre le tiroir là où on l'avait laissé.
            accueil = new Accueil(racine.Q<VisualElement>("accueil"),
                () =>
                {
                    menu.Ouvrir(CategorieDeReglages.Sauvegarde);
                    dock.Choisir(Tiroir.Reglages);
                },
                () => dock.Choisir(Tiroir.Reglages),
                AffichageDeLApplication.QuitterPossible, Application.Quit, Format.Identite(IdentiteDuBuild.DuJeu()),
                () => reglages != null && reglages.Courants.MouvementReduit,
                () =>
                {
                    AfficherLesAnnonces();
                    OuvrirLePanneauDuPc();
                });
            pause = new Pause(racine.Q<VisualElement>("pause"), reglages, AffichageDeLApplication.Mobile,
                () =>
                {
                    reglagesDepuisLaPause = true;
                    dock.Choisir(Tiroir.Reglages);
                },
                RevenirALAccueil, AffichageDeLApplication.QuitterPossible, Application.Quit,
                () => reglages != null && reglages.Courants.MouvementReduit,
                () =>
                {
                    AfficherLesAnnonces();
                    RouvrirLEpingle();
                }, ChoisirLaVue);
            vues = new VuesDeLaMare(racine, vue =>
            {
                // Les annonces attendent le retour ; revenues, elles reprennent leur file.
                annonces?.Suspendre(vue != VueDeLaMare.Normale || (dock.Actif != Tiroir.Aucun && !PanneauFixe));
            });
            ConstruireLaTeteDuTiroir(racine.Q<VisualElement>("tiroir-tete"));
            // Toucher la mare voilée referme le tiroir : on revient à la vue sans viser.
            voile.AddManipulator(new Clic(() => dock.Fermer()));

            ConstruireLesTerritoiresDeLaMare();
            var navigationLaterale = new NavigationLaterale(racine, dock,
                page => OuvrirLaMare(page), () => pagesDeLaMare.Ouverte,
                OuvrirLaCarte,
                page => { pagesDeLOeuf.Ouvrir(page); dock.Choisir(Tiroir.Oeuf); }, () => pagesDeLOeuf.Ouverte);
            rafraichisseurs = new Action<EtatJeu>[]
            {
                RafraichirLesTerritoiresDeLaMare, navigationLaterale.Rafraichir, barre.Rafraichir, lieu.Rafraichir, objectif.Rafraichir, voyage.Rafraichir, visite.Rafraichir, carteDesProfondeurs.Rafraichir, creusement.Rafraichir, pierre.Rafraichir, fiche.Rafraichir,
                heros.Rafraichir, captation.Rafraichir, mare.Rafraichir, renaissance.Rafraichir,
                succes.Rafraichir, ameliorations.Rafraichir, debloquer.Rafraichir, dock.Rafraichir,
                ameliorationsDuLieu.Rafraichir, pagesDeLaMare.Rafraichir, royaume.Rafraichir, representant.Rafraichir, vues.Rafraichir, e => Elements.Montrer(versLaCarte, e.Cycle.PaliersOuverts > 1),
                premierRetour.Rafraichir, pagesDeLOeuf.Rafraichir, savoirs.Rafraichir, corail.Rafraichir,
            };
            AppliquerLeTiroir();
        }

        /// La poignée, et un bouton fermer à droite : au doigt, la croix se touche sans viser.
        void ConstruireLaTeteDuTiroir(VisualElement tete)
        {
            tete.Add(Elements.Conteneur("tiroir-poignee"));
            var titres = Elements.Conteneur("tiroir-titres");
            titreDuTiroir = Elements.Texte("titre xl", "", "tiroir-titre");
            sousTitreDuTiroir = Elements.Texte("doux sm", "", "tiroir-sous-titre");
            titres.Add(titreDuTiroir);
            titres.Add(sousTitreDuTiroir);
            tete.Add(titres);
            // Arbitrage du 2026-12-09 (#26) : la fermeture reste en accès direct ; la disposition du
            // volet (hauteur, et au PC l'épingle et le repli) se range dans un menu secondaire.
            var boutons = Elements.Conteneur("volet-boutons", "volet-boutons");
            voletMenuBouton = BoutonDuVolet(boutons, Icones.POINTS, "volet-menu-bouton", E.VOLET_MENU,
                () => OuvrirLeMenuDuVolet(!MenuDuVoletOuvert));
            tete.Add(boutons);
            var fermer = Elements.Conteneur("tiroir-fermer", "tiroir-fermer");
            fermer.Add(new Icone(Icones.CROIX));
            fermer.tooltip = E.VOLET_FERMER;
            // `Clic` donne aussi le clavier (focus, Entrée, Espace) : #135.
            fermer.AddManipulator(new Clic(() => dock.Fermer()));
            tete.Add(fermer);
            // Le menu se pose sur le tiroir, après la liste : il la recouvre au lieu de se glisser dessous.
            voletMenu = Elements.Conteneur("volet-menu", "volet-menu");
            voletReduire = CommandeDuVolet(voletMenu, Icones.REDUIRE, "volet-reduire", E.VOLET_REDUIRE,
                () => ChoisirLaHauteur(Volet.Moins(HauteurChoisie)));
            voletAgrandir = CommandeDuVolet(voletMenu, Icones.AGRANDIR, "volet-agrandir", E.VOLET_AGRANDIR,
                () => ChoisirLaHauteur(Volet.Plus(HauteurChoisie)));
            voletReplier = CommandeDuVolet(voletMenu, Icones.REPLIER, "volet-replier", E.VOLET_REPLIER, () =>
            {
                Volet.Replie = !Volet.Replie;
                OuvrirLeMenuDuVolet(false);
                AppliquerLeVolet();
            });
            voletEpingler = CommandeDuVolet(voletMenu, Icones.EPINGLE, "volet-epingler", E.VOLET_EPINGLER, () =>
            {
                Volet.Epingle = !Volet.EpingleAuPc;
                OuvrirLeMenuDuVolet(false);
                AppliquerLeVolet();
            });
            Elements.Montrer(voletMenu, false);
            (tete.parent ?? tete).Add(voletMenu);
            // Glisser la tête choisit la hauteur la plus proche ; la toucher passe à la suivante.
            tete.AddManipulator(new PoigneeDuVolet(() => centre, () => paysage, ChoisirLaHauteur,
                () => ChoisirLaHauteur(Volet.Suivante(HauteurChoisie))));
            AppliquerLeVolet();
        }

        VisualElement voletReduire, voletAgrandir, voletReplier, voletEpingler, voletMenu, voletMenuBouton;
        bool menuDuVoletOuvert;

        /// Un bouton de la tête : au doigt, à la souris et au clavier (focus, Entrée, Espace).
        static VisualElement BoutonDuVolet(VisualElement parent, string[] grille, string nom, string libelle, Action action)
        {
            var bouton = Elements.Conteneur("volet-bouton", nom);
            bouton.Add(new Icone(grille));
            bouton.tooltip = libelle;
            bouton.AddManipulator(new Clic(action));
            parent.Add(bouton);
            return bouton;
        }

        /// Une commande du menu de disposition : le pictogramme et son libellé écrit.
        static VisualElement CommandeDuVolet(VisualElement menu, string[] grille, string nom, string libelle, Action action)
        {
            var commande = BoutonDuVolet(menu, grille, nom, libelle, action);
            commande.AddToClassList("volet-commande");
            commande.Add(Elements.Texte("lg", libelle, nom + "-libelle"));
            return commande;
        }

        /// Déplier ou ranger le menu de disposition du volet.
        public void OuvrirLeMenuDuVolet(bool ouvert)
        {
            if (voletMenu == null) return;
            menuDuVoletOuvert = ouvert;
            Elements.Montrer(voletMenu, ouvert);
            Elements.Marquer(voletMenuBouton, "actif", ouvert);
        }

        public bool MenuDuVoletOuvert => menuDuVoletOuvert;

        /// Le focus est-il sur une commande de la tête du volet ? Espace y active la commande,
        /// il ne creuse pas.
        bool FocusSurUneCommandeDuVolet()
        {
            var focus = racine?.panel?.focusController?.focusedElement as VisualElement;
            for (var e = focus; e != null; e = e.parent)
                if (e.ClassListContains("volet-bouton") || e.ClassListContains("tiroir-fermer")) return true;
            return false;
        }

        /// Navigation du 2026-12-08 (#26) : la hauteur du volet, gardée le temps de la session.
        public void ChoisirLaHauteur(HauteurDuVolet hauteur) => ChoisirLaHauteur(hauteur, null);

        /// `garder` : l'élément à garder en vue (le lien touché), sinon le plus haut de la vue.
        void ChoisirLaHauteur(HauteurDuVolet hauteur, VisualElement garder)
        {
            var ancre = garder != null ? AncreSur(garder) : AncreDuDefilement();
            Volet.Retenir(TiroirOuvert, hauteur);
            Volet.Replie = false;
            AppliquerLeVolet();
            Reancrer(ancre);
        }

        /// <summary>
        /// Changer la taille du volet ne doit pas perdre la lecture (#31, recette du 2026-12-11) :
        /// en paysage, le volet compact est une colonne étroite, le texte s'y replie et la liste
        /// double de hauteur — un défilement gardé en pixels montrerait une autre carte. On retient
        /// l'élément nommé le plus haut encore visible et sa distance au haut de la vue ; après la
        /// mise en page, on le remet à la même distance.
        /// </summary>
        (VisualElement Element, float Ecart)? AncreDuDefilement()
        {
            if (defilement == null || TiroirOuvert == Tiroir.Aucun) return null;
            var vue = defilement.contentViewport.worldBound;
            if (!(vue.height > 0f)) return null;
            VisualElement meilleur = null;
            var ecart = float.MaxValue;
            defilement.contentContainer.Query<VisualElement>().ForEach(e =>
            {
                if (string.IsNullOrEmpty(e.name) || e.resolvedStyle.display == DisplayStyle.None) return;
                var b = e.worldBound;
                if (!(b.height > 0f) || b.yMax <= vue.yMin || b.yMin >= vue.yMax) return;
                var d = b.yMin - vue.yMin;
                if (d >= -b.height && Mathf.Abs(d) < Mathf.Abs(ecart)) { meilleur = e; ecart = d; }
            });
            return meilleur == null ? null : (meilleur, ecart);
        }

        /// L'élément à garder, à sa distance du haut de la vue, bornée pour qu'il y tienne encore
        /// quand la vue rétrécit (volet compact) : au plus au premier tiers.
        (VisualElement Element, float Ecart)? AncreSur(VisualElement element)
        {
            if (defilement == null || element?.panel == null) return null;
            var vue = defilement.contentViewport.worldBound;
            var ecart = element.worldBound.yMin - vue.yMin;
            return (element, Mathf.Clamp(ecart, 0f, vue.height / 3f));
        }

        void Reancrer((VisualElement Element, float Ecart)? ancre)
        {
            if (ancre == null) return;
            var (element, ecart) = ancre.Value;
            void Recaler()
            {
                if (defilement == null || element.panel == null) return;
                var d = element.worldBound.yMin - defilement.contentViewport.worldBound.yMin;
                if (Mathf.Abs(d - ecart) < 0.5f) return;
                defilement.scrollOffset = new Vector2(defilement.scrollOffset.x, defilement.scrollOffset.y + d - ecart);
            }
            // Deux passes : la mise en page de la liste peut demander plus d'une image.
            defilement.schedule.Execute(Recaler);
            defilement.schedule.Execute(Recaler).StartingIn(120);
        }

        /// La hauteur du tiroir ouvert (ou celle d'ouverture, tiroir fermé).
        public HauteurDuVolet HauteurChoisie => Volet.HauteurDe(TiroirOuvert);

        /// Replier le volet en bande, ou le déplier (PC en paysage ; ailleurs, sans effet visible).
        public void ReplierLeVolet(bool replie)
        {
            Volet.Replie = replie;
            AppliquerLeVolet();
        }
        public bool VoletEpingle => Volet.EpingleAuPc && EstAuPc;
        public bool VoletReplie => Volet.Replie && EstAuPc;
        bool EstAuPc => racine != null && racine.ClassListContains(Adaptation.CLASSE_PC);

        /// Le panneau de droite du PC en paysage, épinglé : une colonne à côté de la mare,
        /// qui ne la couvre pas (refonte du 18 décembre).
        bool PanneauFixe => VoletEpingle && paysage;

        /// Les classes du volet sur la racine : le .uss en tire hauteur, largeur et repli, et la
        /// mare se range dans ce qui reste. L'épingle et le repli ne valent qu'au PC.
        void AppliquerLeVolet()
        {
            if (racine == null) return;
            foreach (var classe in Volet.CLASSES_DE_HAUTEUR)
                racine.EnableInClassList(classe, classe == Volet.ClasseDe(HauteurChoisie));
            racine.EnableInClassList(Volet.CLASSE_EPINGLE, VoletEpingle);
            racine.EnableInClassList(Volet.CLASSE_REPLIE, VoletReplie);
            if (voletReduire == null) return;
            Elements.Marquer(voletReduire, "inactif", HauteurChoisie == HauteurDuVolet.Compact);
            Elements.Marquer(voletAgrandir, "inactif", HauteurChoisie == HauteurDuVolet.Etendu);
            Elements.Marquer(voletEpingler, "actif", VoletEpingle);
            Elements.Marquer(voletReplier, "actif", VoletReplie);
            var libelleEpingle = VoletEpingle ? E.VOLET_DESEPINGLER : E.VOLET_EPINGLER;
            var libelleRepli = VoletReplie ? E.VOLET_DEPLIER : E.VOLET_REPLIER;
            voletEpingler.tooltip = libelleEpingle;
            voletReplier.tooltip = libelleRepli;
            Elements.Poser(voletEpingler.Q<Label>(), libelleEpingle);
            Elements.Poser(voletReplier.Q<Label>(), libelleRepli);
        }

        static void ConfigurerLeDefilement(ScrollView defilement)
        {
            if (defilement == null) return;
            defilement.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            // Au doigt, on fait défiler sans viser une barre : elle ne mangerait que la largeur.
            defilement.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            // Au doigt, la liste glisse et revient ; à la souris, la molette suffit.
            defilement.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
        }

        /* ─── Ce que la partie raconte ─────────────────────────────────────────────── */

        // Une panne d'un panneau ne doit pas arrêter le jeu. Ces gestionnaires sont appelés
        // PAR la partie, au milieu de `Avancer` : une exception ici sauterait l'annonce des
        // succès qui suit, dans le tick même. On la journalise, panneau par panneau, et le
        // reste de l'écran continue de vivre. Les délégués sont créés une fois : dix ticks
        // par seconde ne doivent pas allouer dix fois huit fermetures.
        void SurEtat(EtatJeu etat)
        {
            if (paliersVus >= 0 && etat.Cycle.PaliersOuverts > paliersVus) annonces?.Retenir(RETENUE_APRES_UNE_DESCENTE_MS);
            paliersVus = etat.Cycle.PaliersOuverts;
            foreach (var rafraichir in rafraichisseurs)
            {
                try { rafraichir(etat); }
                catch (Exception exception) { Debug.LogException(exception, this); }
            }
            // Une annonce arrivée sans succès — un chapitre, un lieu, une expédition rentrée —
            // s'affiche au pas suivant, sans attendre le prochain succès (2026-12-02 : c'est ce
            // qui ouvre le générique à temps).
            var enAttente = partie.AAnnoncer.Count;
            if (enAttente != annoncesVues)
            {
                annoncesVues = enAttente;
                if (enAttente > 0)
                {
                    try { AfficherLesAnnonces(); }
                    catch (Exception exception) { Debug.LogException(exception, this); }
                }
            }
        }

        /// Le nombre d'annonces en attente au dernier pas : un changement les fait afficher.
        int annoncesVues;

        /// Le creux le plus bas au dernier pas : une descente retient les annonces (ticket #25).
        int paliersVus = -1;

        /// Le tiroir d'avant : quitter la Bibliothèque marque son récit comme lu.
        Tiroir tiroirPrecedent = Tiroir.Aucun;
        readonly MemoireDeDefilement defilements = new MemoireDeDefilement();

        /// Le délai entre une descente et sa première annonce : le temps que le fond s'ouvre et que
        /// l'alevin y plonge (ticket #22) : le joueur voit son geste avant toute annonce.
        static long RETENUE_APRES_UNE_DESCENTE_MS => Scene.Plongee.DureeMs;

        /// L'annonce d'un chapitre touchée : la Bibliothèque s'ouvre, sur ce chapitre.
        /// Ticket #39 : ouvre la Bibliothèque sur un rayon (ou son sommaire).
        public void OuvrirLaBibliotheque(RayonDeLaBibliotheque rayon)
        {
            if (dock == null) return;
            succes?.Ouvrir(rayon);
            dock.Choisir(Tiroir.Journal);
        }

        /// Le rayon de la Bibliothèque ouvert (pour les tests et les captures).
        public RayonDeLaBibliotheque RayonOuvert => succes?.Rayon ?? RayonDeLaBibliotheque.Sommaire;

        /// <summary>
        /// La carte des profondeurs depuis Explorer (navigation du 2026-12-08) : le volet se
        /// ferme pour rendre la mare et la carte s'y pose sans changer son cadrage.
        /// Rien que la caméra : ni achat, ni récolte.
        /// </summary>
        public void OuvrirLaCarte()
        {
            if (partie == null) return;
            dock?.Fermer();
            carteDesProfondeurs.Ouvrir(true);
            carteDesProfondeurs.Rafraichir(partie.Etat);
        }

        /// <summary>
        /// Une cavité connue sélectionnée sur la carte mène à sa fiche existante, sans paiement.
        /// </summary>
        void OuvrirLaFicheDeLaCavite(string id)
        {
            if (partie == null || Cavites.Lire(partie.Etat, id) == EtatDeCavite.Inconnue) return;
            dock?.Choisir(Tiroir.Debloquer);
            debloquer?.Rafraichir(partie.Etat);
            var cible = racine.Q<VisualElement>("fiche-de-cavite-" + id);
            if (cible != null) defilement.schedule.Execute(() =>
            {
                if (dock.Actif == Tiroir.Debloquer) defilement.ScrollTo(cible);
            }).StartingIn(50);
        }

        bool OuvrirLeRefugeSiTouche(Vector2 pointDuPanneau)
        {
            var s = SceneDessinee();
            if (partie == null || s == null || !s.SurLArche(pointDuPanneau)) return false;
            OuvrirLaFicheDuRefuge();
            return true;
        }

        /// <summary>
        /// #88 : toucher un gerris pas encore observé l'observe — un regard, sa fiche au Carnet —,
        /// au lieu de récolter. Observé, il ne retient plus le doigt : la mare se récolte comme avant.
        /// </summary>
        bool ObserverSiTouche(Vector2 pointDuPanneau)
        {
            var s = SceneDessinee();
            if (partie == null || s == null || Observations.EstObservee(partie.Etat, Observations.GERRIS)) return false;
            var centre = s.GerrisAuPoint(pointDuPanneau);
            if (centre == null) return false;
            partie.ObserverLaFaune(Observations.GERRIS);
            s.RegarderLaFaune(centre);
            return true;
        }

        public void OuvrirLaFicheDuRefuge()
        {
            dock?.Choisir(Tiroir.Debloquer);
            debloquer?.Rafraichir(partie.Etat);
            var fiche = debloquer?.RacineDuRefuge;
            if (fiche != null && defilement != null) defilement.schedule.Execute(() => defilement.ScrollTo(fiche));
        }

        /// La carte des profondeurs est-elle ouverte ? (tests)
        public bool CarteOuverte => carteDesProfondeurs != null && carteDesProfondeurs.Ouverte;

        /// Revue #66 : ouvre les réglages sur une catégorie (ou leur sommaire).
        public void OuvrirLesReglages(CategorieDeReglages categorie)
        {
            if (dock == null) return;
            menu?.Ouvrir(categorie);
            dock.Choisir(Tiroir.Reglages);
        }

        /// La catégorie des réglages ouverte (pour les tests et les captures).
        public CategorieDeReglages CategorieDesReglages => menu?.Categorie ?? CategorieDeReglages.Sommaire;

        /// Revue Carnet : l'annonce d'un chapitre (#25) ouvre CE chapitre dans le lecteur.
        void OuvrirLeChapitre(string chapitre)
        {
            if (dock == null) return;
            if (partie != null) succes?.Rafraichir(partie.Etat);
            succes?.LireLeChapitre(chapitre);
            if (dock.Actif != Tiroir.Journal) defilements.ParUnLien();
            dock.Choisir(Tiroir.Journal);
        }

        /// Le chapitre ouvert dans le lecteur de la Bibliothèque (pour les tests).
        public string ChapitreEnLecture => succes?.ChapitreEnLecture;

        void SurSucces(System.Collections.Generic.IReadOnlyList<string> _)
        {
            try { AfficherLesAnnonces(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        /// <summary>
        /// Annonces masquées : celles qui attendent sont oubliées tout de suite, sans quoi
        /// elles ressurgiraient toutes ensemble quand le joueur les réactive. Les succès,
        /// eux, sont arrivés : le Journal et la pastille du dock les comptent.
        /// </summary>
        void AfficherLesAnnonces()
        {
            // Sous l'accueil, rien ne s'annonce ni ne s'arme : les annonces attendent l'entrée
            // dans la mare, sans quoi elles expireraient avant que le joueur ne les voie.
            // L'accueil demandé mais pas encore ouvert (pendant le branchement) compte aussi.
            if (ServicesDePartie.AccueilDemande || (accueil != null && accueil.Ouvert)) return;
            // Sous la pause non plus : elles s'y éteindraient sans être lues.
            if (pause != null && pause.Ouverte) return;
            // « Franchir » (2026-12-02) : pas une ligne, le générique. Les autres annonces attendent
            // qu'il se referme.
            // Le préambule (2026-12-08) : à la première entrée, le premier chapitre en grand, une
            // fois, au lieu de son annonce.
            if (preambule != null)
            {
                if (preambule.Ouvert) return;
                if (Preambule.AOuvrir(preambuleAttendu, partie.AAnnoncer))
                {
                    preambuleAttendu = false;
                    partie.OublierAnnonce(Preambule.ANNONCE);
                    preambule.Ouvrir();
                    return;
                }
            }
            if (generique != null)
            {
                if (generique.Ouvert) return;
                var fin = Partie.ANNONCE_DE_CHAPITRE + Chapitres.FRANCHIR;
                if (partie.AAnnoncer.Contains(fin))
                {
                    partie.OublierAnnonce(fin);
                    generique.Ouvrir();
                    return;
                }
            }
            // Une partie reprise d'une copie se dit toujours : ce n'est pas un succès, c'est ce
            // qu'il est arrivé à la sauvegarde du joueur.
            if (!reglages.Courants.AnnoncesAffichees)
                foreach (var id in partie.AAnnoncer.ToArray())
                    if (id != Partie.ANNONCE_DE_SECOURS) partie.OublierAnnonce(id);
            annonces.Afficher(partie.AAnnoncer);
        }

        /// <summary>
        /// Recommencer, depuis les réglages ou l'accueil. Ce que l'écran montrait de
        /// l'ancienne partie (la carte du retour, les annonces) part avec elle.
        /// </summary>
        void EffacerLaPartie()
        {
            partie.Reinitialiser(Boucle.DossierDeSauvegarde());
            Boucle.JournalCourant?.Coupure("effacee", partie.Etat);
            retour.Afficher(partie.Retour, partie.Rapport);
            AfficherLesAnnonces();
        }

        /// <summary>
        /// Tout effacer (2026-12-23) : la partie et tout ce que le jeu a écrit, puis les réglages
        /// par défaut et le regard du premier lancement. Une sauvegarde est demandée tout de
        /// suite : dans un navigateur, c'est elle qui retire les fichiers effacés d'IndexedDB.
        /// </summary>
        void ToutEffacer()
        {
            partie.ToutEffacer(Boucle.DossierDeSauvegarde());
            // Le tampon tient encore des lignes de l'ancienne partie : elles ne se réécrivent pas.
            Boucle.JournalCourant?.Vider();
            Boucle.JournalCourant?.Coupure("tout-efface", partie.Etat);
            reglages.Modifier(_ => Reglages.ParDefaut);
            regardEcrit = null;
            var scene = SceneDessinee();
            if (scene != null)
            {
                var cadre = DernierRegard.PAR_DEFAUT;
                scene.Choisir(cadre.Mode);
                scene.Observer(cadre.Bande);
                scene.PoserLeDecalage(cadre.Decalage);
            }
            retour.Afficher(partie.Retour, partie.Rapport);
            AfficherLesAnnonces();
            Boucle.SauvegarderMaintenant();
        }

        /// <summary>
        /// Reprendre la partie d'un code, depuis les réglages. Refusé, rien ne bouge et le menu
        /// dit pourquoi. Accepté, comme après Effacer : ce que l'écran montrait de l'ancienne
        /// partie part avec elle, l'accueil ouvert parle de la nouvelle, et le tiroir se ferme
        /// sur la mare, où l'annonce le dit.
        /// </summary>
        string ImporterLaPartie(string code) => ApresLImport(partie.Importer(code, Boucle.DossierDeSauvegarde()));

        /// #137 : reprendre la partie d'un fichier, comme d'un code.
        string ImporterLaPartieDUnFichier(string texte) => ApresLImport(partie.ImporterUnFichier(texte, Boucle.DossierDeSauvegarde()));

        string ApresLImport(Import import)
        {
            if (!import.Reussi) return import.Refus;
            Boucle.JournalCourant?.Coupure("importee", partie.Etat);
            retour.Afficher(partie.Retour, partie.Rapport);
            if (accueil.Ouvert) accueil.Ouvrir(ResumeDeLaPartie.De(partie.Etat, null, premiereFois: false));
            dock.Fermer();
            AfficherLesAnnonces();
            return null;
        }

        /// <summary>
        /// Le relevé de la partie, pour la mesurer (télémétrie, 2026-12-02) : la partie et le
        /// journal sont d'abord écrits, pour que le paquet soit à jour, puis il part.
        /// </summary>
        void EnvoyerLeReleve(Action<string> fini)
        {
            var dossier = Boucle.DossierDeSauvegarde();
            try
            {
                partie.Sauvegarder(dossier);
                var journal = Boucle.JournalCourant;
                if (journal != null) JournalSurDisque.Ajouter(dossier, journal.Vider());
                var maintenant = new HorlogeSysteme().MaintenantMs();
                var paquet = PaquetDeReleve.Construire(dossier, maintenant, Application.platform.ToString(), $"{Screen.width}x{Screen.height}",
                    MesureDePerformance.Courante?.EnJson());
                EnvoiDuReleve.Obtenir().Envoyer(paquet, PaquetDeReleve.NomDeFichier(maintenant), dossier,
                    issue => fini(EnvoiDuReleve.Libelle(issue)));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                fini(EnvoiDuReleve.Libelle("echec"));
            }
        }

        /* ─── La pause et le clavier (2026-12-01) ──────────────────────────────────── */

        /// La roue : ouvre la pause, ou la referme. Un tiroir ouvert se ferme d'abord.
        void BasculerLaPause()
        {
            if (pause == null || accueil.Ouvert) return;
            if (pause.Ouverte && dock.Actif == Tiroir.Aucun)
            {
                pause.Fermer();
                return;
            }
            reglagesDepuisLaPause = false;
            // Un volet épinglé est rangé le temps du Menu, et revient à la reprise.
            if (Volet.RevientApresInterruption(VoletEpingle, dock.Actif)) tiroirARouvrir = dock.Actif;
            dock.Fermer();
            pause.Ouvrir();
        }

        /// Depuis la pause : l'écran d'accueil, avec ce qu'on sait de la partie.
        void RevenirALAccueil()
        {
            tiroirARouvrir = Tiroir.Aucun;
            pause.Effacer();
            dock.Fermer();
            accueil.Ouvrir(ResumeDeLaPartie.De(partie.Etat, null, premiereFois: false));
        }

        /// Échap — et le bouton Retour d'Android : recule d'un cran (`Raccourcis.Echap`).
        /// <summary>
        /// Ticket #46 : passer en contemplation ou en vue minimaliste, depuis la pause. La pause
        /// et le tiroir se ferment ; la mare reste vivante derrière.
        /// </summary>
        public void ChoisirLaVue(VueDeLaMare vue)
        {
            if (vues == null) return;
            if (vue != VueDeLaMare.Normale)
            {
                if (Volet.RevientApresInterruption(VoletEpingle, dock.Actif)) tiroirARouvrir = dock.Actif;
                if (dock.Actif != Tiroir.Aucun) dock.Fermer();
                pause?.Effacer();
            }
            vues.Choisir(vue);
            if (vue == VueDeLaMare.Normale) RouvrirLEpingle();
        }

        /// Le tiroir épinglé rangé par une interruption (Menu, vue réduite), à rouvrir ensuite.
        Tiroir tiroirARouvrir = Tiroir.Aucun;

        void RouvrirLEpingle()
        {
            var quel = tiroirARouvrir;
            tiroirARouvrir = Tiroir.Aucun;
            if (quel == Tiroir.Aucun || !VoletEpingle || accueil == null || accueil.Ouvert) return;
            if (pause != null && pause.Ouverte) return;
            if (vues != null && vues.Reduite) return;
            if (dock.Actif == Tiroir.Aucun) dock.Choisir(quel);
        }

        /// <summary>
        /// Refonte du 18 décembre (maquettes validées) : au PC en paysage, le panneau de droite
        /// est une colonne fixe, pas un tiroir qu'on appelle. En entrant dans la mare, il s'ouvre
        /// donc sur la Mare si rien n'est ouvert, que le volet est épinglé (le défaut au PC) et
        /// que la Mare est déjà révélée. La croix le ferme toujours : c'est un choix du joueur.
        /// </summary>
        void OuvrirLePanneauDuPc()
        {
            if (!VoletEpingle || !paysage || dock.Actif != Tiroir.Aucun) return;
            if (pause != null && pause.Ouverte) return;
            if (vues != null && vues.Reduite) return;
            if (!dock.EstMontre(Tiroir.Especes)) return;
            dock.Choisir(Tiroir.Especes);
        }

        public VueDeLaMare VueCourante => vues?.Vue ?? VueDeLaMare.Normale;

        /// Revue #66 : le tiroir ouvert montre-t-il une page sous son sommaire ?
        bool SousPageOuverte()
        {
            switch (dock.Actif)
            {
                case Tiroir.Reglages:
                    return menu != null && menu.Categorie != CategorieDeReglages.Sommaire;
                case Tiroir.Journal:
                    return succes != null && (succes.ChapitreEnLecture != null || succes.Rayon != RayonDeLaBibliotheque.Sommaire);
                // NAVIGATION §5 : la comparaison dépliée se replie avant que le volet se ferme.
                case Tiroir.Especes:
                    return PageDeLaMareOuverte == PageDeLaMare.Tribus && mare?.Comparaison != null && mare.Comparaison.Ouverte;
                // NAVIGATION §5 : une confirmation, l'aperçu de Tout améliorer, le sous-écran des tribus.
                case Tiroir.Oeuf:
                    // Seulement sur la page à l'écran : un cran caché ne retient pas Échap.
                    return PageDeLOeufOuverte == PageDeLOeuf.Rentrer
                        ? renaissance != null && renaissance.ConfirmationDemandee
                        : PageDeLOeufOuverte == PageDeLOeuf.Souffle && ameliorations != null && ameliorations.PeutRemonter;
                default:
                    return false;
            }
        }

        /// Une page plus haut : le chapitre rend le récit, le rayon ou la catégorie leur sommaire.
        void RemonterDansLeTiroir()
        {
            if (dock.Actif == Tiroir.Especes)
            {
                mare?.Comparaison?.Ouvrir(false);
                return;
            }
            if (dock.Actif == Tiroir.Oeuf)
            {
                // La confirmation d'abord (« Rester »), puis l'aperçu, puis le sous-écran.
                if (PageDeLOeufOuverte == PageDeLOeuf.Rentrer) renaissance?.Remonter();
                else if (PageDeLOeufOuverte == PageDeLOeuf.Souffle) ameliorations?.Remonter();
                return;
            }
            if (dock.Actif == Tiroir.Reglages) menu.Ouvrir(CategorieDeReglages.Sommaire);
            else if (succes.ChapitreEnLecture != null) succes.Recit.Lire(null);
            else succes.Ouvrir(RayonDeLaBibliotheque.Sommaire);
        }

        void Reculer()
        {
            if (CarteOuverte)
            {
                carteDesProfondeurs.Ouvrir(false);
                return;
            }
            // Le menu de disposition se range avant tout : Échap ne ferme pas le panneau d'un coup.
            if (MenuDuVoletOuvert)
            {
                OuvrirLeMenuDuVolet(false);
                return;
            }
            switch (Raccourcis.Echap(accueil.Ouvert, pause.Ouverte, dock.Actif != Tiroir.Aucun, reglagesDepuisLaPause,
                vues != null && vues.Reduite, SousPageOuverte()))
            {
                case Recul.RemonterDansLeTiroir:
                    RemonterDansLeTiroir();
                    break;
                case Recul.QuitterLaVue:
                    ChoisirLaVue(VueDeLaMare.Normale);
                    break;
                case Recul.FermerLeTiroir:
                case Recul.RevenirALaPause:
                    dock.Fermer();
                    break;
                case Recul.FermerLaPause:
                    pause.Fermer();
                    break;
                case Recul.OuvrirLaPause:
                    BasculerLaPause();
                    break;
            }
        }

        static readonly (KeyCode Touche, KeyCode Pave, Tiroir Tiroir)[] TOUCHES_DES_TIROIRS =
        {
            (KeyCode.Alpha1, KeyCode.Keypad1, Tiroir.Toi),
            (KeyCode.Alpha2, KeyCode.Keypad2, Tiroir.Especes),
            (KeyCode.Alpha3, KeyCode.Keypad3, Tiroir.Debloquer),
            // Codex v1.6 : l'ordre du dock, Héros | Tribus | Explorer | Carnet | L'œuf.
            (KeyCode.Alpha4, KeyCode.Keypad4, Tiroir.Journal),
            (KeyCode.Alpha5, KeyCode.Keypad5, Tiroir.Oeuf),
        };

        void Update()
        {
            if (racine == null || pause == null || accueil == null || reglages == null) return;
            ReprendreLeRegard();
            // On écrit dans un champ (le code d'une partie) : le clavier est à lui.
            if (SaisieEnCours()) return;
            if (preambule != null && preambule.Ouvert)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    preambule.Fermer();
                return;
            }
            var carteRetientLeClavier = carteDesProfondeurs != null && carteDesProfondeurs.RetientLesRaccourcis;
            if (Input.GetKeyDown(KeyCode.Escape)) Reculer();
            // Échap reste disponible. Les autres touches appartiennent à la carte, même si
            // leur activation vient de la fermer avant cet Update.
            if (carteRetientLeClavier || (carteDesProfondeurs != null && carteDesProfondeurs.RetientLesRaccourcis)) return;
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                && Raccourcis.ContinuerPermis(reglages.Courants, accueil.Ouvert, dock.Actif != Tiroir.Aucun))
                accueil.Continuer();
            if (!Raccourcis.Permis(reglages.Courants, accueil.Ouvert, pause.Ouverte, vues != null && vues.Reduite)) return;
            if (Input.GetKeyDown(KeyCode.Space) && !FocusSurUneCommandeDuVolet()) partie.Creuser();
            foreach (var (touche, pave, quel) in TOUCHES_DES_TIROIRS)
                if ((Input.GetKeyDown(touche) || Input.GetKeyDown(pave)) && dock.EstMontre(quel))
                    dock.Choisir(dock.Actif == quel ? Tiroir.Aucun : quel);
        }

        bool SaisieEnCours()
        {
            var focus = racine.panel?.focusController?.focusedElement as VisualElement;
            return focus != null && (focus is TextField || focus.GetFirstAncestorOfType<TextField>() != null);
        }

        /// La pause ouverte, pour les tests.
        public bool PauseOuverte => pause != null && pause.Ouverte;

        /// Le préambule ouvert, pour les tests.
        public bool PreambuleOuvert => preambule != null && preambule.Ouvert;

        /* ─── Les réglages ─────────────────────────────────────────────────────────── */

        void SurReglages(Reglages r)
        {
            try { AppliquerLesReglages(r); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        /// <summary>
        /// Tout ce que les réglages changent à l'écran. Chaque morceau est protégé : un
        /// réglage qui échoue n'empêche pas les autres de s'appliquer.
        /// </summary>
        void AppliquerLesReglages(Reglages r)
        {
            var avant = reglagesAppliques;
            reglagesAppliques = r;
            Proteger(() => AffichageDeLApplication.Appliquer(avant, r));
            Proteger(() => mare?.Regler(r.QuantiteDAchat));
            Proteger(() =>
            {
                racine.EnableInClassList("mouvement-reduit", r.MouvementReduit);
                racine.EnableInClassList("contraste", r.ContrasteRenforce);
                Adapter(racine.layout.width, racine.layout.height, force: true);
            });
            Proteger(() =>
            {
                if (r.Notation == notationPosee && Format.Notation == r.Notation) return;
                notationPosee = r.Notation;
                Format.Notation = r.Notation;
                // Tous les nombres de l'écran se réécrivent maintenant, pas au tick suivant.
                SurEtat(partie.Etat);
            });
            Proteger(AfficherLesAnnonces);
            Proteger(() => menu?.Rafraichir(r));
            Proteger(() => pause?.Rafraichir(r));
        }

        void Proteger(Action appliquer)
        {
            try { appliquer(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        FormatDAffichage FormatReconnu() =>
            Adaptation.Detecter(Screen.width, Screen.height, Screen.dpi, AffichageDeLApplication.Mobile);

        /// <summary>
        /// L'échelle passe par la résolution de référence du panneau (« Scale With Screen
        /// Size ») : une référence plus petite agrandit l'interface. On part toujours de la
        /// résolution relevée au branchement, jamais de la courante, pour ne pas cumuler.
        /// </summary>
        void Echelonner(FormatDAffichage format)
        {
            if (panneau == null) return;
            var facteur = Adaptation.FacteurDEchelle(format, reglages.Courants.TailleDInterface);
            var voulue = new Vector2Int(
                Mathf.RoundToInt(resolutionDeBase.x / (float)facteur),
                Mathf.RoundToInt(resolutionDeBase.y / (float)facteur));
            if (panneau.referenceResolution != voulue) panneau.referenceResolution = voulue;
        }

        void SurRetour(AbsenceCreditee absence)
        {
            try { retour.Afficher(absence, partie?.Rapport); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        /* ─── L'adaptation ─────────────────────────────────────────────────────────── */

        void SurGeometrie(GeometryChangedEvent evenement) => Adapter(evenement.newRect.width, evenement.newRect.height);

        /// <summary>
        /// Paysage si la largeur vaut au moins 1,2 fois la hauteur, sinon portrait. Le
        /// contrôleur ne pose que la classe : la mise en page est dans `Mare.uss`.
        /// </summary>
        void Adapter(float largeur, float hauteur, bool force = false)
        {
            if (reglages != null)
            {
                // Le format ne dépend pas de la taille de la racine : il se pose même avant
                // le premier calcul de mise en page.
                var format = Adaptation.Resoudre(reglages.Courants.Affichage, FormatReconnu());
                var classe = Adaptation.ClasseDu(format);
                if (force || classe != classeDeFormat)
                {
                    classeDeFormat = classe;
                    foreach (var autre in Adaptation.CLASSES_DE_FORMAT) racine.EnableInClassList(autre, autre == classe);
                    Echelonner(format);
                    debloquer?.AdapterLeFormat(format);
                    AppliquerLeVolet();
                }
            }
            if (!(largeur > 0 && hauteur > 0)) return;
            EviterLesBordsCaches();
            var estPaysage = Adaptation.EstPaysage(largeur, hauteur);
            if (estPaysage == paysage && racine.ClassListContains(estPaysage ? Adaptation.CLASSE_PAYSAGE : Adaptation.CLASSE_PORTRAIT))
                return;
            paysage = estPaysage;
            racine.EnableInClassList(Adaptation.CLASSE_PAYSAGE, estPaysage);
            racine.EnableInClassList(Adaptation.CLASSE_PORTRAIT, !estPaysage);
        }

        /// <summary>
        /// L'encoche, les coins arrondis, la barre de geste : `Screen.safeArea` dit où l'écran
        /// est vraiment libre. La racine s'en écarte d'autant ; son fond, lui, va jusqu'au bord.
        /// </summary>
        void EviterLesBordsCaches()
        {
            var largeurDuPanneau = racine.panel != null ? racine.panel.visualTree.worldBound.width : 0f;
            if (!(largeurDuPanneau > 0) || Screen.width <= 0) return;
            var parPixel = largeurDuPanneau / Screen.width;
            var sure = Screen.safeArea;
            racine.style.paddingTop = (Screen.height - sure.yMax) * parPixel;
            racine.style.paddingBottom = sure.yMin * parPixel;
            racine.style.paddingLeft = sure.xMin * parPixel;
            racine.style.paddingRight = (Screen.width - sure.xMax) * parPixel;
        }

        /// La durée du glissement, la même que celle du .uss (`.tiroir`, `.voile-du-tiroir`).
        const long DUREE_DU_TIROIR_MS = 260;

        /// <summary>
        /// Un seul tiroir à la fois. Fermé, la mare est entière ; ouvert, elle reste vivante et
        /// jouable à côté de lui (ticket #26) : pas de voile, la scène se cadre dans l'eau qui
        /// reste (au-dessus du volet en portrait, à gauche de la colonne en paysage), et un toucher
        /// sur l'eau récolte sans fermer le panneau. Seuls les réglages, un geste de la pause,
        /// gardent le voile. Changer de tiroir remet le défilement en haut : on ouvre un
        /// panneau par son titre, pas au milieu de la liste du précédent.
        ///
        /// Le tiroir glisse : la classe `ouvert` porte la position, le .uss la transition. Il
        /// n'est montré qu'une image avant de recevoir la classe, sans quoi il apparaîtrait
        /// déjà arrivé ; et il n'est caché qu'une fois redescendu, sans quoi il disparaîtrait
        /// d'un coup.
        /// </summary>
        void AppliquerLeTiroir()
        {
            if (racine == null) return;
            var actif = dock.Actif;
            racine.EnableInClassList("explorer-ouvert", actif == Tiroir.Debloquer);
            if (actif != Tiroir.Aucun) carteDesProfondeurs?.Ouvrir(false);
            // Changer de tiroir ou le fermer range le menu de disposition.
            OuvrirLeMenuDuVolet(false);
            // Chaque tiroir s'ouvre à sa hauteur (choisie dans la session, sinon la sienne).
            AppliquerLeVolet();
            // Le bilan d'absence ne reste pas derrière un tiroir : ouvrir un tiroir, c'est
            // reprendre (ticket #24).
            if (actif != Tiroir.Aucun) retour?.Fermer();
            // Tiroir ouvert, les annonces narratives attendent qu'il se referme (ticket #25) —
            // sauf la colonne fixe du PC, qui ne couvre jamais la mare (refonte du 18 décembre).
            annonces?.Suspendre(actif != Tiroir.Aucun && !PanneauFixe);
            // Quitter la Bibliothèque : ce qu'elle racontait est lu.
            // Tickets #26, #35 : le tiroir qu'on quitte garde sa position de défilement.
            if (tiroirPrecedent != actif) defilements.Garder(tiroirPrecedent, defilement.scrollOffset);
            // #110 : chaque tiroir ouvert se compte dans la minute du relevé (navigations, réouvertures).
            if (tiroirPrecedent != actif && actif != Tiroir.Aucun) Boucle.JournalCourant?.Navigation(actif.ToString());
            SurNavigationDeLaMare(tiroirPrecedent, actif);
            var changeDeTiroir = tiroirPrecedent != actif;
            // #136 : ouvrir, fermer ou passer d'un tiroir à l'autre se fait entendre, très bas.
            var sonDuTiroir = Scene.Sons.EffetDuTiroir(tiroirPrecedent != Tiroir.Aucun, actif != Tiroir.Aucun, !changeDeTiroir);
            if (sonDuTiroir != null) JouerLInterface(sonDuTiroir.Value);
            tiroirPrecedent = actif;
            // Quitter les réglages, même pour un autre tiroir, désarme ce qui attendait une
            // confirmation : un seul toucher au retour ne doit rien effacer.
            if (actif != Tiroir.Reglages) menu?.Fermer();
            accueil?.Recouvrir(actif != Tiroir.Aucun);
            pause?.Recouvrir(actif != Tiroir.Aucun);
            if (actif == Tiroir.Aucun) reglagesDepuisLaPause = false;
            if (actif != Tiroir.Aucun)
            {
                var (titre, sousTitre) = TitresDu(actif);
                Elements.Poser(titreDuTiroir, titre);
                Elements.Poser(sousTitreDuTiroir, sousTitre);
                foreach (var paire in contenus) Elements.Montrer(paire.Value, paire.Key == actif);
                if (changeDeTiroir)
                {
                    // Posée tout de suite, puis après la mise en page : avant elle, la liste n'a
                    // pas encore sa hauteur et le défilement serait ramené en haut.
                    var position = defilements.Retrouver(actif);
                    if (actif == Tiroir.Especes) RestaurerLaPositionDeLaMare();
                    else defilement.scrollOffset = position;
                    defilement.schedule.Execute(() =>
                    {
                        if (dock.Actif == actif && actif != Tiroir.Especes) defilement.scrollOffset = position;
                    });
                }
                var voilee = AvecVoile(actif);
                Elements.Montrer(voile, voilee);
                if (!voilee) voile.RemoveFromClassList("ouvert");
                Elements.Montrer(tiroir, true);
                voile.pickingMode = voilee ? PickingMode.Position : PickingMode.Ignore;
                centre?.AddToClassList(CLASSE_TIROIR_OUVERT);
                tiroir.schedule.Execute(() =>
                {
                    if (dock.Actif == Tiroir.Aucun) return;
                    tiroir.AddToClassList("ouvert");
                    if (AvecVoile(dock.Actif)) voile.AddToClassList("ouvert");
                });
                return;
            }

            centre?.RemoveFromClassList(CLASSE_TIROIR_OUVERT);
            var etaitOuvert = tiroir.ClassListContains("ouvert");
            tiroir.RemoveFromClassList("ouvert");
            voile.RemoveFromClassList("ouvert");
            voile.pickingMode = PickingMode.Ignore;
            if (!etaitOuvert)
            {
                Elements.Montrer(voile, false);
                Elements.Montrer(tiroir, false);
                return;
            }
            tiroir.schedule.Execute(() =>
            {
                if (dock.Actif != Tiroir.Aucun) return;
                Elements.Montrer(voile, false);
                Elements.Montrer(tiroir, false);
            }).StartingIn(reglages != null && reglages.Courants.MouvementReduit ? 0 : DUREE_DU_TIROIR_MS);
        }

        public const string CLASSE_TIROIR_OUVERT = "tiroir-ouvert";

        /// Ticket #26 : les panneaux de jeu laissent la mare jouable ; seuls les réglages (un
        /// geste de la pause) la voilent.
        public static bool AvecVoile(Tiroir tiroir) => tiroir == Tiroir.Reglages;

        static (string Titre, string SousTitre) TitresDu(Tiroir tiroir)
        {
            switch (tiroir)
            {
                case Tiroir.Toi: return (E.DOCK_TOI, E.SOUS_TITRE_TOI);
                case Tiroir.Especes: return (E.DOCK_MARE, E.SOUS_TITRE_ESPECES);
                case Tiroir.Debloquer: return (E.DOCK_EXPLORER, E.SOUS_TITRE_DEBLOQUER);
                case Tiroir.Oeuf: return (E.DOCK_OEUF, E.SOUS_TITRE_OEUF);
                case Tiroir.Journal: return (E.DOCK_JOURNAL, E.SOUS_TITRE_JOURNAL);
                case Tiroir.Reglages: return (E.REGLAGES, E.SOUS_TITRE_REGLAGES);
                default: return ("", "");
            }
        }

        /// Le tiroir ouvert, pour les tests et les ateliers.
        public Tiroir TiroirOuvert => dock != null ? dock.Actif : Tiroir.Aucun;

        public void Ouvrir(Tiroir quel) => dock?.Choisir(quel);

        /// <summary>
        /// Ticket #32 (arbitrage du 2026-12-09) : ouvre Mare → Améliorations, sur un lieu visé par
        /// son identifiant (le lien « Améliorations du lieu » de la carte des profondeurs) ou,
        /// sans lieu, sur le lieu actuel. Rien n'est acheté.
        /// </summary>
        public void OuvrirLesAmeliorations(string lieu = null)
        {
            LieuVise = lieu;
            OuvrirLaMare(PageDeLaMare.Ameliorations, lieu);
        }

        /// Le dernier lieu visé par un lien (pour les tests).
        public string LieuVise { get; private set; }

        /// L'onglet de Mare ouvert (pour les tests et les captures).
        public PageDeLaMare PageDeLaMareOuverte => pagesDeLaMare?.Ouverte ?? PageDeLaMare.Tribus;

        /// Le lieu dont Mare → Améliorations montre les bonus (pour les tests).
        public string LieuDesAmeliorations => ameliorationsDuLieu?.LieuMontre;

        /// Le catalogue d'art de la scène dessinée, cherché une fois : l'interface y prend le
        /// portrait des représentants. Null sans scène (un test d'interface seul).
        Scene.SceneDeLaMare sceneDessinee;

        Visite visite;
        ObjectifDeLaMare objectif;
        VoyageSurLaMare voyage;

        /// <summary>
        /// Ouvre Espèces sur la fiche d'une tribu (ticket #43) : un lien explicite, donc sans
        /// filtre qui la cacherait ; on y défile une fois la liste mise en page.
        /// </summary>
        public void OuvrirLaFicheDeLEspece(string espece)
        {
            if (partie == null || dock == null || racine == null) return;
            var tribu = Especes.ParId(espece);
            if (tribu == null || !ContexteDeLaMare.Accessible(partie.Etat, tribu.Assise)) return;
            OuvrirLaMare(PageDeLaMare.Tribus, tribu.Assise);
            mare?.Rafraichir(partie.Etat);
            var revision = contexteMare.Revision;
            var fiche = racine.Q<VisualElement>("espece-" + espece);
            if (fiche != null) defilement.schedule.Execute(() =>
            {
                if (dock.Actif == Tiroir.Especes && contexteMare.Revision == revision) defilement.ScrollTo(fiche);
            }).StartingIn(50);
        }
        CarteDesProfondeurs carteDesProfondeurs;

        /* ─── #124 : le dernier regard sur la mare (option B, décision du 2026-12-11) ─── */

        bool regardRepris;
        DernierRegard regardEcrit;

        /// <summary>
        /// Une fois, dès que la scène a dessiné ses bandes : le regard gardé, revalidé contre la
        /// partie (`DernierRegard.Revalider` : creux fermé, lieu non atteint, renaissance depuis →
        /// le fond). Seulement la caméra : aucun tiroir ne se rouvre, rien ne change au jeu.
        /// </summary>
        void ReprendreLeRegard()
        {
            if (regardRepris || partie == null) return;
            var scene = SceneDessinee();
            if (scene == null || scene.BandesOuvertes == 0) return;
            regardRepris = true;
            var cadre = DernierRegard.Revalider(DernierRegard.Lire(Boucle.DossierDeSauvegarde()), partie.Etat);
            scene.Choisir(cadre.Mode);
            scene.Observer(cadre.Bande);
            scene.PoserLeDecalage(cadre.Decalage);
            regardEcrit = RegardActuel(scene);
        }

        DernierRegard RegardActuel(Scene.SceneDeLaMare scene) =>
            DernierRegard.Depuis(scene.Mode, scene.BandeObservee, scene.DecalageDuLieu, partie.Etat.Permanent.NombreDeRenaissances);

        /// Avant chaque sauvegarde : le regard du moment, s'il a changé depuis la dernière écriture.
        void EcrireLeRegard()
        {
            if (!regardRepris || partie == null) return;
            var scene = SceneDessinee();
            if (scene == null) return;
            var regard = RegardActuel(scene);
            if (regard == regardEcrit) return;
            if (DernierRegard.Ecrire(Boucle.DossierDeSauvegarde(), regard)) regardEcrit = regard;
        }

        /// <summary>
        /// Ticket #31 : « Observer la tribu ». La caméra va à la bande de son banc (comme la carte
        /// des profondeurs, #28) et le volet descend en compact pour rendre la mare, la fiche
        /// toujours sous la main. Rien que la caméra : ni achat, ni récolte, le héros ne bouge pas.
        /// </summary>
        public void ObserverLaTribu(string espece)
        {
            var scene = SceneDessinee();
            var bande = scene?.BandeDeLEspece(espece);
            if (bande == null) return;
            scene.MontrerLEnsemble(false);
            scene.Observer(bande);
            scene.Regarder(espece);
            // La fiche reste sous la main dans le volet réduit : on garde son lien en vue.
            ChoisirLaHauteur(HauteurDuVolet.Compact, racine?.Q<VisualElement>("observer-" + espece));
        }

        /// <summary>
        /// #41 : « Visiter » un lieu atteint depuis sa fiche. La caméra va à son premier creux
        /// (comme la carte des profondeurs, #28) et le volet rend la mare, la fiche sous la main.
        /// Rien que la caméra.
        /// </summary>
        public void VisiterLeLieu(string lieu)
        {
            var scene = SceneDessinee();
            var assise = Assises.ParId(lieu);
            if (scene == null || assise == null || assise.IndexPremierPalier >= scene.BandesOuvertes) return;
            scene.MontrerLEnsemble(false);
            scene.Observer(assise.IndexPremierPalier);
            ChoisirLaHauteur(HauteurDuVolet.Compact, racine?.Q<VisualElement>("visiter-" + lieu));
        }

        /// <summary>
        /// #41 (arbitrage du 2026-12-16, point 3) : toucher un creux ouvert dans la miniature d'un
        /// lieu. La caméra y glisse et le volet se replie pour rendre la mare ; rien d'autre, aucune
        /// dépense. Si les creux sont trop petits à l'écran pour être choisis au doigt, le premier
        /// toucher agrandit d'abord le volet, et la miniature avec lui.
        /// </summary>
        public void AllerAuCreux(int bande, float hauteurDUnCreux)
        {
            if (hauteurDUnCreux < ApercuDuLieu.HAUTEUR_MIN_D_UN_CREUX && HauteurChoisie != HauteurDuVolet.Etendu && !VoletEpingle)
            {
                ChoisirLaHauteur(HauteurDuVolet.Etendu, racine?.Q<VisualElement>("apercu-" + Assises.DuPalier(bande).Id));
                return;
            }
            var scene = SceneDessinee();
            if (scene == null || bande < 0 || bande >= scene.BandesOuvertes) return;
            scene.MontrerLEnsemble(false);
            scene.Observer(bande);
            if (!VoletEpingle) ChoisirLaHauteur(HauteurDuVolet.Compact, racine?.Q<VisualElement>("apercu-" + Assises.DuPalier(bande).Id));
        }

        /// <summary>
        /// #41 : « Au Carnet » depuis la fiche d'un lieu. Le Carnet s'ouvre sur ses tribus, à la
        /// première de ce lieu ; il n'en dit que ce que la partie a révélé.
        /// </summary>
        public void OuvrirLeCarnetDuLieu(string lieu)
        {
            var premiere = IdlePond.Noyau.Donnees.Especes.Toutes.FirstOrDefault(e => e.Assise == lieu);
            if (premiere != null) OuvrirLHistoireDeLaTribu(premiere.Id);
            else OuvrirLaBibliotheque(RayonDeLaBibliotheque.Tribus);
        }

        /// <summary>
        /// Ticket #31 : « Découvrir son histoire ». Le Carnet s'ouvre sur ses tribus, à l'entrée
        /// de celle-ci ; elle n'y dit que ce que la partie a révélé (`Bibliotheque.Tribus`).
        /// </summary>
        public void OuvrirLHistoireDeLaTribu(string espece)
        {
            OuvrirLaBibliotheque(RayonDeLaBibliotheque.Tribus);
            var entree = racine?.Q<VisualElement>("tribu-" + espece);
            if (entree != null && defilement != null) defilement.schedule.Execute(() =>
            {
                if (dock != null && dock.Actif == Tiroir.Journal) defilement.ScrollTo(entree);
            }).StartingIn(50);
        }

        /// #136 : joue un son d'interface, si la scène et son joueur de sons sont là.
        void JouerLInterface(Scene.Effet effet) => SceneDessinee()?.JoueurDeSons?.Interface(effet);

        /// <summary>
        /// #136 : un toucher sur un bouton marqué `inactif` (un achat hors de portée, une action
        /// indisponible) joue le son « indisponible ». Le bouton lui-même ne change pas : son
        /// prix et son bénéfice restent lisibles, comme avant.
        /// </summary>
        void SurToucherDUnBouton(PointerUpEvent evt)
        {
            for (var e = evt.target as VisualElement; e != null && e != racine; e = e.parent)
            {
                if (!e.ClassListContains("bouton")) continue;
                if (e.ClassListContains("inactif")) JouerLInterface(Scene.Effet.Indisponible);
                return;
            }
        }

        Scene.SceneDeLaMare SceneDessinee()
        {
            if (sceneDessinee == null) sceneDessinee = FindAnyObjectByType<Scene.SceneDeLaMare>();
            return sceneDessinee;
        }

        Scene.CatalogueDArt CatalogueDeLaScene()
        {
            var scene = SceneDessinee();
            return scene != null ? scene.Catalogue : null;
        }
    }
}
