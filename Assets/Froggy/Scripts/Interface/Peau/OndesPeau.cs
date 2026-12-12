using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Ce qui part d'un clic : une goutte tombe dans l'eau. Deux ronds et quelques éclats là où la souris a appuyé ; au clavier
    /// et à la manette, le contour du bouton qui s'éloigne. Sur un canevas à part, au-dessus des écrans : un clic qui change
    /// d'écran garde son onde. Il ne reçoit aucun clic. Tout est dans un seul maillage, refait tant qu'une onde vit.
    /// </summary>
    public sealed class OndesPeau : MaskableGraphic
    {
        private struct Onde
        {
            public Vector2 Centre, Demi;   // le demi-contour au départ (0 : un point)
            public float Rayon, Elan, Trait, Age, Duree;
            public Color Couleur;
        }

        private struct Eclat
        {
            public Vector2 Place, Vitesse;
            public float Rayon, Age, Duree;
            public Color Couleur;
        }

        private static OndesPeau actuel;
        private readonly List<Onde> ondes = new List<Onde>();
        private readonly List<Eclat> eclats = new List<Eclat>();
        private readonly System.Random hasard = new System.Random(7);

        /// <summary>Ondes et éclats en vie (sondes).</summary>
        public static int EnVie => actuel != null ? actuel.ondes.Count + actuel.eclats.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => actuel = null;

        private static OndesPeau Actuel()
        {
            if (actuel != null) return actuel;
            var objet = new GameObject("Ondes de l'interface", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(objet);
            var c = objet.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 250;   // au-dessus de la pause (200), sous l'écran de chargement (300)
            var s = objet.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920f, 1080f);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var dessin = new GameObject("Ondes", typeof(RectTransform), typeof(CanvasRenderer));
            dessin.transform.SetParent(objet.transform, false);
            actuel = dessin.AddComponent<OndesPeau>();
            actuel.raycastTarget = false;
            FabriqueMenu.Etirer(actuel.rectTransform);
            return actuel;
        }

        /// <summary>Un clic de souris à ce point de l'écran : un rond de chaque couleur (l'une se voit sur le bouton, l'autre autour).</summary>
        public static void Goutte(Vector2 ecran, Color dehors, Color dedans)
        {
            float dose = MouvementPeau.Dose;
            if (dose <= 0f) return;
            OndesPeau o = Actuel();
            Vector2 p = o.Ici(ecran);
            o.Rond(p, dehors, 96f, 9f, 0f, .40f, dose);
            o.Rond(p, dedans, 54f, 6f, .05f, .32f, dose);
            o.Eclater(p, dehors, 4, 300f, 7f, dose);
        }

        /// <summary>Une validation au clavier ou à la manette : le contour du bouton s'éloigne.</summary>
        public static void Tour(RectTransform bouton, Color couleur)
        {
            float dose = MouvementPeau.Dose;
            if (dose <= 0f || bouton == null) return;
            OndesPeau o = Actuel();
            bouton.GetWorldCorners(coins);
            Vector2 a = o.Ici(coins[0]), b = o.Ici(coins[2]), demi = (b - a) * .5f + Vector2.one * 10f;
            demi = new Vector2(Mathf.Abs(demi.x), Mathf.Abs(demi.y));
            o.ondes.Add(new Onde { Centre = (a + b) * .5f, Demi = demi, Rayon = Mathf.Min(demi.x, demi.y, 46f), Elan = 34f, Trait = 8f, Duree = .38f, Couleur = Doser(couleur, dose) });
        }

        /// <summary>Un achat, une grenouille débloquée : une grande gerbe de ses couleurs.</summary>
        public static void Gerbe(Vector2 ecran, Color a, Color b)
        {
            float dose = MouvementPeau.Dose;
            if (dose <= 0f) return;
            OndesPeau o = Actuel();
            Vector2 p = o.Ici(ecran);
            o.Rond(p, a, 330f, 22f, 0f, .6f, dose);
            o.Rond(p, b, 220f, 14f, .08f, .55f, dose);
            o.Eclater(p, a, 11, 900f, 17f, dose);
            o.Eclater(p, b, 9, 700f, 13f, dose);
        }

        private static readonly Vector3[] coins = new Vector3[4];

        private static Color Doser(Color c, float dose) => new Color(c.r, c.g, c.b, dose);

        private Vector2 Ici(Vector2 ecran)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, ecran, null, out Vector2 p);
            return p;
        }

        private void Rond(Vector2 p, Color c, float elan, float trait, float retard, float duree, float dose) =>
            ondes.Add(new Onde { Centre = p, Rayon = 6f, Elan = elan, Trait = trait, Age = -retard, Duree = duree, Couleur = Doser(c, dose) });

        // des éclats vers le haut surtout, jamais deux fois pareils : l'angle et l'élan varient un peu
        private void Eclater(Vector2 p, Color c, int nombre, float vitesse, float rayon, float dose)
        {
            for (int i = 0; i < nombre; i++)
            {
                float a = Mathf.Lerp(.12f, .88f, (i + (float)hasard.NextDouble()) / nombre) * Mathf.PI;
                float v = vitesse * Mathf.Lerp(.6f, 1f, (float)hasard.NextDouble()) * Mathf.Lerp(.6f, 1f, dose);
                eclats.Add(new Eclat
                {
                    Place = p, Vitesse = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, Couleur = Doser(c, dose),
                    Rayon = rayon * Mathf.Lerp(.6f, 1f, (float)hasard.NextDouble()), Duree = Mathf.Lerp(.32f, .55f, (float)hasard.NextDouble()) * (vitesse > 500f ? 1.6f : 1f),
                });
            }
        }

        private void Update()
        {
            if (ondes.Count == 0 && eclats.Count == 0) return;
            float dt = MouvementPeau.Dt;
            for (int i = ondes.Count - 1; i >= 0; i--)
            {
                Onde o = ondes[i];
                o.Age += dt;
                if (o.Age >= o.Duree) ondes.RemoveAt(i);
                else ondes[i] = o;
            }
            for (int i = eclats.Count - 1; i >= 0; i--)
            {
                Eclat e = eclats[i];
                e.Age += dt;
                e.Vitesse.y -= 1900f * dt;
                e.Place += e.Vitesse * dt;
                if (e.Age >= e.Duree) eclats.RemoveAt(i);
                else eclats[i] = e;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (Onde o in ondes)
            {
                if (o.Age < 0f) continue;
                float t = o.Age / o.Duree, loin = o.Elan * ReglesMouvement.Sortie(t);
                Color c = o.Couleur;
                c.a *= 1f - t * t;
                Dessins.Anneau(vh, o.Centre, o.Demi + Vector2.one * loin, o.Rayon + loin, o.Trait * (1f - t), c);
            }
            foreach (Eclat e in eclats)
            {
                float t = e.Age / e.Duree;
                Dessins.Disque(vh, e.Place, e.Rayon * (1f - t * t), e.Couleur);
            }
        }
    }

    /// <summary>Des traits et des disques au bord lissé, dans un maillage d'interface.</summary>
    internal static class Dessins
    {
        private const float Lisse = 1f;

        /// <summary>Le contour d'un rectangle arrondi : « demi » sa demi-taille (au moins le rayon), « trait » son épaisseur.</summary>
        public static void Anneau(VertexHelper vh, Vector2 centre, Vector2 demi, float rayon, float trait, Color c, int parCoin = 12)
        {
            if (trait <= .05f || c.a <= 0f) return;
            demi = Vector2.Max(demi, Vector2.one * rayon);
            int debut = vh.currentVertCount, n = parCoin * 4;
            Color32 plein = c, vide = new Color(c.r, c.g, c.b, 0f);
            float m = trait * .5f;
            for (int i = 0; i < n; i++)
            {
                int coin = i / parCoin;
                float a = (coin + i % parCoin / (float)(parCoin - 1)) * Mathf.PI * .5f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var k = new Vector2(coin == 0 || coin == 3 ? 1f : -1f, coin < 2 ? 1f : -1f);
                Vector2 p = centre + Vector2.Scale(k, demi - Vector2.one * rayon) + d * rayon;
                vh.AddVert(p + d * (m + Lisse), vide, Vector2.zero);
                vh.AddVert(p + d * m, plein, Vector2.zero);
                vh.AddVert(p - d * m, plein, Vector2.zero);
                vh.AddVert(p - d * (m + Lisse), vide, Vector2.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = debut + i * 4, b = debut + (i + 1) % n * 4;
                for (int j = 0; j < 3; j++)
                {
                    vh.AddTriangle(a + j, b + j, b + j + 1);
                    vh.AddTriangle(a + j, b + j + 1, a + j + 1);
                }
            }
        }

        public static void Disque(VertexHelper vh, Vector2 centre, float rayon, Color c, int n = 18)
        {
            if (rayon <= .1f || c.a <= 0f) return;
            int debut = vh.currentVertCount;
            Color32 plein = c, vide = new Color(c.r, c.g, c.b, 0f);
            vh.AddVert(centre, plein, Vector2.zero);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vh.AddVert(centre + d * rayon, plein, Vector2.zero);
                vh.AddVert(centre + d * (rayon + Lisse), vide, Vector2.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = debut + 1 + i * 2, b = debut + 1 + (i + 1) % n * 2;
                vh.AddTriangle(debut, b, a);
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(a, b + 1, a + 1);
            }
        }
    }
}
