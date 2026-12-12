using System;
using System.Collections.Generic;
using System.IO;
using Froggy.Progression;
using Froggy.Reseau;
using UnityEngine;

namespace Froggy.Especes
{
    /// <summary>
    /// Le skin porté par chaque espèce, choisi par le joueur de cette machine et gardé d'une partie à l'autre (un petit
    /// fichier par fenêtre de joueur ; hors jeu, rien n'est lu ni écrit). Le vœu reste écrit même quand le skin n'est pas
    /// (encore) à soi : le profil arrive après le lancement. Porte() ne rend que ce qui est à soi.
    /// </summary>
    public static class ChoixSkin
    {
        [Serializable] private class Tenue { public List<string> skins = new List<string>(); }

        private static Dictionary<Espece, string> voulus;

        public static event Action Change;

        /// <summary>Faux : rien ne va sur le disque (serveur d'essai de l'éditeur).</summary>
        public static bool SurDisque = true;

        private static string Chemin
        {
            get
            {
                string fenetre = ServicesFroggy.ProfilDeCetteFenetre();
                return Path.Combine(Application.persistentDataPath, "tenue" + (string.IsNullOrEmpty(fenetre) ? "" : "_" + fenetre) + ".json");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reinitialiser()
        {
            voulus = null;
            Change = null;
            SurDisque = true;
        }

        /// <summary>Le skin que cette espèce porte vraiment ; null : son habit d'origine.</summary>
        public static string Porte(Espece espece)
        {
            Lire();
            return voulus.TryGetValue(espece, out string s) && AccesSkins.Possede(s) ? s : null;
        }

        public static void Porter(Espece espece, string skin)
        {
            Lire();
            if (skin != null && ReglesSkins.EspeceDe(skin) != espece.ToString()) return;
            if (voulus.TryGetValue(espece, out string avant) ? avant == skin : skin == null) return;
            if (skin == null) voulus.Remove(espece);
            else voulus[espece] = skin;
            Ecrire();
            Change?.Invoke();
        }

        private static void Lire()
        {
            if (voulus != null) return;
            voulus = new Dictionary<Espece, string>();
            if (!Application.isPlaying || !SurDisque) return;
            try
            {
                if (!File.Exists(Chemin)) return;
                var t = JsonUtility.FromJson<Tenue>(File.ReadAllText(Chemin));
                foreach (string s in t?.skins ?? new List<string>())
                    if (ContenuSkins.Trouver(s, out Habit h)) voulus[h.Espece] = s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Skins] Tenue illisible, habits d'origine : " + e.Message);
            }
        }

        private static void Ecrire()
        {
            if (!Application.isPlaying || !SurDisque) return;
            try
            {
                File.WriteAllText(Chemin, JsonUtility.ToJson(new Tenue { skins = new List<string>(voulus.Values) }));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Skins] Tenue pas enregistrée : " + e.Message);
            }
        }
    }
}
