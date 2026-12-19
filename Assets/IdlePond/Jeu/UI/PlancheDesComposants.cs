using System.Linq;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le catalogue des composants (ticket #55, guide UI/UX V2 §7) : une planche qui pose les
    /// composants communs avec les VRAIES classes de `Theme.uss` et `Mare.uss`, dans leurs états
    /// — textes et couleurs, compteurs, jauge, boutons d'achat (payable, part réunie, chaque
    /// cause de blocage du #56), boutons d'action, cartes, filtres, puces, annonce. Rien n'y est
    /// redessiné : un style qui change dans le jeu change ici, et la capture de contrôle
    /// (`outils/unity.sh captures`, `composants*.png`) le montre.
    ///
    /// Les valeurs sont fictives (comme celles des maquettes) : la planche ne lit aucune partie
    /// et n'achète rien. Elle se pose dans l'élément `racine` (les variables du thème y vivent).
    /// </summary>
    public static class PlancheDesComposants
    {
        public const string NOM = "planche-des-composants";

        public static VisualElement Construire()
        {
            var planche = new ScrollView(ScrollViewMode.Vertical)
            {
                name = NOM,
                // La barre grise par défaut de Unity n'est pas un composant du jeu.
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            var s = planche.style;
            s.position = Position.Absolute;
            s.left = 0; s.right = 0; s.top = 0; s.bottom = 0;
            s.backgroundColor = new UnityEngine.Color(16 / 255f, 33 / 255f, 31 / 255f, 1f);
            s.paddingLeft = 48; s.paddingRight = 48; s.paddingTop = 48; s.paddingBottom = 48;

            planche.Add(Elements.Texte("titre xl", "Composants"));
            planche.Add(Elements.Texte("doux sm", "Les classes du jeu, dans leurs états. Valeurs fictives."));

            Section(planche, "Textes et couleurs", corps =>
            {
                foreach (var (classes, libelle) in new[]
                {
                    ("xxl chiffre mana", "1,25 M"), ("xl titre", "Titre de tiroir"), ("lg", "Texte large"),
                    ("base", "Texte courant"), ("sm doux", "Texte doux"), ("xs tu", "Texte « tu », le plus discret"),
                    ("base souffle", "Souffle (permanent)"), ("base souffle-doux", "Souffle doux"),
                    ("base densite", "Vie et croissance"), ("base trouble", "Eau trouble"),
                })
                    corps.Add(Elements.Texte(classes, libelle));
            });

            Section(planche, "Compteurs et jauge", corps =>
            {
                var ligne = Elements.Conteneur("rangee");
                ligne.style.flexDirection = FlexDirection.Row;
                ligne.style.alignItems = Align.FlexEnd;
                ligne.Add(Elements.Texte("chiffre mana xxl", "36,9"));
                var debits = Elements.Conteneur("");
                debits.style.marginLeft = 24;
                debits.Add(Elements.Texte("sm", "+0,1 mana/s"));
                debits.Add(Elements.Texte("sm", "+0,1 par toucher"));
                ligne.Add(debits);
                corps.Add(ligne);
                foreach (var (part, fantome, trouble, libelle) in new[]
                {
                    (0.0, 0.0, false, "vide"), (0.42, 0.18, false, "42 %, l'acquis de séjour en fantôme"),
                    (1.0, 0.0, false, "pleine"), (0.8, 0.0, true, "eau trouble"),
                })
                {
                    var rail = Elements.Conteneur("jauge");
                    var ombre = Elements.Conteneur("jauge-fantome");
                    Elements.RegleLaLargeur(ombre, fantome);
                    var remplissage = Elements.Conteneur("jauge-remplissage" + (trouble ? " eau-trouble" : ""));
                    Elements.RegleLaLargeur(remplissage, part);
                    rail.Add(ombre);
                    rail.Add(remplissage);
                    corps.Add(rail);
                    corps.Add(Elements.Texte("tu xs", libelle));
                }
            });

            Section(planche, "Boutons d'achat (#56)", corps =>
            {
                var prix = new Decimal(1200);
                foreach (var (libelle, d) in new[]
                {
                    ("Payable", new Disponibilite(CauseDeBlocage.Aucune, prix, Decimal.Zero, 1)),
                    ("Manque de mana, attente estimée", new Disponibilite(CauseDeBlocage.ManqueDeMana, prix, new Decimal(780), 0.35, AttenteSecondes: 260)),
                    ("Manque de mana, attente très longue", new Disponibilite(CauseDeBlocage.ManqueDeMana, prix, new Decimal(1100), 0.08)),
                    ("Production nulle", new Disponibilite(CauseDeBlocage.ProductionNulle, prix, new Decimal(1200), 0)),
                    ("Contenance insuffisante", new Disponibilite(CauseDeBlocage.Contenance, prix, new Decimal(600), 0.5)),
                    ("Souffle", new Disponibilite(CauseDeBlocage.ManqueDeSouffle, new Decimal(3), new Decimal(2), 0.33)),
                    ("Condition", new Disponibilite(CauseDeBlocage.Condition, prix, Decimal.Zero, 0.5, Condition: "Rallie d'abord deux tribus")),
                    ("Maximum", new Disponibilite(CauseDeBlocage.Maximum, prix, Decimal.Zero, 1)),
                })
                {
                    corps.Add(Elements.Texte("tu xs", libelle));
                    var bouton = new BoutonDAchat("bouton-large", "Accueillir", () => { });
                    Elements.Poser(bouton.Cout, Format.Montant(d.Prix));
                    corps.Add(bouton.Racine);
                    bouton.Expliquer(d);
                }
            });

            Section(planche, "Boutons d'action", corps =>
            {
                foreach (var (classes, libelle) in new[]
                {
                    ("bouton bouton-large", "Action principale"), ("bouton bouton-sobre", "Action sobre"),
                    ("bouton bouton-sobre a-confirmer", "Sobre, à confirmer"), ("bouton bouton-souffle", "Action du Souffle"),
                    ("bouton bouton-danger", "Effacer la partie"), ("bouton bouton-danger a-confirmer", "Effacer : confirmer"),
                    ("bouton bouton-renaissance", "Rentrer dans l'œuf"), ("bouton bouton-renaissance pressant", "Rentrer dans l'œuf (pressant)"),
                    ("bouton bouton-compact inactif", "Compact, inactif"),
                })
                {
                    var bouton = Elements.Conteneur(classes);
                    bouton.Add(Elements.Texte("base", libelle));
                    if (classes.Contains("inactif")) bouton.SetEnabled(false);
                    corps.Add(bouton);
                }
                corps.Add(Elements.Texte("lien sm", "Un lien"));
            });

            Section(planche, "Cartes", corps =>
            {
                foreach (var (classes, titre) in new[]
                {
                    ("carte", "Carte"), ("carte carte-claire", "Carte claire"),
                    ("carte eau-trouble", "Carte, eau trouble"), ("carte carte-souffle", "Carte du Souffle"),
                })
                {
                    var carte = Elements.Conteneur(classes);
                    carte.Add(Elements.Texte("lg", titre));
                    carte.Add(Elements.Texte("doux sm", "Une ligne d'explication, sur deux lignes au besoin quand le texte est long."));
                    corps.Add(carte);
                }
            });

            Section(planche, "Filtres, puces, annonce", corps =>
            {
                var filtres = Elements.Conteneur("filtres");
                foreach (var (libelle, actif) in new[] { ("Tribus", true), ("Améliorations", false) })
                {
                    var filtre = Elements.Conteneur("filtre" + (actif ? " actif" : ""));
                    filtre.Add(Elements.Texte("texte base", libelle));
                    filtres.Add(filtre);
                }
                corps.Add(filtres);
                var puces = Elements.Conteneur("");
                puces.style.flexDirection = FlexDirection.Row;
                puces.style.flexWrap = Wrap.Wrap;
                foreach (var (classes, libelle) in new[] { ("puce", "puce"), ("puce-de-relique", "relique en silhouette"), ("puce-de-relique tenue", "relique tenue") })
                {
                    var puce = Elements.Conteneur(classes);
                    puce.Add(Elements.Texte("xs", libelle));
                    puces.Add(puce);
                }
                puces.Add(Elements.Conteneur("emplacement-vide"));
                corps.Add(puces);
                var annonce = Elements.Conteneur("annonce annonce-visible");
                annonce.Add(Elements.Texte("base", "Un chapitre s'écrit : La première heure."));
                corps.Add(annonce);
            });

            Section(planche, "Six états", corps =>
            {
                corps.Add(Elements.Texte("doux sm",
                    "Repos, survol, enfoncé, focus clavier, choisi, éteint. « — » : l'état n'a pas de sens pour ce composant."));
                Etats(corps, "Bouton d'achat", "bouton", TousSaufChoisi, () =>
                {
                    var bouton = new BoutonDAchat("bouton-compact", "Accueillir", () => { });
                    Elements.Poser(bouton.Cout, Format.Montant(new Decimal(1200)));
                    return bouton.Racine;
                });
                Etats(corps, "Bouton sobre", "bouton", TousSaufChoisi, () => Bouton("bouton bouton-compact bouton-sobre", "Lire"));
                Etats(corps, "Bouton du Souffle", "bouton", TousSaufChoisi, () => Bouton("bouton bouton-compact bouton-souffle", "Éveiller"));
                Etats(corps, "Filtre", "filtre", Tous, () =>
                {
                    var filtre = Elements.Conteneur("filtre");
                    filtre.Add(Elements.Texte("texte base", "Tribus"));
                    return filtre;
                });
                Etats(corps, "Onglet de la colonne", "navigation-categorie", TousSaufEteint, () =>
                {
                    var groupe = Elements.Conteneur("navigation-groupe");
                    var categorie = Elements.Conteneur("navigation-categorie");
                    categorie.Add(Elements.Texte("base navigation-libelle", "Mare"));
                    groupe.Add(categorie);
                    return groupe;
                });
                Etats(corps, "Bouton du dock", "dock-bouton", TousSaufEteint, () =>
                {
                    var bouton = Elements.Conteneur("dock-bouton");
                    // Dans le dock, il s'étire ; seul sur la planche, il garde une largeur de dock.
                    bouton.style.minWidth = 180;
                    bouton.Add(Elements.Texte("xs dock-libelle", "Héros"));
                    return bouton;
                });
                Etats(corps, "Carte", "carte", new[] { Etat.Repos, Etat.Survol, Etat.Focus }, () =>
                {
                    var carte = Elements.Conteneur("carte");
                    carte.Add(Elements.Texte("sm", "Carte"));
                    return carte;
                });
                Etats(corps, "Lien", "lien", new[] { Etat.Repos, Etat.Survol, Etat.Focus }, () =>
                {
                    var lien = Elements.Conteneur("lien");
                    lien.Add(Elements.Texte("texte sm", "Observer"));
                    return lien;
                });
            });

            Section(planche, "Cadres pixel", corps =>
            {
                corps.Add(Elements.Texte("doux sm", "La terre des parois, découpée en neuf : les coins ne s'étirent jamais."));
                var annonce = Elements.Conteneur("annonce annonce-visible");
                annonce.Add(Elements.Texte("base", "Cadre : panneaux, lieu, annonces."));
                corps.Add(annonce);
                var rangee = Elements.Conteneur("");
                rangee.style.flexDirection = FlexDirection.Row;
                rangee.style.alignItems = Align.Center;
                rangee.style.marginTop = 12;
                var pastille = Elements.Conteneur("pastille-souffle");
                pastille.Add(Elements.Texte("chiffre souffle", "12"));
                rangee.Add(pastille);
                var actif = Elements.Conteneur("dock-bouton actif");
                actif.style.flexGrow = 0;
                actif.style.marginLeft = 24;
                actif.style.minWidth = 520;
                actif.Add(Elements.Texte("xs dock-libelle", "Cadre or · cadre actif"));
                rangee.Add(actif);
                corps.Add(rangee);
            });

            return planche;
        }

        /// Les six états (Theme.uss), dans l'ordre de la planche.
        public enum Etat { Repos, Survol, Enfonce, Focus, Choisi, Eteint }

        public static readonly string[] LIBELLES_DES_ETATS = { "repos", "survol", "enfoncé", "focus", "choisi", "éteint" };

        static readonly Etat[] Tous = { Etat.Repos, Etat.Survol, Etat.Enfonce, Etat.Focus, Etat.Choisi, Etat.Eteint };
        static readonly Etat[] TousSaufChoisi = { Etat.Repos, Etat.Survol, Etat.Enfonce, Etat.Focus, Etat.Eteint };
        static readonly Etat[] TousSaufEteint = { Etat.Repos, Etat.Survol, Etat.Enfonce, Etat.Focus, Etat.Choisi };

        /// La classe jumelle d'une pseudo-classe (Theme.uss) ; null pour les états portés autrement.
        public static string ClasseDe(Etat etat) => etat switch
        {
            Etat.Survol => "etat-survol",
            Etat.Enfonce => "etat-enfonce",
            Etat.Focus => "etat-focus",
            Etat.Choisi => "actif",
            Etat.Eteint => "inactif",
            _ => null,
        };

        /// Une rangée : le nom du composant, puis une case par état. `cible` est la classe de
        /// l'élément qui porte survol, enfoncé, focus et éteint ; « choisi » va à la racine (le
        /// groupe d'un onglet de la colonne, l'élément lui-même ailleurs).
        static void Etats(VisualElement corps, string nom, string cible, Etat[] applicables, System.Func<VisualElement> fabrique)
        {
            corps.Add(Elements.Texte("lg etats-composant", nom));
            var rangee = Elements.Conteneur("etats-rangee");
            rangee.style.flexDirection = FlexDirection.Row;
            rangee.style.flexWrap = Wrap.Wrap;
            rangee.style.alignItems = Align.FlexEnd;
            rangee.style.marginBottom = 18;
            foreach (Etat etat in System.Enum.GetValues(typeof(Etat)))
            {
                var cas = Elements.Conteneur("etats-cas");
                cas.style.marginRight = 18;
                cas.style.marginTop = 8;
                cas.style.alignItems = Align.FlexStart;
                if (System.Array.IndexOf(applicables, etat) >= 0)
                {
                    var racine = fabrique();
                    racine.style.flexGrow = 0;
                    var element = racine.ClassListContains(cible) ? racine : racine.Q<VisualElement>(className: cible) ?? racine;
                    var classe = ClasseDe(etat);
                    if (etat == Etat.Choisi) racine.AddToClassList(classe);
                    else if (classe != null) element.AddToClassList(classe);
                    if (etat == Etat.Eteint) element.SetEnabled(false);
                    cas.Add(racine);
                }
                else cas.Add(Elements.Texte("tu base etats-absent", "—"));
                cas.Add(Elements.Texte("tu xs etats-libelle", LIBELLES_DES_ETATS[(int)etat]));
                rangee.Add(cas);
            }
            corps.Add(rangee);
        }

        static VisualElement Bouton(string classes, string libelle)
        {
            var bouton = Elements.Conteneur(classes);
            bouton.Add(Elements.Texte("texte base", libelle));
            return bouton;
        }

        static void Section(VisualElement planche, string titre, System.Action<VisualElement> remplir)
        {
            var section = Elements.Conteneur("panneau");
            section.style.marginTop = 36;
            section.Add(Elements.Texte("titre lg souffle-doux", titre));
            var corps = Elements.Conteneur("");
            corps.style.marginTop = 12;
            remplir(corps);
            section.Add(corps);
            planche.Add(section);
        }

        /// Les noms des sections, pour les tests (dans l'ordre de la planche).
        public static string[] Sections(VisualElement planche) =>
            planche.Query<Label>().Where(l => l.ClassListContains("souffle-doux") && l.ClassListContains("titre"))
                .ToList().Select(l => l.text).ToArray();
    }
}
