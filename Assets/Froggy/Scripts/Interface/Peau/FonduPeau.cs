using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>Un dessin qui change de couleur en fondu : la boutique prend celles du skin regardé.</summary>
    public sealed class FonduPeau : MonoBehaviour
    {
        private Graphic cible;
        private Color depart, arrivee;
        private float temps = -1f;

        /// <summary>Vers cette couleur ; tout de suite si les menus ne bougent pas, ou si le dessin n'est pas à l'écran.</summary>
        public static void Vers(Graphic g, Color c)
        {
            bool la = g.TryGetComponent(out FonduPeau f);
            if (MouvementPeau.Dose <= 0f || !g.isActiveAndEnabled)
            {
                if (la) f.temps = -1f;
                g.color = c;
                return;
            }
            if (la && f.temps >= 0f ? f.arrivee == c : g.color == c) return;
            if (!la) f = g.gameObject.AddComponent<FonduPeau>();
            f.cible = g;
            f.depart = g.color;
            f.arrivee = c;
            f.temps = 0f;
        }

        /// <summary>Un voile qui vient d'être affiché monte depuis rien.</summary>
        public static void Apparaitre(Graphic g)
        {
            if (MouvementPeau.Dose <= 0f || !g.isActiveAndEnabled) return;
            Color c = g.color;
            g.color = new Color(c.r, c.g, c.b, 0f);
            Vers(g, c);
        }

        private void OnDisable()
        {
            if (temps >= 0f) cible.color = arrivee;
            temps = -1f;
        }

        private void Update()
        {
            if (temps < 0f) return;
            temps += MouvementPeau.Dt;
            float t = temps / ReglesMouvement.Couleurs;
            cible.color = Color.Lerp(depart, arrivee, ReglesMouvement.Sortie(t));
            if (t >= 1f) temps = -1f;
        }
    }
}
