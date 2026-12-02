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
    /// On ne punit jamais l'absence, et on ne la fête pas non plus : la ligne dit ce qui a
    /// été crédité, puis s'en va. Sous elle, le séjour rapporté et la jauge des tranches
    /// d'absence (2026-11-27). Avec le dernier nœud d'Entretien, « Ce qui s'est passé pendant »
    /// (§7.3), « Ce qui a bougé » : ce que le peuple a fait seul (2026-12-01). Un toucher
    /// l'écarte ; rien ne le force.
    /// </summary>
    public sealed class Retour
    {
        readonly VisualElement racine;
        readonly Label ligne;
        readonly Label sejour;
        readonly VisualElement tranches;
        readonly VisualElement[] tranche;
        readonly VisualElement[] trancheRemplie;
        readonly Label[] tranchePart;
        readonly Label plafonne;
        readonly Label mana;
        readonly Label contenance;
        readonly Label plein;
        readonly Label descente;
        readonly Label succes;
        readonly Label expeditions;
        readonly Label exploits;
        readonly Label titreDesMouvements;
        readonly Label mouvements;

        public Retour(VisualElement racine, Action surFermeture)
        {
            this.racine = racine;
            // L'enveloppe porte le fond plein : tout ce qui n'est pas la scène doit être
            // opaque, la caméra ne dessinant que dans son rectangle.
            racine.AddToClassList("retour");
            var carte = Elements.Conteneur("retour-ligne");
            ligne = Elements.Texte("doux sm");
            carte.Add(ligne);
            // Le séjour rapporté, et la jauge de ses tranches : le joueur voit sans lire de
            // règle qu'une absence courte rapporte plus par heure (2026-11-27).
            sejour = Elements.Texte("sm retour-detail", "", "retour-sejour");
            carte.Add(sejour);
            tranches = Elements.Conteneur("retour-tranches", "retour-tranches");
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
            carte.Add(tranches);
            // Le détail : une ligne par chose qui a bougé, montrée seulement si elle a bougé.
            mana = Elements.Texte("chiffre mana base retour-detail", "", "retour-mana");
            contenance = Elements.Texte("sm retour-detail", "", "retour-contenance");
            plein = Elements.Texte("souffle-doux sm retour-detail", "", "retour-plein");
            descente = Elements.Texte("sm retour-detail", "", "retour-descente");
            succes = Elements.Texte("doux sm retour-detail", "", "retour-succes");
            // Un nombre variable de retours : une étiquette, une ligne par tribu rentrée.
            expeditions = Elements.Texte("doux sm retour-detail", "", "retour-expeditions");
            // Les reliques d'exploit tombées absent : une ligne chacune, comme à l'annonce.
            exploits = Elements.Texte("doux sm retour-detail", "", "retour-exploits");
            plafonne = Elements.Texte("doux xs retour-detail", "", "retour-plafonne");
            // « Ce qui s'est passé pendant » (2026-12-01) : ce que le peuple a fait seul, une
            // ligne par chose, sous un titre. Seulement avec le nœud.
            titreDesMouvements = Elements.Texte("gras sm retour-detail retour-bouge-titre", E.RETOUR_BOUGE, "retour-bouge-titre");
            mouvements = Elements.Texte("sm retour-detail", "", "retour-bouge");
            foreach (var detail in new VisualElement[] { sejour, tranches, mana, contenance, plein, descente, succes, expeditions, exploits, titreDesMouvements, mouvements, plafonne })
            {
                Elements.Montrer(detail, false);
                carte.Add(detail);
            }
            carte.Add(Elements.Texte("doux xs retour-detail", E.RETOUR_FERMER));
            carte.AddManipulator(new Clickable(() =>
            {
                surFermeture();
                Afficher(null);
            }));
            racine.Add(carte);
            Elements.Montrer(racine, false);
        }

        /// Null efface la ligne : l'absence était trop brève pour valoir d'être annoncée,
        /// ou le joueur l'a écartée.
        public void Afficher(AbsenceCreditee absence, RapportDeRetour rapport = null)
        {
            Elements.Montrer(racine, absence != null);
            // Les annonces vivent au même endroit : la carte ouverte, elles descendent (Mare.uss).
            racine.parent?.EnableInClassList("retour-ouvert", absence != null);
            Detailler(absence == null ? null : rapport);
            if (absence == null) return;
            Elements.Poser(ligne, Format.Remplir(
                E.RETOUR_ABSENCE,
                Format.NomDeLAssiseCapitale(IdlePond.Noyau.Donnees.Assises.Toutes[0].Id),
                Format.Duree(absence.SecondesCreditees)));
        }

        void Detailler(RapportDeRetour rapport)
        {
            var aDuSejour = rapport != null && rapport.SecondesDeSejour >= 1;
            Ligne(sejour, aDuSejour, () => Format.Remplir(E.RETOUR_SEJOUR, Format.Duree(rapport.SecondesDeSejour)));
            Elements.Montrer(tranches, aDuSejour);
            if (aDuSejour) Trancher(rapport.Tranches);
            Ligne(mana, rapport != null && rapport.ManaGagne.Gt(0),
                () => Format.Remplir(E.RETOUR_MANA, Format.Montant(rapport.ManaGagne)));
            Ligne(contenance, rapport != null && rapport.ContenanceGagnee.Gt(0),
                () => Format.Remplir(E.RETOUR_CONTENANCE, Format.Montant(rapport.ContenanceGagnee)));
            Ligne(plein, rapport != null && rapport.StockPlein, () => E.RETOUR_STOCK_PLEIN);
            Ligne(descente, rapport != null && (rapport.PeutCreuser || rapport.DescenteRouverte),
                () => rapport.PeutCreuser ? E.RETOUR_PEUT_CREUSER : E.RETOUR_DESCENTE_ROUVERTE);
            Ligne(succes, rapport != null && rapport.Succes.Count > 0,
                () => rapport.Succes.Count == 1 ? E.RETOUR_UN_SUCCES : Format.Remplir(E.RETOUR_SUCCES, rapport.Succes.Count));
            Ligne(expeditions, rapport != null && rapport.Expeditions.Count > 0,
                () => string.Join("\n", rapport.Expeditions.Select(r => Format.RetourDExpedition(r.Espece, r.Assise, r.Relique))));
            Ligne(exploits, rapport != null && rapport.Exploits.Count > 0,
                () => string.Join("\n", rapport.Exploits.Select(Format.ReliqueDExploit)));
            var lignes = Format.LignesDeLAbsence(rapport?.Mouvements);
            Elements.Montrer(titreDesMouvements, lignes.Count > 0);
            Ligne(mouvements, lignes.Count > 0, () => string.Join("\n", lignes));
            Ligne(plafonne, rapport != null && rapport.Plafonnee,
                () => Format.Remplir(E.RETOUR_PLAFONNE, Format.Duree(rapport.SecondesAbsentes), Format.Duree(rapport.SecondesCreditees)));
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
