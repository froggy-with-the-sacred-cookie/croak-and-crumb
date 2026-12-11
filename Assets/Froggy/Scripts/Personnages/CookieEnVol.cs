using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Un cookie lâché qui tombe de la tête (11 décembre 2026, demande de Florent : « voir le cookie tomber de sa tête,
    /// actuellement il se téléporte de sa tête au sol »). Une copie inerte du cookie porté part du sommet de la pile,
    /// à sa place exacte, et retombe en cloche jusqu'au point de chute (ReglesImpact.PointDuVol : avance régulière,
    /// hauteur en parabole, comme un objet lancé), en tournant sur lui-même et en prenant la taille du cookie au sol ;
    /// à l'arrivée il disparaît et le cookie au sol (gardé caché par PartieCookies.RetenirAuSol) apparaît. Rien que du
    /// dessin : la règle a posé le cookie au sol dès le coup.
    /// </summary>
    public sealed class CookieEnVol : MonoBehaviour
    {
        private Vector3 depart, arrivee, axe;
        private Quaternion rotation;
        private float tailleDepart, tailleArrivee, duree, age, tours;

        /// <summary>La part du vol déjà faite, de 0 à 1.</summary>
        public float Fraction => duree > 0f ? Mathf.Clamp01(age / duree) : 1f;

        /// <summary>
        /// Lance un vol : « gabarit » est le cookie porté (1 m de diamètre, posé sur son dessous, « epaisseur » de haut),
        /// « depart », « orientation » et « taille » sont ceux du cookie du haut de la pile ; il arrive au centre
        /// « arrivee » à la taille « tailleArrivee », en « duree » secondes.
        /// </summary>
        public static CookieEnVol Lancer(GameObject gabarit, float epaisseur, Vector3 depart, Quaternion orientation, float taille,
            Vector3 arrivee, float tailleArrivee, float duree, float tours)
        {
            var racine = new GameObject("Cookie lâché (en vol)");
            var vol = racine.AddComponent<CookieEnVol>();
            if (gabarit != null)
            {
                var copie = Instantiate(gabarit, racine.transform);
                copie.name = "Cookie";
                copie.transform.localPosition = Vector3.down * (0.5f * epaisseur);   // tourne autour de son centre
                copie.transform.localRotation = Quaternion.identity;
                copie.transform.localScale = Vector3.one;
                copie.SetActive(true);
            }
            vol.depart = depart + orientation * Vector3.up * (0.5f * epaisseur * taille);
            vol.arrivee = arrivee;
            vol.rotation = orientation;
            vol.tailleDepart = taille;
            vol.tailleArrivee = tailleArrivee > 0f ? tailleArrivee : taille;
            vol.duree = duree;
            vol.tours = tours;
            Vector3 plat = arrivee - depart;
            plat.y = 0f;
            // il bascule vers l'avant de sa course, comme une pièce lancée
            vol.axe = plat.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, plat.normalized) : Vector3.right;
            vol.Avancer(0f);
            return vol;
        }

        private void Update() => Avancer(Time.deltaTime);

        /// <summary>Le temps avance (un test l'appelle hors jeu). À la fin du vol, il disparaît.</summary>
        public void Avancer(float dt)
        {
            age += dt;
            float u = Fraction;
            transform.SetPositionAndRotation(ReglesImpact.PointDuVol(depart, arrivee, u, ReglesImpact.HauteurVol),
                Quaternion.AngleAxis(360f * tours * u, axe) * rotation);
            transform.localScale = Vector3.one * Mathf.Lerp(tailleDepart, tailleArrivee, u * u);
            if (u < 1f) return;
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }
}
