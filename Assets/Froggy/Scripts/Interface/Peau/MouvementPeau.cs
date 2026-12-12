using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>
    /// Combien les menus bougent : le réglage du joueur (Paramètres ▸ Confort ▸ Menus animés), coupé hors du jeu (tests) et
    /// par Froggy ▸ Menus ▸ Interface animée, qui rend l'interface d'avant, sans mouvement ni son (garde-fou 7). À 0, rien
    /// ne disparaît : l'anneau du focus, la taille au survol et les couleurs sont là tout de suite.
    /// </summary>
    public static class MouvementPeau
    {
        private const string Cle = "Froggy.Menus.mouvement";

        /// <summary>Un test l'impose ; null : la bascule.</summary>
        public static bool? Impose;

        public static bool Actif
        {
            get
            {
                if (Impose.HasValue) return Impose.Value;
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(Cle, true);
#else
                return true;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(Cle, value);
#endif
            }
        }

        /// <summary>De 0 (tout se pose d'un coup) à 1 (tel que réglé).</summary>
        public static float Dose => Doser(Actif, Application.isPlaying, Application.isPlaying ? ReglagesJoueur.Actuels.animationsMenus : 0f);

        public static float Doser(bool actif, bool enJeu, float reglage) => actif && enJeu ? Mathf.Clamp01(reglage) : 0f;

        /// <summary>Le temps de l'image, pause comprise (le solo fige le temps du jeu) ; une image longue ne saute pas l'animation.</summary>
        public static float Dt => Mathf.Min(Time.unscaledDeltaTime, 1f / 25f);

        /// <summary>L'amorti d'un ressort à cette dose : à demi, il rebondit moins ; à 0, il ne rebondit plus.</summary>
        public static float Amorti(float plein, float dose) => Mathf.Lerp(1f, plein, dose);
    }
}
