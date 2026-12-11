using System.Collections.Generic;
using Froggy.Arene;
using Froggy.Objets;
using Froggy.Personnages;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Froggy.Interface
{
    /// <summary>
    /// Le fond de la minimap : l'arène photographiée d'en haut, une fois au chargement (le décor ne bouge pas), sans ce
    /// qui bouge (Froggy, cookies, boîtes, gobelin, balises, particules), ni brouillard ni ombres. L'emprise est celle du
    /// sol de l'arène (« Vitrine_Sol… », Tools/blender/vitrine_jardin.py), sinon celle des repères du Bâtisseur.
    /// </summary>
    public static class PhotoMinimap
    {
        /// <summary>Le début du nom du sol de l'arène.</summary>
        public const string PrefixeSol = "Vitrine_Sol";

        /// <summary>La marge autour des repères quand l'arène n'a pas de sol reconnu (en mètres).</summary>
        public const float MargeReperes = 8f;

        /// <summary>
        /// L'emprise de l'arène (x, z en mètres) d'après son sol, et ce sol. Faux : pas encore d'arène chargée (le jardin
        /// arrive en différé, DecorDeTest : la minimap attend ce sol avant sa photo).
        /// </summary>
        public static bool TrouverSol(out Rect emprise, out Renderer sol, out float hauteur)
        {
            emprise = default;
            sol = null;
            hauteur = 0f;
            Bounds b = default;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (!r.name.StartsWith(PrefixeSol)) continue;
                if (sol == null) { b = r.bounds; sol = r; }
                else b.Encapsulate(r.bounds);
            }
            if (sol == null) return false;
            return Emprise(b, out emprise, out hauteur);
        }

        /// <summary>
        /// À défaut de sol reconnu (une autre arène), l'emprise des repères du Bâtisseur, avec une marge. À ne prendre
        /// qu'après avoir attendu le sol : les repères de la partie sont là avant le décor.
        /// </summary>
        public static bool TrouverReperes(out Rect emprise, out float hauteur)
        {
            emprise = default;
            hauteur = 0f;
            var reperes = RepereArene.Actifs();
            if (reperes.Count < 2) return false;
            var b = new Bounds(reperes[0].transform.position, Vector3.zero);
            foreach (var r in reperes) b.Encapsulate(r.transform.position);
            b.Expand(new Vector3(MargeReperes * 2f, 4f, MargeReperes * 2f));
            return Emprise(b, out emprise, out hauteur);
        }

        private static bool Emprise(Bounds b, out Rect emprise, out float hauteur)
        {
            emprise = Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
            hauteur = b.max.y;
            return emprise.width > 1f && emprise.height > 1f;
        }

        /// <summary>Photographie l'emprise d'en haut, nord en haut, dans une texture de cette largeur (pixels).</summary>
        public static RenderTexture Photographier(Rect emprise, float hauteur, int largeur = 512)
        {
            float format = emprise.width / emprise.height;
            int w = largeur, h = Mathf.Max(16, Mathf.RoundToInt(largeur / format));
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "Minimap" };

            var objet = new GameObject("Caméra de la minimap");
            var cam = objet.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = emprise.height * .5f;
            cam.aspect = format;
            cam.transform.position = new Vector3(emprise.center.x, hauteur + 40f, emprise.center.y);
            cam.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);   // +Z en haut de l'image
            cam.nearClipPlane = .3f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.07f, .15f, .1f, 1f);
            cam.targetTexture = rt;
            var urp = objet.AddComponent<UniversalAdditionalCameraData>();
            urp.renderShadows = false;
            urp.renderPostProcessing = false;

            var caches = Mobiles();
            bool brouillard = RenderSettings.fog;
            RenderSettings.fog = false;
            try
            {
                cam.Render();
            }
            finally
            {
                RenderSettings.fog = brouillard;
                foreach (var r in caches) if (r != null) r.enabled = true;
                cam.targetTexture = null;
                if (Application.isPlaying) Object.Destroy(objet);
                else Object.DestroyImmediate(objet);
            }
            return rt;
        }

        // ce qui bouge pendant la partie : éteint le temps de la photo (rendu ensuite tel quel)
        private static List<Renderer> Mobiles()
        {
            var racines = new List<Component>();
            racines.AddRange(Object.FindObjectsByType<FroggyApparence>(FindObjectsInactive.Exclude));
            racines.AddRange(Object.FindObjectsByType<PartieCookies>(FindObjectsInactive.Exclude));
            racines.AddRange(Object.FindObjectsByType<PartieObjets>(FindObjectsInactive.Exclude));
            racines.AddRange(Object.FindObjectsByType<FuiteGobelin>(FindObjectsInactive.Exclude));
            racines.AddRange(Object.FindObjectsByType<BalisesCookies>(FindObjectsInactive.Exclude));
            var eteints = new List<Renderer>();
            foreach (var c in racines)
                if (c != null)
                    foreach (var r in c.GetComponentsInChildren<Renderer>())
                        Eteindre(r, eteints);
            foreach (var r in Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Exclude)) Eteindre(r, eteints);
            foreach (var r in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Exclude)) Eteindre(r, eteints);
            foreach (var r in Object.FindObjectsByType<TrailRenderer>(FindObjectsInactive.Exclude)) Eteindre(r, eteints);
            return eteints;
        }

        private static void Eteindre(Renderer r, List<Renderer> eteints)
        {
            if (r == null || !r.enabled) return;
            r.enabled = false;
            eteints.Add(r);
        }
    }
}
