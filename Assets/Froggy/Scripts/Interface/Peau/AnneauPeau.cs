using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Un anneau qui entoure son parent : il arrive en se resserrant, respire à peine tant qu'il est là (on le retrouve d'un
    /// coup d'œil à la manette), et s'efface. Le focus (FocusPeau) et le skin regardé dans la boutique.
    /// </summary>
    public sealed class AnneauPeau : MonoBehaviour
    {
        private Image image;
        private Color couleur;
        private float marge, alpha, depuis;
        private Ressort ecart;
        private bool montre;

        public static AnneauPeau Poser(string nom, Transform parent, Color couleur, float finesse, float marge)
        {
            Image i = FabriqueMenu.Arrondi(nom, parent, false, couleur, finesse);
            FabriqueMenu.Etirer(i.rectTransform);
            var a = i.gameObject.AddComponent<AnneauPeau>();
            a.image = i;
            a.couleur = couleur;
            a.marge = marge;
            a.Appliquer();
            return a;
        }

        public Color Couleur
        {
            get => couleur;
            set
            {
                couleur = value;
                Appliquer();
            }
        }

        public void Montrer(bool oui)
        {
            bool anime = MouvementPeau.Dose > 0f && isActiveAndEnabled;
            if (oui == montre && anime) return;
            if (oui && !montre)
            {
                depuis = 0f;
                if (anime && alpha < .2f) ecart = new Ressort(18f);
            }
            montre = oui;
            if (!anime)
            {
                ecart = new Ressort(0f);
                alpha = oui ? 1f : 0f;
            }
            Appliquer();
        }

        private void OnDisable()
        {
            ecart = new Ressort(0f);
            alpha = montre ? 1f : 0f;
            Appliquer();
        }

        private void Update()
        {
            if (!montre && alpha <= 0f) return;
            float dose = MouvementPeau.Dose, dt = MouvementPeau.Dt;
            if (dose <= 0f)
            {
                Montrer(montre);
                return;
            }
            depuis += dt;
            alpha = Mathf.MoveTowards(alpha, montre ? 1f : 0f, dt / (montre ? .06f : .1f));
            ecart.Avancer(montre ? 0f : 10f, 5.5f, MouvementPeau.Amorti(.5f, dose), dt);
            Appliquer(1.6f * dose * Mathf.Sin(depuis * 2f * Mathf.PI / 1.8f) * Mathf.Clamp01(depuis - .6f));
        }

        private void Appliquer(float souffle = 0f)
        {
            if (image == null) return;
            image.enabled = alpha > 0f;
            image.color = new Color(couleur.r, couleur.g, couleur.b, couleur.a * alpha);
            float m = marge + ecart.Valeur + souffle;
            image.rectTransform.offsetMin = new Vector2(-m, -m);
            image.rectTransform.offsetMax = new Vector2(m, m);
        }
    }
}
