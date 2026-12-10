using System.IO;
using NUnit.Framework;

/// <summary>
/// Les tests lisent `Assets/…` relativement au dossier courant, comme dans Unity (la racine du
/// projet). Hors d'Unity, `dotnet test` part du dossier de sortie : on remonte jusqu'à la racine.
/// Sans espace de noms : l'initialisation vaut pour tout l'assembly.
/// </summary>
[SetUpFixture]
public class RacineDuProjet
{
    [OneTimeSetUp]
    public void SePlacerALaRacine()
    {
        var dossier = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (dossier != null && !Directory.Exists(Path.Combine(dossier.FullName, "Assets", "IdlePond")))
            dossier = dossier.Parent;
        if (dossier != null) Directory.SetCurrentDirectory(dossier.FullName);
    }
}
