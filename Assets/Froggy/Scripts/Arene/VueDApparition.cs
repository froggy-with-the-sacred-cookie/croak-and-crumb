using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Arene
{
    /// <summary>
    /// Ce que voit la caméra quand une Froggy apparaît (8 décembre 2026 : au départ, la vue du joueur 2 était bouchée par
    /// la couronne d'un pin, juste derrière son repère). La Froggy apparaît tournée vers le centre et la caméra se pose
    /// derrière elle, à sa distance et à son inclinaison de départ (CameraOrbitale). Le petit décor n'arrête pas la caméra
    /// (skill camera) : un arbre dans son dos se met donc entre la caméra et la Froggy. Une apparition doit laisser ce
    /// trajet libre ; la pose des repères de l'arène (VitrineJardin) et la vérification du Bâtisseur s'en servent.
    /// </summary>
    public static class VueDApparition
    {
        /// <summary>Les valeurs de départ de CameraOrbitale (distanceDepart, inclinaisonDepart, et le pivot au-dessus des pieds).</summary>
        public const float Distance = 6f, Inclinaison = 18f, HauteurPivot = 1.25f;
        /// <summary>Le plan proche de la caméra a une épaisseur : un obstacle à moins de ça bouche aussi la vue.</summary>
        public const float Marge = .3f;

        /// <summary>La place de la caméra au départ, pour une Froggy debout en pied, tournée vers centre.</summary>
        public static Vector3 Camera(Vector3 pied, Vector3 centre)
        {
            var regard = centre - pied;
            regard.y = 0f;
            regard = regard.sqrMagnitude > .01f ? regard.normalized : Vector3.forward;
            float a = Inclinaison * Mathf.Deg2Rad;
            return Pivot(pied) - regard * (Distance * Mathf.Cos(a)) + Vector3.up * (Distance * Mathf.Sin(a));
        }

        /// <summary>Le point que la caméra vise : le haut de la Froggy.</summary>
        public static Vector3 Pivot(Vector3 pied) => pied + Vector3.up * HauteurPivot;

        /// <summary>Cette boîte (celle d'un élément du décor) coupe-t-elle le trajet de la caméra de départ à la Froggy ?</summary>
        public static bool Coupe(Bounds boite, Vector3 pied, Vector3 centre)
        {
            var cam = Camera(pied, centre);
            var vers = Pivot(pied) - cam;
            boite.Expand(2f * Marge);
            if (boite.Contains(cam)) return true;
            return boite.IntersectRay(new Ray(cam, vers.normalized), out float d) && d < vers.magnitude;
        }

        /// <summary>
        /// Le premier rendu qui bouche la vue de départ, ou null. Ne comptent pas : les très grands rendus (le sol, l'eau,
        /// une muraille d'un seul tenant, qui arrête la caméra de toute façon), les particules, et ce qui appartient à une
        /// Froggy (un mannequin, un bot).
        /// </summary>
        public static Renderer Obstacle(Vector3 pied, Vector3 centre, IEnumerable<Renderer> rendus)
        {
            foreach (var r in rendus)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                if (b.size.x > 30f || b.size.z > 30f) continue;
                if (r.GetComponentInParent<CharacterController>() != null || r.GetComponentInParent<Rigidbody>() != null) continue;
                if (Coupe(b, pied, centre)) return r;
            }
            return null;
        }
    }
}
