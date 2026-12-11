using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Les images de l'impact de la torgnole, dessinées ici (rien à importer) : le point et l'anneau de l'éclat (RetourCoup),
    /// et les éléments cartoon (11 décembre 2026, CartoonCoup) : les deux étoiles d'impact, l'étoile qui tourne au-dessus
    /// de la tête, la traînée des traits de vitesse et la bouffée de poussière.
    /// Les étoiles ont un contour sombre et un cœur clair, pas blanc (skill rendu-vivant : ce qui luit ne se peint pas en
    /// blanc) : elles se lisent en niveaux de gris, sur l'herbe comme sur l'eau.
    /// Le matériau est celui des balises de cookies (Particles/Unlit, mélange alpha, gardé au build par Resources).
    /// </summary>
    public static class DessinsCoup
    {
        private static Texture2D point, anneau, etourdi, trait, bouffee;
        private static readonly Texture2D[] etoiles = new Texture2D[ReglesImpact.EtoilesImpact.Length];
        private static readonly Dictionary<Texture2D, Material> materiaux = new Dictionary<Texture2D, Material>();

        public static Texture2D Point => point != null ? point : point = Rond("Éclat (point)", 64, d => Mathf.Clamp01(1f - d * d));

        public static Texture2D Anneau => anneau != null ? anneau : anneau = Rond("Éclat (anneau)", 64,
            d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.16f) * (d < 1f ? 1f : 0f));

        /// <summary>L'étoile d'impact numéro « i » (ReglesImpact.EtoilesImpact) : cœur crème, bord jaune, contour brun-rouge.</summary>
        public static Texture2D EtoileImpact(int i)
        {
            i = Mathf.Clamp(i, 0, etoiles.Length - 1);
            if (etoiles[i] != null) return etoiles[i];
            var (branches, creux) = ReglesImpact.EtoilesImpact[i];
            return etoiles[i] = Etoile("Étoile d'impact " + (i + 1), branches, creux, false, 0.12f,
                new Color(1f, 0.95f, 0.72f), new Color(1f, 0.78f, 0.22f), new Color(0.5f, 0.16f, 0.06f));
        }

        /// <summary>L'étoile qui tourne au-dessus de la tête : jaune, contour brun, cinq branches égales.</summary>
        public static Texture2D Etourdi => etourdi != null ? etourdi : etourdi = Etoile("Étoile d'étourdi",
            ReglesImpact.BranchesEtourdi, ReglesImpact.CreuxEtourdi, true, 0.17f,
            new Color(1f, 0.93f, 0.5f), new Color(1f, 0.76f, 0.12f), new Color(0.32f, 0.14f, 0.05f));

        /// <summary>La traînée des traits de vitesse : pleine au milieu, douce sur les bords (v : la largeur).</summary>
        public static Texture2D Trait
        {
            get
            {
                if (trait != null) return trait;
                const int l = 32, h = 16;
                var t = Nouvelle("Trait de vitesse", l, h);
                var px = new Color32[l * h];
                for (int y = 0; y < h; y++)
                {
                    float v = (y + .5f) / h * 2f - 1f;
                    byte a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01((1f - Mathf.Abs(v)) * 2.2f));
                    for (int x = 0; x < l; x++) px[y * l + x] = new Color32(255, 255, 255, a);
                }
                t.SetPixels32(px);
                t.Apply(false, true);
                return trait = t;
            }
        }

        /// <summary>Une bouffée de poussière : un rond bosselé, plus clair au milieu (la teinte vient de la particule).</summary>
        public static Texture2D Bouffee
        {
            get
            {
                if (bouffee != null) return bouffee;
                const int n = 64;
                var t = Nouvelle("Bouffée de poussière", n, n);
                var px = new Color[n * n];
                float aa = 3f / n;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                        float bord = 0.78f + 0.08f * Mathf.Sin(5f * a) + 0.05f * Mathf.Sin(3f * a + 1f);
                        float alpha = Mathf.Clamp01((bord - d) / aa) * Mathf.Lerp(0.95f, 0.7f, Mathf.Clamp01(d / bord));
                        float clair = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01(d / bord));
                        px[y * n + x] = new Color(clair, clair, clair, alpha);
                    }
                t.SetPixels(px);
                t.Apply(false, true);
                return bouffee = t;
            }
        }

        /// <summary>Le matériau d'une de ces images (une copie par image, sans tri des faces : les quads se voient des deux côtés).</summary>
        public static Material Materiau(Texture2D texture)
        {
            if (materiaux.TryGetValue(texture, out var m) && m != null) return m;
            var modele = Resources.Load<Material>("BaliseCookie");
            m = modele != null ? new Material(modele) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.name = "Impact : " + texture.name;
            m.hideFlags = HideFlags.DontSave;
            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Cull", 0f);
            materiaux[texture] = m;
            return m;
        }

        // ── le dessin ──

        private static Texture2D Nouvelle(string nom, int l, int h) =>
            new Texture2D(l, h, TextureFormat.RGBA32, false) { name = nom, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };

        private static Texture2D Rond(string nom, int n, System.Func<float, float> alpha)
        {
            var t = Nouvelle(nom, n, n);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                    float a = alpha(Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * a));
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // une étoile pleine : contour sombre d'épaisseur « contour » (en part du rayon du bout), puis le bord, puis le cœur
        private static Texture2D Etoile(string nom, int branches, float creux, bool reguliere, float contour,
            Color coeur, Color bord, Color trait_)
        {
            const int n = 128;
            const float rayon = 0.96f;   // une marge pour le contour adouci
            var t = Nouvelle(nom, n, n);
            var px = new Color[n * n];
            float aa = 2.5f / n;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float r = rayon * ReglesImpact.BordEtoile(Mathf.Atan2(dy, dx) + Mathf.PI * 0.5f, branches, creux, reguliere);
                    float dedans = r - d;                                    // > 0 dans l'étoile
                    float alpha = Mathf.Clamp01(dedans / aa);
                    float vers = Mathf.Clamp01((dedans - contour * rayon * 0.5f) / aa);   // 0 dans le contour, 1 au-delà
                    Color c = Color.Lerp(bord, coeur, Mathf.Clamp01(1f - d / Mathf.Max(0.01f, r)) * 1.4f);
                    c = Color.Lerp(trait_, c, vers);
                    c.a = alpha;
                    px[y * n + x] = c;
                }
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }
    }
}
