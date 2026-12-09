using System.Collections.Generic;
using Froggy.Deplacement;
using Froggy.Objets;
using UnityEngine;

namespace Froggy.Audio
{
    /// <summary>
    /// Met les effets sonores dans toute scène de jeu (#157), sans rien poser dans les scènes ni dans PlayerTemplate.
    /// Il s'installe seul au lancement, comme le HUD, et toutes les demi-secondes :
    /// - pose le lecteur des effets (préfabriqué Resources/Sons_Froggy) si aucun n'est actif ;
    /// - donne SonsMouvement (pas, saut, atterrissage, plouf, brasses) à chaque Froggy qui n'en a pas : joueur, bots,
    ///   Froggy en ligne ;
    /// - suit l'emplacement d'objet de chaque Froggy : quand il se remplit, une boîte mystère vient de s'ouvrir.
    /// Une scène qui a déjà son lecteur (la vitrine) le garde.
    /// </summary>
    public sealed class EquipeurSons : MonoBehaviour
    {
        private const float Periode = .5f;

        public static EquipeurSons Actuel { get; private set; }

        private readonly List<(PorteurObjet porteur, FicheObjet fiche)> emplacements = new();
        private float prochaineRecherche;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider() => Actuel = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var go = new GameObject("Sons");
            DontDestroyOnLoad(go);
            go.AddComponent<EquipeurSons>();
        }

        private void Awake()
        {
            if (Actuel != null && Actuel != this) { Destroy(this); return; }
            Actuel = this;
        }

        private void OnDestroy()
        {
            if (Actuel == this) Actuel = null;
        }

        private void Update()
        {
            if (Time.unscaledTime >= prochaineRecherche)
            {
                prochaineRecherche = Time.unscaledTime + Periode;
                Rechercher();
            }
            SuivreLesBoites();
        }

        private void Rechercher()
        {
            if (SonsPartie.Actif == null)
            {
                var modele = Resources.Load<GameObject>(SonsPartie.Chemin);
                if (modele != null) Instantiate(modele, transform).name = modele.name;
            }

            foreach (var froggy in FindObjectsByType<DeplacementWow>())
                if (froggy.GetComponent<SonsMouvement>() == null && froggy.GetComponent<Rigidbody>() != null)
                    froggy.gameObject.AddComponent<SonsMouvement>();

            // une Froggy qui arrive avec un objet ne fait pas de son : seul un emplacement qui se remplit en fait un
            foreach (var porteur in FindObjectsByType<PorteurObjet>())
                if (!emplacements.Exists(e => e.porteur == porteur)) emplacements.Add((porteur, porteur.Fiche));
        }

        private void SuivreLesBoites()
        {
            for (int i = emplacements.Count - 1; i >= 0; i--)
            {
                var (porteur, avant) = emplacements[i];
                if (porteur == null) { emplacements.RemoveAt(i); continue; }
                FicheObjet apres = porteur.Fiche;
                if (apres == avant) continue;
                emplacements[i] = (porteur, apres);
                if (OuvreUneBoite(avant, apres) && porteur.isActiveAndEnabled)
                    SonsPartie.Actif?.Jouer(IdSon.BoiteMystereOuverture, porteur.transform.position);
            }
        }

        /// <summary>L'emplacement passe de vide à plein : la Froggy vient d'ouvrir une boîte mystère.</summary>
        public static bool OuvreUneBoite(FicheObjet avant, FicheObjet apres) => avant == null && apres != null;
    }
}
