using UnityEngine;

namespace Froggy.Regles
{
    /// <summary>Réglages de la torgnole (P4-10). La recharge vient de la carte ; le reste est PROVISOIRE.</summary>
    [CreateAssetMenu(fileName = "ReglagesTorgnole", menuName = "Froggy/Règles/Réglages de la torgnole")]
    public class ReglagesTorgnole : ScriptableObject
    {
        [Tooltip("Temps avant de pouvoir refrapper, en s, coup raté compris. P4-10 : 5 s.")]
        [Min(0f)] public float recharge = 5f;

        [Tooltip("Recharge après un coup raté de près (une rivale à moins de « distance de près »), en s, au plus la " +
                 "recharge. Décision de Florent du 11/12/2026 ; le chiffre est PROVISOIRE (Docs/Equilibrage, série « torgnole »).")]
        [Min(0f)] public float rechargeRateDePres = 2f;

        [Tooltip("Un coup raté est « de près » si une rivale était à moins de cette distance à plat, en m (la portée est " +
                 "de 1,6 m). 0 : comme avant, recharge entière même raté de près. PROVISOIRE.")]
        [Min(0f)] public float distanceRateDePres = 3f;

        [Tooltip("Distance à plat jusqu'où le coup touche, en m (Froggy fait 1 m de large). PROVISOIRE.")]
        [Min(0f)] public float portee = 1.6f;

        [Tooltip("Demi-angle du cône devant Froggy où le coup touche, en degrés. PROVISOIRE.")]
        [Range(0f, 180f)] public float demiAngle = 60f;

        [Tooltip("Écart de hauteur maximal avec la cible, en m (pas de coup à travers un étage). PROVISOIRE.")]
        [Min(0f)] public float hauteur = 1.2f;

        [Tooltip("Vitesse donnée à la cible touchée, à l'opposé du frappeur, en m/s : le recul dit « touché ». PROVISOIRE.")]
        [Min(0f)] public float recul = 4f;

        [Tooltip("Le cookie lâché tombe du côté du frappeur (il le reprend en passant) au lieu de derrière la cible : la " +
                 "torgnole devient un vol. Faux : comme avant. PROPOSITION B d'équilibrage (Docs/Equilibrage), à TRANCHER.")]
        public bool lacherVersFrappeur;
    }
}
