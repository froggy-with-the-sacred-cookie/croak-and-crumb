using Froggy.Especes;
using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>
    /// L'interface « La peau » (demandée par Florent le 12 décembre 2026, « quelque chose de neuf ») : tous les écrans
    /// prennent les couleurs et le motif de la grenouille du joueur. Vrai par défaut ; faux : les menus d'après les maquettes
    /// de Julien (garde-fou 7), par Froggy ▸ Menus ▸ Interface « La peau ». Gardé dans l'éditeur, toujours vrai dans un build.
    /// </summary>
    public static class ThemePeau
    {
        private const string Cle = "Froggy.Menus.peau";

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

        /// <summary>L'habit du joueur de cette machine : ses couleurs sont celles de l'interface.</summary>
        public static Habit Habit => ContenuSkins.De(ChoixEspece.Locale, ChoixSkin.Porte(ChoixEspece.Locale));

        /// <summary>Le ventre, un peu ombré : une rangée ou un bouton posé sur un panneau.</summary>
        public static Color Creux(Habit h, float part = .1f) => Color.Lerp(h.Ventre, h.Nuit, part);

        /// <summary>Rapport de contraste de deux couleurs (WCAG) : 4,5 au moins pour un texte.</summary>
        public static float Contraste(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + .05f) / (Mathf.Min(la, lb) + .05f);
        }

        private static float Luminance(Color c)
        {
            c = c.linear;
            return .2126f * c.r + .7152f * c.g + .0722f * c.b;
        }
    }
}
