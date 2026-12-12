using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Une question par-dessus tout l'écran, barre de navigation comprise. « Annuler » prend le focus : on ne dépense pas
    /// par mégarde. Échap ou B annule (l'écran appelle Fermer).
    /// </summary>
    public sealed class ConfirmationPeau : MonoBehaviour
    {
        private Text question;
        private Button annuler, accepter;
        private Action oui;
        private Selectable retourFocus;

        public bool Ouverte => gameObject.activeSelf;
        public string Question => question.text;

        public static ConfirmationPeau Creer(Transform parent, FabriqueMenu f)
        {
            var objet = new GameObject("Confirmation", typeof(RectTransform), typeof(Image));
            objet.transform.SetParent(parent, false);
            FabriqueMenu.Etirer((RectTransform)objet.transform);
            Image voile = objet.GetComponent<Image>();
            Color n = ThemePeau.Habit.Nuit;
            voile.color = new Color(n.r, n.g, n.b, .82f);   // rien derrière ne reçoit de clic
            var c = objet.AddComponent<ConfirmationPeau>();
            RectTransform boite = FabriqueMenu.Panneau("Boîte", objet.transform, Vector2.zero, new Vector2(1000f, 380f),
                FabriqueMenu.Nuit, FabriqueMenu.Turquoise);
            c.question = f.Texte("", boite, 36, FabriqueMenu.Ivoire, TextAnchor.MiddleCenter, new Vector2(0f, 65f), new Vector2(880f, 170f));
            c.annuler = f.Pilule("Annuler", boite, new Vector2(-220f, -105f), new Vector2(380f, 92f), c.Fermer);
            c.accepter = f.Feuille("Acheter", boite, true, new Vector2(220f, -105f), new Vector2(380f, 92f), c.Accepter);
            c.annuler.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = c.accepter };
            c.accepter.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = c.annuler };
            objet.SetActive(false);
            return c;
        }

        /// <summary>Passe au-dessus de tout : un canevas à part, plus haut que celui du menu.</summary>
        public static void AuDessus(GameObject objet)
        {
            if (objet.TryGetComponent(out Canvas _)) return;
            var canevas = objet.AddComponent<Canvas>();
            canevas.overrideSorting = true;
            canevas.sortingOrder = 110;
            objet.AddComponent<GraphicRaycaster>();
        }

        public void Ouvrir(string texte, string libelle, Action accepte)
        {
            question.text = texte;
            FabriqueMenu.Libeller(accepter, libelle);
            oui = accepte;
            GameObject avant = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            retourFocus = avant != null ? avant.GetComponent<Selectable>() : null;
            gameObject.SetActive(true);
            AuDessus(gameObject);   // affiché d'abord : un canevas caché refuse de passer au-dessus
            FonduPeau.Apparaitre(GetComponent<Image>());
            if (EventSystem.current != null) annuler.Select();
        }

        public void Fermer()
        {
            gameObject.SetActive(false);
            oui = null;
            if (EventSystem.current != null && retourFocus != null) retourFocus.Select();
        }

        /// <summary>« Oui » : ferme, puis agit.</summary>
        public void Accepter()
        {
            Action a = oui;
            Fermer();
            a?.Invoke();
        }
    }
}
