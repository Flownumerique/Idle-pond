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
        /// #136 (Q28) : les sons d'interface, très en dessous des effets de jeu.
        const float BASE_INTERFACE = 0.35f;

        readonly CatalogueDeSons catalogue;
        readonly AudioSource[] ambiances = new AudioSource[2];
        readonly SourceSonore[] reglagesDesAmbiances = new SourceSonore[2];
        readonly AudioSource[] voix = new AudioSource[VOIX];
        readonly Limiteur limiteur = new Limiteur();
        /// #136 : une source à part pour l'interface, qui ne prend pas de voix aux effets de jeu.
        readonly AudioSource sourceDInterface;
        readonly RafaleDInterface rafale = new RafaleDInterface();
        /// L'ordre des voix, de la plus ancienne à la plus récente.
        readonly List<int> ordreDesVoix = new List<int>();
        int touchers;
        int active;
        double debutDuFondu = double.NegativeInfinity;
        string lieu;
        /// Le volume de base de chaque ambiance : où il en est, d'où part le fondu, où il va.
        readonly float[] niveaux = new float[2];
        readonly float[] departs = new float[2];
        readonly float[] cibles = new float[2];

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
            sourceDInterface = Source(racine, "interface", Canal.Effets, BASE_INTERFACE).Item1;
        }

        /// <summary>
        /// Un son d'interface (#136) : sur sa propre source, en `PlayOneShot`, plus bas à chaque
        /// son d'une rafale. Le volume des effets et le mode silencieux s'appliquent par la
        /// `SourceSonore` de la source, comme pour les autres.
        /// </summary>
        public void Interface(Effet effet) => Interface(effet, Time.realtimeSinceStartupAsDouble);

        /// La même chose à un instant donné, en secondes du moteur (les tests tiennent l'instant).
        public void Interface(Effet effet, double instant)
        {
            if (!Sons.EstDInterface(effet) || sourceDInterface == null) return;
            var clip = catalogue != null ? catalogue.De(Sons.Nom(effet)) : null;
            if (clip == null) return;
            var volume = rafale.Volume(instant);
            if (volume <= 0f) return;
            sourceDInterface.PlayOneShot(clip, volume);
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
        /// sans ambiance éteint doucement celle qui jouait. Un second changement pendant un
        /// fondu repart des volumes où ils en sont : rien ne saute.
        public void Lieu(string assise, double instant)
        {
            if (assise == lieu) return;
            lieu = assise;
            var clip = catalogue != null ? catalogue.De(Sons.AmbianceDe(assise)) : null;
            var sortante = 1 - active;
            if (clip != null && ambiances[sortante].clip == clip && ambiances[sortante].isPlaying)
                // On revient au lieu qu'on quittait : le fondu repart en arrière.
                active = sortante;
            else
            {
                // La plus discrète des deux sources prend le nouveau lieu.
                active = Sons.LaPlusDiscrete(niveaux[0], niveaux[1]);
                var source = ambiances[active];
                source.Stop();
                source.clip = clip;
                Poser(active, 0f);
                if (clip != null) source.Play();
            }
            departs[0] = niveaux[0];
            departs[1] = niveaux[1];
            cibles[active] = ambiances[active].clip != null ? BASE_AMBIANCE : 0f;
            cibles[1 - active] = 0f;
            debutDuFondu = instant;
        }

        void Poser(int i, float niveau)
        {
            niveaux[i] = niveau;
            reglagesDesAmbiances[i].PoserLeVolumeDeBase(niveau);
        }

        public void Recevoir(IEnumerable<EvenementDeJeu> evenements, double instant)
        {
            foreach (var e in evenements)
            {
                var effet = Sons.EffetDe(e);
                if (effet == null)
                {
                    var dInterface = Sons.EffetDInterface(e);
                    if (dInterface != null) Interface(dInterface.Value, instant);
                    continue;
                }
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
            for (var i = 0; i < 2; i++) Poser(i, Mathf.Lerp(departs[i], cibles[i], a));
            if (a >= 1f)
            {
                if (cibles[1 - active] <= 0f) ambiances[1 - active].Stop();
                debutDuFondu = double.NegativeInfinity;
            }
        }

        void Jouer(Effet effet, double instant, float hauteur)
        {
            if (!limiteur.Autoriser(effet, instant)) return;
            var clip = catalogue != null ? catalogue.De(Sons.Nom(effet)) : null;
            if (clip == null) return;
            // Une voix libre d'abord ; sinon la plus ancienne. Une rafale de touchers ne coupe
            // pas une cloche qui sonne encore, tant qu'une voix est libre.
            var occupees = new bool[VOIX];
            var libres = 0;
            for (var i = 0; i < VOIX; i++) { occupees[i] = voix[i].isPlaying; if (!occupees[i]) libres++; }
            // Le toucher est le son ordinaire : faute de voix libre, il se tait plutôt que de
            // couper un seuil ou une renaissance.
            if (libres == 0 && effet == Effet.Toucher) return;
            var choisie = Sons.VoixAPrendre(occupees, ordreDesVoix);
            ordreDesVoix.Remove(choisie);
            ordreDesVoix.Add(choisie);
            var v = voix[choisie];
            v.Stop();
            v.clip = clip;
            v.pitch = hauteur;
            v.Play();
        }
    }
}
