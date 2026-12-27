// Les rares noms que la mise en forme pure (`Format`, `Objectifs`…) demande à des fichiers qui, eux,
// demandent Unity. Même forme, sans comportement : seuls les tests hors d'Unity les compilent.
namespace IdlePond.Jeu
{
    public sealed class SuiviDeSauvegarde
    {
        public enum Etat { Aucune, Ecrite, EnCoursDEnregistrement, Enregistree, EchecDEcriture, EchecDEnregistrement }
        public Etat Courant { get; set; }
        public System.DateTime? DerniereConfirmee { get; set; }
        public System.DateTime? DerniereTentative { get; set; }
    }

    public sealed class IdentiteDuBuild
    {
        public string version = "", commit = "", date_utc = "";
        public bool arbre_modifie;
        public bool Connue => !string.IsNullOrEmpty(commit);
        public string CommitCourt => commit.Length > 7 ? commit.Substring(0, 7) : commit;
    }
}
namespace IdlePond.Jeu.UI
{
    public enum Tiroir { Aucun, Toi, Especes, Oeuf, Journal, Reglages, Debloquer }
}
