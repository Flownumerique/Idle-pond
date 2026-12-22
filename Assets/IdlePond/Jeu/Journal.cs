using System;
using System.Collections.Generic;
using IdlePond.Noyau;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Decimal = IdlePond.Noyau.Decimal;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — le journal d'une vraie partie (spec du 2026-12-02).
    ///
    /// Une ligne JSON par moment qui compte : session, pause, absence, achat, succès, lieu, mare
    /// pleine, renaissance, coupure, et une ligne par minute d'application ouverte. Chaque ligne
    /// porte `t` (l'instant, sur l'horloge de la partie), `jeu` (le temps de jeu de l'état) et
    /// `type`.
    ///
    /// Pur : il ne fait que rendre des lignes. Les touchers (jusqu'à dix par seconde) et les
    /// achats des techniques ne font pas de ligne chacun, ils se comptent dans la minute. Les
    /// lignes attendent dans un tampon que la boucle vide à chaque sauvegarde : jamais une
    /// écriture par événement.
    /// </summary>
    public sealed class Journal
    {
        public const double SECONDES_PAR_MINUTE = 60;

        readonly IHorloge horloge;
        readonly List<string> tampon = new List<string>();
        double cumulDeLaMinute;
        int touchersDeLaMinute;
        int achatsAutoDeLaMinute;
        /// #110 : les tiroirs ouverts dans la minute, par tiroir (navigation, réouvertures).
        readonly SortedDictionary<string, int> tiroirsDeLaMinute = new SortedDictionary<string, int>();

        public Journal(IHorloge horloge) => this.horloge = horloge;

        public int EnAttente => tampon.Count;

        public void Session(string raison, EtatJeu etat, string plateforme, string ecran)
        {
            var ligne = Ligne("session", etat);
            ligne["raison"] = raison;
            ligne["renaissances"] = etat.Permanent.NombreDeRenaissances;
            ligne["creux"] = etat.Cycle.PaliersOuverts;
            ligne["plateforme"] = plateforme;
            ligne["ecran"] = ecran;
            Ajouter(ligne);
        }

        public void Pause(string raison, EtatJeu etat, double dureeSessionSecondes)
        {
            var ligne = Ligne("pause", etat);
            ligne["raison"] = raison;
            ligne["dureeSession"] = dureeSessionSecondes;
            Ajouter(ligne);
        }

        public void Absence(AbsenceMesuree mesure, EtatJeu etat)
        {
            var ligne = Ligne("absence", etat);
            ligne["absentes"] = mesure.SecondesAbsentes;
            ligne["creditees"] = mesure.SecondesCreditees;
            ligne["plafond"] = mesure.PlafondSecondes;
            ligne["succes"] = mesure.Succes;
            Ajouter(ligne);
        }

        /// Les achats du joueur font une ligne ; ceux des techniques se comptent dans la minute.
        /// La mare pleine fait une ligne. Les succès viennent de `Succes`, pas d'ici.
        public void Evenements(IReadOnlyList<EvenementDeJeu> evenements, EtatJeu apres)
        {
            if (evenements == null) return;
            foreach (var evenement in evenements)
            {
                if (EstUnAchat(evenement.Genre))
                {
                    if (evenement.Automatique) { achatsAutoDeLaMinute++; continue; }
                    var ligne = Ligne("achat", apres);
                    ligne["genre"] = evenement.Genre.ToString();
                    ligne["sujet"] = evenement.Sujet;
                    ligne["valeur"] = evenement.Valeur;
                    ligne["manaRestant"] = Nombre(apres.Cycle.ManaCourant);
                    Ajouter(ligne);
                }
                else if (evenement.Genre == GenreDEvenement.ContenancePleine)
                    Ajouter(Ligne("pleine", apres));
            }
        }

        public void Succes(IReadOnlyList<string> ids, EtatJeu etat)
        {
            if (ids == null) return;
            foreach (var id in ids)
            {
                var ligne = Ligne("succes", etat);
                ligne["id"] = id;
                Ajouter(ligne);
            }
        }

        public void Lieu(string assiseId, EtatJeu etat)
        {
            var ligne = Ligne("lieu", etat);
            ligne["id"] = assiseId;
            Ajouter(ligne);
        }

        public void Toucher() => touchersDeLaMinute++;

        /// <summary>
        /// #110 : un tiroir ouvert (Mare, Explorer, Carnet…), compté dans la minute comme les
        /// touchers — de quoi mesurer les navigations et les réouvertures par vie. Rien d'autre
        /// n'est noté : ni ce qu'on y regarde, ni où l'on touche.
        /// </summary>
        public void Navigation(string tiroir)
        {
            if (string.IsNullOrEmpty(tiroir)) return;
            tiroirsDeLaMinute.TryGetValue(tiroir, out var n);
            tiroirsDeLaMinute[tiroir] = n + 1;
        }

        /// Le temps de mur au premier plan : chaque minute franchie fait sa ligne.
        public void Avancer(double secondesDeMur, EtatJeu etat)
        {
            if (!(secondesDeMur > 0)) return;
            cumulDeLaMinute += secondesDeMur;
            while (cumulDeLaMinute >= SECONDES_PAR_MINUTE)
            {
                cumulDeLaMinute -= SECONDES_PAR_MINUTE;
                var ligne = Ligne("minute", etat);
                ligne["manaParSeconde"] = Nombre(Economie.ProductionTotaleParSeconde(etat));
                ligne["mana"] = Nombre(etat.Cycle.ManaCourant);
                if (Constantes.CONTENANCE_ACTIVE) ligne["contenance"] = Nombre(Economie.Contenance(etat));
                ligne["creux"] = etat.Cycle.PaliersOuverts;
                ligne["touchers"] = touchersDeLaMinute;
                ligne["achatsAuto"] = achatsAutoDeLaMinute;
                ligne["niveauHeros"] = etat.Cycle.NiveauDuHeros;
                if (tiroirsDeLaMinute.Count > 0) ligne["tiroirs"] = JObject.FromObject(tiroirsDeLaMinute);
                Ajouter(ligne);
                touchersDeLaMinute = 0;
                achatsAutoDeLaMinute = 0;
                tiroirsDeLaMinute.Clear();
            }
        }

        /// Le dernier cycle clos, avec les champs de l'ancienne `telemetrie.jsonl`.
        public void Renaissance(Releve releve, EtatJeu etat)
        {
            if (releve == null || releve.Cycles.Count == 0) return;
            var cycle = releve.Cycles[releve.Cycles.Count - 1];
            var ligne = Ligne("renaissance", etat);
            ligne["renaissances"] = releve.NombreDeRenaissances;
            ligne["cycle"] = cycle.Index;
            ligne["dureeSecondes"] = cycle.DureeEcouleeSecondes;
            ligne["paliersOuverts"] = cycle.PaliersOuverts;
            ligne["productionPicParSeconde"] = cycle.ProductionPicParSeconde;
            ligne["souffleGagne"] = cycle.SouffleGagne;
            ligne["intervalleMoyenEntreSuccesSecondes"] = releve.IntervalleMoyenEntreSuccesSecondes;
            ligne["tempsEcouleSecondes"] = releve.TempsEcouleSecondes;
            Ajouter(ligne);
        }

        /// La partie a été effacée ou remplacée : une ligne marque la coupure, et la minute en
        /// cours ne mêle pas les deux parties.
        public void Coupure(string raison, EtatJeu etat)
        {
            var ligne = Ligne("partie", etat);
            ligne["raison"] = raison;
            Ajouter(ligne);
            cumulDeLaMinute = 0;
            touchersDeLaMinute = 0;
            achatsAutoDeLaMinute = 0;
            tiroirsDeLaMinute.Clear();
        }

        public IReadOnlyList<string> Vider()
        {
            var lignes = tampon.ToArray();
            tampon.Clear();
            return lignes;
        }

        static bool EstUnAchat(GenreDEvenement genre)
        {
            switch (genre)
            {
                case GenreDEvenement.CreuxOuvert:
                case GenreDEvenement.EspeceConvaincue:
                case GenreDEvenement.CransMontes:
                case GenreDEvenement.HerosGrandi:
                case GenreDEvenement.BonusAchete:
                case GenreDEvenement.AmeliorationAchetee:
                case GenreDEvenement.TechniqueApprise:
                case GenreDEvenement.OffrandeFaite:
                case GenreDEvenement.AmenagementRealise:
                    return true;
                default:
                    return false;
            }
        }

        JObject Ligne(string type, EtatJeu etat) => new JObject
        {
            ["t"] = horloge.MaintenantMs(),
            ["jeu"] = etat.TempsJeuSecondes,
            ["type"] = type,
        };

        void Ajouter(JObject ligne) => tampon.Add(ligne.ToString(Formatting.None));

        /// Un nombre du noyau, en double quand il tient ; au-delà, en mantisse-exposant.
        static JToken Nombre(Decimal valeur)
        {
            var d = valeur.ToNumber();
            return double.IsInfinity(d) || double.IsNaN(d) ? (JToken)Persistance.SerialiserDecimal(valeur) : d;
        }
    }
}
