using System.Collections.Generic;
using Froggy.Interface;
using Froggy.Meteo;
using UnityEngine;

namespace Froggy.Audio
{
    /// <summary>
    /// Le son de la météo (12 décembre 2026) : les nappes de pluie et de neige, l'annonce de chaque événement et le tonnerre. S'installe
    /// seul en jeu et lit la même source que l'image (AmbianceMeteo) : ce qui s'entend suit ce qui tombe, en ligne aussi.
    /// Une ambiance, pas des sons posés dans l'arène : en 2D. Volume : Paramètres ▸ Ambiance, relu à chaque image.
    /// Dosage : Postes/6_InterfaceSon/Resources/ReglagesSonMeteo. Couper : Froggy ▸ Météo ▸ Rendu ▸ Sons.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class AmbianceSonore : MonoBehaviour
    {
        public const string Chemin = "ReglagesSonMeteo";

        public static AmbianceSonore Actuelle { get; private set; }

        private struct Coup { public float dans, volume, hauteur; public AudioClip clip; }

        private ReglagesSonMeteo reglages;
        private AudioSource pluie, gouttes, neige;
        private readonly List<(AudioSource source, float volume)> coups = new List<(AudioSource, float)>();
        private readonly List<Coup> attendus = new List<Coup>();
        private VueOrage orage;
        private DefinitionEvenement annonce;
        private System.Random hasard;
        private int dernierTonnerre = -1;

        /// <summary>Ce qui a été annoncé et les coups de tonnerre joués (une sonde les lit).</summary>
        public int Annonces { get; private set; }
        public int Tonnerres { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider() => Actuelle = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuelle != null) return;
            var go = new GameObject("Sons de la météo");
            DontDestroyOnLoad(go);
            go.AddComponent<AmbianceSonore>();
        }

        private void Awake()
        {
            Actuelle = this;
            hasard = new System.Random();
            reglages = Resources.Load<ReglagesSonMeteo>(Chemin);
            if (reglages == null) { enabled = false; return; }
            pluie = Source(reglages.pluie, true);
            gouttes = Source(reglages.gouttes, true);
            neige = Source(reglages.neige, true);
        }

        private void OnDestroy()
        {
            if (orage != null) orage.Foudre -= Tonner;
            if (Actuelle == this) Actuelle = null;
        }

        private AudioSource Source(AudioClip clip, bool boucle)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = boucle;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.priority = 160;   // les coups et les pas passent devant
            return s;
        }

        private static float Volume => VersionMeteo.Son ? ReglagesJoueur.Actuels.volumeAmbiance * Annonceur.Baisse : 0f;

        private void LateUpdate()
        {
            var ambiance = AmbianceMeteo.Actuelle;
            if (ambiance == null) return;
            if (orage != ambiance.Orage)
            {
                if (orage != null) orage.Foudre -= Tonner;
                orage = ambiance.Orage;
                if (orage != null) orage.Foudre += Tonner;
            }
            float v = Volume;
            Doser(pluie, ReglesSonMeteo.Pluie(ambiance.Etat) * reglages.volumePluie * v);
            Doser(gouttes, ReglesSonMeteo.Gouttes(ambiance.Etat) * reglages.volumeGouttes * v);
            Doser(neige, ReglesSonMeteo.Neige(ambiance.Etat) * reglages.volumeNeige * v);

            var annoncee = ambiance.Annoncee;
            if (annoncee != annonce)
            {
                annonce = annoncee;
                var son = annonce != null ? reglages.Annonce(annonce) : null;
                if (son != null) { Annonces++; attendus.Add(new Coup { clip = son.clip, volume = son.volume, hauteur = 1f }); }
            }

            // un tonnerre attend le temps de jeu : en pause, il attend aussi
            for (int i = attendus.Count - 1; i >= 0; i--)
            {
                var c = attendus[i];
                c.dans -= Time.deltaTime;
                attendus[i] = c;
                if (c.dans > 0f) continue;
                attendus.RemoveAt(i);
                Jouer(c);
            }
            foreach (var (source, volume) in coups)
                if (source.isPlaying) source.volume = volume * v;
        }

        // une boucle muette s'arrête ; elle repart d'un endroit quelconque, pas toujours du même
        private void Doser(AudioSource s, float volume)
        {
            if (s.clip == null) return;
            s.volume = volume;
            if (volume > 0.0005f)
            {
                if (s.isPlaying) return;
                s.time = (float)hasard.NextDouble() * s.clip.length * 0.9f;
                s.Play();
            }
            else if (s.isPlaying) s.Stop();
        }

        private void Tonner(ReglesOrage.Eclair e)
        {
            int n = reglages.tonnerres.Count;
            if (n == 0) return;
            int i = hasard.Next(n);
            if (i == dernierTonnerre) i = (i + 1) % n;   // jamais deux fois de suite le même
            dernierTonnerre = i;
            Tonnerres++;
            attendus.Add(new Coup
            {
                dans = e.RetardTonnerre, clip = reglages.tonnerres[i],
                volume = reglages.volumeTonnerre * ReglesSonMeteo.VolumeTonnerre(e.eloignement),
                hauteur = ReglesSonMeteo.HauteurTonnerre(e.eloignement, (float)hasard.NextDouble()),
            });
        }

        private void Jouer(Coup c)
        {
            int i = coups.FindIndex(x => !x.source.isPlaying);
            if (i < 0) { coups.Add((Source(null, false), 0f)); i = coups.Count - 1; }
            var s = coups[i].source;
            s.clip = c.clip;
            s.pitch = c.hauteur;
            s.volume = c.volume * Volume;
            s.Play();
            coups[i] = (s, c.volume);
        }
    }
}
