using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using UnityEngine.UIElements;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Le tiroir « Débloquer », que le dock nomme Explorer (navigation validée le 2026-12-08).
    /// Arbitrage du 2026-12-09 (ticket #32) : il ne garde que les destinations — la carte des
    /// profondeurs (posée en tête par la racine), chaque lieu atteint avec sa maîtrise (ses
    /// creux ouverts dans cette vie) et ce qu'elle ouvre, le lieu suivant, fermé, avec ce qu'il
    /// faut pour l'atteindre, et au-delà de ce qui est livré, « ??? ». Les achats ont quitté
    /// ce tiroir : les bonus d'un lieu vivent dans Mare → Améliorations, les techniques chez
    /// le héros.
    ///
    /// L'écran ne dit jamais « palier », « assise » ni « zone » (Codex §5) : il dit le nom du
    /// lieu, la maîtrise, des creux. Aucune règle ici (§5.3) : ce qui est ouvert vient
    /// d'`Economie`. Les cartes sont créées une fois puis mises à jour.
    /// </summary>
    public sealed class Debloquer
    {
        sealed class Jalon
        {
            public Bonus Bonus;
            public VisualElement Racine;
            public Icone Atteint;
            public Icone Ferme;
        }

        sealed class CarteDeLieu
        {
            public Assise Lieu;
            public VisualElement Racine;
            public Icone Ouvert;
            public Icone Ferme;
            public Label SousTitre;
            public Label Etat;
            public VisualElement Maitrise;
            public Label Compte;
            public VisualElement Remplissage;
            public readonly List<Jalon> Jalons = new List<Jalon>();
            /// #41 : ses tribus accueillies, et les liens Visiter / Ses améliorations / Au Carnet.
            public Label Tribus;
            /// #41 : sa magie, et la marque que le héros en garde (si elle est acquise).
            public Label Magie;
            public Label Marque;
            public VisualElement Liens;
            public VisualElement Details;
            public ApercuDuLieu Apercu;
            public Label Repli;
        }

        /// <summary>
        /// #41 (revue Exploration, « fiche lieu ») : depuis la carte d'un lieu atteint, y aller
        /// (la caméra), ouvrir ses améliorations, ou ses tribus au Carnet. Posés par la racine ;
        /// sans eux, pas de lien. Consulter ne dépense rien.
        /// </summary>
        public Action<string> SurVisiter { get; set; }
        public Action<string> SurAmeliorations { get; set; }
        public Action<string> SurCarnet { get; set; }
        /// #41 : la miniature du lieu. Les sprites des tribus et du héros (le catalogue de la
        /// scène), la bande que montre la caméra, et le toucher d'un creux (sa bande, la hauteur
        /// d'un creux à l'écran).
        public Func<string, UnityEngine.Sprite> SpriteDeLEspece { get; set; }
        public Func<int, UnityEngine.Sprite> SpriteDuHeros { get; set; }
        public Func<int?> BandeObservee { get; set; }
        public Func<int?> BandeDuHeros { get; set; }
        public Action<int, float> SurCreux { get; set; }
        /// La miniature est repliée (au volet intermédiaire), le temps de la session.
        public bool ApercuReplie => choixDApercu ?? formatTelephone;
        bool? choixDApercu;
        bool formatTelephone;

        readonly List<CarteDeLieu> cartes = new List<CarteDeLieu>();
        readonly Label lieuxAtteints;
        readonly VisualElement aVenir;
        /// Le refuge (2026-12-09, #74) : sa fiche vit dans la carte de la Noue, son lieu.
        readonly FicheDuRefuge refuge;
        /// La fiche du refuge, pour y mener le défilement quand on touche l'arche (#74).
        public VisualElement RacineDuRefuge => refuge?.Racine;
        /// Le monde continu (2026-12-16, #190) : les fiches des cavités, chacune dans la carte de
        /// son lieu, avant le refuge. L'ouverture s'achète ici, jamais au toucher du décor.
        readonly List<FicheDeCavite> cavites = new List<FicheDeCavite>();
        public IReadOnlyList<FicheDeCavite> FichesDeCavites => cavites;

        /// La boucle des reliques (2026-12-27) : trois cavités à fouiller par lieu ; elles remplacent la fiche payée.
        readonly List<FicheDeFouille> fouilles = new List<FicheDeFouille>();

        static IEnumerable<Assise> LieuxLivres() => Assises.Toutes.Where(a => a.IndexPremierPalier < Assises.PALIERS_LIVRES);

        /// `surAmenager` : l'identifiant de l'aménagement que le joueur réalise (2026-12-09) ;
        /// `surOuvrir` : celui de la cavité qu'il ouvre (2026-12-16, #190).
        public Debloquer(VisualElement racine, Action<string> surAmenager = null, Action<string> surOuvrir = null, GestesDeFouille gestes = null)
        {
            racine.AddToClassList("panneau");

            var lieux = Elements.Conteneur("debloquer-vue", "debloquer-lieux");
            lieuxAtteints = Elements.Texte("doux sm debloquer-explique");
            lieux.Add(lieuxAtteints);
            foreach (var lieu in LieuxLivres())
            {
                var carte = CreerCarteDeLieu(lieu);
                PoserLesLiens(carte);
                lieux.Add(carte.Racine);
                cartes.Add(carte);
                foreach (var cavite in RegistreDesCavites.DuLieu(lieu.Id))
                {
                    var fiche = new FicheDeCavite(cavite.Id, surOuvrir);
                    carte.Racine.Add(fiche.Racine);
                    cavites.Add(fiche);
                }
                foreach (var cavite in RegistreDesFouilles.DuLieu(lieu.Id))
                {
                    var fiche = new FicheDeFouille(cavite, gestes);
                    carte.Racine.Add(fiche.Racine);
                    fouilles.Add(fiche);
                }
                if (refuge == null && lieu.Id == Amenagements.ParId(Amenagements.REFUGE)?.Lieu)
                {
                    refuge = new FicheDuRefuge(surAmenager);
                    carte.Racine.Add(refuge.Racine);
                }
                // Les passages achetables précèdent le détail de maîtrise et les liens.
                carte.Racine.Add(carte.Details);
                carte.Racine.Add(carte.Liens);
            }
            AppliquerLeRepli();
            aVenir = Elements.Conteneur("lieu-a-venir");
            aVenir.Add(new Icone(Icones.CADENAS));
            aVenir.Add(Elements.Texte("doux base", E.INCONNU));
            lieux.Add(aVenir);
            racine.Add(lieux);
        }

        /* ─── La construction ─────────────────────────────────────────────────────── */

        CarteDeLieu CreerCarteDeLieu(Assise lieu)
        {
            var carte = new CarteDeLieu { Lieu = lieu };
            carte.Racine = Elements.Conteneur("carte-de-lieu explorer-lieu", "lieu-" + lieu.Id);

            var tete = Elements.Conteneur("carte-de-lieu-tete");
            carte.Ouvert = new Icone(Icones.ESPECES);
            carte.Ferme = new Icone(Icones.CADENAS);
            tete.Add(carte.Ouvert);
            tete.Add(carte.Ferme);
            var noms = Elements.Conteneur("entete-de-lieu-noms");
            noms.Add(Elements.Texte("titre base explorer-lieu-nom", Format.NomDeLAssiseCapitale(lieu.Id)));
            carte.SousTitre = Elements.Texte("doux xs");
            noms.Add(carte.SousTitre);
            tete.Add(noms);
            carte.Etat = Elements.Texte("sm carte-de-lieu-etat");
            tete.Add(carte.Etat);
            carte.Racine.Add(tete);

            carte.Maitrise = Elements.Conteneur("carte-de-lieu-maitrise");
            var ligne = Elements.Conteneur("rangee entre");
            ligne.Add(Elements.Texte("doux sm", E.MAITRISE));
            carte.Compte = Elements.Texte("chiffre doux sm");
            ligne.Add(carte.Compte);
            carte.Maitrise.Add(ligne);
            var rail = Elements.Conteneur("rail-de-seuil");
            carte.Remplissage = Elements.Conteneur("rail-de-seuil-remplissage");
            rail.Add(carte.Remplissage);
            carte.Maitrise.Add(rail);

            // #41 (arbitrage du 2026-12-16) : la miniature du lieu, sous la maîtrise, avant ce
            // qu'elle ouvre. Repliable ; le volet décide de sa hauteur (`Mare.uss`).
            carte.Apercu = new ApercuDuLieu(lieu.Id, id => SpriteDeLEspece?.Invoke(id), stade => SpriteDuHeros?.Invoke(stade))
            {
                SurCreux = (bande, hauteur) => SurCreux?.Invoke(bande, hauteur),
            };
            carte.Maitrise.Add(carte.Apercu.Racine);
            // Comme les liens de la fiche : un conteneur qui porte le toucher, son texte dedans.
            var repli = Elements.Conteneur("lien apercu-du-lieu-repli", "apercu-repli-" + lieu.Id);
            carte.Repli = Elements.Texte("xs", E.LIEU_REPLIER_LA_CARTE);
            repli.Add(carte.Repli);
            repli.AddManipulator(new Clic(() => Replier(!ApercuReplie)));
            carte.Maitrise.Add(repli);

            carte.Details = Elements.Conteneur("explorer-lieu-details");
            // Ce que la maîtrise ouvre, dans l'ordre où elle l'ouvre. Un bonus de cavité (#190) ne
            // s'ouvre pas à une maîtrise : sa cavité le dit, pas ces jalons.
            foreach (var bonus in RegistreDesBonus.DuLieu(lieu.Id).Where(b => b.Cavite == null).OrderBy(b => b.MaitriseRequise))
            {
                var jalon = new Jalon { Bonus = bonus };
                jalon.Racine = Elements.Conteneur("carte-de-lieu-jalon");
                jalon.Atteint = new Icone(Icones.ETINCELLE);
                jalon.Ferme = new Icone(Icones.CADENAS);
                jalon.Racine.Add(jalon.Atteint);
                jalon.Racine.Add(jalon.Ferme);
                jalon.Racine.Add(Elements.Texte("chiffre sm carte-de-lieu-jalon-niveau",
                    Format.Remplir(E.MAITRISE_SUR, bonus.MaitriseRequise, lieu.NombreDePaliers)));
                jalon.Racine.Add(Elements.Texte("sm", Textes.DuBonus(bonus.Id).Nom));
                carte.Details.Add(jalon.Racine);
                carte.Jalons.Add(jalon);
            }
            carte.Racine.Add(carte.Maitrise);

            carte.Tribus = Elements.Texte("doux sm carte-de-lieu-tribus", "", "lieu-tribus-" + lieu.Id);
            carte.Details.Add(carte.Tribus);
            carte.Magie = Elements.Texte("souffle-doux sm", "", "lieu-magie-" + lieu.Id);
            carte.Details.Add(carte.Magie);
            carte.Marque = Elements.Texte("doux sm", "", "lieu-marque-" + lieu.Id);
            carte.Details.Add(carte.Marque);
            carte.Liens = Elements.Conteneur("rangee-espece-liens carte-de-lieu-liens");
            return carte;
        }

        /// Replier ou montrer la miniature de chaque lieu (une seule préférence, pour la session).
        public void Replier(bool replie)
        {
            choixDApercu = replie;
            AppliquerLeRepli();
        }

        /// Le téléphone démarre replié ; un choix explicite prime ensuite dans toute la séance.
        public void AdapterLeFormat(FormatDAffichage format)
        {
            formatTelephone = format == FormatDAffichage.Telephone;
            AppliquerLeRepli();
        }

        void AppliquerLeRepli()
        {
            foreach (var carte in cartes)
            {
                carte.Apercu.Replier(ApercuReplie);
                Elements.Poser(carte.Repli, ApercuReplie ? E.LIEU_VOIR_LA_CARTE : E.LIEU_REPLIER_LA_CARTE);
            }
        }

        void PoserLesLiens(CarteDeLieu carte)
        {
            var id = carte.Lieu.Id;
            foreach (var (texte, nom, action) in new (string, string, Func<Action<string>>)[]
            {
                (E.LIEU_VISITER, "visiter-", () => SurVisiter),
                (E.LIEU_SES_AMELIORATIONS, "vers-ameliorations-", () => SurAmeliorations),
                (E.LIEU_AU_CARNET, "carnet-de-", () => SurCarnet),
            })
            {
                var lien = Elements.Conteneur("lien", nom + id);
                lien.Add(Elements.Texte("sm", texte));
                lien.AddManipulator(new Clic(() => action()?.Invoke(id)));
                carte.Liens.Add(lien);
            }
        }

        /* ─── La mise à jour ──────────────────────────────────────────────────────── */

        public void Rafraichir(EtatJeu etat)
        {
            // Les lieux : les atteints, et le premier qu'on n'atteint pas, fermé.
            var premierFerme = true;
            Assise precedent = null;
            var atteints = 0;
            foreach (var carte in cartes)
            {
                var lieu = carte.Lieu;
                var atteint = lieu.IndexPremierPalier < etat.Cycle.PaliersOuverts;
                if (atteint) atteints++;
                var visible = atteint || premierFerme;
                if (!atteint) premierFerme = false;
                Elements.Montrer(carte.Racine, visible);
                Elements.Marquer(carte.Racine, "verrouillee", !atteint);
                Elements.Montrer(carte.Ouvert, atteint);
                Elements.Montrer(carte.Ferme, !atteint);
                Elements.Montrer(carte.Maitrise, atteint);
                Elements.Montrer(carte.Details, atteint);
                Elements.Montrer(carte.Tribus, atteint);
                var magie = atteint && Textes.MAGIE_DU_LIEU.TryGetValue(lieu.Id, out var m) ? m : null;
                Elements.Montrer(carte.Magie, magie != null);
                if (magie != null) Elements.Poser(carte.Magie, Format.Remplir(E.MARQUES_MAGIE, Format.Capitale(magie)));
                // La marque ne se nomme qu'acquise (#20) : avant, rien n'en est dit.
                var marque = atteint ? LectureDesMarques.Acquises(etat.Permanent.Couches).FirstOrDefault(x => x.Id == lieu.Id) : null;
                Elements.Montrer(carte.Marque, marque != null);
                if (marque != null) Elements.Poser(carte.Marque, Format.Remplir(E.LIEU_SA_MARQUE, marque.Libelle));
                Elements.Montrer(carte.Liens, atteint);
                Elements.Poser(carte.Etat, atteint ? E.LIEU_OUVERT : E.VERROUILLE);
                if (atteint)
                {
                    var maitrise = Economie.MaitriseDuLieu(etat, lieu);
                    Elements.Poser(carte.Compte, Format.Remplir(E.MAITRISE_SUR, maitrise, lieu.NombreDePaliers));
                    Elements.RegleLaLargeur(carte.Remplissage, maitrise / (double)lieu.NombreDePaliers);
                    carte.Apercu.Rafraichir(etat, BandeObservee?.Invoke(), BandeDuHeros?.Invoke());
                    var plusBas = Math.Max(0, Math.Min(etat.Cycle.PaliersOuverts, lieu.IndexPremierPalier + lieu.NombreDePaliers) - 1);
                    Elements.Poser(carte.SousTitre, Format.JusquA(plusBas));
                    var tribus = Especes.Toutes.Where(e => e.Assise == lieu.Id).ToList();
                    var accueillies = tribus.Count(e => etat.Cycle.Especes.TryGetValue(e.Id, out var v) && v.Debloquee && v.Niveau > 0);
                    Elements.Poser(carte.Tribus, Format.Remplir(E.TRIBUS_ACCUEILLIES, accueillies, tribus.Count));
                    foreach (var jalon in carte.Jalons)
                    {
                        var ouvert = maitrise >= jalon.Bonus.MaitriseRequise;
                        Elements.Montrer(jalon.Atteint, ouvert);
                        Elements.Montrer(jalon.Ferme, !ouvert);
                        Elements.Marquer(jalon.Racine, "a-venir", !ouvert);
                    }
                }
                else if (precedent != null)
                    Elements.Poser(carte.SousTitre, Format.Remplir(E.LIEU_FERME_CONDITION, Format.NomDeLAssise(precedent.Id)));
                precedent = lieu;
            }
            foreach (var fiche in cavites) fiche.Rafraichir(etat);
            foreach (var fiche in fouilles) fiche.Rafraichir(etat);
            refuge?.Rafraichir(etat);
            Elements.Poser(lieuxAtteints, Format.Remplir(E.LIEUX_ATTEINTS, atteints, Assises.Toutes.Count));
            Elements.Montrer(aVenir, premierFerme && Assises.Toutes.Any(a => a.IndexPremierPalier >= Assises.PALIERS_LIVRES));
        }
    }
}
