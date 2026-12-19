using System;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Toi — le héros. Le quatrième achat (spec 2026-09-17), `Heros.tsx`.
    ///
    /// Même gabarit que la carte d'une espèce dans `Mare` : ce que grandir ajoute à un
    /// toucher (spec du 2026-10-11 : le héros ne capte plus par seconde), un bouton avec son coût. Le héros n'a pas de nom propre (GDD : « aucun nom
    /// propre définitif ») ; l'écran dit « toi ».
    /// </summary>
    public sealed class Heros
    {
        /// Grandir d'un niveau fait-il passer le corps au stade suivant (`Gabarits.StadeDuNiveau`) ?
        public static bool ChangeDeForme(int niveau) =>
            Scene.Gabarits.StadeDuNiveau(niveau + 1) > Scene.Gabarits.StadeDuNiveau(niveau);

        readonly Label production;
        readonly Label bonus;
        readonly Label cible;
        readonly Label global;
        readonly Label nature;
        readonly Label forme;
        readonly BoutonDAchat grandir;

        public Heros(VisualElement racine, Action surCroissance)
        {
            racine.AddToClassList("carte");
            racine.AddToClassList("carte-souffle");
            // Refonte du 18 décembre (phase 4) : une ligne d'achat — ce que grandir donne à
            // gauche, le bouton accroché à droite ; la raison d'attendre, sous les infos.
            racine.AddToClassList("ligne-grandir");
            var infos = Elements.Conteneur("grandir-infos");
            racine.Add(infos);

            // Le nom et la taille du héros sont dans la fiche, juste au-dessus : la carte ne
            // porte que ce qu'il capte et de quoi grandir.
            cible = Elements.Texte("doux sm heros-cible", "", "heros-cible");
            infos.Add(cible);
            var milieu = Elements.Conteneur("rangee wrap");
            production = Elements.Texte("chiffre mana base", "", "heros-toucher");
            bonus = Elements.Texte("chiffre tu sm heros-bonus");
            milieu.Add(production);
            milieu.Add(bonus);
            infos.Add(milieu);
            global = Elements.Texte("chiffre tu sm heros-global", "", "heros-global");
            infos.Add(global);
            // Revue 2026-12-09 : ne jamais laisser croire que le héros produit lui-même.
            nature = Elements.Texte("doux xs heros-nature", E.GRANDIR_NE_PRODUIT_PAS, "heros-ne-produit-pas");
            infos.Add(nature);
            forme = Elements.Texte("tu sm heros-forme", E.GRANDIR_CHANGE_DE_FORME, "heros-forme");
            infos.Add(forme);

            grandir = new BoutonDAchat("bouton-compact bouton-souffle", E.GRANDIR, surCroissance);
            racine.Add(grandir.Racine);
            grandir.PoserLaRaisonDans(infos);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var niveauDuHeros = etat.Cycle.NiveauDuHeros;
            var prix = Economie.CoutDeCroissance(etat, niveauDuHeros);
            var pourcentage = (int)Decimal.JsRound((Economie.MultiplicateurDuHeros(etat) - 1) * 100);

            // Ce que grandir ajoute à un toucher : le niveau ET le multiplicateur global montent.
            var grandi = etat with { Cycle = etat.Cycle with { NiveauDuHeros = niveauDuHeros + 1 } };
            Elements.Poser(production, Format.Remplir(E.GRANDIR_TOUCHER,
                Format.Montant(Economie.ValeurDuToucher(etat)), Format.Montant(Economie.ValeurDuToucher(grandi))));
            Elements.Poser(cible, Format.Remplir(E.GRANDIR_VERS, niveauDuHeros, niveauDuHeros + 1));
            // Le niveau multiplie toute la production (`MultiplicateurDuHeros`) : ce qu'il ajoute
            // à la mare entière, par le même calcul que la barre. Rien tant que rien ne produit.
            var avant = Economie.ProductionTotaleParSeconde(etat);
            var apres = Economie.ProductionTotaleParSeconde(grandi);
            var produit = apres.Gt(avant);
            Elements.Montrer(global, produit);
            Elements.Montrer(nature, produit);
            if (produit) Elements.Poser(global, Format.Remplir(E.GRANDIR_TRIBUS, Format.Montant(avant), Format.Montant(apres)));
            // Le corps change au seuil de stade de la mare : dit seulement quand le prochain niveau le franchit.
            Elements.Montrer(forme, ChangeDeForme(niveauDuHeros));
            Elements.Montrer(bonus, pourcentage > 0);
            if (pourcentage > 0) Elements.Poser(bonus, Format.Remplir(E.BONUS_DU_HEROS, pourcentage));
            Elements.Poser(grandir.Cout, Format.Cout(prix));
            // Ticket #56 : payable, ou pourquoi pas (manque et attente, contenance).
            grandir.Expliquer(Disponibilites.EnMana(etat, prix));
        }
    }
}
