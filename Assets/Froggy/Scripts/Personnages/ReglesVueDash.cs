using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Ce qui se voit d'un dash (11 décembre 2026, demandé par Florent : « de vrais effets visuels comme la torgnole »),
    /// en C# pur. Toutes les valeurs sont PROVISOIRES, à juger en jeu. Les tailles sont en part de la hauteur de la
    /// Froggy : tout suit la taille de l'espèce. Chaque élément se coupe dans Froggy ▸ Dash ▸ Effets (VersionDash).
    /// - Le départ : une bouffée de poussière en éventail derrière les pieds, qui poussent le sol (dos au dash).
    /// - Pendant le geste : des images rémanentes, la silhouette laissée en arrière à la couleur du joueur, qui
    ///   s'effacent ; et des traits de vitesse autour du corps, plus serrés et plus longs que ceux de l'élan.
    /// - L'arrivée, s'il n'y a pas eu de choc : un petit dérapage, de la poussière devant les pieds qui freinent.
    /// - Le choc : celui de la torgnole (RetourCoup, CartoonCoup), au poids de ReglesImpact.Bousculade ou
    ///   ReglesImpact.Assommement.
    /// </summary>
    public static class ReglesVueDash
    {
        /// <summary>Les images rémanentes : à quels moments du geste elles se posent (part de sa durée), leur vie en s,
        /// leur opacité au départ, et combien la couleur du joueur s'éclaircit vers le crème (0 : la couleur pure).</summary>
        public static readonly float[] MomentsRemanentes = { 0.1f, 0.4f, 0.7f };
        public const float VieRemanente = 0.24f, OpaciteRemanente = 0.5f, ClarteRemanente = 0.45f;

        /// <summary>
        /// Une image rémanente ne se montre qu'après ce temps (s) : posée là où est la Froggy, elle la teintait un instant
        /// (vu sur capture le 11 décembre 2026) ; à 20 m/s, elle apparaît une fois le corps parti d'un mètre.
        /// </summary>
        public const float RetardRemanente = 0.05f;

        /// <summary>
        /// La part d'opacité des images rémanentes de sa propre Froggy : la caméra du jeu, derrière elle, les voit entre
        /// elle et le joueur. PROVISOIRE.
        /// </summary>
        public const float PartSienne = 0.4f;

        /// <summary>Les traits de vitesse : combien sur tout le geste, leur vie en s, leur largeur, leur longueur (en
        /// largeurs) et la part de la vitesse du dash qu'ils gardent (ils restent en arrière).</summary>
        public const int TraitsParDash = 10;
        public const float VieTrait = 0.22f, LargeurTrait = 0.04f, LongueurTrait = 26f, PartHeritee = 0.25f;

        /// <summary>La poussière du départ : combien de bouffées (de, à), l'ouverture de l'éventail (degrés de part et
        /// d'autre de l'arrière), leur vitesse (hauteurs par seconde), leur taille et leur vie.</summary>
        public const int DepartMin = 5, DepartMax = 7;
        public const float OuvertureDepart = 65f, VitesseDepart = 1.3f, TailleDepart = 0.2f, VieDepart = 0.45f;

        /// <summary>Le dérapage de l'arrivée : moins de bouffées, devant les pieds, plus petites.</summary>
        public const int ArriveeMin = 3, ArriveeMax = 4;
        public const float OuvertureArrivee = 45f, VitesseArrivee = 0.8f, TailleArrivee = 0.15f, VieArrivee = 0.38f;

        /// <summary>
        /// L'opacité d'une image rémanente t secondes après sa pose (avant le camouflage) : rien pendant RetardRemanente,
        /// puis pleine, et elle s'efface en douceur (skill rendu-vivant : rien ne s'éteint d'un coup).
        /// </summary>
        public static float Remanente(float t)
        {
            t -= RetardRemanente;
            if (t < 0f || t >= VieRemanente) return 0f;
            float u = 1f - t / VieRemanente;
            return OpaciteRemanente * u * u;
        }

        /// <summary>Vrai quand une image rémanente posée il y a t secondes a fini (retard et vie passés).</summary>
        public static bool RemanenteFinie(float t) => t >= RetardRemanente + VieRemanente;

        /// <summary>La couleur d'une image rémanente : celle du joueur, éclaircie vers le crème.</summary>
        public static Color CouleurRemanente(Color joueur, float alpha)
        {
            Color c = Color.Lerp(joueur, new Color(1f, 0.97f, 0.88f), ClarteRemanente);
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        /// <summary>Combien d'images rémanentes sont dues « t » secondes après le départ d'un geste de « duree » s.</summary>
        public static int RemanentesDues(float t, float duree)
        {
            int n = 0;
            foreach (float m in MomentsRemanentes) if (m * duree <= t) n++;
            return n;
        }

        /// <summary>L'angle (degrés, autour de l'arrière ou de l'avant) de la bouffée i sur n, d'un éventail de
        /// « ouverture » degrés de part et d'autre, plus « ecart » (entre -1 et 1) d'un dixième d'ouverture.</summary>
        public static float AngleEventail(int i, int n, float ouverture, float ecart) =>
            ((i + 0.5f) / Mathf.Max(1, n) * 2f - 1f) * ouverture + Mathf.Clamp(ecart, -1f, 1f) * ouverture * 0.1f;
    }
}
