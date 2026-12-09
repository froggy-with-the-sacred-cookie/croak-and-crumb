using UnityEngine;
using UnityEngine.SceneManagement;

namespace Froggy.Socle
{
    /// <summary>
    /// Dans une scène de test (socle commun, T-01) : charge un décor par-dessus, avec sa Froggy et sa caméra, au lieu
    /// d'en garder une copie. Il n'y a qu'un jardin : quand il change, toutes les scènes de test le voient, et personne
    /// ne modifie son fichier en travaillant dans la sienne. Pour tester sur une autre arène, changer « decor ».
    /// Le décor devient la scène active en jeu : la lumière, le ciel et le brouillard viennent de la scène active.
    /// Dans l'éditeur, ScenesDeTest l'ouvre aussi à côté de la scène de test, pour le voir sans lancer le jeu.
    /// </summary>
    public class DecorDeTest : MonoBehaviour
    {
        public const string Jardin = ChoixArene.Arene;   // l'arène de 76 × 56 m (8 décembre 2026 ; la petite vitrine est aux Archives)

        [Tooltip("Chemin de la scène qui sert de décor (elle apporte Froggy, la caméra, la lumière).")]
        [SerializeField] private string decor = Jardin;

        [Tooltip("Coché (la partie complète) : le décor est l'arène choisie (ChoixArene : l'arène de 76 × 56 m, ou la " +
                 "petite vitrine d'avant par le menu Froggy ▸ Arène), et « decor » ne sert plus.")]
        [SerializeField] private bool areneDeLaPartie;

        public string Decor
        {
            get => areneDeLaPartie ? ChoixArene.Scene : decor;
            set { decor = value; areneDeLaPartie = false; }
        }

        /// <summary>Vrai : le décor suit le choix d'arène de la partie (ChoixArene).</summary>
        public bool AreneDeLaPartie { get => areneDeLaPartie; set => areneDeLaPartie = value; }

        private void Start()
        {
            Scene scene = SceneManager.GetSceneByPath(Decor);
            if (scene.IsValid() && scene.isLoaded) { Activer(); return; }   // déjà ouvert à côté dans l'éditeur
            // déjà en cours de chargement (en ligne, le salon charge le décor juste avant la partie) : on l'attend
            if (scene.IsValid()) { StartCoroutine(AttendreLeDecor()); return; }

            AsyncOperation chargement;
#if UNITY_EDITOR
            // dans l'éditeur, pas besoin que le décor soit dans la liste des scènes du build
            chargement = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                Decor, new LoadSceneParameters(LoadSceneMode.Additive));
#else
            chargement = SceneManager.LoadSceneAsync(Decor, LoadSceneMode.Additive);
#endif
            if (chargement == null) { Debug.LogError($"Décor de test introuvable : {Decor}", this); return; }
            chargement.completed += _ => Activer();
        }

        private System.Collections.IEnumerator AttendreLeDecor()
        {
            while (!SceneManager.GetSceneByPath(Decor).isLoaded) yield return null;
            Activer();
        }

        private void Activer()
        {
            Scene scene = SceneManager.GetSceneByPath(Decor);
            if (scene.IsValid() && scene.isLoaded) SceneManager.SetActiveScene(scene);
        }
    }
}
