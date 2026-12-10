using UnityEngine;

namespace Froggy.Audio
{
    /// <summary>
    /// Les morceaux et le dosage de la musique (P6-08). Deux versions, deux fichiers :
    /// - ReglagesMusique (Chemin) : la musique générée avec Sound Forge à partir du thème A « Jardin malicieux », choisi
    ///   par Florent le 19 novembre 2026, en quatre couches lues ensemble (partition Tools/musique/froggy_musique.py) ;
    /// - ReglagesMusique_ElevenLabs (CheminElevenLabs), jouée par défaut : les prises ElevenLabs choisies par Florent le
    ///   8 décembre 2026, en morceaux (intro puis boucle) ; la dernière minute est un autre morceau, enchaîné sur la
    ///   mesure (Tools/sons/boucles_musique.py, manifeste Audio/Musique/mus_v02_manifeste.json).
    /// Les morceaux remplis, ils remplacent le thème du menu et les couches. Les durées et volumes sont des PROPOSITIONS,
    /// à régler à l'oreille en jeu (P6-09 pour le mixage).
    /// </summary>
    [CreateAssetMenu(menuName = "Froggy/Audio/Réglages de la musique", fileName = "ReglagesMusique")]
    public sealed class ReglagesMusique : ScriptableObject
    {
        /// <summary>Le nom à charger par Resources : la version d'avant, en couches (Sound Forge).</summary>
        public const string Chemin = "ReglagesMusique";

        /// <summary>Le nom à charger par Resources : la version ElevenLabs, en morceaux.</summary>
        public const string CheminElevenLabs = "ReglagesMusique_ElevenLabs";

        /// <summary>Les réglages de la version demandée ; la version d'avant si la nouvelle manque.</summary>
        public static ReglagesMusique Charger(bool avant)
        {
            var r = avant ? null : Resources.Load<ReglagesMusique>(CheminElevenLabs);
            return r != null ? r : Resources.Load<ReglagesMusique>(Chemin);
        }

        /// <summary>
        /// Un morceau joué d'un bout : l'intro une fois, puis la boucle, enchaînée à l'échantillon. Les deux font des
        /// mesures entières à partir de la première barre ; l'intro peut commencer un peu avant (une levée).
        /// </summary>
        [System.Serializable]
        public sealed class Morceau
        {
            [Tooltip("Jouée une fois au départ ; vide, la boucle part tout de suite.")]
            public AudioClip intro;
            [Tooltip("Enchaînée après l'intro, puis en boucle.")]
            public AudioClip boucle;
            [Tooltip("Tempo mesuré du morceau, en battements par minute : les changements attendent sa barre de mesure.")]
            [Min(1f)] public float tempo = 120f;
            [Min(1)] public int tempsParMesure = 4;
            [Tooltip("Où tombe la première barre de mesure dans l'intro, en s (une levée la précède).")]
            [Min(0f)] public float premiereMesure;

            public bool Rempli => boucle != null;
            public double DureeMesure => tempsParMesure * 60d / tempo;
        }

        [Header("Menu")]
        [Tooltip("Le thème du menu, en boucle.")]
        public AudioClip menu;

        [Header("Partie (jardin japonais) : quatre couches de même longueur, lues ensemble en boucle")]
        public AudioClip ambiance;
        public AudioClip melodie;
        public AudioClip rythme;
        [Tooltip("S'ajoute dans la dernière minute et en prolongation.")]
        public AudioClip tension;

        [Tooltip("Tempo des couches, en battements par minute : la tension attend la mesure suivante pour entrer.")]
        [Min(1f)] public float tempo = 112f;
        [Min(1)] public int tempsParMesure = 4;

        [Header("Fin de partie")]
        public AudioClip victoire;
        public AudioClip defaite;
        [Tooltip("En boucle pendant que la barre d'XP monte sur l'écran de fin (VueHud). Vide : muette.")]
        public AudioClip monteeXp;
        [Tooltip("Joué à chaque niveau que la barre d'XP passe. Vide : muet.")]
        public AudioClip niveauGagne;

        [Header("Dosage (PROPOSITIONS)")]
        [Tooltip("Volume de la musique sous les effets, avant le réglage « Musique » du joueur.")]
        [Range(0f, 1f)] public float volume = .6f;

        [Tooltip("Temps restant, en s, sous lequel la tension entre.")]
        [Min(0f)] public float seuilDerniereMinute = 60f;

        [Tooltip("La tension ne ressort qu'au-dessus du seuil plus cette marge, en s (hystérésis).")]
        [Min(0f)] public float margeSortie = 5f;

        [Tooltip("Durée d'un fondu qui monte (menu, départ, mélodie), en s.")]
        [Min(0f)] public float fonduEntree = 1.5f;

        [Tooltip("Durée du fondu de la tension, en s : elle entre sans coupure.")]
        [Min(0f)] public float fonduTension = 2f;

        [Tooltip("Durée d'un fondu qui descend, en s.")]
        [Min(0f)] public float fonduSortie = 1f;

        [Tooltip("Durée du fondu du jardin quand la partie finit, en s (le jingle part tout de suite).")]
        [Min(0f)] public float fonduFin = .4f;

        [Tooltip("En morceaux : le morceau qui part s'efface en tant de s quand l'autre entre sur la barre.")]
        [Min(0f)] public float fonduBascule = .3f;

        [Header("Morceaux (ElevenLabs) : remplis, ils remplacent le thème du menu et les couches")]
        public Morceau morceauMenu = new Morceau();
        public Morceau morceauPartie = new Morceau();
        [Tooltip("Remplace celui de la partie dans la dernière minute et en prolongation.")]
        public Morceau morceauDerniereMinute = new Morceau();

        /// <summary>Vrai si la partie se joue en morceaux (ElevenLabs) plutôt qu'en couches.</summary>
        public bool EnMorceaux => morceauPartie != null && morceauPartie.Rempli;

        /// <summary>La durée d'une mesure des couches, en s.</summary>
        public double DureeMesure => tempsParMesure * 60d / tempo;

        /// <summary>Le morceau d'une couche du jardin, ou le thème du menu (null pour les voix des morceaux).</summary>
        public AudioClip Clip(Couche c) => c switch
        {
            Couche.Menu => menu,
            Couche.Ambiance => ambiance,
            Couche.Melodie => melodie,
            Couche.Rythme => rythme,
            Couche.Tension => tension,
            _ => null,
        };

        /// <summary>Le morceau d'une voix : menu, partie ou dernière minute (null pour une couche).</summary>
        public Morceau MorceauDe(Couche c) => c switch
        {
            Couche.Menu => morceauMenu,
            Couche.MorceauPartie => morceauPartie,
            Couche.MorceauDerniereMinute => morceauDerniereMinute,
            _ => null,
        };
    }
}
