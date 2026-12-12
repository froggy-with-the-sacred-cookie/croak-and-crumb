using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>
    /// Le motif de la peau respire : chaque tache gonfle un peu, à son rythme à elle (décalé d'après sa place, donc toujours
    /// le même et jamais d'accord avec la voisine). Seulement ce qui n'a pas de texte dessus : un fond qui bouge derrière un
    /// texte gêne la lecture (consigne Xbox 117).
    /// </summary>
    public sealed class SoufflePeau : MonoBehaviour
    {
        private RectTransform cible;
        private Vector2 repos, centre;
        private float periode, phase, ample;
        private bool pose = true;

        /// <summary>« centre » : le milieu du dessin vu depuis son pivot (une tache se dessine loin du sien).</summary>
        public static void Poser(RectTransform cible, Vector2 centre, float ample)
        {
            var s = cible.gameObject.AddComponent<SoufflePeau>();
            s.cible = cible;
            s.centre = centre;
            s.ample = ample;
            s.repos = cible.anchoredPosition;
            Vector2 p = s.repos + centre;
            float h = Mathf.Repeat(Mathf.Sin(p.x * 12.9898f + p.y * 78.233f) * 43758.55f, 1f);
            s.periode = 3.4f + 2f * h;
            s.phase = h * 6.28f;
        }

        private void Update()
        {
            float dose = MouvementPeau.Dose;
            if (dose <= 0f && pose) return;
            pose = dose <= 0f;
            float e = 1f + ample * dose * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI / periode + phase);
            cible.localScale = new Vector3(e, e, 1f);
            cible.anchoredPosition = repos + centre * (1f - e);
        }
    }
}
