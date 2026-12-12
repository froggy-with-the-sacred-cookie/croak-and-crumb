using System.Collections.Generic;
using Froggy.Especes;
using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Pose un skin sur un modèle d'espèce : la texture de la peau change, par copies de matériau partagées (une par
    /// skin). Le modèle doit porter ses matériaux d'origine (tout juste instancié). Les modèles sans texture (Froggy P) n'ont pas de skin.
    /// </summary>
    public static class PeauSkin
    {
        private static readonly int Texture = Shader.PropertyToID("_BaseMap");
        private static readonly Dictionary<(Material, string), Material> copies = new Dictionary<(Material, string), Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Oublier() => copies.Clear();

        /// <summary>Vrai si une peau a changé ; null, skin inconnu ou texture absente : le modèle reste d'origine.</summary>
        public static bool Poser(GameObject modele, string skin)
        {
            if (modele == null || !ContenuSkins.Trouver(skin, out _)) return false;
            var texture = Resources.Load<Texture2D>("Skins/" + skin);
            if (texture == null)
            {
                Debug.LogWarning("[Skins] Texture absente : Skins/" + skin);
                return false;
            }
            bool change = false;
            foreach (var r in modele.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool ici = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !m.name.EndsWith("_Peau") || !m.HasProperty(Texture) || m.GetTexture(Texture) == null) continue;
                    if (!copies.TryGetValue((m, skin), out Material copie) || copie == null)
                    {
                        copie = new Material(m) { name = m.name + " (" + skin + ")" };
                        copie.SetTexture(Texture, texture);
                        copies[(m, skin)] = copie;
                    }
                    mats[i] = copie;
                    ici = true;
                }
                if (!ici) continue;
                r.sharedMaterials = mats;
                change = true;
            }
            return change;
        }
    }
}
