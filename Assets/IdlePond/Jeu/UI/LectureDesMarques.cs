using System;
using System.Collections.Generic;
using System.Linq;
using IdlePond.Noyau.Donnees;
using E = IdlePond.Noyau.Donnees.Textes.Ecran;

namespace IdlePond.Jeu.UI
{
    /// <summary>
    /// Les marques du héros, lues pour la fiche (ticket #20, arbitrage du 2026-12-09).
    ///
    /// Pure : de la liste des marques acquises (celle de la partie, dans l'ordre des lieux),
    /// elle sort ce que la fiche nomme. Seules les marques ACQUISES sortent : une marque pas
    /// encore gagnée n'a ni libellé, ni point, ni ligne — rien ne la laisse deviner. La Saumure
    /// n'ajoute aucune marque corporelle : elle ne sort jamais, même si elle est dans la liste.
    ///
    /// Aucune marque n'a d'effet sur la mare : le noyau ne les lit pas (seule la scène les
    /// dessine, avec une teinte pour la Braise). La fiche le dit, sans laisser croire à un bonus.
    /// Les identifiants internes (ceux des lieux) et leur sauvegarde ne changent pas.
    /// </summary>
    public static class LectureDesMarques
    {
        /// `Id` : l'identifiant interne (celui du lieu d'origine). `Ancrage` : le point du corps
        /// où la marque est dessinée, repris de la scène. `Effet` : le texte de son effet réel.
        public sealed record Marque(string Id, string Libelle, string Corps, string Apparence,
            string Origine, string Magie, string Effet, Scene.AncrageId Ancrage);

        /// Les marques acquises, dans l'ordre des lieux, sans doublon ; les identifiants qui ne
        /// sont pas une marque nommée (la Saumure, un inconnu) sont ignorés.
        public static IReadOnlyList<Marque> Acquises(IEnumerable<string> acquises)
        {
            var connues = new HashSet<string>(acquises ?? Array.Empty<string>());
            var marques = new List<Marque>();
            foreach (var lieu in Assises.Toutes)
            {
                if (!connues.Contains(lieu.Id)) continue;
                if (!Textes.MARQUES_DU_HEROS.TryGetValue(lieu.Id, out var texte)) continue;
                var dessin = Scene.RegistreDArt.MarqueDe(lieu.Id);
                if (dessin == null) continue;
                marques.Add(new Marque(lieu.Id, texte.Libelle, texte.Corps, texte.Apparence,
                    Format.Capitale(Format.NomDeLAssise(lieu.Id)), Format.Capitale(texte.Magie),
                    EffetReel(lieu.Id), dessin.Ancrage));
            }
            return marques;
        }

        /// L'effet mécanique réel d'une marque. Le noyau n'en lit aucune : toutes sont visuelles.
        /// Si une marque en gagnait un un jour, c'est ici qu'elle le dirait.
        public static string EffetReel(string id) => E.MARQUES_SANS_EFFET;

        /// Les lignes de la fiche d'une marque, dans l'ordre : corps, apparence, origine, magie, effet.
        public static IReadOnlyList<string> Lignes(Marque m) => new[]
        {
            Format.Remplir(E.MARQUES_CORPS, m.Corps),
            Format.Remplir(E.MARQUES_APPARENCE, m.Apparence),
            Format.Remplir(E.MARQUES_ORIGINE, m.Origine),
            Format.Remplir(E.MARQUES_MAGIE, m.Magie),
            Format.Remplir(E.MARQUES_EFFET, m.Effet),
        };

        /// Où poser le point de la `rang`-ième marque parmi celles qui partagent un ancrage
        /// (le Gour et la Fosse sont toutes deux sur le dos) : le rang de chacune, 0 pour la première.
        public static IReadOnlyList<int> RangsSurLAncrage(IReadOnlyList<Marque> marques)
        {
            var vus = new Dictionary<Scene.AncrageId, int>();
            var rangs = new List<int>();
            foreach (var m in marques)
            {
                vus.TryGetValue(m.Ancrage, out var n);
                rangs.Add(n);
                vus[m.Ancrage] = n + 1;
            }
            return rangs;
        }
    }
}
