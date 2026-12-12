using UnityEngine;
using UnityEngine.EventSystems;

namespace Froggy.Interface
{
    /// <summary>Un bouton qui part dès l'appui (pas au relâchement, que la caméra peut avaler).</summary>
    public class AppuiHud : MonoBehaviour, IPointerDownHandler, ISubmitHandler
    {
        public System.Action Action;
        public void OnPointerDown(PointerEventData eventData) => Action?.Invoke();
        /// <summary>Au clavier ou à la manette, quand le bouton a le focus.</summary>
        public void OnSubmit(BaseEventData eventData) => Action?.Invoke();
    }
}
