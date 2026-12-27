using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Ce qui s'est passé pendant l'absence (`Retour.tsx`).
    ///
    /// On ne punit jamais l'absence, et on ne la fête pas non plus : la carte dit combien de
    /// temps et ce qui a été crédité, puis s'en va. Ce qui a eu lieu (la mare pleine, les
    /// succès, les expéditions, les reliques, « Ce qui a bougé » avec le dernier nœud
    /// d'Entretien) reste en vue. Le comment — le séjour rapporté, la jauge des tranches
    /// (2026-11-27), la contenance gagnée, le plafond — attend dans un détail qu'on déplie
    /// (ticket #24, 2026-12-07).
    ///
    /// Elle ne dit rien de ce que le solde permet : il change au premier achat, et le bouton
    /// Creuser le dit à l'instant. Un bouton Reprendre l'écarte ; ouvrir un tiroir aussi.
    /// </summary>
    public sealed class Retour
    {
        readonly VisualElement racine;
        readonly Action surFermeture;
        readonly Label ligne;
        readonly Label mana;
        readonly Label plein;
        readonly Label succes;
        readonly Label expeditions;
        readonly Label exploits;
        readonly Label fouilles;
        readonly Label titreDesMouvements;
        readonly Label mouvements;
        readonly VisualElement voirLeDetail;
        readonly Label libelleDuDetail;
        readonly VisualElement detail;
        readonly Label sejour;
        readonly VisualElement tranches;
        readonly VisualElement[] tranche;
        readonly VisualElement[] trancheRemplie;
        readonly Label[] tranchePart;
        readonly Label contenance;
        readonly Label plafonne;
        readonly VisualElement versLaBibliotheque;
        bool detailOuvert;

        /// `surBibliotheque` (revue #66, §5) : ouvre la Bibliothèque, où les succès et les
        /// reliques de l'absence sont rangés. Ouvrir un tiroir ferme la carte, comme toujours.
        public Retour(VisualElement racine, Action surFermeture, Action surBibliotheque = null)
        {
            this.racine = racine;
            this.surFermeture = surFermeture;
            // L'enveloppe porte le fond plein : tout ce qui n'est pas la scène doit être
            // opaque, la caméra ne dessinant que dans son rectangle.
            racine.AddToClassList("retour");
            var carte = Elements.Conteneur("retour-ligne");
            // Refonte, phase 5 : la durée et le gain sur l'abysse, comme la partie à l'accueil.
            var resume = Elements.Conteneur("retour-resume", "retour-resume");
            ligne = Elements.Texte("base retour-duree");
            resume.Add(ligne);
            // Le gain effectivement crédité, juste sous la durée, en police pixel.
            mana = Elements.Texte("chiffre mana pixel retour-gain", "", "retour-mana");
            resume.Add(mana);
            carte.Add(resume);

            // Ce qui a eu lieu : une ligne par chose, montrée seulement si elle a eu lieu.
            plein = Elements.Texte("souffle-doux sm retour-ligne-detail", "", "retour-plein");
            succes = Elements.Texte("doux sm retour-ligne-detail", "", "retour-succes");
            // Un nombre variable de retours : une étiquette, une ligne par tribu rentrée.
            expeditions = Elements.Texte("doux sm retour-ligne-detail", "", "retour-expeditions");
            // Les reliques d'exploit tombées absent : une ligne chacune, comme à l'annonce.
            exploits = Elements.Texte("doux sm retour-ligne-detail", "", "retour-exploits");
            fouilles = Elements.Texte("doux sm retour-ligne-detail", "", "retour-fouilles");
            // « Ce qui s'est passé pendant » (2026-12-01) : ce que le peuple a fait seul, une
            // ligne par chose, sous un titre. Seulement avec le nœud.
            titreDesMouvements = Elements.Texte("gras sm retour-ligne-detail retour-bouge-titre", E.RETOUR_BOUGE, "retour-bouge-titre");
            mouvements = Elements.Texte("sm retour-ligne-detail", "", "retour-bouge");
            // Le plafond se dit en avant (revue #66) : la durée créditée n'est pas celle de l'absence.
            plafonne = Elements.Texte("doux sm retour-ligne-detail", "", "retour-plafonne");
            foreach (var evenement in new VisualElement[] { mana, plafonne, plein, succes, expeditions, exploits, fouilles, titreDesMouvements, mouvements })
            {
                Elements.Montrer(evenement, false);
                if (evenement != mana) carte.Add(evenement);
            }

            // Un lien vers la Bibliothèque, seulement quand il y a de quoi y lire.
            versLaBibliotheque = Elements.Conteneur("lien retour-voir-detail", "retour-bibliotheque");
            versLaBibliotheque.Add(Elements.Texte("sm", E.RETOUR_VOIR_LA_BIBLIOTHEQUE));
            if (surBibliotheque != null) versLaBibliotheque.AddManipulator(new Clic(surBibliotheque));
            Elements.Montrer(versLaBibliotheque, false);
            if (surBibliotheque != null) carte.Add(versLaBibliotheque);

            // Le comment, replié : on le déplie d'un toucher, sans fermer la carte.
            // Un conteneur porte le toucher : les libellés n'en reçoivent jamais (`Elements.Texte`).
            voirLeDetail = Elements.Conteneur("lien retour-voir-detail", "retour-voir-detail");
            libelleDuDetail = Elements.Texte("sm", E.RETOUR_VOIR_DETAIL);
            voirLeDetail.Add(libelleDuDetail);
            voirLeDetail.AddManipulator(new Clic(() => Deplier(!detailOuvert)));
            carte.Add(voirLeDetail);
            detail = Elements.Conteneur("retour-replie", "retour-detail");
            // Le séjour rapporté, et la jauge de ses tranches : le joueur voit sans lire de
            // règle qu'une absence courte rapporte plus par heure (2026-11-27).
            sejour = Elements.Texte("sm retour-ligne-detail", "", "retour-sejour");
            tranches = Elements.Conteneur("retour-tranches retour-ligne-detail", "retour-tranches");
            var rangee = Elements.Conteneur("retour-tranches-rangee");
            var nombre = Constantes.PARTS_DU_SEJOUR_EN_ABSENCE.Count;
            tranche = new VisualElement[nombre];
            trancheRemplie = new VisualElement[nombre];
            tranchePart = new Label[nombre];
            for (var i = 0; i < nombre; i++)
            {
                tranche[i] = Elements.Conteneur("retour-tranche");
                var rail = Elements.Conteneur("jauge retour-tranche-rail");
                trancheRemplie[i] = Elements.Conteneur($"jauge-remplissage retour-tranche-{i + 1}");
                rail.Add(trancheRemplie[i]);
                tranche[i].Add(rail);
                tranchePart[i] = Elements.Texte("doux xs retour-tranche-part");
                tranche[i].Add(tranchePart[i]);
                rangee.Add(tranche[i]);
            }
            tranches.Add(rangee);
            tranches.Add(Elements.Texte("doux xs", E.RETOUR_TRANCHES));
            contenance = Elements.Texte("sm retour-ligne-detail", "", "retour-contenance");
            foreach (var partie in new VisualElement[] { sejour, tranches, contenance })
            {
                Elements.Montrer(partie, false);
                detail.Add(partie);
            }
            carte.Add(detail);

            var reprendre = Elements.Conteneur("bouton retour-reprendre", "retour-reprendre");
            reprendre.Add(Elements.Texte("base titre texte retour-reprendre-texte", E.RETOUR_REPRENDRE));
            reprendre.AddManipulator(new Clic(Fermer));
            carte.Add(reprendre);

            racine.Add(carte);
            Elements.Montrer(racine, false);
        }

        /// Écarte la carte et oublie le retour : le bouton Reprendre, ou un tiroir qui s'ouvre.
        /// Sans effet si elle n'est pas montrée.
        public void Fermer()
        {
            if (racine.style.display == DisplayStyle.None) return;
            surFermeture();
            Afficher(null);
        }

        /// Null efface la carte : l'absence était trop brève pour valoir d'être annoncée,
        /// ou le joueur l'a écartée.
        public void Afficher(AbsenceCreditee absence, RapportDeRetour rapport = null)
        {
            Elements.Montrer(racine, absence != null);
            // Les annonces vivent au même endroit : la carte ouverte, elles descendent (Mare.uss).
            racine.parent?.EnableInClassList("retour-ouvert", absence != null);
            Deplier(false);
            Detailler(absence == null ? null : rapport);
            if (absence == null) return;
            Elements.Poser(ligne, Format.Remplir(
                E.RETOUR_ABSENCE,
                Format.NomDeLAssiseCapitale(IdlePond.Noyau.Donnees.Assises.Toutes[0].Id),
                Format.Duree(absence.SecondesCreditees)));
        }

        void Deplier(bool ouvert)
        {
            detailOuvert = ouvert;
            Elements.Montrer(detail, ouvert);
            Elements.Poser(libelleDuDetail, ouvert ? E.RETOUR_MASQUER_DETAIL : E.RETOUR_VOIR_DETAIL);
        }

        void Detailler(RapportDeRetour rapport)
        {
            Ligne(mana, rapport != null && rapport.ManaGagne.Gt(0),
                () => Format.Remplir(E.RETOUR_MANA, Format.Montant(rapport.ManaGagne)));
            // Capacité éteinte (2026-12-21) : ni mare pleine, ni séjour, ni capacité gagnée.
            var capacite = Constantes.CONTENANCE_ACTIVE;
            Ligne(plein, capacite && rapport != null && rapport.StockPlein, () => E.RETOUR_STOCK_PLEIN);
            Ligne(succes, rapport != null && rapport.Succes.Count > 0,
                () => rapport.Succes.Count == 1 ? E.RETOUR_UN_SUCCES : Format.Remplir(E.RETOUR_SUCCES, rapport.Succes.Count));
            Ligne(expeditions, rapport != null && rapport.Expeditions.Count > 0,
                () => string.Join("\n", rapport.Expeditions.Select(r => PhrasesDeLaBoucle.EstDeLaBoucle(r.Relique, r.Savoir)
                    ? PhrasesDeLaBoucle.Retour(r.Espece, r.Assise, r.Relique, r.Savoir, r.Credite)
                    : Format.RetourDExpedition(r.Espece, r.Assise, r.Relique, r.Credite, r.Expire, r.PremiereDecouverte, r.RendementPourcent))));
            Ligne(exploits, rapport != null && rapport.Exploits.Count > 0,
                () => string.Join("\n", rapport.Exploits.Select(Format.ReliqueDExploit)));
            Ligne(fouilles, rapport != null && rapport.Fouillees.Count > 0,
                () => string.Join("\n", rapport.Fouillees.Select(PhrasesDeLaBoucle.FouilleFinie)));
            var lignes = Format.LignesDeLAbsence(rapport?.Mouvements);
            Elements.Montrer(titreDesMouvements, lignes.Count > 0);
            Ligne(mouvements, lignes.Count > 0, () => string.Join("\n", lignes));

            var aDuSejour = capacite && rapport != null && rapport.SecondesDeSejour >= 1;
            Ligne(sejour, aDuSejour, () => Format.Remplir(E.RETOUR_SEJOUR, Format.Duree(rapport.SecondesDeSejour)));
            Elements.Montrer(tranches, aDuSejour);
            if (aDuSejour) Trancher(rapport.Tranches);
            var aDeLaContenance = capacite && rapport != null && rapport.ContenanceGagnee.Gt(0);
            Ligne(contenance, aDeLaContenance,
                () => Format.Remplir(E.RETOUR_CONTENANCE, Format.Montant(rapport.ContenanceGagnee)));
            var plafonnee = rapport != null && rapport.Plafonnee;
            Ligne(plafonne, plafonnee,
                () => Format.Remplir(E.RETOUR_PLAFONNE, Format.Duree(rapport.SecondesAbsentes), Format.Duree(rapport.SecondesCreditees)));
            // Rien à déplier : pas de lien.
            Elements.Montrer(voirLeDetail, aDuSejour || aDeLaContenance);
            var aLire = rapport != null && (rapport.Succes.Count > 0 || rapport.Exploits.Count > 0
                || rapport.Expeditions.Any(x => !string.IsNullOrEmpty(x.Relique)));
            Elements.Montrer(versLaBibliotheque, aLire);
        }

        /// Une tranche par part, large comme sa durée ; celles au-delà du plafond se cachent.
        void Trancher(IReadOnlyList<TrancheDAbsence> parts)
        {
            for (var i = 0; i < tranche.Length; i++)
            {
                var montree = i < parts.Count;
                Elements.Montrer(tranche[i], montree);
                if (!montree) continue;
                tranche[i].style.flexGrow = (float)(parts[i].Fin - parts[i].Debut);
                Elements.RegleLaLargeur(trancheRemplie[i], parts[i].Remplie);
                Elements.Poser(tranchePart[i], Format.Remplir(E.RETOUR_PART, Math.Round(1 / parts[i].Part)));
            }
        }

        static void Ligne(Label etiquette, bool visible, Func<string> texte)
        {
            Elements.Montrer(etiquette, visible);
            if (visible) Elements.Poser(etiquette, texte());
        }
    }
}
