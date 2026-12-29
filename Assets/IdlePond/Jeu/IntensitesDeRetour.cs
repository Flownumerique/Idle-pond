using IdlePond.Noyau;

namespace IdlePond.Jeu
{
    /// <summary>
    /// Les trois intensités de retour (guide UI/UX V2 §5, ticket #59). C'est la table unique à
    /// laquelle les sons, les vibrations et les gerbes doivent répondre.
    /// - **Courant** : un toucher, un achat ordinaire, un creux, un changement d'état de l'eau.
    ///   Discret, il ne vibre jamais.
    /// - **Seuil** : un seuil d'espèce, une tribu ralliée, le héros qui grandit, un nœud appris,
    ///   un succès, une offrande — et la première brasse (#22), la découverte qu'ouvrir le fond
    ///   fait de la place au vivant : la plongée et la caméra la portent déjà, les annonces
    ///   attendent qu'on ait vu.
    /// - **Exceptionnel** : la percée vers un nouveau lieu, la renaissance.
    ///
    /// La table décrit, elle ne joue rien. `Sons`, `Vibrations` et `Gerbes` gardent leur rôle, et
    /// les tests vérifient qu'ils restent dans l'ordre : un retour plus fort ne sonne ni ne vibre
    /// moins qu'un plus faible.
    /// </summary>
    public enum IntensiteDeRetour { Courant = 0, Seuil = 1, Exceptionnel = 2 }

    public static class IntensitesDeRetour
    {
        /// Le creux de la première brasse : le premier qu'on ouvre sous la surface.
        public const int PREMIERE_BRASSE = 1;

        public static IntensiteDeRetour De(EvenementDeJeu e)
        {
            switch (e.Genre)
            {
                case GenreDEvenement.CreuxOuvert:
                    if (Economie.EstUnePercee((int)e.Valeur)) return IntensiteDeRetour.Exceptionnel;
                    return (int)e.Valeur == PREMIERE_BRASSE ? IntensiteDeRetour.Seuil : IntensiteDeRetour.Courant;
                case GenreDEvenement.Renaissance:
                    return IntensiteDeRetour.Exceptionnel;
                case GenreDEvenement.SeuilFranchi:
                case GenreDEvenement.EspeceConvaincue:
                case GenreDEvenement.TribuEvoluee:
                case GenreDEvenement.HerosGrandi:
                case GenreDEvenement.TechniqueApprise:
                case GenreDEvenement.SuccesObtenu:
                case GenreDEvenement.OffrandeFaite:
                case GenreDEvenement.AmenagementRealise:
                    return IntensiteDeRetour.Seuil;
                default:
                    return IntensiteDeRetour.Courant;
            }
        }
    }
}
