using System;
using System.IO;
using System.Linq;
using System.Text;
using IdlePond.Noyau;
using IdlePond.Noyau.Donnees;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace IdlePond.Jeu
{
    /// <summary>
    /// Le dernier regard sur la mare (#124, décision de l'auteur du 2026-12-11, option B) : le
    /// cadrage, le creux observé et le décalage dans la Noue élargie, gardés comme une
    /// PRÉFÉRENCE D'INTERFACE — dans `regard.json`, à côté des réglages, jamais dans la partie :
    /// il ne voyage pas avec un export, et l'effacer ne change rien au jeu.
    ///
    /// Le creux est retenu par son lieu et son rang dans le lieu, pas par un index de bande :
    /// un lieu reste un lieu si la partie change. À la reprise, tout se REVALIDE contre la
    /// partie réelle (`Revalider`) : un creux fermé depuis, un lieu non atteint, une renaissance
    /// survenue entre-temps (on repart alors toujours du fond) ramènent le cadrage par défaut.
    /// Aucun tiroir ne se rouvre (décision du 2026-12-11) : seul le regard sur la mare revient.
    /// Pur, sauf la lecture et l'écriture du fichier, qui ne lèvent jamais vers le jeu.
    /// </summary>
    public sealed record DernierRegard(string Cadrage, string Lieu, int? Creux, int Decalage, int Renaissances)
    {
        public const string NOM_DU_FICHIER = "regard.json";
        const int VERSION = 1;

        /// Ce que la scène doit montrer : son cadrage, la bande observée (null : le fond) et
        /// le décalage dans la Noue (que la scène reborne elle-même).
        public sealed record Cadre(Scene.ModeDeCadrage Mode, int? Bande, int Decalage);

        public static readonly Cadre PAR_DEFAUT = new Cadre(Scene.ModeDeCadrage.Lieu, null, 0);

        /// Ce que la scène montre, retenu par lieu et creux. `bande` null : le fond.
        public static DernierRegard Depuis(Scene.ModeDeCadrage mode, int? bande, int decalage, int renaissances)
        {
            if (bande == null) return new DernierRegard(mode.ToString(), null, null, decalage, renaissances);
            var lieu = Assises.Toutes.FirstOrDefault(a => bande.Value >= a.IndexPremierPalier && bande.Value < a.IndexPremierPalier + a.NombreDePaliers);
            return lieu == null
                ? new DernierRegard(mode.ToString(), null, null, decalage, renaissances)
                : new DernierRegard(mode.ToString(), lieu.Id, bande.Value - lieu.IndexPremierPalier, decalage, renaissances);
        }

        /// <summary>
        /// Ce qu'on peut montrer de ce regard, dans cette partie. Rien de gardé, une renaissance
        /// depuis, un lieu inconnu ou non atteint, un creux fermé : le cadrage par défaut (au
        /// fond). La vue d'ensemble demande deux profondeurs ; sinon, le lieu.
        /// </summary>
        public static Cadre Revalider(DernierRegard regard, EtatJeu etat)
        {
            if (regard == null || etat == null || regard.Renaissances != etat.Permanent.NombreDeRenaissances) return PAR_DEFAUT;
            if (!Enum.TryParse<Scene.ModeDeCadrage>(regard.Cadrage, out var mode)) mode = Scene.ModeDeCadrage.Lieu;
            var ouverts = etat.Cycle.PaliersOuverts;
            if (mode == Scene.ModeDeCadrage.Ensemble && ouverts <= 1) mode = Scene.ModeDeCadrage.Lieu;
            int? bande = null;
            if (regard.Lieu != null && regard.Creux.HasValue)
            {
                var lieu = Assises.ParId(regard.Lieu);
                if (lieu == null || regard.Creux.Value < 0 || regard.Creux.Value >= lieu.NombreDePaliers) return PAR_DEFAUT;
                var b = lieu.IndexPremierPalier + regard.Creux.Value;
                if (b >= ouverts) return PAR_DEFAUT;
                // La dernière bande ouverte, c'est le fond.
                bande = b >= ouverts - 1 ? (int?)null : b;
            }
            return new Cadre(mode, bande, regard.Decalage);
        }

        public static string Serialiser(DernierRegard r) => new JObject
        {
            ["version"] = VERSION,
            ["cadrage"] = r.Cadrage,
            ["lieu"] = r.Lieu,
            ["creux"] = r.Creux.HasValue ? new JValue(r.Creux.Value) : JValue.CreateNull(),
            ["decalage"] = r.Decalage,
            ["renaissances"] = r.Renaissances,
        }.ToString(Formatting.Indented);

        /// Null si le texte n'est pas un regard lisible : on reprend alors au fond.
        public static DernierRegard Deserialiser(string texte)
        {
            try
            {
                using var lecteur = new JsonTextReader(new StringReader(texte ?? "")) { DateParseHandling = DateParseHandling.None };
                if (!(JToken.ReadFrom(lecteur) is JObject o)) return null;
                if (o["version"]?.Type != JTokenType.Integer || (int)o["version"] != VERSION) return null;
                var creux = o["creux"];
                return new DernierRegard(
                    (string)o["cadrage"] ?? Scene.ModeDeCadrage.Lieu.ToString(),
                    (string)o["lieu"],
                    creux == null || creux.Type == JTokenType.Null ? (int?)null : (int)creux,
                    o["decalage"]?.Type == JTokenType.Integer ? (int)o["decalage"] : 0,
                    o["renaissances"]?.Type == JTokenType.Integer ? (int)o["renaissances"] : -1);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// Le regard gardé dans `dossier`, ou null. Ne lève jamais : un regard perdu n'est qu'un
        /// retour au fond.
        public static DernierRegard Lire(string dossier)
        {
            try
            {
                var chemin = Path.Combine(dossier, NOM_DU_FICHIER);
                return File.Exists(chemin) ? Deserialiser(File.ReadAllText(chemin, Encoding.UTF8)) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// Écrit le regard (fichier temporaire puis remplacement). Faux si l'écriture rate.
        public static bool Ecrire(string dossier, DernierRegard regard)
        {
            try
            {
                Directory.CreateDirectory(dossier);
                var cible = Path.Combine(dossier, NOM_DU_FICHIER);
                var temporaire = cible + ".tmp";
                File.WriteAllText(temporaire, Serialiser(regard), new UTF8Encoding(false));
                Fichiers.Remplacer(temporaire, cible);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
