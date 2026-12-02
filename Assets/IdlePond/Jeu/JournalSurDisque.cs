using System.Collections.Generic;
using System.IO;
using System.Text;

namespace IdlePond.Jeu
{
    /// <summary>
    /// IdlePond — le journal sur le disque (2026-12-02) : `journal.jsonl`, à côté de la partie.
    ///
    /// Remplace `telemetrie.jsonl` (une ligne par renaissance), dont les lignes vivent désormais
    /// dans le journal. Le dossier est injecté, comme pour `Persistance` : les ateliers et les
    /// tests qui redirigent la sauvegarde redirigent aussi ce fichier. Il ne fait que grandir ;
    /// seul le relevé le relit.
    /// </summary>
    public static class JournalSurDisque
    {
        public const string NOM_DU_FICHIER = "journal.jsonl";

        public static string Chemin(string dossier) => Path.Combine(dossier, NOM_DU_FICHIER);

        /// Ajoute les lignes à la suite. Une liste vide n'écrit rien.
        public static void Ajouter(string dossier, IReadOnlyList<string> lignes)
        {
            if (lignes == null || lignes.Count == 0) return;
            Directory.CreateDirectory(dossier);
            var texte = new StringBuilder();
            foreach (var ligne in lignes) texte.Append(ligne).Append('\n');
            File.AppendAllText(Chemin(dossier), texte.ToString(), new UTF8Encoding(false));
        }

        /// Les lignes du journal, sans les vides. Un journal absent se lit vide.
        public static IReadOnlyList<string> Lire(string dossier)
        {
            var chemin = Chemin(dossier);
            if (!File.Exists(chemin)) return new string[0];
            var lignes = new List<string>();
            foreach (var ligne in File.ReadAllLines(chemin, Encoding.UTF8))
                if (!string.IsNullOrWhiteSpace(ligne)) lignes.Add(ligne);
            return lignes;
        }
    }
}
