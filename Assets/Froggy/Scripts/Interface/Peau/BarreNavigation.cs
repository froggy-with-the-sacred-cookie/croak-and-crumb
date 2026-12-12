using System.Collections.Generic;
using Froggy.Especes;
using Froggy.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Le haut de l'écran de « La peau » : le nom du jeu, cinq onglets, les deux monnaies et les réglages. L'onglet ouvert
    /// est posé sur une tache (une forme, pas seulement une couleur). À la manette : les gâchettes hautes passent d'un
    /// onglet à l'autre (actions « UI/OngletPrecedent » et « UI/OngletSuivant »), ou l'on monte jusqu'à la barre. La boutique
    /// n'a pas d'onglet tant qu'elle est fermée (AccesSkins.BoutiqueVisible).
    /// </summary>
    public sealed class BarreNavigation : MonoBehaviour
    {
        private sealed class Onglet
        {
            public Ecran Ecran;
            public Button Bouton;
            public Text Texte;
            public FocusPeau Focus;
            public float Largeur;
        }

        private static readonly (Ecran Ecran, string Nom)[] noms =
        {
            (Ecran.Accueil, "Jouer"), (Ecran.Especes, "Grenouilles"), (Ecran.Boutique, "Boutique"),
            (Ecran.Quetes, "Quêtes"), (Ecran.Profil, "Profil"),
        };

        /// <summary>Les écrans où la barre se montre (dans un salon, elle se cache : on ne quitte pas la salle sans le dire).</summary>
        public static bool Pour(Ecran e) => e == Ecran.Accueil || e == Ecran.Especes || e == Ecran.Boutique || e == Ecran.Quetes || e == Ecran.Profil;

        private readonly List<Onglet> onglets = new List<Onglet>();
        private Text logo, cookies, froggycoins;
        private RectTransform rangee, soldes, gauche, droite;
        private Button reglages;
        private FocusPeau focusReglages;
        private List<Graphic> roue;
        private RectTransform moyeu;
        private Ressort tourRoue;

        // une seule tache, qui saute d'un onglet à l'autre : elle s'étire en route et se pose sur le suivant
        private const float DemiTache = 100f;
        private FormePeau tache;
        private Ressort place, demi;
        private bool posee;
        private Habit avant;
        private float fondu = 1f;
        private Image touchePrecedente, toucheSuivante;
        private Ecran ouvert;
        private Habit habit;
        private InputAction precedent, suivant;

        /// <summary>L'onglet de l'écran ouvert : le focus y va quand l'écran n'a rien à choisir.</summary>
        public Selectable Actif
        {
            get
            {
                foreach (Onglet o in onglets)
                    if (o.Ecran == ouvert) return o.Bouton;
                return null;
            }
        }

        public static BarreNavigation Creer(Transform parent, FabriqueMenu f, System.Action<Ecran> ouvrir)
        {
            RectTransform r = FabriqueMenu.Zone("Barre de navigation", parent, Vector2.zero, Vector2.zero);
            FabriqueMenu.Etirer(r);
            var b = r.gameObject.AddComponent<BarreNavigation>();
            b.Construire(f, ouvrir);
            return b;
        }

        private void Construire(FabriqueMenu f, System.Action<Ecran> ouvrir)
        {
            habit = ThemePeau.Habit;
            logo = f.Affiche("froggy", transform, 52, habit.Nuit, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(logo.rectTransform, DecorPeau.HautGauche, 48f, 28f, 280f, 80f);

            rangee = FabriqueMenu.Zone("Onglets", transform, Vector2.zero, Vector2.zero);
            rangee.anchorMin = rangee.anchorMax = DecorPeau.Haut;
            rangee.anchoredPosition = new Vector2(0f, -68f);
            tache = FormePeau.Tache("Tache", rangee, DecorPeau.Centre, habit.Nuit, Vector2.zero, new Vector2(DemiTache, 37f), 15, .07f);
            foreach (var (ecran, nom) in noms)
            {
                var o = new Onglet { Ecran = ecran };
                RectTransform z = FabriqueMenu.Zone("Onglet - " + nom, rangee, Vector2.zero, Vector2.zero);
                o.Texte = f.Texte(nom, z, 29, habit.Nuit, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
                o.Texte.font = f.PoliceTitre;
                o.Texte.horizontalOverflow = HorizontalWrapMode.Overflow;
                o.Largeur = Mathf.Ceil(o.Texte.preferredWidth);
                z.sizeDelta = new Vector2(o.Largeur + 24f, 60f);
                FabriqueMenu.Etirer(o.Texte.rectTransform);
                var touche = z.gameObject.AddComponent<Image>();   // toute la zone se clique, pas seulement les lettres
                touche.color = Color.clear;
                o.Bouton = z.gameObject.AddComponent<Button>();
                o.Bouton.targetGraphic = o.Texte;
                o.Bouton.colors = FabriqueMenu.TeintesPleines;
                o.Focus = FocusPeau.Poser(o.Bouton, habit.Nuit, .7f, 12f);
                o.Focus.Son = null;   // le souffle de la tache qui part (MenuPrincipal)
                Ecran cible = ecran;
                o.Bouton.onClick.AddListener(() => ouvrir(cible));
                onglets.Add(o);
            }
            gauche = Touche("Onglet précédent", out touchePrecedente);
            droite = Touche("Onglet suivant", out toucheSuivante);

            soldes = FabriqueMenu.Zone("Soldes", transform, Vector2.zero, Vector2.zero);
            soldes.anchorMin = soldes.anchorMax = DecorPeau.HautDroite;
            soldes.anchoredPosition = new Vector2(0f, -68f);
            DecorPeau.Cookie(soldes, new Vector2(-412f, 0f), 44f);
            cookies = f.Texte("", soldes, 32, habit.Nuit, TextAnchor.MiddleLeft, new Vector2(-322f, 0f), new Vector2(124f, 50f));
            DecorPeau.Jeton(soldes, new Vector2(-240f, 0f), 42f);
            froggycoins = f.Texte("", soldes, 32, habit.Nuit, TextAnchor.MiddleLeft, new Vector2(-150f, 0f), new Vector2(124f, 50f));

            RectTransform zr = FabriqueMenu.Zone("Réglages", transform, Vector2.zero, new Vector2(60f, 60f));
            zr.anchorMin = zr.anchorMax = DecorPeau.HautDroite;
            zr.anchoredPosition = new Vector2(-62f, -68f);
            zr.gameObject.AddComponent<Image>().color = Color.clear;
            moyeu = FabriqueMenu.Zone("Moyeu", zr, Vector2.zero, new Vector2(48f, 48f));
            roue = DecorPeau.Roue(moyeu, 48f, habit.Nuit, habit.Fond);
            reglages = zr.gameObject.AddComponent<Button>();
            reglages.transition = Selectable.Transition.None;
            reglages.onClick.AddListener(() => ouvrir(Ecran.Parametres));
            focusReglages = FocusPeau.Poser(reglages, habit.Nuit, FabriqueMenu.FinessePilule(72f), 6f);

            precedent = InputSystem.actions != null ? InputSystem.actions.FindAction("UI/OngletPrecedent") : null;
            suivant = InputSystem.actions != null ? InputSystem.actions.FindAction("UI/OngletSuivant") : null;
            Ranger();
            Solder();
        }

        private RectTransform Touche(string nom, out Image image)
        {
            RectTransform r = FabriqueMenu.Zone(nom, rangee, Vector2.zero, new Vector2(52f, 52f));
            image = r.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return r;
        }

        private void OnEnable()
        {
            ProfilJoueur.Change += Suivre;
            precedent?.Enable();
            suivant?.Enable();
            if (rangee != null) Suivre();
        }

        private void OnDisable()
        {
            ProfilJoueur.Change -= Suivre;
            posee = false;   // au retour, la tache est déjà sur le bon onglet
        }

        private void Suivre()
        {
            Ranger();
            Solder();
        }

        // les onglets côte à côte, centrés ; sans la boutique, ils se resserrent
        private void Ranger()
        {
            const float ecart = 34f;
            float total = -ecart;
            foreach (Onglet o in onglets)
            {
                bool la = o.Ecran != Ecran.Boutique || AccesSkins.BoutiqueVisible();
                o.Bouton.gameObject.SetActive(la);
                if (la) total += o.Largeur + 24f + ecart;
            }
            // un peu à gauche du milieu : les soldes prennent plus de place que le nom du jeu
            float x = -total * .5f - 30f;
            gauche.anchoredPosition = new Vector2(x - 62f, 0f);
            foreach (Onglet o in onglets)
            {
                if (!o.Bouton.gameObject.activeSelf) continue;
                float l = o.Largeur + 24f;
                ((RectTransform)o.Bouton.transform).anchoredPosition = new Vector2(x + l * .5f, 0f);
                x += l + ecart;
            }
            droite.anchoredPosition = new Vector2(x - ecart + 62f, 0f);
            Glisser(0f);
        }

        private void Solder()
        {
            Profil p = ProfilJoueur.Actuel?.Profil;
            soldes.gameObject.SetActive(p != null);
            if (p == null) return;
            // sans séparateur de milliers : l'espace fine du français n'est pas dans la police
            CompteurPeau.Montrer(cookies, p.Cookies);
            CompteurPeau.Montrer(froggycoins, p.Froggycoins);
        }

        /// <summary>L'onglet de cet écran passe sur sa tache.</summary>
        public void Ouvrir(Ecran e)
        {
            ouvert = e;
            Teindre(habit);
            Glisser(0f);
        }

        /// <summary>Aux couleurs de cet habit : celui du joueur, ou celui qu'on regarde dans la boutique.</summary>
        public void Teindre(Habit h)
        {
            if (!h.Meme(habit))
            {
                avant = habit;
                fondu = MouvementPeau.Dose > 0f && isActiveAndEnabled ? 0f : 1f;
            }
            habit = h;
            Peindre();
        }

        // les couleurs de cet instant : entre celles d'avant et celles de l'habit pendant le fondu
        private void Peindre()
        {
            float t = ReglesMouvement.Sortie(fondu);
            Color n = fondu < 1f ? Color.Lerp(avant.Nuit, habit.Nuit, t) : habit.Nuit;
            Color v = fondu < 1f ? Color.Lerp(avant.Ventre, habit.Ventre, t) : habit.Ventre;
            logo.color = cookies.color = froggycoins.color = tache.color = n;
            foreach (Onglet o in onglets)
            {
                o.Texte.color = Color.Lerp(n, v, Couvert(o));
                o.Focus.Teindre(n);
            }
            for (int i = 0; i < roue.Count; i++) roue[i].color = i < roue.Count - 1 ? n : ouvert == Ecran.Boutique ? v : habit.Fond;
            focusReglages.Teindre(n);
            touchePrecedente.color = toucheSuivante.color = n;
        }

        // 1 : la tache est sous ce mot, 0 : elle n'y est pas ; le mot s'éclaircit à son passage
        private float Couvert(Onglet o)
        {
            if (!tache.gameObject.activeSelf || !o.Bouton.gameObject.activeSelf) return 0f;
            float loin = Mathf.Abs(((RectTransform)o.Bouton.transform).anchoredPosition.x - place.Valeur);
            return 1f - Mathf.Clamp01(loin / (o.Largeur * .5f + 20f));
        }

        /// <summary>La tache va vers l'onglet ouvert ; tout de suite la première fois, ou si les menus ne bougent pas.</summary>
        private void Glisser(float dt)
        {
            Onglet sous = null;
            foreach (Onglet o in onglets)
                if (o.Ecran == ouvert && o.Bouton.gameObject.activeSelf) sous = o;
            tache.gameObject.SetActive(sous != null);
            if (sous == null)
            {
                posee = false;
                return;
            }
            float x = ((RectTransform)sous.Bouton.transform).anchoredPosition.x, l = sous.Largeur * .5f + 34f, dose = MouvementPeau.Dose;
            if (!posee || dose <= 0f || !isActiveAndEnabled)
            {
                place = new Ressort(x);
                demi = new Ressort(l);
                posee = true;
            }
            else
            {
                if (place.Pose(x) && demi.Pose(l) && dt > 0f) return;
                place.Avancer(x, 3.6f, MouvementPeau.Amorti(.62f, dose), dt);
                demi.Avancer(l, 3.6f, MouvementPeau.Amorti(.7f, dose), dt);
            }
            float etire = Mathf.Clamp(Mathf.Abs(place.Vitesse) / 6000f, 0f, .45f) * dose;
            tache.rectTransform.anchoredPosition = new Vector2(place.Valeur, 0f);
            tache.rectTransform.localScale = new Vector3(demi.Valeur / DemiTache * (1f + etire), 1f - etire * .55f, 1f);
            Peindre();
        }

        /// <summary>L'onglet d'à côté, en boucle.</summary>
        public Ecran Voisin(int pas)
        {
            var la = new List<Ecran>();
            foreach (Onglet o in onglets)
                if (o.Bouton.gameObject.activeSelf) la.Add(o.Ecran);
            int i = la.IndexOf(ouvert);
            return i < 0 ? ouvert : la[((i + pas) % la.Count + la.Count) % la.Count];
        }

        /// <summary>-1 ou 1 si une gâchette vient de demander l'onglet d'à côté ; 0 sinon.</summary>
        public int Demande()
        {
            if (precedent != null && precedent.WasPressedThisFrame()) return -1;
            return suivant != null && suivant.WasPressedThisFrame() ? 1 : 0;
        }

        private void Update()
        {
            float dt = MouvementPeau.Dt, dose = MouvementPeau.Dose;
            Glisser(dt);
            if (fondu < 1f)
            {
                fondu = dose > 0f ? Mathf.Min(1f, fondu + dt / ReglesMouvement.Couleurs) : 1f;
                Peindre();
            }
            float but = focusReglages.Vif ? -90f : 0f;   // la roue tourne d'un quart sous la main
            if (dose <= 0f) tourRoue = new Ressort(0f);
            else tourRoue.Avancer(but, 2.6f, MouvementPeau.Amorti(.5f, dose), dt);
            if (Mathf.Abs(moyeu.localEulerAngles.z - Mathf.Repeat(tourRoue.Valeur, 360f)) > .05f)
                moyeu.localEulerAngles = new Vector3(0f, 0f, tourRoue.Valeur);

            Sprite g = Gamepad.current != null ? IconesTouches.Pour(precedent, 0) : null;
            Sprite d = Gamepad.current != null ? IconesTouches.Pour(suivant, 0) : null;
            touchePrecedente.enabled = g != null;
            toucheSuivante.enabled = d != null;
            touchePrecedente.sprite = g;
            toucheSuivante.sprite = d;
        }
    }
}
