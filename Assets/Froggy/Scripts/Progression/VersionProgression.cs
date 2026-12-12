using System;
using UnityEngine;

namespace Froggy.Progression
{
    /// <summary>
    /// Les bascules de la progression pour l'équipe (garde-fou 7, sur le modèle de VersionEspeces). « Espèces libres » :
    /// toutes les espèces se choisissent sans les débloquer, pour essayer sans compte ni cookies. Vrai par défaut dans
    /// l'éditeur (EditorPrefs, menu Froggy ▸ Progression ▸ Espèces libres) ; toujours faux dans un build. La case du
    /// menu de debug (EspecesLibresSession) vaut pour la partie en cours et n'écrit rien.
    /// </summary>
    public static class VersionProgression
    {
        private const string Cle = "Froggy.Progression.especesLibres";
        private static bool session;

        /// <summary>Levé quand une bascule change : les écrans qui montrent des cadenas se redessinent.</summary>
        public static event Action Change;

        public static bool EspecesLibres
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(Cle, true);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(Cle, value);
#endif
                Change?.Invoke();
            }
        }

        private const string CleSkins = "Froggy.Progression.skinsLibres";

        /// <summary>Tous les skins se portent sans les acheter (éditeur, menu Froggy ▸ Progression) ; faux par défaut.</summary>
        public static bool SkinsLibres
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(CleSkins, false);
#else
                return false;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(CleSkins, value);
#endif
                Change?.Invoke();
            }
        }

        public static bool EspecesLibresSession
        {
            get => session;
            set
            {
                if (session == value) return;
                session = value;
                Change?.Invoke();
            }
        }

        // sans rechargement du domaine à l'entrée en Play, la case et les abonnés d'avant resteraient
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Oublier()
        {
            session = false;
            Change = null;
        }
    }
}
