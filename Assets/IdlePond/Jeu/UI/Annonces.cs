using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;
using UnityEngine.UIElements;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Les annonces de succès (`Annonces.tsx`).
    ///
    /// §8.2 : « Notification discrète et non bloquante — une ligne qui apparaît et
    /// s'efface. JAMAIS une fenêtre. » Rien ici ne prend le focus, rien n'attend un clic,
    /// rien n'interrompt : le conteneur ignore les touchers, et un joueur absent ne rate
    /// rien — le détail reste dans l'écran des succès.
    ///
    /// Chaque annonce a sa minuterie, posée une seule fois quand elle apparaît ; au bout de
    /// six secondes elle s'efface, puis la partie l'oublie. Seules les trois dernières se
    /// voient, mais toutes s'éteignent : une rafale de succès ne laisse pas de file d'attente
    /// qui s'afficherait plus tard comme du bruit.
    ///
    /// Ticket #25 (2026-12-07) : une seule ligne à la fois, en bas de la mare, hors du poisson.
    /// Les annonces narratives — un chapitre, un lieu atteint, les expéditions qui s'ouvrent,
    /// une partie reprise — passent d'abord, l'une après l'autre, chacune ses six secondes :
    /// leur minuterie ne part qu'à leur apparition. Les autres (les succès, les retours) gardent
    /// leur minuterie dès l'arrivée et s'éteignent même sans être vues : la Bibliothèque les garde.
    /// Après une descente, elles se retiennent un instant (`Retenir`) : le décor d'abord. Tiroir
    /// ouvert, elles attendent (`Suspendre`). L'annonce d'un chapitre se touche : elle ouvre
    /// son entrée dans la Bibliothèque.
    /// </summary>
    public sealed class Annonces
    {
        public const long DUREE_MS = 6000;
        const long DUREE_DE_L_EFFACEMENT_MS = 600;

        readonly VisualElement racine;
        readonly Action<string> surExpiration;
        readonly Action<string> surChapitre;
        bool retenues;
        bool suspendues;
        IVisualElementScheduledItem finDeLaRetenue;
        readonly Dictionary<string, Label> lignes = new Dictionary<string, Label>();
        readonly HashSet<string> minuteries = new HashSet<string>();
        string derniereAffichee = "";
        IReadOnlyList<string> source;

        /// `surChapitre` : l'identifiant du chapitre dont l'annonce a été touchée.
        public Annonces(VisualElement racine, Action<string> surExpiration, Action<string> surChapitre = null)
        {
            this.racine = racine;
            this.surExpiration = surExpiration;
            this.surChapitre = surChapitre;
            racine.AddToClassList("annonces");
            // Rien de ce qui est ici n'attrape un toucher : le bouton dessous reste le bouton.
            racine.pickingMode = PickingMode.Ignore;
        }

        /// `ids` est la liste vivante de la partie : on la garde pour la relire quand une
        /// annonce s'éteint et qu'une autre, jusque-là cachée derrière les trois dernières,
        /// peut enfin se voir.
        public void Afficher(IReadOnlyList<string> ids)
        {
            source = ids;
            foreach (var id in ids)
                if (!EstNarrative(id) && minuteries.Add(id)) Armer(id);

            var suivante = retenues || suspendues ? null : LaSuivante(ids, TexteDe);
            if (suivante != null && EstNarrative(suivante) && minuteries.Add(suivante)) Armer(suivante);
            var cle = suivante ?? "";
            if (cle == derniereAffichee) return;
            derniereAffichee = cle;

            racine.Clear();
            if (suivante == null) return;
            if (lignes.TryGetValue(suivante, out var existante))
            {
                racine.Add(existante);
                return;
            }
            var ligne = Elements.Texte("annonce base titre", TexteDe(suivante));
            if (suivante.StartsWith(Partie.ANNONCE_DE_LIEU)) ligne.AddToClassList("annonce-de-lieu");
            if (suivante.StartsWith(Partie.ANNONCE_DE_CHAPITRE) && surChapitre != null)
            {
                // La seule ligne qu'on touche : elle mène au chapitre. Le conteneur, lui, laisse
                // passer le toucher vers la mare.
                var chapitre = suivante.Substring(Partie.ANNONCE_DE_CHAPITRE.Length);
                ligne.AddToClassList("annonce-de-chapitre");
                ligne.pickingMode = PickingMode.Position;
                ligne.AddManipulator(new Clic(() => surChapitre(chapitre)));
            }
            lignes[suivante] = ligne;
            racine.Add(ligne);
            // Elle se lève au tour suivant : une classe posée avant le premier calcul de
            // style ne déclenche aucune transition, et la ligne surgirait au lieu de
            // s'élever.
            ligne.schedule.Execute(() => ligne.AddToClassList("annonce-visible")).StartingIn(30);
        }

        /// Après une descente : aucune annonce pendant `ms`, le temps que le décor paraisse.
        public void Retenir(long ms)
        {
            retenues = true;
            finDeLaRetenue?.Pause();
            finDeLaRetenue = racine.schedule.Execute(() =>
            {
                retenues = false;
                derniereAffichee = null;
                if (source != null) Afficher(source);
            }).StartingIn(ms);
            derniereAffichee = null;
            if (source != null) Afficher(source);
        }

        /// Tiroir ouvert : les annonces narratives attendent qu'il se referme pour paraître.
        public void Suspendre(bool oui)
        {
            if (suspendues == oui) return;
            suspendues = oui;
            derniereAffichee = null;
            if (source != null) Afficher(source);
        }

        /// Un chapitre, un lieu atteint, les expéditions qui s'ouvrent, une partie reprise :
        /// ce qui se raconte, et ne doit pas s'éteindre sans avoir été vu.
        public static bool EstNarrative(string id) =>
            id.StartsWith(Partie.ANNONCE_DE_CHAPITRE) || id.StartsWith(Partie.ANNONCE_DE_LIEU)
            || id == Partie.ANNONCE_DES_EXPEDITIONS || id == Partie.ANNONCE_DE_SECOURS || id == Partie.ANNONCE_D_IMPORT || id == Partie.ANNONCE_D_IMPORT_DE_FICHIER
            // Le refuge (2026-12-09) : sa proposition, sa réalisation, le premier retour (#77).
            || id.StartsWith(Partie.ANNONCE_DE_PROPOSITION) || id.StartsWith(Partie.ANNONCE_D_AMENAGEMENT)
            || id.StartsWith(Partie.ANNONCE_DE_SCENE)
            // Une relique qui sort d'une cavité ne doit pas s'éteindre sans avoir été vue.
            || id.StartsWith(Partie.ANNONCE_DE_FOUILLE)
            || id.StartsWith(Partie.ANNONCE_DE_PHASE) || id.StartsWith(Partie.ANNONCE_D_OUVRAGE)
            || id.StartsWith(Partie.ANNONCE_DE_RENCONTRE) || id.StartsWith(Partie.ANNONCE_D_ACCUEIL);

        /// <summary>
        /// L'annonce à montrer seule : la première narrative arrivée, sinon la dernière des autres
        /// (après le dédoublonnage par texte de `AMontrer`). Null s'il n'y en a aucune.
        /// </summary>
        public static string LaSuivante(IReadOnlyList<string> ids, Func<string, string> texteDe)
        {
            var distinctes = AMontrer(ids, texteDe, int.MaxValue);
            foreach (var id in distinctes)
                if (EstNarrative(id)) return id;
            return distinctes.Count > 0 ? distinctes[distinctes.Count - 1] : null;
        }

        /// #99 : « Ton chemin se refait seul : 3 creux, 1 tribu. »
        public static string TexteDuChemin(string comptes)
        {
            var morceaux = comptes.Split('|');
            int.TryParse(morceaux[0], out var creux);
            var tribus = 0;
            if (morceaux.Length > 1) int.TryParse(morceaux[1], out tribus);
            return Format.Remplir(Textes.Ecran.CHEMIN_REFAIT,
                creux == 1 ? Textes.Ecran.CHEMIN_UN_CREUX : Format.Remplir(Textes.Ecran.CHEMIN_CREUX, creux),
                tribus == 1 ? Textes.Ecran.CHEMIN_UNE_TRIBU : Format.Remplir(Textes.Ecran.CHEMIN_TRIBUS, tribus));
        }

        public static string TexteDe(string id)
        {
            if (id == Partie.ANNONCE_DES_EXPEDITIONS) return Textes.Ecran.EXPEDITIONS_OUVERTES;
            if (id == Partie.ANNONCE_DE_SECOURS) return Textes.Ecran.PARTIE_REPRISE_DU_SECOURS;
            if (id.StartsWith(Partie.ANNONCE_DE_CHAPITRE))
                return Format.Remplir(Textes.Ecran.CHAPITRE_OUVERT, Textes.DuChapitre(id.Substring(Partie.ANNONCE_DE_CHAPITRE.Length)).Titre);
            if (id == Partie.ANNONCE_D_IMPORT) return Textes.Ecran.PARTIE_REPRISE_DU_CODE;
            if (id == Partie.ANNONCE_D_IMPORT_DE_FICHIER) return Textes.Ecran.PARTIE_REPRISE_DU_FICHIER;
            if (id.StartsWith(Partie.ANNONCE_DE_LIEU)) return Textes.ArriveeDans(id.Substring(Partie.ANNONCE_DE_LIEU.Length));
            if (id.StartsWith(Partie.ANNONCE_DU_CHEMIN)) return TexteDuChemin(id.Substring(Partie.ANNONCE_DU_CHEMIN.Length));
            if (id.StartsWith(Partie.ANNONCE_D_EXPEDITION))
            {
                var morceaux = id.Substring(Partie.ANNONCE_D_EXPEDITION.Length).Split('|');
                var relique = morceaux.Length > 2 ? morceaux[2] : null;
                if (morceaux.Length < 6) return Format.RetourDExpedition(morceaux[0], morceaux.Length > 1 ? morceaux[1] : null, relique);
                // #65 : un septième morceau porte le rendement ; vide ou absent (annonce ancienne) : rien.
                int? rendement = morceaux.Length > 6 && int.TryParse(morceaux[6], System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : (int?)null;
                var savoir = morceaux.Length > 7 && int.TryParse(morceaux[7], out var s) ? s : 0;
                if (PhrasesDeLaBoucle.EstDeLaBoucle(relique, savoir))
                    return PhrasesDeLaBoucle.Retour(morceaux[0], morceaux[1], relique, savoir, Decimal.Parse(morceaux[3]));
                return Format.RetourDExpedition(morceaux[0], morceaux[1], relique,
                    Decimal.Parse(morceaux[3]), Decimal.Parse(morceaux[4]), morceaux[5] == "1", rendement);
            }
            if (id.StartsWith(Partie.ANNONCE_D_OBSERVATION))
            {
                var bete = Textes.TEXTES_DE_LA_FAUNE.FirstOrDefault(f => f.Id == id.Substring(Partie.ANNONCE_D_OBSERVATION.Length));
                if (bete.Texte != null) return Format.Remplir(Textes.Ecran.FAUNE_OBSERVEE, bete.Texte.Nom);
            }
            if (id.StartsWith(Partie.ANNONCE_D_EXPLOIT)) return Format.ReliqueDExploit(id.Substring(Partie.ANNONCE_D_EXPLOIT.Length));
            if (id.StartsWith(Partie.ANNONCE_DE_FOUILLE)) return PhrasesDeLaBoucle.FouilleFinie(id.Substring(Partie.ANNONCE_DE_FOUILLE.Length));
            if (id.StartsWith(Partie.ANNONCE_DE_DECOUVERTE)) return PhrasesDeLaBoucle.CaviteDecouverte(id.Substring(Partie.ANNONCE_DE_DECOUVERTE.Length));
            if (id.StartsWith(Partie.ANNONCE_DE_PEUPLE)) return PhrasesDeLaBoucle.PeupleAuComplet(id.Substring(Partie.ANNONCE_DE_PEUPLE.Length));
            if (id.StartsWith(Partie.ANNONCE_DE_RENCONTRE)) return TextesDesRepresentants.Rencontre(id.Substring(Partie.ANNONCE_DE_RENCONTRE.Length));
            if (id.StartsWith(Partie.ANNONCE_D_ACCUEIL)) return TextesDesRepresentants.Accueil(id.Substring(Partie.ANNONCE_D_ACCUEIL.Length));
            if (id.StartsWith(Partie.ANNONCE_DE_PHASE))
                return TextesDuRoyaume.Ouverture((IdlePond.Noyau.PhaseDeJeu)Enum.Parse(typeof(IdlePond.Noyau.PhaseDeJeu), id.Substring(Partie.ANNONCE_DE_PHASE.Length)));
            if (id.StartsWith(Partie.ANNONCE_D_OUVRAGE)) return PhrasesDuRoyaume.OuvrageDebout(id.Substring(Partie.ANNONCE_D_OUVRAGE.Length));
            // Un seul aménagement et une seule mise en scène dans cette tranche : leur texte.
            if (id.StartsWith(Partie.ANNONCE_DE_PROPOSITION)) return Textes.Ecran.REFUGE_PROPOSE;
            if (id.StartsWith(Partie.ANNONCE_D_AMENAGEMENT)) return Textes.Ecran.REFUGE_AMENAGE;
            if (id.StartsWith(Partie.ANNONCE_DE_SCENE)) return Textes.Ecran.PREMIER_RETOUR_A_LA_NOUE;
            // Une seule cavité dans cette tranche (#190, fiche N-4) : son texte.
            if (id.StartsWith(Partie.ANNONCE_DE_CAVITE)) return Textes.Ecran.PASSAGE_DES_LOCHES_OUVERT;
            return Textes.DuSucces(id).Rapport;
        }

        /// <summary>
        /// Les annonces à montrer, dans l'ordre : une seule ligne par texte — plusieurs succès
        /// partagent la même phrase (« Celui-là ne prendra plus personne. » pour chaque creux
        /// saturé), et deux lignes identiques empilées se lisent comme un bug —, puis les
        /// `visibles` dernières. Les doublons cachés gardent leur minuterie et s'éteignent
        /// avec les autres.
        /// </summary>
        public static IReadOnlyList<string> AMontrer(IReadOnlyList<string> ids, Func<string, string> texteDe, int visibles)
        {
            var vus = new HashSet<string>();
            var distinctes = new List<string>();
            foreach (var id in ids)
                if (vus.Add(texteDe(id))) distinctes.Add(id);
            return distinctes.Count > visibles ? distinctes.GetRange(distinctes.Count - visibles, visibles) : distinctes;
        }

        void Armer(string id)
        {
            racine.schedule.Execute(() =>
            {
                if (lignes.TryGetValue(id, out var ligne)) ligne.RemoveFromClassList("annonce-visible");
            }).StartingIn(DUREE_MS - DUREE_DE_L_EFFACEMENT_MS);

            racine.schedule.Execute(() =>
            {
                surExpiration(id);
                minuteries.Remove(id);
                if (lignes.TryGetValue(id, out var ligne)) ligne.RemoveFromHierarchy();
                lignes.Remove(id);
                // La liste a changé sous nos yeux : on la relit, pour qu'une annonce restée
                // cachée derrière les trois dernières prenne la place libérée.
                derniereAffichee = "";
                if (source != null) Afficher(source);
            }).StartingIn(DUREE_MS);
        }
    }
}
