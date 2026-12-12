using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Une forme souple pleine, sans image : une courbe fermée qui passe par ses points (Catmull-Rom), découpée en
    /// triangles, au bord lissé. Les points se donnent depuis l'ancre, en unités de l'écran de référence, y vers le haut.
    /// </summary>
    public sealed class FormePeau : MaskableGraphic
    {
        private const int Pas = 12;
        private const float Lisse = .8f;

        private Vector2[] points = new Vector2[0];
        private List<Vector2> contour;

        public static FormePeau Creer(string nom, Transform parent, Vector2 ancre, Color couleur, params Vector2[] points)
        {
            var f = new GameObject(nom, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<FormePeau>();
            f.transform.SetParent(parent, false);
            RectTransform r = f.rectTransform;
            r.anchorMin = r.anchorMax = ancre;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = Vector2.zero;
            f.points = points;
            f.color = couleur;
            f.raycastTarget = false;
            return f;
        }

        /// <summary>Une tache : une ellipse irrégulière, toujours la même pour une même graine.</summary>
        public static FormePeau Tache(string nom, Transform parent, Vector2 ancre, Color couleur, Vector2 centre, Vector2 rayons,
            int graine, float ecart = .15f)
        {
            var hasard = new System.Random(graine);
            var pts = new Vector2[7];
            float tour = (float)hasard.NextDouble() * 3f;
            for (int i = 0; i < pts.Length; i++)
            {
                float a = tour + i * Mathf.PI * 2f / pts.Length;
                float e = 1f + ecart * (2f * (float)hasard.NextDouble() - 1f);
                pts[i] = centre + new Vector2(rayons.x * e * Mathf.Cos(a), rayons.y * e * Mathf.Sin(a));
            }
            return Creer(nom, parent, ancre, couleur, pts);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points == null || points.Length < 3) return;
            contour ??= Courbe(points);
            int n = contour.Count;
            Color32 plein = color, vide = new Color(color.r, color.g, color.b, 0f);
            for (int i = 0; i < n; i++)
            {
                // la normale vers l'extérieur (contour dans le sens inverse des aiguilles d'une montre)
                Vector2 d = (contour[(i + 1) % n] - contour[(i + n - 1) % n]).normalized;
                var dehors = new Vector2(d.y, -d.x) * Lisse;
                vh.AddVert(contour[i] - dehors, plein, Vector2.zero);
                vh.AddVert(contour[i] + dehors, vide, Vector2.zero);
            }
            foreach (int t in Triangles(contour)) tri.Add(t * 2);
            for (int i = 0; i < tri.Count; i += 3) vh.AddTriangle(tri[i], tri[i + 1], tri[i + 2]);
            tri.Clear();
            for (int i = 0; i < n; i++)
            {
                int a = i * 2, b = (i + 1) % n * 2;
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        private readonly List<int> tri = new List<int>();

        /// <summary>La courbe fermée qui passe par ces points, dans le sens inverse des aiguilles d'une montre.</summary>
        public static List<Vector2> Courbe(Vector2[] p)
        {
            int k = p.Length;
            var l = new List<Vector2>(k * Pas);
            for (int i = 0; i < k; i++)
            {
                Vector2 a = p[(i + k - 1) % k], b = p[i], c = p[(i + 1) % k], d = p[(i + 2) % k];
                for (int j = 0; j < Pas; j++)
                {
                    float t = j / (float)Pas;
                    l.Add(.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            }
            if (Aire(l) < 0f) l.Reverse();
            return l;
        }

        private static float Aire(List<Vector2> l)
        {
            float s = 0f;
            for (int i = 0; i < l.Count; i++) s += Croix(l[i], l[(i + 1) % l.Count]);
            return s * .5f;
        }

        private static float Croix(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>Découpe un polygone simple en triangles, une oreille à la fois.</summary>
        public static List<int> Triangles(List<Vector2> p)
        {
            var reste = new List<int>(p.Count);
            for (int i = 0; i < p.Count; i++) reste.Add(i);
            var t = new List<int>((p.Count - 2) * 3);
            int i0 = 0, echecs = 0;
            while (reste.Count > 3 && echecs < reste.Count)
            {
                int n = reste.Count;
                int a = reste[(i0 + n - 1) % n], b = reste[i0 % n], c = reste[(i0 + 1) % n];
                if (Oreille(p, reste, a, b, c))
                {
                    t.Add(a); t.Add(b); t.Add(c);
                    reste.RemoveAt(i0 % n);
                    echecs = 0;
                    i0 = (i0 + 1) % reste.Count;   // on avance : des triangles moins effilés
                }
                else
                {
                    i0 = (i0 + 1) % n;
                    echecs++;
                }
            }
            if (reste.Count == 3) t.AddRange(reste);
            return t;
        }

        private static bool Oreille(List<Vector2> p, List<int> reste, int a, int b, int c)
        {
            Vector2 A = p[a], B = p[b], C = p[c];
            if (Croix(B - A, C - B) < 0f) return false;
            foreach (int i in reste)
            {
                if (i == a || i == b || i == c) continue;
                Vector2 q = p[i];
                if (Croix(B - A, q - A) > 0f && Croix(C - B, q - B) > 0f && Croix(A - C, q - C) > 0f) return false;
            }
            return true;
        }
    }
}
