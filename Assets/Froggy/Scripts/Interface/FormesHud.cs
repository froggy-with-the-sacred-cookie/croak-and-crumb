using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Les formes du HUD habillé, dessinées par code (pas d'image à importer) : disque, anneau, et l'étiquette penchée.
    /// Lissées sur 1 px, blanches : la couleur vient de l'Image. Les icônes, elles, sont peintes (Resources/Hud/Icones).
    /// </summary>
    public static class FormesHud
    {
        private const int Taille = 128;
        private static Sprite disque, losange;
        private static readonly Dictionary<int, Sprite> anneaux = new Dictionary<int, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider()
        {
            disque = null;
            degrade = null;
            anneaux.Clear();
        }

        private static Sprite degrade;

        /// <summary>Un dégradé vertical, opaque en bas et transparent en haut (pour poser du texte sur une peinture).</summary>
        public static Sprite Degrade
        {
            get
            {
                if (degrade != null) return degrade;
                var texture = new Texture2D(4, 64, TextureFormat.RGBA32, false)
                {
                    name = "HUD_Degrade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                var pixels = new Color32[4 * 64];
                for (int y = 0; y < 64; y++)
                {
                    float t = 1f - y / 63f;
                    byte a = (byte)Mathf.RoundToInt(255f * t * t);
                    for (int x = 0; x < 4; x++) pixels[y * 4 + x] = new Color32(255, 255, 255, a);
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return degrade = Sprite.Create(texture, new Rect(0, 0, 4, 64), new Vector2(.5f, .5f), 100f);
            }
        }

        /// <summary>Un disque plein, 128 px.</summary>
        public static Sprite Disque => disque != null ? disque : disque = Dessiner("HUD_Disque", 0f);

        /// <summary>
        /// Un losange plein, 128 px : le jeton de l'équipe Lotus en 2v2 (la couleur d'équipe ne suffit pas, skill
        /// accessibilite). Même dessin que le disque, avec la distance |dx| + |dy|.
        /// </summary>
        public static Sprite Losange => losange != null ? losange : losange = Dessiner("HUD_Losange", 0f, true);

        /// <summary>Un anneau, épaisseur en pixels sur 128 (8 : un trait de 5 px pour un bouton de 80 px).</summary>
        public static Sprite Anneau(int epaisseur)
        {
            if (anneaux.TryGetValue(epaisseur, out Sprite s) && s != null) return s;
            s = Dessiner("HUD_Anneau_" + epaisseur, epaisseur);
            anneaux[epaisseur] = s;
            return s;
        }

        private static Sprite Dessiner(string nom, float epaisseur, bool enLosange = false)
        {
            var texture = new Texture2D(Taille, Taille, TextureFormat.RGBA32, false)
            {
                name = nom, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[Taille * Taille];
            float r = Taille * .5f, centre = Taille * .5f;
            for (int y = 0; y < Taille; y++)
            for (int x = 0; x < Taille; x++)
            {
                float dx = x + .5f - centre, dy = y + .5f - centre;
                float d = enLosange ? Mathf.Abs(dx) + Mathf.Abs(dy) : Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d);
                if (epaisseur > 0f) a *= Mathf.Clamp01(d - (r - epaisseur));
                pixels[y * Taille + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Taille, Taille), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
