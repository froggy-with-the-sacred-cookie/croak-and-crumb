using System;
using System.Collections.Generic;
using Froggy.Interface;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Meteo
{
    /// <summary>
    /// Dessine la foudre de l'orage (ReglesOrage) : un trait brisé et ses branches au-delà de l'arène, et la lueur que lisent le
    /// ciel (_FroggyEclair) et le soleil (AmbianceMeteo). Tout est dosé par le réglage « Flashs » du joueur : à 0, ni trait ni
    /// lueur, il reste le tonnerre. Les instants sont communs à tous ; la direction suit le regard de chacun (c'est un décor).
    /// </summary>
    public class VueOrage : MonoBehaviour
    {
        public const int Points = 34, Branches = 3;
        public const float Haut = 75f, Epaisseur = 1.9f;

        private static readonly int IdEclair = Shader.PropertyToID("_FroggyEclair");

        private readonly LineRenderer[] traits = new LineRenderer[Branches + 1];
        private List<ReglesOrage.Eclair> eclairs;
        private int graine, suivant;
        private float age = 10f, force;
        private Vector3 direction = Vector3.up;

        /// <summary>L'éclair vient de tomber : le tonnerre suit après son retard.</summary>
        public event Action<ReglesOrage.Eclair> Foudre;

        /// <summary>La lueur du moment, réglage du joueur compris (0 : rien).</summary>
        public float Lueur { get; private set; }

        /// <summary>Le dernier éclair tombé (une capture le lit).</summary>
        public ReglesOrage.Eclair Dernier { get; private set; }

        /// <summary>À chaque image : « temps » depuis le début de l'orage, négatif s'il n'y en a pas.</summary>
        public void Suivre(int graineOrage, float duree, float temps, float dt, float flashs)
        {
            if (temps < 0f) { eclairs = null; }
            else
            {
                if (eclairs == null || graine != graineOrage)
                {
                    graine = graineOrage;
                    eclairs = ReglesOrage.Tirer(graine, duree);
                    suivant = 0;
                    while (suivant < eclairs.Count && eclairs[suivant].instant < temps - 0.5f) suivant++;   // arrivé en cours d'orage
                }
                if (suivant < eclairs.Count && temps >= eclairs[suivant].instant) Tomber(eclairs[suivant++], flashs);
            }
            age += dt;
            Lueur = ReglesOrage.Lueur(age) * force * Mathf.Clamp01(flashs);
            Montrer();
        }

        public void Tomber(ReglesOrage.Eclair e, float flashs)
        {
            age = 0f;
            force = e.Force;
            Dernier = e;
            if (flashs > 0f) Dessiner(e);
            Foudre?.Invoke(e);
        }

        public void Eteindre()
        {
            eclairs = null;
            age = 10f;
            Lueur = 0f;
            Montrer();
        }

        private void Montrer()
        {
            Shader.SetGlobalVector(IdEclair, new Vector4(direction.x, direction.y, direction.z, Lueur));
            for (int i = 0; i < traits.Length; i++)
            {
                if (traits[i] == null) continue;
                traits[i].enabled = Lueur > 0.004f;
                // le trait reste net un instant de plus que la lueur, puis s'efface avec elle
                float a = Mathf.Clamp01(Lueur * 1.8f) * (i == 0 ? 1f : 0.6f);
                traits[i].startColor = new Color(1f, 1f, 1f, a * 0.35f);   // le haut se perd dans les nuages
                traits[i].endColor = new Color(1f, 1f, 1f, a);
            }
        }

        private void Dessiner(ReglesOrage.Eclair e)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (traits[0] == null && !Preparer()) return;
            Vector3 regard = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            if (regard.sqrMagnitude < 1e-4f) regard = Vector3.forward;
            Vector3 sens = Quaternion.AngleAxis(e.ecart, Vector3.up) * regard.normalized;
            Vector3 cote = Vector3.Cross(Vector3.up, sens);
            Vector3 pied = cam.transform.position + sens * e.Distance;
            pied.y = -2f;
            direction = (pied + Vector3.up * Haut * 0.2f - cam.transform.position).normalized;

            var alea = new System.Random(e.forme);
            float Hasard() => (float)alea.NextDouble() * 2f - 1f;
            var tronc = new Vector3[Points];
            float x = Hasard() * 9f, pente = -x / (Points - 1);
            for (int i = 0; i < Points; i++)
            {
                float h = 1f - i / (Points - 1f);
                tronc[i] = pied + Vector3.up * (h * Haut + (i == 0 || i == Points - 1 ? 0f : Hasard() * 0.7f)) + cote * x;
                x += pente + Hasard() * 1.2f + (i % 2 == 0 ? 1.5f : -1.5f) * (0.5f + Mathf.Abs(Hasard()));   // en zigzag : un éclair de dessin
            }
            traits[0].SetPositions(tronc);
            for (int b = 1; b <= Branches; b++)
            {
                int depart = Points / 4 + alea.Next(Points * 2 / 3 - 4);   // plutôt bas : le haut sort de l'écran
                float vers = (b % 2 == 0 ? 1f : -1f) * (1.2f + Mathf.Abs(Hasard()));
                Vector3 p = tronc[depart];
                int n = 5 + alea.Next(3);
                traits[b].positionCount = n;
                for (int i = 0; i < n; i++)
                {
                    traits[b].SetPosition(i, p);
                    p += cote * (vers + (i % 2 == 0 ? 0.9f : -0.9f)) - Vector3.up * (1.3f + Mathf.Abs(Hasard()));
                }
            }
        }

        private bool Preparer()
        {
            var matiere = Resources.Load<Material>("Eclair");   // en asset : le build garde le shader
            if (matiere == null) return false;
            for (int i = 0; i < traits.Length; i++)
            {
                var go = new GameObject(i == 0 ? "Éclair" : "Éclair (branche " + i + ")");
                go.transform.SetParent(transform, false);
                var l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true;
                l.sharedMaterial = matiere;
                l.positionCount = Points;                   // plus de 2 points : le dégradé ne se lit qu'à eux
                l.startWidth = Epaisseur * (i == 0 ? 1f : 0.55f);
                l.endWidth = Epaisseur * (i == 0 ? 0.7f : 0.12f);
                l.numCornerVertices = 0;   // des coins vifs
                l.alignment = LineAlignment.View;
                l.shadowCastingMode = ShadowCastingMode.Off;
                l.receiveShadows = false;
                l.enabled = false;
                traits[i] = l;
            }
            return true;
        }
    }
}
