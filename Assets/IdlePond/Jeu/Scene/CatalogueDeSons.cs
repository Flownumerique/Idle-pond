using System;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — les sons du jeu, par nom (spec du 2026-11-29). Rempli par l'éditeur
    /// (« IdlePond ▸ Générer les sons provisoires »), jamais à la main. Comme le catalogue
    /// d'art, toutes les lectures sont sûres : un son manquant rend null, et rien ne joue.
    /// </summary>
    public sealed class CatalogueDeSons : ScriptableObject
    {
        [Serializable] public sealed class Clip { public string Nom; public AudioClip Son; }

        public Clip[] Clips = Array.Empty<Clip>();

        public AudioClip De(string nom)
        {
            if (Clips == null) return null;
            foreach (var c in Clips) if (c != null && c.Nom == nom) return c.Son;
            return null;
        }
    }
}
