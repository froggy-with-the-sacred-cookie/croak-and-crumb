using System.Collections.Generic;
using Froggy.Interface;
using Froggy.Meteo;
using Froggy.Regles;
using Froggy.Reseau;
using UnityEngine;

namespace Froggy.Audio
{
    /// <summary>
    /// Le commentateur de la partie (12 décembre 2026) : trois notes et un départ, puis une rainette surexcitée qui annonce la météo,
    /// la dernière minute avec son gobelin, et la prolongation. S'installe seul, comme la musique, et lit la partie que
    /// cette machine montre (en ligne, celle de l'hôte) : ReglesAnnonceur décide quand parler, ReglagesAnnonceur donne les
    /// sons. Tout ce qu'il dit est aussi à l'écran (HUD). En 2D : il n'est pas dans l'arène.
    /// Volumes : Paramètres ▸ Effets pour le départ, ▸ Voix pour les phrases. Pendant une phrase, la musique et la météo
    /// baissent (Baisse). Couper : menu Froggy ▸ Annonceur.
    /// </summary>
    public sealed class Annonceur : MonoBehaviour
    {
        private const float Recherche = .5f;

        public static Annonceur Actuel { get; private set; }

        /// <summary>Par quoi multiplier la musique et la météo : 1, moins pendant une phrase.</summary>
        public static float Baisse { get; private set; } = 1f;

        private readonly ReglesAnnonceur regles = new ReglesAnnonceur();
        private readonly List<(SignalAnnonceur signal, object evenement)> sorties = new List<(SignalAnnonceur, object)>();
        private ReglagesAnnonceur reglages;
        private AudioSource depart, voix;
        private DeroulementPartie deroulement;
        private PartieCookieSacre sacre;
        private float prochaineRecherche;

        /// <summary>Ce qui a sonné depuis le lancement, dans l'ordre (une sonde le lit).</summary>
        public List<string> Journal { get; } = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider()
        {
            Actuel = null;
            Baisse = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var r = Resources.Load<ReglagesAnnonceur>(ReglagesAnnonceur.Chemin);
            if (r == null) return;
            var go = new GameObject("Annonceur");
            DontDestroyOnLoad(go);
            go.AddComponent<Annonceur>().reglages = r;
        }

        private void Awake()
        {
            if (Actuel != null && Actuel != this) { Destroy(this); return; }
            Actuel = this;
            depart = Source();
            voix = Source();
        }

        private void OnDestroy()
        {
            if (Actuel != this) return;
            Actuel = null;
            Baisse = 1f;
        }

        private AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.priority = 0;   // une annonce ne se fait jamais voler sa voix
            s.bypassReverbZones = true;
            return s;
        }

        private void Update()
        {
            if (reglages == null) return;
            Chercher();
            var photo = Photographier();
            sorties.Clear();
            regles.Pas(photo, Time.deltaTime, voix.isPlaying, sorties);
            foreach (var (signal, evenement) in sorties) Sonner(signal, evenement);
            // au menu, pendant le compte à rebours et à la fin (le jingle), plus personne ne parle
            bool enJeu = photo.PartieConnue && (photo.Phase == Phase.EnJeu || photo.Phase == Phase.Prolongation);
            if (voix.isPlaying && (!enJeu || !VersionAnnonceur.Voix)) voix.Stop();

            float v = ReglagesJoueur.Actuels.volumeVoix;
            voix.volume = reglages.volumeVoix * v;
            depart.volume = reglages.volumeDepart * ReglagesJoueur.Actuels.volumeEffets;
            bool parle = voix.isPlaying && v > 0f;
            float duree = parle ? reglages.dureeBaisse : reglages.dureeRetour;
            Baisse = Mathf.MoveTowards(Baisse, parle ? reglages.baisse : 1f,
                duree > 0f ? (1f - reglages.baisse) * Time.unscaledDeltaTime / duree : 1f);
        }

        private void Chercher()
        {
            if (Time.unscaledTime < prochaineRecherche) return;
            prochaineRecherche = Time.unscaledTime + Recherche;
            var reseau = PartieReseau.Actuelle;
            if (reseau != null && reseau.Deroulement != null)
            {
                if (deroulement != reseau.Deroulement) sacre = reseau.GetComponent<PartieCookieSacre>();
                deroulement = reseau.Deroulement;
            }
            if (deroulement == null) deroulement = FindAnyObjectByType<DeroulementPartie>();
            if (sacre == null) sacre = FindAnyObjectByType<PartieCookieSacre>();
        }

        private PhotoAnnonceur Photographier()
        {
            var p = new PhotoAnnonceur();
            if (MenuPrincipal.MenuVisible() || deroulement == null || deroulement.Regles == null) return p;
            p.PartieConnue = true;
            p.Phase = deroulement.Regles.Phase;
            p.Reste = deroulement.Regles.Reste;
            p.Gobelin = sacre != null && sacre.Regles != null && sacre.Regles.Etat == EtatCookieSacre.Gobelin;
            var ambiance = AmbianceMeteo.Actuelle;   // la même source que le ciel et le son de la météo
            p.Meteo = ambiance != null && ambiance.Annoncee != null ? ambiance.Annoncee : null;
            return p;
        }

        private void Sonner(SignalAnnonceur signal, object evenement)
        {
            bool note = signal == SignalAnnonceur.Note || signal == SignalAnnonceur.Partez;
            if (note ? !VersionAnnonceur.Depart : !VersionAnnonceur.Voix) return;
            AudioClip clip = signal switch
            {
                SignalAnnonceur.Note => reglages.note,
                SignalAnnonceur.Partez => reglages.partez,
                SignalAnnonceur.Gobelin => reglages.gobelin,
                SignalAnnonceur.Prolongation => reglages.prolongation,
                _ => reglages.Meteo(evenement as DefinitionEvenement),
            };
            if (clip == null) return;
            var source = note ? depart : voix;
            source.clip = clip;
            source.volume = note ? reglages.volumeDepart * ReglagesJoueur.Actuels.volumeEffets
                : reglages.volumeVoix * ReglagesJoueur.Actuels.volumeVoix;
            source.Play();
            Journal.Add(clip.name);
        }
    }
}
