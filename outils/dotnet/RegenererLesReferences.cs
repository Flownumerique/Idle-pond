using IdlePond.Tests.Outils;
using NUnit.Framework;

/// <summary>
/// Régénère les références de parité sans Unity. Pour un changement VOULU seulement, nommé dans le
/// commit et dans `docs/RESULTATS.md` :
/// `REGENERER=1 dotnet test outils/dotnet/IdlePond.Pur.csproj --filter Name=Regenerer_les_references`
/// </summary>
public class RegenererLesReferences
{
    [Test]
    public void Regenerer_les_references()
    {
        if (System.Environment.GetEnvironmentVariable("REGENERER") != "1")
            Assert.Ignore("REGENERER=1 pour réécrire les références de parité");
        GenerateurDeReferences.Regenerer();
    }
}
