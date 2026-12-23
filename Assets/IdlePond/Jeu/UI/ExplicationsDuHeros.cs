using System.Collections.Generic;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using Decimal = IdlePond.Noyau.Decimal;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// D'où viennent les chiffres de la fiche (ticket #47) : le toucher et la capacité, terme à
    /// terme, avec la source de chacun ; puis le multiplicateur global du héros, la production
    /// effective de toute la mare et, si la capacité est pleine, ce qui se perd. Ce sont les lignes du noyau, sans nouveau calcul :
    /// `Economie.DetailDuToucher` pour le toucher, et pour la capacité les trois facteurs de
    /// `Economie.Contenance`. Le produit des lignes redonne la valeur affichée.
    ///
    /// C'est le savoir de « Compter les siens », comme la table de captation : sans ce nœud, la
    /// section ne se montre pas, et aucune formule ne se lit avant son heure.
    /// </summary>
    public static class LectureDesExplications
    {
        public sealed record Ligne(string Terme, string Valeur, string Source);

        /// Les trois facteurs de la capacité : la contenance gardée, l'acquis du séjour, le savoir.
        public sealed record FacteursDeContenance(Decimal Gardee, double Sejour, double Savoir);

        public static FacteursDeContenance Contenance(EtatJeu etat) => new FacteursDeContenance(
            etat.Permanent.ContenanceMana, 1 + etat.Cycle.AcquisDeSejour,
            Technique.FacteurDeTechnique(etat, TermeDeFormule.ContenanceDeDepart));

        /// Sur quoi la ligne agit et si elle survit à la renaissance : « toute la mare · permanent ».
        public static string Nature(NatureDeTerme nature)
        {
            var portee = nature.Portee switch
            {
                PorteeDeTerme.ToutLaMare => E.PORTEE_TOUTE_LA_MARE,
                PorteeDeTerme.LeToucher => E.PORTEE_LE_TOUCHER,
                _ => E.PORTEE_UNE_TRIBU_OU_UN_LIEU,
            };
            var duree = nature.Duree == DureeDeTerme.Permanent ? E.DUREE_PERMANENT : E.DUREE_CETTE_VIE;
            return Format.Remplir(E.NATURE_DE_LIGNE, portee, duree);
        }

        /// La source d'une ligne du noyau, suivie de sa nature : une seule colonne de texte.
        static string SourceEtNature(LigneDeCaptation l) =>
            Format.SourceDuTerme(l.Source) + " — " + Nature(Economie.NatureDeLaLigne(l));

        public static IReadOnlyList<Ligne> LignesDeLaContenance(EtatJeu etat)
        {
            var f = Contenance(etat);
            var lignes = new List<Ligne>
            {
                new Ligne(E.TERME_CONTENANCE_GARDEE, Format.Montant(f.Gardee),
                    E.SOURCE_RENAISSANCES + " — " + Nature(Economie.NatureDeLaContenanceGardee)),
                new Ligne(E.TERME_ACQUIS_DE_SEJOUR, Format.Terme(f.Sejour),
                    E.SOURCE_SEJOUR + " — " + Nature(Economie.NatureDeLAcquisDeSejour)),
            };
            // Un facteur neutre ne s'écrit pas : il n'explique rien.
            if (f.Savoir != 1)
                lignes.Add(new Ligne(Termes.Identifiant(TermeDeFormule.ContenanceDeDepart), Format.Terme(f.Savoir),
                    E.SOURCE_SAVOIR + " — " + Nature(Economie.NatureDuSavoir)));
            return lignes;
        }

        public static IReadOnlyList<Ligne> LignesDuToucher(EtatJeu etat)
        {
            var lignes = new List<Ligne>();
            foreach (var l in Economie.DetailDuToucher(etat))
                lignes.Add(new Ligne(Termes.Identifiant(l.Terme), Format.Terme(l.Valeur), SourceEtNature(l)));
            return lignes;
        }

        /// Le multiplicateur global du héros (`Economie.DetailDuHeros`) : il porte sur toute la
        /// production, il n'en est pas une.
        public static IReadOnlyList<Ligne> LignesDuHeros(EtatJeu etat)
        {
            var lignes = new List<Ligne>();
            foreach (var l in Economie.DetailDuHeros(etat))
                lignes.Add(new Ligne(Termes.Identifiant(l.Terme), Format.Terme(l.Valeur), SourceEtNature(l)));
            return lignes;
        }

        /// La section se montre-t-elle ? Le savoir de « Compter les siens ».
        public static bool Lisible(EtatJeu etat) => Economie.LitLesDebits(etat);
    }

    /// La section repliable de la fiche du héros (ticket #47). Repliée par défaut.
    public sealed class ExplicationsDuHeros
    {
        readonly VisualElement racine;
        readonly VisualElement corps;
        readonly VisualElement tableDuToucher;
        readonly VisualElement tableDeLaContenance;
        readonly VisualElement tableDuHeros;
        readonly Label totalDuToucher;
        readonly Label totalDeLaContenance;
        readonly Label totalDeLaCaptation;
        readonly Label saturee;
        bool ouverte;

        public ExplicationsDuHeros(VisualElement parent)
        {
            racine = Elements.Conteneur("carte explications", "explications");
            var tete = Elements.Conteneur("rangee entre lien explications-tete", "explications-tete");
            tete.Add(Elements.Texte("titre doux base", E.EXPLICATIONS_TITRE));
            tete.AddManipulator(new Clic(() =>
            {
                ouverte = !ouverte;
                Elements.Montrer(corps, ouverte);
            }));
            racine.Add(tete);
            corps = Elements.Conteneur("explications-corps", "explications-corps");
            corps.Add(Elements.Texte("tu sm", E.EXPLICATIONS_LEGENDE));
            corps.Add(Elements.Texte("doux sm", E.FICHE_PAR_TOUCHER));
            tableDuToucher = Elements.Conteneur("table");
            corps.Add(tableDuToucher);
            totalDuToucher = Elements.Texte("chiffre mana base explications-total");
            corps.Add(totalDuToucher);
            // Capacité éteinte (2026-12-21) : le bloc de la capacité reste construit, caché.
            var blocDeLaContenance = Elements.Conteneur("explications-contenance", "explications-contenance");
            blocDeLaContenance.Add(Elements.Texte("doux sm", E.FICHE_CONTENANCE));
            tableDeLaContenance = Elements.Conteneur("table");
            blocDeLaContenance.Add(tableDeLaContenance);
            totalDeLaContenance = Elements.Texte("chiffre mana base explications-total");
            blocDeLaContenance.Add(totalDeLaContenance);
            Elements.Montrer(blocDeLaContenance, Constantes.CONTENANCE_ACTIVE);
            corps.Add(blocDeLaContenance);
            corps.Add(Elements.Texte("doux sm", E.FICHE_CAPTATION));
            corps.Add(Elements.Texte("tu sm", E.EXPLICATIONS_HEROS_MULTIPLIE));
            tableDuHeros = Elements.Conteneur("table");
            corps.Add(tableDuHeros);
            totalDeLaCaptation = Elements.Texte("chiffre mana base explications-total", "", "explications-captation");
            corps.Add(totalDeLaCaptation);
            saturee = Elements.Texte("tu sm explications-saturee", E.EXPLICATIONS_SATUREE, "explications-saturee");
            corps.Add(saturee);
            racine.Add(corps);
            Elements.Montrer(corps, false);
            parent.Add(racine);
        }

        public void Rafraichir(EtatJeu etat)
        {
            var lisible = LectureDesExplications.Lisible(etat);
            Elements.Montrer(racine, lisible);
            if (!lisible || !ouverte) return;
            Remplir(tableDuToucher, LectureDesExplications.LignesDuToucher(etat));
            Elements.Poser(totalDuToucher, Format.Remplir(E.EXPLICATIONS_TOTAL, Format.Montant(Economie.ValeurDuToucher(etat))));
            if (Constantes.CONTENANCE_ACTIVE)
            {
                Remplir(tableDeLaContenance, LectureDesExplications.LignesDeLaContenance(etat));
                Elements.Poser(totalDeLaContenance, Format.Remplir(E.EXPLICATIONS_TOTAL, Format.Montant(Economie.Contenance(etat))));
            }
            Remplir(tableDuHeros, LectureDesExplications.LignesDuHeros(etat));
            Elements.Poser(totalDeLaCaptation, Format.Remplir(E.EXPLICATIONS_TOTAL_PAR_SECONDE,
                Format.Montant(Economie.ProductionTotaleParSeconde(etat))));
            Elements.Montrer(saturee, Economie.EstSature(etat));
        }

        static void Remplir(VisualElement table, IReadOnlyList<LectureDesExplications.Ligne> lignes)
        {
            while (table.childCount < lignes.Count)
            {
                var rangee = Elements.Conteneur("table-ligne");
                rangee.Add(Elements.Texte("chiffre tu sm table-terme"));
                rangee.Add(Elements.Texte("chiffre base table-valeur"));
                rangee.Add(Elements.Texte("tu sm table-source"));
                table.Add(rangee);
            }
            for (var i = 0; i < table.childCount; i++)
            {
                var rangee = table[i];
                var visible = i < lignes.Count;
                Elements.Montrer(rangee, visible);
                if (!visible) continue;
                Elements.Poser((Label)rangee[0], lignes[i].Terme);
                Elements.Poser((Label)rangee[1], lignes[i].Valeur);
                Elements.Poser((Label)rangee[2], lignes[i].Source);
            }
        }
    }
}
