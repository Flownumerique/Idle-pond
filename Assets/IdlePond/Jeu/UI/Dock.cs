using System;
using System.Collections.Generic;
using System.Globalization;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// `Reglages` n'a pas de bouton dans le dock, qui reste au jeu : la roue de la barre l'ouvre.
    public enum Tiroir { Aucun, Toi, Especes, Oeuf, Journal, Reglages, Debloquer }

    /// <summary>
    /// Le dock, en bas de l'écran (spec du 2026-10-07, §1 ; navigation validée le 2026-12-08,
    /// Codex v1.6 ; arbitrage du 2026-12-09, ticket #32) : cinq entrées, Héros | Mare | Explorer |
    /// Carnet | L'œuf, un tiroir chacune. Mare (tiroir `Especes`) regroupe la gestion locale :
    /// les tribus et les améliorations du lieu. Explorer (tiroir historique `Debloquer`) ne
    /// garde que les destinations et mène à la carte des profondeurs. Les techniques, qui valent
    /// partout, sont chez le héros. Les identifiants internes ne changent pas.
    /// Les améliorations vivent dans le tiroir de l'œuf : elles se paient en Souffle, et le
    /// Souffle se gagne en y rentrant.
    /// Toucher le bouton du tiroir ouvert le referme — on revient à la mare sans viser une
    /// croix. Le contrôleur ne garde que le tiroir choisi ; c'est la racine qui montre et
    /// cache, comme elle le faisait des anciens onglets.
    ///
    /// La pastille du Journal compte les succès arrivés depuis sa dernière ouverture. Ceux
    /// d'avant l'ouverture de l'écran ne comptent pas : ils ont déjà été annoncés.
    /// </summary>
    public sealed class Dock
    {
        readonly Action surChangement;
        readonly Dictionary<Tiroir, VisualElement> boutons = new Dictionary<Tiroir, VisualElement>();
        readonly Label pastille;
        int succesVus = -1;
        int succesConnus;
        /// Ce qui a déjà paru pendant la séance (ticket #23) : un bouton montré le reste.
        readonly Revelation.Memoire revelees = new Revelation.Memoire();
        readonly HashSet<Tiroir> montres = new HashSet<Tiroir>();

        /// Le bouton de ce tiroir est-il dans le dock ? Les raccourcis ne mènent pas ailleurs.
        public bool EstMontre(Tiroir tiroir) => montres.Contains(tiroir) || tiroir == Tiroir.Reglages || tiroir == Tiroir.Aucun;

        public Tiroir Actif { get; private set; } = Tiroir.Aucun;

        public Dock(VisualElement racine, Action surChangement)
        {
            this.surChangement = surChangement;
            Bouton(racine, Tiroir.Toi, Icones.TOI, E.DOCK_TOI, "dock-toi");
            Bouton(racine, Tiroir.Especes, Icones.ESPECES, E.DOCK_MARE, "dock-especes");
            Bouton(racine, Tiroir.Debloquer, Icones.BOUSSOLE, E.DOCK_EXPLORER, "dock-explorer");
            var journal = Bouton(racine, Tiroir.Journal, Icones.JOURNAL, E.DOCK_JOURNAL, "dock-journal");
            Bouton(racine, Tiroir.Oeuf, Icones.OEUF, E.DOCK_OEUF, "dock-oeuf").AddToClassList("dock-dore");

            pastille = Elements.Texte("chiffre xs dock-pastille", "", "dock-pastille");
            journal.Add(pastille);
            Elements.Montrer(pastille, false);
        }

        VisualElement Bouton(VisualElement parent, Tiroir tiroir, string[] grille, string libelle, string nom)
        {
            var bouton = Elements.Conteneur("dock-bouton", nom);
            bouton.Add(new Icone(grille));
            bouton.Add(Elements.Texte("xs dock-libelle", libelle));
            bouton.AddManipulator(new Clic(() => Choisir(Actif == tiroir ? Tiroir.Aucun : tiroir)));
            parent.Add(bouton);
            boutons[tiroir] = bouton;
            return bouton;
        }

        public void Fermer() => Choisir(Tiroir.Aucun);

        public void Choisir(Tiroir tiroir)
        {
            Actif = tiroir;
            foreach (var paire in boutons) Elements.Marquer(paire.Value, "actif", paire.Key == tiroir);
            if (tiroir == Tiroir.Journal) succesVus = succesConnus;
            MettreLaPastille();
            surChangement();
        }

        public void Rafraichir(EtatJeu etat)
        {
            // Un bouton paraît quand son tiroir devient utile ; celui qui est ouvert reste.
            foreach (var paire in boutons)
            {
                var montre = revelees.Montre(etat, paire.Key) || paire.Key == Actif;
                if (montre) montres.Add(paire.Key);
                Elements.Montrer(paire.Value, montre);
            }
            succesConnus = etat.Permanent.Succes.Count;
            if (succesVus < 0) succesVus = succesConnus;
            if (Actif == Tiroir.Journal) succesVus = succesConnus;
            MettreLaPastille();
        }

        /// Les succès arrivés depuis la dernière ouverture du Carnet (la pastille).
        public int SuccesNouveaux => Math.Max(0, succesConnus - Math.Max(0, succesVus));

        void MettreLaPastille()
        {
            var nouveaux = SuccesNouveaux;
            Elements.Montrer(pastille, nouveaux > 0);
            if (nouveaux > 0) Elements.Poser(pastille, nouveaux.ToString(CultureInfo.InvariantCulture));
        }
    }
}
