using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// L'EventSystem de tous les écrans (menu, pause, fin de partie) : un seul, posé au premier besoin, gardé d'une scène
    /// à l'autre et rangé sous aucun canevas. Chaque écran l'appelle par Assurer() au lieu de poser le sien.
    ///
    /// 8 décembre 2026 : chacun posait le sien sous son propre canevas. Au retour d'une partie finie, le menu trouvait
    /// celui du HUD (posé pour « Rejouer ») et n'allumait pas le sien ; le HUD se cachait l'image d'après et l'emportait :
    /// plus aucun EventSystem, aucun bouton du menu ne répondait. Un test échoue si un autre script en crée un.
    /// </summary>
    public static class SaisieInterface
    {
        public const string Nom = "Saisie de l'interface";

        private static EventSystem systeme;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider() => systeme = null;

        /// <summary>L'EventSystem des écrans, créé s'il manque, et allumé. Hors jeu (un test), rien : pas de saisie.</summary>
        public static EventSystem Assurer()
        {
            if (!Application.isPlaying) return null;
            if (systeme == null)
            {
                var objet = new GameObject(Nom, typeof(EventSystem), typeof(InputSystemUIInputModule));
                Object.DontDestroyOnLoad(objet);
                systeme = objet.GetComponent<EventSystem>();
            }
            if (!systeme.gameObject.activeSelf) systeme.gameObject.SetActive(true);
            systeme.enabled = true;
            return systeme;
        }
    }
}
