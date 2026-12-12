using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// L'interface change de peau : la nouvelle se découvre par un rond qui s'ouvre depuis la grenouille ou le bouton touché,
    /// par-dessus l'ancienne, puis l'ancienne s'en va. La nouvelle se clique dès la première image.
    /// </summary>
    public sealed class BalayagePeau : MonoBehaviour
    {
        private static BalayagePeau actuel;

        private RectTransform neuve, ancienne;
        private Transform parent;
        private DisquePeau trou, bord;
        private float temps, loin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => actuel = null;

        /// <summary>À appeler avant de construire la nouvelle : les grenouilles de l'ancienne deviennent des images.</summary>
        public static void Figer(RectTransform ancienne)
        {
            foreach (VitrineFroggy v in ancienne.GetComponentsInChildren<VitrineFroggy>()) v.Figer();
        }

        public static void Jouer(RectTransform neuve, RectTransform ancienne, Vector2 ecran, Color trait)
        {
            Finir();
            // « interactable » griserait ses boutons pendant qu'elle s'en va : ils s'éteignent un par un, sans changer de couleur
            ancienne.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            foreach (Selectable s in ancienne.GetComponentsInChildren<Selectable>()) s.enabled = false;

            Transform parent = neuve.parent;
            RectTransform r = FabriqueMenu.Zone("Balayage", parent, Vector2.zero, Vector2.zero);
            FabriqueMenu.Etirer(r);
            r.SetSiblingIndex(neuve.GetSiblingIndex());
            actuel = r.gameObject.AddComponent<BalayagePeau>();
            actuel.parent = parent;
            actuel.neuve = neuve;
            actuel.ancienne = ancienne;
            actuel.trou = DisquePeau.Poser(r.gameObject, Color.white);
            r.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            neuve.SetParent(r, false);

            RectTransform rb = FabriqueMenu.Zone("Bord du balayage", parent, Vector2.zero, Vector2.zero);
            FabriqueMenu.Etirer(rb);
            rb.SetSiblingIndex(r.GetSiblingIndex() + 1);
            actuel.bord = DisquePeau.Poser(rb.gameObject, trait);
            actuel.bord.Trait = 26f;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(r, ecran, null, out Vector2 p);
            actuel.trou.Centre = actuel.bord.Centre = p;
            Vector2 demi = r.rect.size * .5f;
            actuel.loin = new Vector2(Mathf.Abs(p.x) + demi.x, Mathf.Abs(p.y) + demi.y).magnitude + 40f;
            actuel.Appliquer();
        }

        /// <summary>Termine tout de suite un balayage en route.</summary>
        public static void Finir()
        {
            if (actuel == null) return;
            BalayagePeau b = actuel;
            actuel = null;
            if (b.neuve != null)
            {
                b.neuve.SetParent(b.parent, false);
                b.neuve.SetSiblingIndex(b.transform.GetSiblingIndex());
            }
            if (b.ancienne != null)
            {
                b.ancienne.gameObject.SetActive(false);
                Destroy(b.ancienne.gameObject);
            }
            Destroy(b.bord.gameObject);
            Destroy(b.gameObject);
        }

        private void Update()
        {
            temps += MouvementPeau.Dt;
            if (temps >= ReglesMouvement.Balayage || MouvementPeau.Dose <= 0f) Finir();
            else Appliquer();
        }

        private void Appliquer()
        {
            float r = Mathf.Lerp(20f, loin, ReglesMouvement.Doux(temps / ReglesMouvement.Balayage));
            trou.Rayon = r;
            bord.Rayon = r;
        }
    }

    /// <summary>Un disque, ou un rond d'une épaisseur donnée, à une place libre d'un rectangle étiré.</summary>
    public sealed class DisquePeau : MaskableGraphic
    {
        private Vector2 centre;
        private float rayon, trait;

        public Vector2 Centre { get => centre; set { centre = value; SetVerticesDirty(); } }
        public float Rayon { get => rayon; set { rayon = value; SetVerticesDirty(); } }
        public float Trait { get => trait; set { trait = value; SetVerticesDirty(); } }

        public static DisquePeau Poser(GameObject objet, Color couleur)
        {
            if (!objet.TryGetComponent(out CanvasRenderer _)) objet.AddComponent<CanvasRenderer>();
            var d = objet.AddComponent<DisquePeau>();
            d.color = couleur;
            d.raycastTarget = false;
            return d;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (trait > 0f) Dessins.Anneau(vh, centre, Vector2.zero, rayon, trait, color, 24);
            else Dessins.Disque(vh, centre, rayon, color, 96);
        }
    }
}
