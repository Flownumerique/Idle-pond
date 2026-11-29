using System.Collections.Generic;
using UnityEngine;

namespace IdlePond.Jeu.Scene
{
    /// <summary>
    /// IdlePond — joue les sons (spec du 2026-11-29) : l'ambiance du lieu du bas, croisée en
    /// fondu quand il change, et les effets des événements sur quatre voix. Il ne décide rien :
    /// `Sons` dit quoi jouer, `Limiteur` s'il le peut. Chaque source porte une `SourceSonore`,
    /// qui suit les curseurs du menu. Sans catalogue, ou sans un son, il se tait.
    /// </summary>
    public sealed class JoueurDeSons
    {
        public const int VOIX = 4;
        public const double FONDU = 2.0;
        const float BASE_AMBIANCE = 0.6f;
        const float BASE_EFFETS = 0.8f;

        readonly CatalogueDeSons catalogue;
        readonly AudioSource[] ambiances = new AudioSource[2];
        readonly SourceSonore[] reglagesDesAmbiances = new SourceSonore[2];
        readonly AudioSource[] voix = new AudioSource[VOIX];
        readonly Limiteur limiteur = new Limiteur();
        int prochaineVoix;
        int touchers;
        int active;
        double debutDuFondu = double.NegativeInfinity;
        string lieu;

        public JoueurDeSons(Transform parent, CatalogueDeSons catalogue)
        {
            this.catalogue = catalogue;
            var racine = new GameObject("Sons").transform;
            racine.SetParent(parent, false);
            for (var i = 0; i < 2; i++)
            {
                (ambiances[i], reglagesDesAmbiances[i]) = Source(racine, "ambiance-" + i, Canal.Musique, 0f);
                ambiances[i].loop = true;
            }
            for (var i = 0; i < VOIX; i++) voix[i] = Source(racine, "voix-" + i, Canal.Effets, BASE_EFFETS).Item1;
        }

        static (AudioSource, SourceSonore) Source(Transform racine, string nom, Canal canal, float volume)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(racine, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            var reglage = go.AddComponent<SourceSonore>();
            reglage.PoserLeCanal(canal);
            reglage.PoserLeVolumeDeBase(volume);
            return (source, reglage);
        }

        /// Le lieu du bas : son ambiance prend la place de l'autre en `FONDU` secondes. Un lieu
        /// sans ambiance éteint doucement celle qui jouait.
        public void Lieu(string assise, double instant)
        {
            if (assise == lieu) return;
            lieu = assise;
            var clip = catalogue != null ? catalogue.De(Sons.AmbianceDe(assise)) : null;
            active = 1 - active;
            var source = ambiances[active];
            source.Stop();
            source.clip = clip;
            reglagesDesAmbiances[active].PoserLeVolumeDeBase(0f);
            if (clip != null) source.Play();
            debutDuFondu = instant;
        }

        public void Recevoir(IEnumerable<EvenementDeJeu> evenements, double instant)
        {
            foreach (var e in evenements)
            {
                var effet = Sons.EffetDe(e);
                if (effet == null) continue;
                // Une renaissance coupe ce qui sonnait encore de la vie d'avant.
                if (effet == Effet.Renaissance) foreach (var v in voix) v.Stop();
                Jouer(effet.Value, instant, 1f);
            }
        }

        /// Un toucher qui a rapporté.
        public void Toucher(double instant) => Jouer(Effet.Toucher, instant, Sons.HauteurDuToucher(touchers++));

        public void Animer(double instant)
        {
            if (double.IsNegativeInfinity(debutDuFondu)) return;
            var a = Mathf.Clamp01((float)((instant - debutDuFondu) / FONDU));
            reglagesDesAmbiances[active].PoserLeVolumeDeBase(BASE_AMBIANCE * a);
            reglagesDesAmbiances[1 - active].PoserLeVolumeDeBase(BASE_AMBIANCE * (1f - a));
            if (a >= 1f)
            {
                ambiances[1 - active].Stop();
                debutDuFondu = double.NegativeInfinity;
            }
        }

        void Jouer(Effet effet, double instant, float hauteur)
        {
            if (!limiteur.Autoriser(effet, instant)) return;
            var clip = catalogue != null ? catalogue.De(Sons.Nom(effet)) : null;
            if (clip == null) return;
            // La voix la plus ancienne est reprise.
            var v = voix[prochaineVoix];
            prochaineVoix = (prochaineVoix + 1) % VOIX;
            v.Stop();
            v.clip = clip;
            v.pitch = hauteur;
            v.Play();
        }
    }
}
