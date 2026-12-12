using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Froggy.Interface
{
    /// <summary>Prévient quand cet élément reçoit le focus (manette, clavier) ou la souris : l'écran montre son détail.</summary>
    public sealed class AuFocus : MonoBehaviour, ISelectHandler, IPointerEnterHandler
    {
        public Action Action;
        /// <summary>Faux : la souris qui passe ne compte pas, seul le focus.</summary>
        public bool Survol = true;

        public void OnSelect(BaseEventData e) => Action?.Invoke();

        public void OnPointerEnter(PointerEventData e)
        {
            if (Survol) Action?.Invoke();
        }
    }
}
