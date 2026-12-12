using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>Un nombre qui défile jusqu'à sa nouvelle valeur, puis sursaute : un solde après un achat, les chiffres du profil.</summary>
    public sealed class CompteurPeau : MonoBehaviour
    {
        private Text texte;
        private int depart, arrivee;
        private float temps = -1f;
        private bool connu;
        private Ressort bond = new Ressort(0f);

        /// <summary>Montre cette valeur ; « depuisZero » : elle monte depuis zéro, sinon depuis celle d'avant (la première se pose).</summary>
        public static void Montrer(Text t, int valeur, bool depuisZero = false)
        {
            if (!t.TryGetComponent(out CompteurPeau c))
            {
                c = t.gameObject.AddComponent<CompteurPeau>();
                c.texte = t;
            }
            if (c.connu && valeur == c.arrivee && !depuisZero) return;
            bool anime = MouvementPeau.Dose > 0f && t.isActiveAndEnabled && (c.connu || depuisZero) && valeur > 0;
            c.depart = depuisZero ? 0 : c.arrivee;
            c.arrivee = valeur;
            c.connu = true;
            c.temps = anime ? 0f : -1f;
            c.Ecrire(anime ? c.depart : valeur);
        }

        private void Ecrire(int n) => texte.text = n.ToString(CultureInfo.InvariantCulture);

        private void OnDisable()
        {
            if (temps >= 0f) Ecrire(arrivee);
            temps = -1f;
            bond = new Ressort(0f);
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float dose = MouvementPeau.Dose, dt = MouvementPeau.Dt;
            if (temps >= 0f)
            {
                temps += dt;
                float t = temps / ReglesMouvement.Nombre;
                Ecrire(Mathf.RoundToInt(Mathf.Lerp(depart, arrivee, ReglesMouvement.Sortie(t))));
                if (t < 1f) return;
                temps = -1f;
                bond.Vitesse = 3.2f * dose;
            }
            if (bond.Vitesse == 0f && bond.Valeur == 0f) return;
            bond.Avancer(0f, 5f, .4f, dt);
            if (bond.Pose(0f)) bond = new Ressort(0f);
            transform.localScale = Vector3.one * (1f + bond.Valeur);
        }
    }

    /// <summary>Une barre de progression qui se remplit jusqu'à sa part (DecorPeau.Barre).</summary>
    public sealed class RemplissagePeau : MonoBehaviour
    {
        private RectTransform plein;
        private float depart, arrivee, temps = -1f;

        public static void Vers(RectTransform plein, float part, float depuis)
        {
            GameObject piste = plein.parent.gameObject;
            if (!piste.TryGetComponent(out RemplissagePeau r)) r = piste.AddComponent<RemplissagePeau>();
            if (r.plein == plein && r.temps < ReglesMouvement.Nombre && Mathf.Approximately(part, r.arrivee)) return;   // déjà en route
            r.plein = plein;
            bool anime = MouvementPeau.Dose > 0f && r.isActiveAndEnabled && !Mathf.Approximately(part, depuis);
            r.depart = depuis;
            r.arrivee = part;
            r.temps = anime ? -.15f : 1f;   // un souffle d'attente : l'écran arrive d'abord
            DecorPeau.Remplir(plein, anime ? depuis : part);
        }

        private void OnDisable()
        {
            if (plein != null) DecorPeau.Remplir(plein, arrivee);
            temps = 1f;
        }

        private void Update()
        {
            if (plein == null || temps >= ReglesMouvement.Nombre) return;
            temps += MouvementPeau.Dt;
            DecorPeau.Remplir(plein, Mathf.Lerp(depart, arrivee, ReglesMouvement.Sortie(temps / ReglesMouvement.Nombre)));
        }
    }
}
