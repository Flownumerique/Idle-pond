using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using B = IdlePond.Noyau.Donnees.TextesDeLaBoucle.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// IdlePond — ce que les écrans de la boucle des reliques disent (étape 2, 2026-12-27). PUR : pas de
    /// UnityEngine, tout se teste sans moteur. Les règles se demandent au noyau, rien n'est recalculé.
    /// </summary>
    public static class PhrasesDeLaBoucle
    {
        static string R(string phrase, params object[] valeurs) => Format.Remplir(phrase, valeurs);
        public static string Nombre(double valeur) => TextesDeLaBoucle.N(Math.Round(valeur, 2));

        /* ─── Une relique ────────────────────────────────────────────────────── */

        /// Ce que fait une relique tenue : sa règle, ou sa force avec son éveil.
        public static string EffetDeRelique(EtatJeu etat, string relique) =>
            TextesDeLaBoucle.RegleDeLaRelique(RegistreDesFouilles.DeLaRelique(relique)?.Regle ?? RegleDeRelique.Aucune)
            ?? R(B.RELIQUE_FORCE, Nombre(BoucleDesReliques.Force(etat, relique)));

        /// La vitrine : ce qu'elle fait, son éveil, si elle dort.
        public static IReadOnlyList<string> FicheDeRelique(EtatJeu etat, string relique)
        {
            var lignes = new List<string> { EffetDeRelique(etat, relique) };
            var eveil = BoucleDesReliques.Eveil(etat, relique);
            if (eveil > 0 && BoucleDesReliques.ForceDeBase(relique) > 1)
                lignes.Add(R(B.RELIQUE_EVEIL, eveil, Constantes.EVEILS_AU_PLUS + (BoucleDesReliques.Sait(etat, RegleDeSavoir.Fondre) ? Constantes.FONTES_AU_PLUS : 0)));
            if (BoucleDesReliques.Acquis(etat).DansLaGlace == relique) lignes.Add(B.RELIQUE_DORT);
            return lignes;
        }

        public static string DOuVientLaRelique(Relique relique) =>
            R(relique.Source == SourceDeRelique.Voyage ? B.RELIQUE_VIENT_D_UN_VOYAGE : B.RELIQUE_VIENT_D_UNE_CAVITE, Format.DuLieu(relique.Assise));

        /// Dans une phrase, sans capitale : « le galet chantant ».
        public static string Nommer(string relique) => Textes.NOM_DES_RELIQUES.TryGetValue(relique, out var t) ? t.Nom : Textes.Ecran.ESPECE_SANS_NOM;

        /* ─── Une cavité ─────────────────────────────────────────────────────── */

        /// `Geste` : le bouton de fouille ; null quand il n'y a rien à fouiller. `Refus` : pourquoi il attend.
        public sealed record Cavite(string Nom, string Etat, string Indice, string Garde, string Cout, string Temps, double Part,
            string Travaux, bool EnCours, string Geste, string Refus, bool TravauxOuverts);

        public static Cavite Lire(EtatJeu etat, CaviteAFouiller c, string tribu = null)
        {
            if (!Fouilles.Decouverte(etat, c)) return null;
            var enCours = Fouilles.EnCours(etat, c.Id);
            var tenue = BoucleDesReliques.Tient(etat, c.Relique);
            var recreuse = tenue && Fouilles.SeRecreuse(etat, c);
            var connue = Fouilles.Connue(etat, c);
            var ouverte = Fouilles.AFouiller(etat, c);
            var travail = Fouilles.Travail(etat, c);
            var seule = enCours != null ? enCours.Tribu != null : tribu != null;
            var reste = Fouilles.SecondesRestantes(etat, c, seule);
            var raison = Fouilles.Raison(etat, c, tribu);
            return new Cavite(
                TextesDeLaBoucle.CAVITES[c.Id].Nom,
                enCours != null ? B.CAVITE_EN_COURS : tenue && !recreuse ? B.CAVITE_VIDE : connue ? B.CAVITE_CONNUE : B.CAVITE_A_FOUILLER,
                connue ? null : TextesDeLaBoucle.CAVITES[c.Id].Indice,
                !ouverte ? null : recreuse ? R(B.CAVITE_DONNERA, Constantes.FRAGMENTS_EN_RECREUSANT)
                    : connue ? R(B.CAVITE_RENDRA, Nommer(c.Relique), EffetDeRelique(etat, c.Relique)) : B.CAVITE_CACHE,
                ouverte && !seule ? CeQueCouteLeLieu(etat, c.Lieu) : null,
                !ouverte ? null : double.IsInfinity(reste) ? B.CAVITE_SANS_TRAVAUX
                    : R(enCours != null ? B.CAVITE_RESTE : B.CAVITE_DURERA, Format.Duree(reste)),
                travail > 0 ? Math.Min(1, Fouilles.Avancee(etat, c) / travail) : 0,
                ouverte ? R(B.CAVITE_PRIX, Fouilles.Rangs(etat, c), Constantes.RANGS_DE_TRAVAUX) : null,
                enCours != null,
                !ouverte ? null : enCours != null ? B.CAVITE_ARRETER : recreuse ? B.CAVITE_RECREUSER : connue ? B.CAVITE_REPRENDRE : B.CAVITE_COMMENCER,
                enCours != null ? null : Pourquoi(raison),
                ouverte && Fouilles.Rangs(etat, c) < Constantes.RANGS_DE_TRAVAUX);
        }

        static string CeQueCouteLeLieu(EtatJeu etat, string lieu)
        {
            var part = Fouilles.PartDuLieu(etat, lieu) * 100;
            var moitie = BoucleDesReliques.Nourri(etat, EffetDeCorail.MoitieDeLEau);
            return R(moitie ? B.CAVITE_COUTE_LA_MOITIE : B.CAVITE_COUTE, Format.NomDeLAssise(lieu), Math.Round(moitie ? part / 2 : part, MidpointRounding.AwayFromZero));
        }

        public static string Pourquoi(Fouilles.Refus refus)
        {
            switch (refus)
            {
                case Fouilles.Refus.LieuVide: return B.CAVITE_LIEU_VIDE;
                case Fouilles.Refus.SansTravaux: return B.CAVITE_SANS_TRAVAUX;
                case Fouilles.Refus.LieuDejaFouille: return B.CAVITE_LIEU_DEJA_FOUILLE;
                case Fouilles.Refus.TribuEnVoyage: return B.CAVITE_TRIBU_EN_VOYAGE;
                case Fouilles.Refus.TropDeFouilles: return B.CAVITE_TROP_DE_FOUILLES;
                default: return null;
            }
        }

        /// Une fouille finie, telle que l'annonce et la carte de retour la disent. `id` : « cavite » ou « cavite|recreusee ».
        public static string FouilleFinie(string id)
        {
            var c = RegistreDesFouilles.ParId(id.Split('|')[0]);
            return id.Contains("|") ? R(B.CAVITE_RECREUSEE, Constantes.FRAGMENTS_EN_RECREUSANT) : R(B.CAVITE_TROUVEE, Nommer(c.Relique));
        }

        public static string CaviteDecouverte(string id) =>
            R(B.CAVITE_APERCUE, char.ToLowerInvariant(TextesDeLaBoucle.CAVITES[id].Nom[0]) + TextesDeLaBoucle.CAVITES[id].Nom.Substring(1));

        public static string PeupleAuComplet(string lieu) =>
            R(B.EXPLOIT_PAYE, Format.DuLieu(lieu), Constantes.SEUIL_DU_DRAPEAU_PERMANENT, Constantes.FRAGMENTS_D_UN_EXPLOIT);

        /* ─── Les murs d'une percée ──────────────────────────────────────────── */

        /// Pourquoi la roche ne cède pas, quand ce n'est ni le mana ni les tribus ; null si elle cède.
        public static string Mur(EtatJeu etat)
        {
            var cavites = BoucleDesReliques.CavitesManquantes(etat);
            if (cavites > 0)
                return R(cavites == 1 ? B.MUR_UNE_CAVITE : B.MUR_DES_CAVITES, Format.DuLieu(Assises.DuPalier(etat.Cycle.PaliersOuverts - 1).Id), cavites);
            switch (BoucleDesReliques.SavoirManquant(etat)?.OuvreVers)
            {
                case "fosse": return B.MUR_DU_FROID;
                case "faille": return B.MUR_DE_LA_CHALEUR;
                case "saumure": return B.MUR_DU_SEL;
                default: return null;
            }
        }

        /* ─── Un voyage ──────────────────────────────────────────────────────── */

        /// Un départ possible : ce que dit le bouton, ce que la tribu rapportera, et pourquoi elle attend.
        public sealed record Depart(Assise Lieu, ButDeVoyage But, bool Traverse, string Libelle, string Rapportera, string Refus);

        /// Les départs à montrer pour cette tribu, dans l'ordre des lieux.
        public static IReadOnlyList<Depart> Departs(EtatJeu etat, Espece espece)
        {
            var departs = new List<Depart>();
            foreach (var lieu in Expeditions.LieuxCompatibles(etat, espece))
            {
                departs.Add(Un(etat, espece, lieu, ButDeVoyage.Apprendre, false));
                if (Voyages.PeutTraverser(etat, lieu)) departs.Add(Un(etat, espece, lieu, ButDeVoyage.Apprendre, true));
                if (Voyages.PeutReprendre(etat, lieu)) departs.Add(Un(etat, espece, lieu, ButDeVoyage.Relique, false));
            }
            return departs;
        }

        static Depart Un(EtatJeu etat, Espece espece, Assise lieu, ButDeVoyage but, bool traverse)
        {
            var duree = Format.Duree(Voyages.Duree(etat, lieu, traverse));
            var relique = Voyages.ReliqueDuVoyage(etat, lieu, but);
            var libelle = but == ButDeVoyage.Relique ? R(B.VOYAGE_REPRENDRE, Nommer(relique), duree)
                : traverse ? R(B.VOYAGE_TRAVERSER, Format.NomDeLAssise(Voyages.AuDessus(lieu).Id), duree)
                : R(B.VOYAGE_APPRENDRE, Format.NomDeLAssise(lieu.Id), duree);
            var savoir = Voyages.SavoirDuVoyage(lieu, traverse);
            var rapportera = but == ButDeVoyage.Relique ? R(B.VOYAGE_RELIQUE, Nommer(relique), EffetDeRelique(etat, relique))
                : R(relique != null ? B.VOYAGE_SAVOIR_ET_RELIQUE : B.VOYAGE_SAVOIR, savoir);
            return new Depart(lieu, but, traverse, libelle, rapportera, Pourquoi(etat, Voyages.Raison(etat, espece, lieu, but, traverse)));
        }

        static string Pourquoi(EtatJeu etat, Voyages.Refus refus)
        {
            switch (refus)
            {
                case Voyages.Refus.DejaEnVoyage:
                    return R(B.VOYAGE_DEJA, Format.Capitale(Format.NomDeLEspece(Voyages.EnCours(etat)[0].Espece)));
                case Voyages.Refus.LieuFouille: return B.VOYAGE_LIEU_FOUILLE;
                case Voyages.Refus.MemeLieu: return B.VOYAGE_MEME_LIEU;
                default: return null;
            }
        }

        /// Ce retour vient d'un voyage de la boucle : il rapporte du savoir ou une relique de voyage.
        public static bool EstDeLaBoucle(string relique, int savoir) =>
            savoir > 0 || Reliques.ParId(relique)?.Source == SourceDeRelique.Voyage;

        /// « Vairon rentre de la Noue. Savoir rapporté : 1. »
        public static string Retour(string espece, string lieu, string relique, int savoir, Noyau.Decimal mana)
        {
            var phrase = R(B.VOYAGE_RETOUR, Format.Capitale(Format.NomDeLEspece(espece)), Format.DuLieu(lieu));
            if (savoir > 0) phrase += " " + R(B.VOYAGE_RETOUR_SAVOIR, savoir);
            if (!string.IsNullOrEmpty(relique)) phrase += " " + R(B.VOYAGE_RETOUR_RELIQUE, Nommer(relique));
            if (mana.Gt(0)) phrase += " " + R(Textes.Ecran.RETOUR_MANA_CREDITE, Format.Montant(mana));
            return phrase;
        }

        /* ─── Savoirs et corail : la même liste ──────────────────────────────── */

        /// `Etat` : appris ou nourri, sinon null. `Prix` et `Manque` : seulement pour le prochain.
        public sealed record Entree(string Id, string Nom, string Effet, string Etat, string Prix, string Manque, bool Payable);

        /// Ceux qu'on sait, et le prochain s'il se montre : la suite reste à découvrir.
        public static IReadOnlyList<Entree> Savoirs(EtatJeu etat)
        {
            var acquis = BoucleDesReliques.Acquis(etat);
            var liste = new List<Entree>();
            var suivant = Voyages.Suivant(etat);
            if (suivant != null && Voyages.SeMontre(etat, suivant))
            {
                var effet = TextesDeLaBoucle.EffetDuSavoir(suivant);
                if (suivant.OuvreVers != null) effet += " " + R(B.SAVOIR_OUVRE, Format.NomDeLAssise(suivant.OuvreVers));
                liste.Add(new Entree(suivant.Id, TextesDeLaBoucle.NomDuSavoir(suivant.Id), effet, null, R(B.SAVOIR_PRIX, suivant.Prix),
                    acquis.Savoir >= suivant.Prix ? null : R(B.SAVOIR_MANQUE, suivant.Prix - acquis.Savoir), Voyages.PeutApprendre(etat, suivant)));
            }
            foreach (var s in RegistreDesSavoirs.Tous.Where(s => acquis.Savoirs.Contains(s.Id)).Reverse())
                liste.Add(new Entree(s.Id, TextesDeLaBoucle.NomDuSavoir(s.Id), TextesDeLaBoucle.EffetDuSavoir(s), B.SAVOIR_SU, null, null, false));
            return liste;
        }

        /// Ce que la page des savoirs dit sous sa liste : où apprendre la suite, ou que tout est su.
        public static string SuiteDesSavoirs(EtatJeu etat)
        {
            var suivant = Voyages.Suivant(etat);
            if (suivant == null) return B.SAVOIRS_TOUS;
            return Voyages.SeMontre(etat, suivant) ? null : R(B.SAVOIR_PLUS_LOIN, Format.NomDeLAssise(suivant.Lieu));
        }

        public static IReadOnlyList<Entree> Corail(EtatJeu etat)
        {
            var acquis = BoucleDesReliques.Acquis(etat);
            var liste = new List<Entree>();
            var suivant = Oeuf.NoeudSuivant(etat);
            if (suivant != null)
                liste.Add(new Entree(suivant.Id, TextesDeLaBoucle.NomDuNoeudDeCorail(suivant.Id), TextesDeLaBoucle.EffetDuNoeudDeCorail(suivant), null,
                    R(B.CORAIL_PRIX, suivant.Prix), acquis.Fragments >= suivant.Prix ? null : R(B.CORAIL_MANQUE, suivant.Prix - acquis.Fragments), Oeuf.PeutNourrir(etat, suivant)));
            foreach (var n in RegistreDuCorail.Tous.Where(n => acquis.Corail.Contains(n.Id)).Reverse())
                liste.Add(new Entree(n.Id, TextesDeLaBoucle.NomDuNoeudDeCorail(n.Id), TextesDeLaBoucle.EffetDuNoeudDeCorail(n), B.CORAIL_NOURRI, null, null, false));
            return liste;
        }

        /// Les savoirs se montrent au premier retour de voyage, le corail à la première relique brisée.
        public static bool SavoirsVisibles(EtatJeu etat) => BoucleDesReliques.Active(etat)
            && (BoucleDesReliques.Acquis(etat).LieuxVisites.Count > 0 || BoucleDesReliques.Acquis(etat).Savoirs.Count > 0);

        public static bool CorailVisible(EtatJeu etat) => BoucleDesReliques.Active(etat)
            && (BoucleDesReliques.Acquis(etat).Fragments > 0 || BoucleDesReliques.Acquis(etat).Corail.Count > 0);

        /* ─── Garder ou briser ───────────────────────────────────────────────── */

        /// Les deux issues d'une relique, côte à côte.
        public static (string Gardee, string Brisee) Issues(EtatJeu etat, string relique)
        {
            var fragments = Oeuf.FragmentsDe(etat, relique);
            return (BoucleDesReliques.ForceDeBase(relique) > 1 ? R(B.OEUF_GARDEE, Nombre(Oeuf.ForceGardee(etat, relique))) : B.OEUF_GARDEE_REGLE,
                fragments == 1 ? B.OEUF_BRISEE_UN : R(B.OEUF_BRISEE, fragments));
        }

        /// Ce que le choix donnera de fragments, et ce qui reste libre.
        public static string BilanDuChoix(EtatJeu etat, ChoixDansLOeuf choix)
        {
            var retenu = Oeuf.Retenu(etat, choix);
            var phrases = new List<string>();
            var libres = Math.Min(Oeuf.ReliquesGardables(etat), etat.Cycle.Reliques.Count) - retenu.Gardees.Count;
            if (libres > 0) phrases.Add(R(B.OEUF_VIDE, libres));
            var fragments = Oeuf.Brisees(etat, choix).Sum(r => Oeuf.FragmentsDe(etat, r));
            if (fragments > 0) phrases.Add(R(B.OEUF_TOTAL, fragments));
            return string.Join(" ", phrases);
        }
    }
}
