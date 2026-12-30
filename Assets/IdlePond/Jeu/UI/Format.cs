using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Decimal = IdlePond.Noyau.Decimal;
using B = IdlePond.Noyau.Donnees.TextesDeLaBoucle.Ecran;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// IdlePond — mise en forme pour l'écran. Portage de `format.ts`, et PUR : pas de
    /// UnityEngine ici, pour que le balayage de la mise en forme se teste sans moteur.
    ///
    /// Règle d'UI absolue (§3) : l'interface n'affiche JAMAIS un nom générique de couche.
    /// Pas de « Zone 3 », pas de « Assise II » — et pas davantage « palier 4 », puisque
    /// `assise` et `palier` sont des termes de code et de GDD, pas d'écran.
    ///
    /// Ce qui s'affiche à la place : le nom propre du lieu, et une PROFONDEUR. Une mesure
    /// n'est pas un nom de couche.
    ///
    /// Toute mise en forme passe par la culture invariante : un joueur dont le téléphone
    /// est réglé en anglais ne doit pas lire « 1.5 » là où l'on écrit « 1,5 » — et
    /// surtout, jamais l'inverse selon la machine. Le séparateur décimal est celui du
    /// jeu, pas celui de la machine.
    /// </summary>
    public static class Format
    {
        /// <summary>
        /// Ce qu'une amélioration de lieu touche, et de combien par rang (2026-12-23, l'auteur :
        /// « +10 % de mana » n'avait pas de sens) : « tribus de la Noue +10 %/rang »,
        /// « creuser dans le Gour −8 %/rang ». Le lieu est toujours dit : le bonus ne vaut que là.
        /// </summary>
        public static string PorteeDuBonus(Bonus bonus)
        {
            var part = Math.Round(bonus.Part * 100).ToString("0", CultureInfo.InvariantCulture);
            var lieu = bonus.Assise != null ? NomDeLAssise(bonus.Assise) : null;
            string Dans(string geste) => lieu != null ? Remplir(E.PORTEE_GESTE_DANS, geste, lieu, part) : Remplir(E.PORTEE_GESTE_PARTOUT, geste, part);
            if (bonus.Genre == GenreDeBonus.Production)
                return lieu != null ? Remplir(E.PORTEE_TRIBUS_DU_LIEU, DeLieu(lieu), part) : Remplir(E.PORTEE_TRIBUS_PARTOUT, part);
            if (bonus.Genre == GenreDeBonus.ReductionDeCout)
                switch (bonus.Terme)
                {
                    case TermeDeFormule.CoutCreuser: return Dans(E.GESTE_CREUSER);
                    case TermeDeFormule.CoutDeblocage: return Dans(E.GESTE_ACCUEILLIR);
                    case TermeDeFormule.CoutNiveau: return Dans(E.GESTE_AMELIORER);
                    case TermeDeFormule.CoutCroissance: return Dans(E.GESTE_GRANDIR);
                }
            return Remplir(Textes.DuBonus(bonus.Id).Effet, part).Replace(", par rang", "");
        }

        /// « de » devant un nom de lieu : « de la Noue », « de l’Aven », mais « du Gour ».
        static string DeLieu(string lieu) => lieu.StartsWith("le ", StringComparison.Ordinal) ? "du " + lieu.Substring(3) : "de " + lieu;

        /// <summary>
        /// Ce que le prochain rang rapporte VRAIMENT, en tête de sa rangée (2026-12-23) : pour un
        /// bonus de production, le mana par seconde en plus et sa part du total (« +0,8 mana/s ·
        /// +3 % au total ») ; pour une réduction, le geste avant » après (« creuser : 1,2 M » 1,1 M »).
        /// Null quand rien ne change (fermé, au maximum, rien qui produise dans le lieu).
        /// </summary>
        public static string GainDuProchainRang(Reductions.Reduction r)
        {
            if (r == null || !r.Ouvert || r.AuMaximum || !(r.Apres.Lt(r.Avant) || r.Apres.Gt(r.Avant))) return null;
            var nom = r.Espece != null ? NomDeLEspece(r.Espece.Id) : null;
            switch (r.Bonus.Terme)
            {
                case TermeDeFormule.MultiplicateurDeLieu:
                {
                    var gain = r.Apres.Sub(r.Avant);
                    var part = gain.Div(r.Avant).ToNumber();
                    var ecrite = part < 0.001 ? E.MOINS_D_UN_DIXIEME : Pourcent(part);
                    return Remplir(E.GAIN_DE_PRODUCTION, Montant(gain), ecrite);
                }
                case TermeDeFormule.CoutCreuser: return Remplir(E.GAIN_CREUSER, Cout(r.Avant), Cout(r.Apres));
                case TermeDeFormule.CoutNiveau: return Remplir(E.GAIN_AMELIORER, nom, Cout(r.Avant), Cout(r.Apres));
                case TermeDeFormule.CoutDeblocage: return Remplir(E.GAIN_ACCUEILLIR, nom, Cout(r.Avant), Cout(r.Apres));
                case TermeDeFormule.CoutCroissance: return Remplir(E.GAIN_GRANDIR, Cout(r.Avant), Cout(r.Apres));
                default: return null;
            }
        }

        /// Refonte du 18 décembre : jusqu'à Q (10³⁰), pour qu'un gain du milieu de partie se lise
        /// « 22,2 Y » et non « 2,22e+25 » — une seule notation à l'écran tant que c'est possible.
        static readonly string[] SUFFIXES = { "", " k", " M", " G", " T", " P", " E", " Z", " Y", " R", " Q" };

        /// <summary>
        /// Les chiffres à la française (guide UI/UX V2, §5, ticket #55) : virgule décimale,
        /// « 1,25 M », « 0,3 mana/s ». Tout ce que l'écran écrit passe par elle ; ce qui se
        /// sauvegarde ou se relève garde l'invariant, ailleurs. Le reste de la culture est
        /// l'invariante : heures « 14:05:09 », exposants « e+6 ».
        /// </summary>
        public static readonly CultureInfo Chiffres = Francaise();

        static CultureInfo Francaise()
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.NumberFormat.NumberDecimalSeparator = ",";
            culture.NumberFormat.PercentDecimalSeparator = ",";
            return CultureInfo.ReadOnly(culture);
        }

        /// <summary>
        /// L'écriture des grands nombres, choisie dans les réglages. Posée par
        /// `RacineDeLInterface` quand le réglage change, puis tout l'écran est réécrit. Sous
        /// 1000, les trois notations écrivent le nombre tel quel.
        /// </summary>
        public static Notation Notation { get; set; } = Notation.Suffixes;

        /// Un montant de mana ou de Souffle, lisible d'un coup d'œil.
        public static string Montant(Decimal valeur)
        {
            var nombre = valeur.ToNumber();
            // Au-delà du double (10⁴⁰⁰), le nombre ne se lit plus que par sa mantisse et son exposant.
            if (double.IsNaN(nombre) || double.IsInfinity(nombre))
                return Notation == Notation.Ingenieur ? Ingenieur(valeur) : Exponentielle(valeur, 2);
            if (nombre < 1000)
            {
                if (EstEntier(nombre)) return nombre.ToString("0", Chiffres);
                return nombre < 10 ? nombre.ToString("F1", Chiffres) : Math.Floor(nombre).ToString("0", Chiffres);
            }
            if (Notation == Notation.Scientifique) return Exponentielle(valeur, 2);
            if (Notation == Notation.Ingenieur) return Ingenieur(valeur);

            var reste = nombre;
            var rang = 0;
            while (reste >= 1000 && rang < SUFFIXES.Length - 1)
            {
                reste /= 1000;
                rang += 1;
            }
            if (rang == SUFFIXES.Length - 1 && reste >= 999.95) return Exponentielle(valeur, 2);
            return reste.ToString(reste < 10 ? "F2" : "F1", Chiffres) + SUFFIXES[rang];
        }

        /// Le débit total avant et après un achat (`Apercus`, ticket #19) : « +0.3 → +0.4 / s ».
        public static string Debits(Apercus.Apercu apercu) =>
            Remplir(E.APERCU_DEBIT, Montant(apercu.DebitAvant), Montant(apercu.DebitApres));

        /// La production d'une espèce, avec la précision des petits gains (ticket #31) : 0.04
        /// ne doit pas s'écrire 0.0. Sous 1, jusqu'à trois décimales ; sous 10, deux ; au-delà,
        /// l'écriture habituelle.
        public static string Production(Decimal valeur)
        {
            var nombre = valeur.ToNumber();
            if (double.IsNaN(nombre) || double.IsInfinity(nombre) || nombre >= 10 || EstEntier(nombre)) return Montant(valeur);
            return nombre.ToString(nombre < 1 ? "0.###" : "0.##", Chiffres);
        }

        /// « Production : 0.3 mana/s ».
        public static string ProductionDeLEspece(Decimal valeur) => Remplir(E.PRODUCTION_DE_L_ESPECE, Production(valeur));

        /// Avant et après un achat, pour l'espèce seule : « 0.3 » 0.45 mana/s ».
        public static string ProductionsDeLApercu(Apercus.Apercu apercu) =>
            apercu.ProductionAvant.HasValue && apercu.ProductionApres.HasValue
                ? Remplir(E.APERCU_PRODUCTION, Production(apercu.ProductionAvant.Value), Production(apercu.ProductionApres.Value))
                : Debits(apercu);

        /// <summary>
        /// Un solde au dixième, arrondi vers le bas, tant qu'il est sous mille (ticket #18,
        /// 2026-12-07) : quand un toucher rapporte 0,1, le chiffre entier ne bougeait qu'un
        /// toucher sur dix. Dès mille, l'écriture habituelle (`Montant`).
        /// </summary>
        public static string MontantAuDixieme(Decimal valeur)
        {
            var nombre = valeur.ToNumber();
            if (double.IsNaN(nombre) || double.IsInfinity(nombre) || nombre >= 1000) return Montant(valeur);
            // Le petit epsilon : 41,3 s'écrit 41,299999… en double, et ne doit pas tomber à 41,2.
            return (Math.Floor(nombre * 10 + 1e-9) / 10).ToString("F1", Chiffres);
        }

        /// <summary>
        /// Un toucher qui vaut `valeur` rapporte-t-il une fraction de mana qui se voit au dixième ?
        /// Alors la barre garde la décimale (`MontantAuDixieme`).
        /// </summary>
        public static bool ToucherFractionnaire(Decimal valeur)
        {
            var nombre = valeur.ToNumber();
            if (double.IsNaN(nombre) || double.IsInfinity(nombre) || nombre >= 1000) return false;
            return Math.Abs(nombre - Math.Round(nombre)) >= 0.05;
        }

        /// <summary>
        /// Un coût, arrondi VERS LE HAUT.
        ///
        /// Un coût de 58,8 affiché « 58 » à côté d'une bourse de 58 donne un bouton grisé
        /// sans raison visible. Sur un montant produit l'arrondi par défaut est honnête ;
        /// sur un montant à payer, il ment.
        /// </summary>
        public static string Cout(Decimal valeur)
        {
            var nombre = valeur.ToNumber();
            if (!double.IsNaN(nombre) && !double.IsInfinity(nombre) && nombre < 1000)
                return nombre < 10 ? nombre.ToString("F1", Chiffres) : Math.Ceiling(nombre).ToString("0", Chiffres);
            return Montant(valeur);
        }

        /// Un entier, par tranches de trois chiffres séparées d'une espace fine insécable.
        public static string Entier(double valeur)
        {
            var chiffres = Math.Floor(Math.Abs(valeur)).ToString("0", Chiffres);
            var sortie = new StringBuilder();
            for (var i = 0; i < chiffres.Length; i++)
            {
                if (i > 0 && (chiffres.Length - i) % 3 == 0) sortie.Append(' ');
                sortie.Append(chiffres[i]);
            }
            return (valeur < 0 ? "−" : "") + sortie;
        }

        public static string Duree(double secondes)
        {
            if (double.IsNaN(secondes) || double.IsInfinity(secondes) || secondes < 0) return E.DUREE_INCONNUE;
            if (secondes < 90) return Decimal.JsRound(secondes).ToString("0", Chiffres) + " s";
            if (secondes < 5400) return Decimal.JsRound(secondes / 60).ToString("0", Chiffres) + " min";
            var heures = secondes / 3600;
            return heures < 24
                ? heures.ToString("F1", Chiffres) + " h"
                : Decimal.JsRound(heures / 24).ToString("0", Chiffres) + " j";
        }

        /// <summary>
        /// La profondeur d'un creux, en brasses. Une mesure, pas un nom de couche : le
        /// premier creux est à zéro brasse, on descend d'une brasse par creusement.
        /// </summary>
        /// Le compte des offrandes faites à la pierre (2026-12-02).
        public static string Offrandes(int n) => n == 1 ? E.OFFRANDES_UNE : Remplir(E.OFFRANDES_PLUSIEURS, n);

        public static string Profondeur(int palier) =>
            palier == 0 ? E.A_FLEUR_D_EAU : Remplir(palier > 1 ? E.BRASSES : E.BRASSE, palier);

        /// <summary>
        /// Où vit quelque chose : « à 3 brasses ». « À fleur d'eau » porte déjà sa
        /// préposition, il ne prend pas la seconde.
        /// </summary>
        public static string ALaProfondeur(int palier) =>
            palier == 0 ? E.A_FLEUR_D_EAU : Remplir(E.A_PROFONDEUR, Profondeur(palier));

        /// <summary>
        /// Jusqu'où un lieu est ouvert : « jusqu'à 4 brasses ». Tant que seul le premier
        /// creux l'est, le lieu est simplement « à fleur d'eau ».
        /// </summary>
        public static string JusquA(int palier) =>
            palier == 0 ? E.A_FLEUR_D_EAU : Remplir(E.JUSQU_A, Profondeur(palier));

        public static string NomDeLAssise(string assise) =>
            assise != null && Textes.NOM_DES_ASSISES.TryGetValue(assise, out var nom) ? nom : E.PLUS_BAS;

        /// Le même nom, en tête de phrase.
        public static string NomDeLAssiseCapitale(string assise)
        {
            var nom = NomDeLAssise(assise);
            return char.ToUpperInvariant(nom[0]) + nom.Substring(1);
        }

        /// Une phrase en tête : sa première lettre en capitale.
        public static string Capitale(string texte) =>
            string.IsNullOrEmpty(texte) ? texte : char.ToUpperInvariant(texte[0]) + texte.Substring(1);

        /// « de la Noue », « du Gour » : la forme contractée, écrite dans `Textes.DU_LIEU`.
        public static string DuLieu(string assise) =>
            assise != null && Textes.DU_LIEU.TryGetValue(assise, out var du) ? du : E.PLUS_BAS;

        /// Le retour d'une expédition, tel que l'annonce et la carte de retour le disent.
        /// `relique` vide ou null : rien n'a été rapporté.
        public static string RetourDExpedition(string espece, string assise, string relique)
        {
            var tribu = Capitale(NomDeLEspece(espece));
            var lieu = DuLieu(assise);
            if (string.IsNullOrEmpty(relique) || !Textes.NOM_DES_RELIQUES.TryGetValue(relique, out var trouvee))
                return Remplir(E.RETOUR_D_EXPEDITION, tribu, lieu);
            return Remplir(E.RETOUR_D_EXPEDITION_AVEC, tribu, lieu, trouvee.Nom);
        }

        /// <summary>
        /// Revue Expéditions : le retour avec ce qu'il a vraiment donné — le mana crédité, ce qui
        /// a débordé la contenance, et si la relique est une première découverte ou retrouvée.
        /// </summary>
        public static string RetourDExpedition(string espece, string assise, string relique, Decimal credite, Decimal expire, bool premiere,
            int? rendement = null)
        {
            var phrase = RetourDExpedition(espece, assise, relique);
            if (!string.IsNullOrEmpty(relique) && Textes.NOM_DES_RELIQUES.ContainsKey(relique))
                phrase += " " + (premiere ? E.RETOUR_RELIQUE_PREMIERE : E.RETOUR_RELIQUE_RETROUVEE);
            if (credite.Gt(0)) phrase += " " + Remplir(E.RETOUR_MANA_CREDITE, Montant(credite));
            // #65 : le rendement exact au retour ; un ancien voyage n'en a pas, rien n'est inventé.
            if (rendement.HasValue) phrase += " " + Remplir(E.RETOUR_RENDEMENT, rendement.Value.ToString(Chiffres));
            if (expire.Gt(0)) phrase += " " + Remplir(E.RETOUR_MANA_DEBORDE, Montant(expire));
            return phrase;
        }

        /// Ce que fait une relique, chiffré : « ×1.20 sur ce que capte le vairon ».
        public static string EffetDeRelique(Relique relique)
        {
            var facteur = Remplir(E.RELIQUE_MULTIPLICATEUR, relique.Multiplicateur.ToString("0.00", Chiffres));
            switch (relique.Portee)
            {
                case PorteeDeRelique.Tribu: return Remplir(E.RELIQUE_EFFET_TRIBU, facteur, NomDeLEspece(relique.Cible));
                case PorteeDeRelique.Lieu: return Remplir(E.RELIQUE_EFFET_LIEU, facteur, DuLieu(relique.Cible));
                default: return Remplir(E.RELIQUE_EFFET_TOUT, facteur);
            }
        }

        /// Le nom d'une relique, en tête de ligne.
        public static string NomDeLaRelique(string relique) =>
            Capitale(Textes.NOM_DES_RELIQUES.TryGetValue(relique, out var texte) ? texte.Nom : E.ESPECE_SANS_NOM);

        /// Une relique que l'exploit du lieu rend.
        public static string ReliqueDExploit(string relique) =>
            Remplir(E.RELIQUE_D_EXPLOIT, Capitale(Textes.NOM_DES_RELIQUES.TryGetValue(relique, out var trouvee) ? trouvee.Nom : E.ESPECE_SANS_NOM));

        public static string NomDeLEspece(string espece) =>
            espece != null && Textes.NOM_DES_ESPECES.TryGetValue(espece, out var nom) ? nom : E.ESPECE_SANS_NOM;

        /// <summary>
        /// Les lignes de « Ce qui a bougé » (2026-12-01), dans l'ordre où on les lit : la
        /// descente, les tribus ralliées, les crans par tribu, le héros, les bonus, l'arbre. Rien
        /// n'a bougé : une seule ligne qui le dit — avec le nœud, on sait aussi ce qui n'a pas bougé.
        /// </summary>
        public static IReadOnlyList<string> LignesDeLAbsence(MouvementsDeLAbsence m)
        {
            var lignes = new List<string>();
            if (m == null) return lignes;
            if (m.Vide)
            {
                lignes.Add(E.RETOUR_RIEN_D_AUTRE);
                return lignes;
            }
            if (m.CreuxOuverts > 0)
                lignes.Add(m.CreuxOuverts == 1 ? E.RETOUR_UN_CREUX : Remplir(E.RETOUR_CREUX, m.CreuxOuverts));
            if (m.TribusRalliees.Count > 0)
                lignes.Add(Remplir(E.RETOUR_RALLIES, Enumerer(m.TribusRalliees.Select(NomDeLEspece).ToList())));
            foreach (var (espece, crans) in m.Crans)
                lignes.Add(crans == 1 ? Remplir(E.RETOUR_UN_CRAN, Capitale(NomDeLEspece(espece)))
                                      : Remplir(E.RETOUR_CRANS, Capitale(NomDeLEspece(espece)), crans));
            if (m.CroissancesDuHeros > 0)
                lignes.Add(m.CroissancesDuHeros == 1 ? E.RETOUR_GRANDI_UNE_FOIS : Remplir(E.RETOUR_GRANDI, m.CroissancesDuHeros));
            foreach (var (bonus, rangs) in m.Bonus)
                lignes.Add(rangs == 1 ? Remplir(E.RETOUR_UN_RANG, Textes.DuBonus(bonus).Nom)
                                      : Remplir(E.RETOUR_RANGS, Textes.DuBonus(bonus).Nom, rangs));
            if (m.NoeudsAppris.Count > 0)
                lignes.Add(Remplir(E.RETOUR_APPRIS, Enumerer(m.NoeudsAppris.Select(n => Textes.DuNoeud(n).Nom).ToList())));
            return lignes;
        }

        /// Le numéro d'un acte, en chiffres romains (1 à 9 : les neuf actes du Codex).
        public static string Romain(int n)
        {
            var chiffres = new[] { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
            return n >= 1 && n < chiffres.Length ? chiffres[n] : n.ToString(CultureInfo.InvariantCulture);
        }

        /// « a », « a et b », « a, b et c ».
        public static string Enumerer(IReadOnlyList<string> noms)
        {
            if (noms.Count == 0) return "";
            if (noms.Count == 1) return noms[0];
            return string.Join(", ", noms.Take(noms.Count - 1)) + E.ET + noms[noms.Count - 1];
        }

        /// « grandi n fois », ou « alevin » tant que le héros n'a jamais grandi.
        public static string LibelleDuHeros(int niveau) =>
            niveau <= 1 ? E.ALEVIN : Remplir(E.GRANDI, niveau - 1);

        /// <summary>
        /// La part d'une espèce dans ce qui est capté, dite en pente, sans aucun chiffre — tant
        /// que le héros ne sait pas compter les siens (2026-11-14).
        /// </summary>
        public static string PenteDeLEspece(double part)
        {
            if (part >= 0.5) return E.PENTE_L_ESSENTIEL;
            if (part >= 0.2) return E.PENTE_BONNE_PART;
            if (part >= 0.05) return E.PENTE_UN_PEU;
            return part > 0 ? E.PENTE_PRESQUE_RIEN : E.PENTE_RIEN_ENCORE;
        }

        /// Des secondes courtes (le séjour d'un toucher) : deux décimales au plus, « 0.25 ».
        public static string Secondes(double secondes) => secondes.ToString("0.##", Chiffres);

        /// Les crans d'une carte d'espèce, avant son débit : « 1 cran · », « 12 crans · ».
        public static string CransDeLaCarte(int niveau) =>
            Remplir(niveau > 1 ? E.CRANS_ET_DEBIT : E.CRAN_ET_DEBIT, niveau.ToString(CultureInfo.InvariantCulture));

        /// La source d'un terme, mise en mots ici et pas dans le noyau.
        public static string SourceDuTerme(SourceDeTerme source)
        {
            var valeur = (int)Math.Round(source.Valeur, MidpointRounding.AwayFromZero);
            switch (source.Quoi)
            {
                case QuoiSource.Niveau:
                    return valeur == 0 ? E.PERSONNE_ENCORE : Remplir(valeur > 1 ? E.CRANS_TENUS : E.CRAN_TENU, valeur);
                case QuoiSource.Palier:
                    return Profondeur(valeur);
                case QuoiSource.DrapeauxPermanents:
                    return valeur == 0
                        ? E.AUCUNE_ESPECE_AU_COMPLET
                        : Remplir(valeur > 1 ? E.ESPECES_AU_COMPLET : E.ESPECE_AU_COMPLET, valeur);
                case QuoiSource.Profondeur:
                    return Profondeur(Math.Max(0, valeur - 1));
                case QuoiSource.Densite:
                    return source.Valeur <= 0 ? E.EAU_NEUTRE : Remplir(E.EAU_A_DENSITE, source.Valeur.ToString("F1", Chiffres));
                case QuoiSource.Heros:
                    return valeur <= 1 ? E.TOI_QUI_CAPTES_SEUL : Remplir(E.TOI_GRANDI, valeur - 1);
                case QuoiSource.AmeliorationDeRenaissance:
                    return valeur == 0 ? E.AUCUNE_AMELIORATION : Remplir(E.AMELIORE_FOIS, valeur);
                case QuoiSource.BonusDeLieu:
                    return valeur == 0 ? E.AUCUN_BONUS_DE_LIEU : Remplir(E.BONUS_DE_LIEU_RANGS, valeur);
                case QuoiSource.Reliques:
                    return valeur == 0 ? E.AUCUNE_RELIQUE_VISEE : valeur == 1 ? E.UNE_RELIQUE_VISEE : Remplir(E.RELIQUES_VISEES, valeur);
                case QuoiSource.Expedition:
                    return E.EN_VOYAGE_NE_CAPTE_RIEN;
                case QuoiSource.Echelle:
                    return E.RYTHME_DE_TOUTE_LA_MARE;
                case QuoiSource.ReliquesDeLaMare:
                    return valeur == 0 ? B.SOURCE_SANS_RELIQUE : valeur == 1 ? B.SOURCE_UNE_RELIQUE : Remplir(B.SOURCE_RELIQUES, valeur);
                case QuoiSource.Savoir:
                    return valeur == 0 ? B.SOURCE_SANS_SAVOIR : valeur == 1 ? B.SOURCE_UN_SAVOIR : Remplir(B.SOURCE_SAVOIRS, valeur);
                case QuoiSource.Fouille:
                    return B.SOURCE_FOUILLE;
                case QuoiSource.Stade:
                    return B.SOURCE_STADE;
                case QuoiSource.Royaume:
                    return Remplir(IdlePond.Noyau.Donnees.TextesDuRoyaume.Ecran.SOURCE_NIVEAU, Constantes.NIVEAU_DU_ROYAUME);
                case QuoiSource.Seuils:
                    return valeur == 1 ? IdlePond.Noyau.Donnees.TextesDuRoyaume.Ecran.SOURCE_UN_SEUIL
                        : Remplir(IdlePond.Noyau.Donnees.TextesDuRoyaume.Ecran.SOURCE_SEUILS, valeur);
                case QuoiSource.EauPrise:
                    return IdlePond.Noyau.Donnees.TextesDesRepresentants.Ecran.SOURCE_EAU_PRISE;
                case QuoiSource.Corail:
                    return valeur == 1 ? B.SOURCE_UN_CORAIL : Remplir(B.SOURCE_CORAIL, valeur);
                case QuoiSource.Reveil:
                    return IdlePond.Noyau.Donnees.TextesDesRepresentants.Ecran.SOURCE_REVEIL;
                default:
                    return E.PLUS_BAS;
            }
        }

        /// La part d'un rang de bonus, en pour cent, sans décimale inutile : 0,08 → « 8 », 0,5 → « 50 ».
        public static string Pourcent(double part) => (part * 100).ToString("0.#", Chiffres);

        /// <summary>
        /// Le nombre d'une ligne de captation : trois décimales sous dix, une au-dessus —
        /// les termes de la table sont des facteurs proches de 1, que « 1,0 » écraserait.
        /// </summary>
        public static string Terme(double valeur) => valeur < 10 ? valeur.ToString("F3", Chiffres) : valeur.ToString("F1", Chiffres);

        /// Remplit les trous `{0}`, `{1}` d'une phrase de `Textes.Ecran`.
        public static string Remplir(string phrase, params object[] valeurs) => string.Format(Chiffres, phrase, valeurs);

        /// <summary>
        /// « mana/s » ne se coupe pas au « / » en fin de ligne (recette du 2026-12-11 : « mana/ »
        /// puis « s » seul à la ligne). Un « word joiner » (U+2060, invisible) après le « / » :
        /// la balise `nobr` essayée d'abord n'a rien changé à l'écran. Le montant qui précède
        /// reste avec son unité : espaces insécables entre le nombre, son suffixe et « mana/s »
        /// (« 5,23 » puis « k mana/s » à la ligne, même recette).
        /// </summary>
        public static string UniteInsecable(string texte) =>
            texte == null ? null
                : UNITE_DE_DEBIT.Replace(texte, m => m.Groups[1].Value + "\u00A0" + (m.Groups[2].Success ? m.Groups[2].Value + "\u00A0" : "") + "mana/\u2060s");

        static readonly System.Text.RegularExpressions.Regex UNITE_DE_DEBIT =
            new System.Text.RegularExpressions.Regex(@"(\d) (?:([kMGTPE]) )?mana/s");

        /// Ticket #56 : la cause d'un achat qui attend, en une ligne ; null s'il est payable.
        public static string RaisonDeBlocage(Disponibilite d)
        {
            if (d == null || d.Payable) return null;
            var raison = RaisonSeule(d);
            return d.RenaitreOuvert && raison != null ? raison + E.RAISON_OU_RENAITRE : raison;
        }

        /// La renaissance seule, pour un bouton qui tait le manque (#71, Creuser) : null sinon.
        public static string RenaitreSeul(Disponibilite d) =>
            d != null && !d.Payable && d.RenaitreOuvert ? E.RAISON_RENAITRE_SEULE : null;

        static string RaisonSeule(Disponibilite d)
        {
            switch (d.Cause)
            {
                case CauseDeBlocage.ManqueDeMana:
                    return d.AttenteSecondes.HasValue
                        ? Remplir(E.RAISON_MANQUE_ATTENTE, Cout(d.Manque), Duree(Math.Max(1, d.AttenteSecondes.Value)))
                        : Remplir(E.RAISON_MANQUE_TRES_LONG, Cout(d.Manque));
                case CauseDeBlocage.ProductionNulle: return Remplir(E.RAISON_PRODUCTION_NULLE, Cout(d.Manque));
                case CauseDeBlocage.Contenance: return E.RAISON_CONTENANCE;
                case CauseDeBlocage.ManqueDeSouffle: return Remplir(E.RAISON_SOUFFLE, Cout(d.Manque));
                case CauseDeBlocage.Maximum: return E.RAISON_MAXIMUM;
                default: return d.Condition;
            }
        }

        /// Ticket #50 : l'état de la sauvegarde, sans annoncer un succès non confirmé. `heure` met
        /// un instant UTC à l'heure de l'appareil.
        public static string EtatDeSauvegarde(SuiviDeSauvegarde suivi, Func<DateTime, string> heure)
        {
            if (suivi == null || suivi.Courant == SuiviDeSauvegarde.Etat.Aucune) return E.SAUVEGARDE_AUCUNE;
            var tentative = suivi.DerniereTentative.HasValue ? heure(suivi.DerniereTentative.Value) : "";
            string texte;
            switch (suivi.Courant)
            {
                case SuiviDeSauvegarde.Etat.Enregistree:
                    return Remplir(E.SAUVEGARDE_ENREGISTREE, heure(suivi.DerniereConfirmee.Value));
                case SuiviDeSauvegarde.Etat.EnCoursDEnregistrement:
                case SuiviDeSauvegarde.Etat.Ecrite:
                    texte = Remplir(E.SAUVEGARDE_EN_COURS, tentative);
                    break;
                case SuiviDeSauvegarde.Etat.EchecDEcriture:
                    texte = Remplir(E.SAUVEGARDE_ECHEC_ECRITURE, tentative);
                    break;
                default:
                    texte = Remplir(E.SAUVEGARDE_ECHEC_NAVIGATEUR, tentative);
                    break;
            }
            return suivi.DerniereConfirmee.HasValue
                ? Remplir(E.SAUVEGARDE_DERNIERE_SURE, texte, heure(suivi.DerniereConfirmee.Value))
                : texte;
        }

        /// L'heure de l'appareil, à la seconde.
        public static string HeureLocale(DateTime utc) => utc.ToLocalTime().ToString("HH:mm:ss", Chiffres);

        /// Ticket #48 : « version 1.0 · 4a8efc3 · 2026-12-08 14:03 UTC », ou le build local.
        public static string Identite(IdentiteDuBuild identite)
        {
            if (identite == null || !identite.Connue) return Remplir(E.VERSION_LOCALE, identite?.version ?? "");
            var date = identite.date_utc ?? "";
            // 2026-12-08T14:03:27Z → 2026-12-08 14:03
            if (date.Length >= 16 && date[10] == 'T') date = date.Substring(0, 10) + " " + date.Substring(11, 5);
            var texte = Remplir(E.VERSION_DU_BUILD, identite.version, identite.CommitCourt, date);
            return identite.arbre_modifie ? Remplir(E.VERSION_NON_COMMITEE, texte) : texte;
        }

        static bool EstEntier(double x) => Math.Floor(x) == x;

        /// <summary>
        /// L'écriture ingénieur : l'exposant ramené au multiple de 3 inférieur, trois
        /// chiffres significatifs — `1.25e+6`, `12.5e+6`, `125e+6`. L'arrondi se fait sur la
        /// mantisse d'abord, pour que la retenue (9,996 → 10,0) change l'exposant avant le
        /// choix du multiple de 3.
        /// </summary>
        static string Ingenieur(Decimal valeur)
        {
            if (double.IsNaN(valeur.Mantisse) || double.IsNaN(valeur.Exposant)) return "NaN";
            var exposant = valeur.Exposant;
            var arrondie = Math.Round(Math.Abs(valeur.Mantisse), 2, MidpointRounding.AwayFromZero);
            if (arrondie >= 10) { arrondie /= 10; exposant += 1; }
            var decalage = (int)(((exposant % 3) + 3) % 3);
            var mantisse = arrondie * Math.Pow(10, decalage);
            exposant -= decalage;
            return (valeur.Mantisse < 0 ? "-" : "") + mantisse.ToString("F" + (2 - decalage), Chiffres)
                + "e" + (exposant >= 0 ? "+" : "-") + Math.Abs(exposant).ToString("0", Chiffres);
        }

        /// <summary>
        /// L'écriture exponentielle à `decimales` chiffres, `1.23e+400`, que `double` ne sait
        /// plus porter : la mantisse et l'exposant du `Decimal` sont lus tels quels.
        /// </summary>
        static string Exponentielle(Decimal valeur, int decimales)
        {
            if (double.IsNaN(valeur.Mantisse) || double.IsNaN(valeur.Exposant)) return "NaN";
            if (valeur.Mantisse == 0) return (0.0).ToString("F" + decimales, Chiffres) + "e+0";
            var mantisse = valeur.Mantisse;
            var exposant = valeur.Exposant;
            var arrondie = Math.Round(Math.Abs(mantisse), decimales, MidpointRounding.AwayFromZero);
            // 9,999 s'arrondit à 10,00 : la retenue passe dans l'exposant.
            if (arrondie >= 10) { arrondie /= 10; exposant += 1; }
            return (mantisse < 0 ? "-" : "") + arrondie.ToString("F" + decimales, Chiffres)
                + "e" + (exposant >= 0 ? "+" : "-") + Math.Abs(exposant).ToString("0", Chiffres);
        }
    }
}
