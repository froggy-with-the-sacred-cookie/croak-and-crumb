using UnityEngine;

namespace Froggy.Objets
{
    /// <summary>
    /// Un objet qui attend d'être pris (8 décembre 2026) : il tourne sur lui-même et flotte doucement, pour se voir de loin
    /// et se distinguer du décor. Le mouvement est en sinus (accéléré et amorti), et chaque place a son départ et sa
    /// vitesse, tirés d'un hachage stable de son numéro : deux objets voisins ne battent jamais en phase (skill
    /// rendu-vivant). Seul le dessin bouge : le ramassage se mesure au centre de la place, pas à l'objet qui flotte.
    /// En apparaissant, l'objet grandit de rien à sa taille avec un léger rebond.
    /// </summary>
    public class ObjetFlottant : MonoBehaviour
    {
        [Tooltip("Tours par seconde, en degrés. PROVISOIRE.")]
        [SerializeField] private float rotation = 70f;
        [Tooltip("Amplitude de la flottaison, en m. PROVISOIRE.")]
        [SerializeField] private float amplitude = 0.12f;
        [Tooltip("Période de la flottaison, en s. PROVISOIRE.")]
        [SerializeField] private float periode = 2.2f;
        [Tooltip("Durée de l'apparition, en s.")]
        [SerializeField] private float dureeApparition = 0.35f;

        private float phase, vitesse = 1f, ne;
        private Vector3 origine;
        private bool origineLue;

        /// <summary>Décale départ et vitesse d'après le numéro de la place (stable d'une machine à l'autre).</summary>
        public void Dephaser(int numero)
        {
            uint h = (uint)numero * 2654435761u;
            h ^= h >> 15;
            phase = (h & 0xFFFF) / 65535f;
            vitesse = 0.85f + ((h >> 16) & 0xFF) / 255f * 0.3f;
        }

        private void OnEnable() => ne = Time.time;

        private void LateUpdate()
        {
            if (!origineLue) { origine = transform.localPosition; origineLue = true; }
            float t = Time.time * vitesse;
            transform.localPosition = origine + Vector3.up * (amplitude * Mathf.Sin((t / periode + phase) * 2f * Mathf.PI));
            transform.localRotation = Quaternion.Euler(0f, (t * rotation + phase * 360f) % 360f, 0f);
            float a = dureeApparition > 0f ? Mathf.Clamp01((Time.time - ne) / dureeApparition) : 1f;
            transform.localScale = Vector3.one * Rebond(a);
        }

        /// <summary>De 0 à 1 avec un léger dépassement (sortie en « back »).</summary>
        public static float Rebond(float a)
        {
            const float c = 1.70158f;
            float x = a - 1f;
            return 1f + (c + 1f) * x * x * x + c * x * x;
        }
    }
}
