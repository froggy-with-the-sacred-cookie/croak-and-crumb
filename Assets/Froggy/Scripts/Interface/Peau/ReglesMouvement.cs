using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>Un ressort amorti : il va vers sa cible, la dépasse un peu et se pose. Sans scène ni horloge.</summary>
    public struct Ressort
    {
        public float Valeur, Vitesse;

        public Ressort(float valeur)
        {
            Valeur = valeur;
            Vitesse = 0f;
        }

        /// <summary>
        /// Avance de « dt » secondes vers la cible. Fréquence en Hz ; amorti : 1 s'arrête net, 0,4 rebondit deux fois.
        /// Calculé par petits pas : la même allure à 30 et à 240 images par seconde, et jamais d'explosion après un gel.
        /// </summary>
        public void Avancer(float cible, float frequence, float amorti, float dt)
        {
            float w = 2f * Mathf.PI * frequence;
            for (float reste = Mathf.Min(dt, .1f); reste > 0f; reste -= Pas)
            {
                float h = Mathf.Min(Pas, reste);
                Vitesse += (-w * w * (Valeur - cible) - 2f * amorti * w * Vitesse) * h;
                Valeur += Vitesse * h;
            }
        }

        private const float Pas = 1f / 240f;

        public bool Pose(float cible) => Mathf.Abs(Valeur - cible) < .0006f && Mathf.Abs(Vitesse) < .02f;
    }

    /// <summary>
    /// Le mouvement des menus (12 décembre 2026, demandé par Florent : « tout ce qui rend l'UI plus vivante »). Tout suit un
    /// seul geste, le saut d'une grenouille : elle gonfle la gorge (survol), s'écrase (appui), s'envole et se reçoit (relâché).
    /// Durées d'après Docs/Recherches/menus-mouvement-2026-12-12.md : une réponse à la main tient sous 0,15 s pour l'appui
    /// et 0,3 s pour le reste, rien n'est linéaire, et rien ne fait attendre : un bouton se clique pendant qu'il arrive.
    /// </summary>
    public static class ReglesMouvement
    {
        public const float Couleurs = .18f, Nombre = .5f, Balayage = .45f, CascadeMax = .16f;

        /// <summary>Ce dont un bouton grossit au survol : 8 unités de chaque côté, quel que soit le bouton, 2 à 6 %.</summary>
        public static float Gonfle(Vector2 taille) => Mathf.Clamp(16f / Mathf.Max(1f, taille.x, taille.y), .02f, .06f);

        /// <summary>
        /// Avec le focus seul, il gonfle de moitié : l'anneau le montre déjà, et la souris qui passe dessus se voit encore
        /// (« Jouer » a le focus dès l'ouverture : sans ça, le survoler ne changeait rien à l'œil).
        /// </summary>
        public const float AuFocus = .5f;

        /// <summary>Ce dont il rapetisse quand on appuie.</summary>
        public static float Enfonce(Vector2 taille) => Mathf.Clamp(12f / Mathf.Max(1f, taille.x, taille.y), .02f, .05f);

        /// <summary>Appuyé, il s'étale : plus large et plus plat d'autant.</summary>
        public const float Ecrase = .035f;

        public static Vector2 Echelle(float taille, float ecrase) => new Vector2(taille * (1f + ecrase), taille * (1f - ecrase));

        /// <summary>
        /// De combien élargir la zone de clic d'un bouton plus petit qu'au repos, dans ses unités : sans ça, appuyer sur
        /// son bord l'écrase sous le pointeur, et le clic se perd.
        /// </summary>
        public static float Rattrapage(float cote, float echelle) => echelle > .01f && echelle < 1f ? cote * .5f * (1f / echelle - 1f) : 0f;

        /// <summary>Quand un élément arrive, en s : une onde part de là où l'on a cliqué et traverse l'écran.</summary>
        public static float Cascade(float distance) => Mathf.Min(CascadeMax, Mathf.Max(0f, distance) / 8000f);

        /// <summary>Départ vif, arrivée douce.</summary>
        public static float Sortie(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        /// <summary>Départ et arrivée doux : le balayage de couleur.</summary>
        public static float Doux(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Le « non » d'un bouton qui ne peut pas : il tourne la tête, en degrés, et s'arrête en moins de 0,45 s.</summary>
        public static float Non(float t, float largeur)
        {
            if (t < 0f || t >= DureeNon) return 0f;
            float ample = Mathf.Clamp(30f / Mathf.Max(1f, largeur) * Mathf.Rad2Deg, 2f, 6f);
            return ample * Mathf.Sin(t * 2f * Mathf.PI * 7.5f) * (1f - t / DureeNon);
        }

        public const float DureeNon = .42f;

        // ---------------------------------------------------------------- Le saut de la grenouille dans sa vitrine

        public const float Appel = .10f, Vol = .30f, Reception = .28f, DureeSaut = Appel + Vol + Reception;

        /// <summary>À cet instant du saut : la hauteur (0 à 1) et l'écrasement (positif : étalée, négatif : étirée).</summary>
        public static void Saut(float t, out float hauteur, out float ecrase)
        {
            hauteur = ecrase = 0f;
            if (t <= 0f || t >= DureeSaut) return;
            if (t < Appel) ecrase = .09f * Mathf.Sin(t / Appel * Mathf.PI * .5f);
            else if (t < Appel + Vol)
            {
                float u = (t - Appel) / Vol;
                hauteur = 4f * u * (1f - u);
                ecrase = -.06f * Mathf.Abs(1f - 2f * u);
            }
            else
            {
                float u = (t - Appel - Vol) / Reception;
                ecrase = .11f * Mathf.Cos(u * Mathf.PI * 2f) * (1f - u) * (1f - u);
            }
        }
    }
}
