using UnityEngine;

namespace Froggy.Deplacement
{
    /// <summary>
    /// Réglages propres au déplacement à la World of Warcraft (DeplacementWow). La course et le saut restent
    /// ceux de TemplateMovementSettings. Toutes PROVISOIRES.
    /// </summary>
    [CreateAssetMenu(fileName = "ReglagesWow", menuName = "Froggy/Vitrine/Réglages du déplacement à la WoW")]
    public class ReglagesWow : ScriptableObject
    {
        [Tooltip("Vitesse en reculant, en fraction de la course. PROVISOIRE (hypothèse : WoW recule à 4,5 m/s pour 7 en course).")]
        [Range(0f, 1f)] public float facteurRecul = 0.65f;

        [Tooltip("En diagonale, Froggy se tourne de cet angle vers sa course, en degrés. PROVISOIRE.")]
        [Range(0f, 90f)] public float angleDiagonale = 45f;

        [Tooltip("Comme WoW : en l'air, on garde l'élan pris au sol (plus de contrôle aérien). COUPÉ par défaut : Notion " +
                 "demande des sauts précis de nénuphar en nénuphar ; à trancher par l'équipe.")]
        public bool elanFigeEnLair;

        [Tooltip("Montée de marche : en marchant, Froggy monte sur un rebord jusqu'à cette hauteur, en m (pierres de gué, " +
                 "planches, bords de pont). 0 la coupe (comportement d'avant). PROVISOIRE (9 décembre 2026 : sans elle, " +
                 "la boîte à fond plat de Froggy butait sur tout rebord, même d'1 cm).")]
        [Range(0f, 0.5f)] public float hauteurMarche = 0.2f;

        [Tooltip("Toujours courir (11 décembre 2026, choix de Florent : « c'est une course ») : à la manette, au-delà du " +
                 "seuil, Froggy va à pleine vitesse au lieu de suivre l'inclinaison du stick. Décoché : comme avant.")]
        public bool coursePleine = true;

        [Tooltip("Inclinaison du stick (0 à 1) à partir de laquelle Froggy court à pleine vitesse ; en dessous, petits " +
                 "ajustements. PROVISOIRE.")]
        [Range(0.05f, 1f)] public float seuilCoursePleine = 0.3f;
    }
}
