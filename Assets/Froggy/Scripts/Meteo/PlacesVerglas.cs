using System.Collections.Generic;
using Froggy.Arene;
using UnityEngine;

namespace Froggy.Meteo
{
    /// <summary>
    /// Cherche dans l'arène où une plaque de verglas peut se poser (ReglesVerglas) : un sol plat, sans rien dessus (ni pierre,
    /// ni lanterne, ni tronc, ni pont), à pied sec de l'étang et loin du départ des joueurs. Sondé par des rayons, une seule
    /// fois, à l'annonce, par la machine qui décide. L'emprise est celle des repères du Bâtisseur : rien à régler par arène.
    /// </summary>
    public static class PlacesVerglas
    {
        public const float LoinDesDeparts = 3f;      // m entre le bord de la plaque et un repère de joueur
        public const float LoinDeLEau = 1.5f;        // m entre le bord et l'eau : on ne glisse pas dedans sans l'avoir cherché
        private const float Creux = 0.08f;           // m : au-delà, ce n'est plus le même sol
        private const float Plat = 0.985f;           // 10°

        private static readonly RaycastHit[] touches = new RaycastHit[24];
        private static readonly Collider[] poses = new Collider[32];

        public static void Tirer(int graine, DefinitionEvenement fiche, List<Vector4> plaques)
        {
            plaques.Clear();
            if (fiche.plaquesDeVerglas <= 0) return;
            var reperes = RepereArene.Actifs();
            if (reperes.Count == 0) return;
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            var departs = new List<Vector3>();
            foreach (var r in reperes)
            {
                Vector3 p = r.transform.position;
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
                if (r.sorte == RepereArene.Sorte.Joueur) departs.Add(p);
            }
            float eau = NiveauEau();
            ReglesVerglas.Placer(graine, fiche.plaquesDeVerglas, fiche.rayonPlaqueMin, fiche.rayonPlaqueMax,
                Rect.MinMaxRect(x0, z0, x1, z1), (x, z, r) => Sol(x, z, r, departs, eau), plaques);
        }

        /// <summary>La hauteur du sol si une plaque tient ici, sinon NaN.</summary>
        public static float Sol(float x, float z, float rayon, List<Vector3> departs, float eau)
        {
            foreach (var d in departs)
            {
                float dx = d.x - x, dz = d.z - z, ecart = rayon + LoinDesDeparts;
                if (dx * dx + dz * dz < ecart * ecart) return float.NaN;
            }
            if (!Toucher(x, z, out float y, out float plat) || plat < Plat || y < eau + 0.03f) return float.NaN;
            if (!Cercle(x, z, rayon, 12, y, eau, true) || !Cercle(x, z, rayon * 0.5f, 8, y, eau, true)
                || !Cercle(x, z, rayon + LoinDeLEau, 12, y, eau, false)) return float.NaN;
            // ce qui est mince passe entre les rayons : une clôture, un bambou (vu sur capture, 12 décembre 2026)
            int n = Physics.OverlapBoxNonAlloc(new Vector3(x, y + 0.7f, z), new Vector3(rayon * 0.9f, 0.5f, rayon * 0.9f), poses,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (poses[i].attachedRigidbody == null) return float.NaN;
            return y;
        }

        private static bool Cercle(float x, float z, float rayon, int points, float y, float eau, bool lisse)
        {
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2f / points;
                if (!Toucher(x + Mathf.Cos(a) * rayon, z + Mathf.Sin(a) * rayon, out float h, out float plat)) return false;
                if (h < eau + 0.03f) return false;
                if (lisse && (plat < Plat || Mathf.Abs(h - y) > Creux)) return false;
            }
            return true;
        }

        // le premier décor rencontré en descendant ; les Froggy et ce qui bouge (un corps) ne comptent pas
        private static bool Toucher(float x, float z, out float y, out float plat)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(x, 30f, z), Vector3.down, touches, 60f, ~0, QueryTriggerInteraction.Ignore);
            y = float.MinValue;
            plat = 0f;
            for (int i = 0; i < n; i++)
            {
                if (touches[i].rigidbody != null || touches[i].point.y <= y) continue;
                y = touches[i].point.y;
                plat = touches[i].normal.y;
            }
            return y > float.MinValue;
        }

        private static float NiveauEau()
        {
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
                if (r.sharedMaterial != null && r.sharedMaterial.shader.name.StartsWith("Froggy/Eau")) return r.bounds.center.y;
            return float.MinValue;
        }
    }
}
