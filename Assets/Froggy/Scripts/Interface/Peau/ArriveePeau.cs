using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>
    /// Ce qui arrive avec un écran sans être un bouton : il grandit jusqu'à sa taille et se pose. Les grandes formes
    /// grandissent depuis leur coin d'écran, une carte de fin de partie pousse du sol. « AuReveil » : à chaque fois qu'on
    /// l'affiche (un panneau, une coche) ; sinon quand l'écran le demande (EntreePeau).
    /// </summary>
    public sealed class ArriveePeau : MonoBehaviour
    {
        private RectTransform cible;
        private float depuis, delai, attente, place;
        private Ressort part = new Ressort(1f);
        private bool enRoute, duSol;

        /// <summary>Se joue à chaque affichage ; sinon, seulement par Jouer.</summary>
        public bool AuReveil { get; private set; }

        public static ArriveePeau Poser(Component cible, float depuis, bool auReveil = false, float delai = 0f, bool duSol = false)
        {
            var a = cible.gameObject.AddComponent<ArriveePeau>();
            a.cible = (RectTransform)cible.transform;
            a.depuis = depuis;
            a.delai = delai;
            a.duSol = duSol;
            a.AuReveil = auReveil;
            if (auReveil && a.isActiveAndEnabled) a.Jouer(0f);
            return a;
        }

        private void OnEnable()
        {
            if (AuReveil && cible != null) Jouer(0f);
        }

        public void Jouer(float attendre)
        {
            if (MouvementPeau.Dose <= 0f || !isActiveAndEnabled) return;
            Finir();
            place = cible.anchoredPosition.y;
            part = new Ressort(0f);
            attente = attendre + delai;
            enRoute = true;
            Appliquer();
        }

        private void OnDisable() => Finir();

        private void Finir()
        {
            if (!enRoute) return;
            part = new Ressort(1f);
            Appliquer();
            enRoute = false;
        }

        private void Update()
        {
            if (!enRoute) return;
            float dose = MouvementPeau.Dose;
            if (dose <= 0f)
            {
                Finir();
                return;
            }
            if (attente > 0f && (attente -= MouvementPeau.Dt) > 0f) return;
            part.Avancer(1f, duSol ? 3.2f : 4.5f, MouvementPeau.Amorti(.62f, dose), MouvementPeau.Dt);
            if (part.Pose(1f)) Finir();
            else Appliquer();
        }

        private void Appliquer()
        {
            float e = Mathf.LerpUnclamped(depuis, 1f, part.Valeur);
            if (!duSol)
            {
                cible.localScale = new Vector3(e, e, 1f);
                return;
            }
            e = Mathf.Max(0f, e);
            cible.localScale = new Vector3(1f, e, 1f);
            // le pied ne bouge pas : c'est le haut qui monte
            cible.anchoredPosition = new Vector2(cible.anchoredPosition.x, place - (1f - e) * cible.rect.height * cible.pivot.y);
        }
    }

    /// <summary>L'arrivée d'un écran : une onde part d'un point, et chaque bouton, carte ou forme arrive à son passage.</summary>
    public static class EntreePeau
    {
        public static void Jouer(Transform ecran, Vector2 origine)
        {
            if (MouvementPeau.Dose <= 0f || ecran == null) return;
            float unite = 1080f / Mathf.Max(1f, Screen.height);
            foreach (FocusPeau f in ecran.GetComponentsInChildren<FocusPeau>())
                f.Arriver(ReglesMouvement.Cascade(Vector2.Distance(f.transform.position, origine) * unite));
            foreach (ArriveePeau a in ecran.GetComponentsInChildren<ArriveePeau>())
                if (!a.AuReveil) a.Jouer(0f);
            foreach (VitrineFroggy v in ecran.GetComponentsInChildren<VitrineFroggy>()) v.Sauter(true);
        }
    }
}
