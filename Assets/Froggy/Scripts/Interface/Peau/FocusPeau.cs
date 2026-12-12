using Froggy.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Ce qui rend un bouton de « La peau » vivant : il gonfle au survol, s'écrase à l'appui, rebondit au relâché, et dit non
    /// de la tête s'il ne peut rien faire. Le focus est un anneau autour ; le survol ne fait que grossir : un seul anneau à
    /// l'écran, donc un seul bouton que « Entrée » ou la manette va déclencher. Une forme, pas une teinte : il se voit
    /// quelles que soient les couleurs de la grenouille. Les portraits d'une carte grandissent dans leur cadre, l'un après
    /// l'autre. Le mouvement se dose (MouvementPeau) ; le clic, lui, ne dépend jamais de ce qui bouge.
    /// </summary>
    public sealed class FocusPeau : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        private AnneauPeau anneau;
        private Selectable cible;
        private Graphic[] zones;
        private Text libelle;
        private bool choisi, survol, enfonce, eveille, actifAvant = true;
        private Ressort taille = new Ressort(1f), ecrase;
        private float attente, valide, non = -1f, vifDepuis;
        private RectTransform[] portraits;
        private Ressort[] bonds;

        /// <summary>Le son de l'appui ; null : le bouton a le sien ailleurs (un onglet).</summary>
        public IdSon? Son = IdSon.MenuClic;

        /// <summary>Un curseur : ni écrasement ni onde, la poignée suit déjà la main.</summary>
        public bool Leger;

        /// <summary>Combien il gonfle par rapport aux autres : plus de 1 pour le bouton qui compte le plus à l'écran.</summary>
        public float Ample = 1f;

        public static FocusPeau Poser(Selectable cible, Color couleur, float finesse, float marge = 10f)
        {
            var f = cible.gameObject.AddComponent<FocusPeau>();
            f.cible = cible;
            f.zones = cible.GetComponents<Graphic>();
            f.anneau = AnneauPeau.Poser("Focus", cible.transform, couleur, finesse, marge);
            return f;
        }

        public void Teindre(Color couleur) => anneau.Couleur = couleur;

        private bool Actif => cible == null || cible.IsInteractable();

        /// <summary>Sous la souris, ou avec le focus, et cliquable.</summary>
        public bool Vif => Actif && (choisi || survol);

        // ---------------------------------------------------------------- Ce que fait le joueur

        public void OnSelect(BaseEventData e)
        {
            choisi = true;
            // déplacé aux flèches ou à la manette ; un focus donné par l'écran ou par un clic ne sonne pas
            if (e is AxisEventData && Actif) SonsMenu.Jouer(IdSon.MenuSurvol);
            Montrer();
        }

        public void OnDeselect(BaseEventData e)
        {
            choisi = false;
            Montrer();
        }

        public void OnPointerEnter(PointerEventData e)
        {
            survol = true;
            if (Actif && !Leger) taille.Vitesse += .35f * MouvementPeau.Dose;   // un petit sursaut sous la souris
            // la souris a bougé jusqu'ici ; si c'est l'écran qui est arrivé sous elle, on se tait
            if (e != null && e.delta.sqrMagnitude > 0f && Actif) SonsMenu.Jouer(IdSon.MenuSurvol);
            Montrer();
        }

        public void OnPointerExit(PointerEventData e)
        {
            survol = false;
            Montrer();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e != null && e.button != PointerEventData.InputButton.Left) return;
            if (!Actif)
            {
                Refuser();
                return;
            }
            enfonce = true;
            if (Son.HasValue) SonsMenu.Jouer(Son.Value);
            if (!Leger && e != null) OndesPeau.Goutte(e.position, anneau.Couleur, Encre);
            Montrer();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!enfonce) return;
            enfonce = false;
            ecrase.Vitesse -= .5f * MouvementPeau.Dose;
            Montrer();
        }

        public void OnSubmit(BaseEventData e)
        {
            if (Leger) return;
            if (!Actif)
            {
                Refuser();
                return;
            }
            if (Son.HasValue) SonsMenu.Jouer(Son.Value);
            OndesPeau.Tour((RectTransform)transform, anneau.Couleur);
            valide = .09f;   // Entrée n'a pas de relâché : un appui court, puis le rebond
            Montrer();
        }

        /// <summary>« Non » : le bouton tourne la tête, avec un son sourd. Le message, lui, dit pourquoi.</summary>
        public void Refuser()
        {
            SonsMenu.Jouer(IdSon.MenuRefus);
            non = 0f;
            Montrer();
        }

        /// <summary>Le bouton arrive avec son écran, après ce délai : un peu petit, déjà cliquable.</summary>
        public void Arriver(float delai)
        {
            float dose = MouvementPeau.Dose;
            if (dose <= 0f || !isActiveAndEnabled) return;
            taille = new Ressort(1f - .2f * dose);
            attente = delai;
            eveille = true;
            Appliquer(0f);
        }

        // ---------------------------------------------------------------- Le mouvement

        private Color Encre
        {
            get
            {
                if (libelle == null) libelle = GetComponentInChildren<Text>();
                return libelle != null ? libelle.color : anneau.Couleur;
            }
        }

        private Vector2 Cote => ((RectTransform)transform).rect.size;
        private bool Bas => Actif && !Leger && (enfonce && survol || valide > 0f);
        private float Cible => Bas ? 1f - ReglesMouvement.Enfonce(Cote) : Vif ? 1f + ReglesMouvement.Gonfle(Cote) * Ample * (survol ? 1f : ReglesMouvement.AuFocus) : 1f;

        private void OnDisable()
        {
            choisi = survol = enfonce = false;
            valide = attente = 0f;
            Montrer();
        }

        private void Montrer()
        {
            if (anneau == null) return;
            anneau.Montrer(Actif && choisi);
            if (MouvementPeau.Dose > 0f && isActiveAndEnabled)
            {
                eveille = true;
                return;
            }
            taille = new Ressort(Cible);
            ecrase = new Ressort(0f);
            non = -1f;
            eveille = false;
            if (bonds != null)
                for (int i = 0; i < bonds.Length; i++) bonds[i] = new Ressort(0f);
            Appliquer(0f);
        }

        private void Update()
        {
            bool actif = Actif;
            if (actif != actifAvant)
            {
                actifAvant = actif;
                Montrer();   // grisé ou rallumé pendant qu'on est dessus : l'anneau suit
            }
            if (!eveille) return;
            float dose = MouvementPeau.Dose, dt = MouvementPeau.Dt;
            if (dose <= 0f)
            {
                Montrer();
                return;
            }
            if (attente > 0f && (attente -= dt) > 0f) return;
            if (valide > 0f && (valide -= dt) <= 0f) ecrase.Vitesse -= .5f * dose;

            bool bas = Bas;
            float but = Cible;
            taille.Avancer(but, bas ? 9f : 5.5f, bas ? .9f : MouvementPeau.Amorti(.5f, dose), dt);
            ecrase.Avancer(bas ? ReglesMouvement.Ecrase * dose : 0f, bas ? 9f : 6f, bas ? .9f : MouvementPeau.Amorti(.35f, dose), dt);
            float angle = 0f;
            if (non >= 0f)
            {
                angle = ReglesMouvement.Non(non += dt, Cote.x) * dose;
                if (non >= ReglesMouvement.DureeNon) non = -1f;
            }
            bool poses = Portraits(dose, dt);
            if (!bas && non < 0f && poses && taille.Pose(but) && ecrase.Pose(0f))
            {
                taille = new Ressort(but);
                ecrase = new Ressort(0f);
                eveille = false;
            }
            Appliquer(angle);
        }

        // les grenouilles d'une carte se redressent dans leur cadre, l'une après l'autre ; vrai quand elles sont posées
        private bool Portraits(float dose, float dt)
        {
            if (portraits == null)
            {
                var l = new System.Collections.Generic.List<RectTransform>();
                foreach (RawImage r in GetComponentsInChildren<RawImage>(true))
                    if (r.name == DecorPeau.NomPortrait) l.Add(r.rectTransform);
                portraits = l.ToArray();
                bonds = new Ressort[portraits.Length];
            }
            if (portraits.Length == 0) return true;
            vifDepuis = Vif ? vifDepuis + dt : 0f;
            bool poses = true;
            for (int i = 0; i < portraits.Length; i++)
            {
                float but = Vif && vifDepuis > i * .05f ? 1f : 0f;
                bonds[i].Avancer(but, 4.5f, MouvementPeau.Amorti(.38f, dose), dt);
                poses &= bonds[i].Pose(but) && (but > 0f || !Vif);
            }
            return poses;
        }

        private void Appliquer(float angle)
        {
            Vector2 e = ReglesMouvement.Echelle(taille.Valeur, ecrase.Valeur);
            transform.localScale = new Vector3(e.x, e.y, 1f);
            transform.localEulerAngles = new Vector3(0f, 0f, angle);
            if (portraits != null)
                for (int i = 0; i < portraits.Length; i++)
                    if (portraits[i] != null) portraits[i].localScale = new Vector3(1f + .045f * bonds[i].Valeur, 1f + .085f * bonds[i].Valeur, 1f);
            if (Leger || zones == null) return;
            Vector2 c = Cote;
            float x = -ReglesMouvement.Rattrapage(c.x, e.x), y = -ReglesMouvement.Rattrapage(c.y, e.y);
            foreach (Graphic g in zones)
                if (g != null) g.raycastPadding = new Vector4(x, y, x, y);
        }
    }
}
