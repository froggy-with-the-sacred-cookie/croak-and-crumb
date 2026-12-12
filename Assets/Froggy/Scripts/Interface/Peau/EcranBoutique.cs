using System;
using System.Globalization;
using System.Threading.Tasks;
using Froggy.Especes;
using Froggy.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// La boutique de skins (demandée par Florent le 12 décembre 2026 ; PROGRESSION.md, section 6 bis) : les huit skins à
    /// droite, celui qu'on regarde porté par sa grenouille à gauche, et tout l'écran à ses couleurs. Un seul bouton, qui
    /// dit ce qu'il fait : « Acheter », « Porter », « Retirer », « Débloquer » la grenouille. L'achat se confirme, et le
    /// serveur décide (prix et solde viennent de lui). Un skin ne change que l'allure, et l'écran le dit.
    /// </summary>
    public sealed class EcranBoutique : EcranMenu
    {
        public const string Promesse = "Un skin change ton allure, jamais tes chances de gagner.";

        /// <summary>Ce que le bouton fera du skin regardé.</summary>
        public enum Geste { Fermee, Debloquer, Acheter, Porter, Retirer }

        private sealed class Carte
        {
            public Habit Habit;
            public Button Bouton;
            public AnneauPeau Cadre;
            public Text Etat;
            public RectTransform Jeton;
            public FocusPeau Focus;
        }

        /// <summary>L'appel au serveur (un test le remplace).</summary>
        public static Func<string, Task<ReponseProfil>> Achat = ClientProgression.AcheterSkin;

        private static string dernierVu;   // gardé quand l'interface se repeint

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => dernierVu = null;

        private readonly Carte[] cartes = new Carte[ReglesSkins.Catalogue.Length];
        private Image fond;
        private FormePeau region, ombre;
        private Text nom, sousTitre, libelle, prix, phrase;
        private RectTransform jeton;
        private Button principal;
        private FocusPeau focusPrincipal;
        private VitrineFroggy vitrine;
        private ConfirmationPeau confirmation;
        private Habit vu;
        private string message = "";
        private bool enCours;

        public override Selectable PremierFocus => cartes[Array.IndexOf(ReglesSkins.Catalogue, vu.Skin)].Bouton;
        public override bool Modal => confirmation != null && confirmation.Ouverte;
        public override string Message { get => message; set { message = value ?? ""; Rafraichir(); } }

        /// <summary>Le skin regardé.</summary>
        public Habit Vu => vu;
        public ConfirmationPeau Confirmation => confirmation;
        public string TexteBouton => libelle.text;
        public string TexteEtat(int i) => cartes[i].Etat.text;

        public override bool Retour()
        {
            if (Modal) confirmation.Fermer();
            else Menu.Afficher(Ecran.Accueil);
            return true;
        }

        protected override void Construire()
        {
            FabriqueMenu f = Fabrique;
            Vector2 c = DecorPeau.Centre;
            fond = new GameObject("Fond", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fond.transform.SetParent(transform, false);
            fond.raycastTarget = false;
            FabriqueMenu.Etirer(fond.rectTransform);
            region = DecorPeau.Forme("Région", transform, c, Color.white,
                -1200, -400, 700, -400, 760, -80, 850, 90, 800, 330, 860, 560, 800, 820, 850, 1160, 780, 1480, -1200, 1480);

            nom = f.Affiche("", transform, 140, Color.white, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(nom.rectTransform, c, 62f, 160f, 700f, 190f);
            sousTitre = f.Texte("", transform, 31, Color.white, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(sousTitre.rectTransform, c, 68f, 344f, 700f, 48f);
            ombre = DecorPeau.Tache(transform, c, Color.white, 430f, 880f, 230f, 32f, .05f);
            vitrine = VitrineFroggy.Creer(transform, c, DecorPeau.P(c, 430f, 888f), 465f);

            principal = f.Plein("Acheter", transform, Color.white, Color.black, true, Vector2.zero, new Vector2(700f, 96f), Agir);
            DecorPeau.Poser((RectTransform)principal.transform, c, 60f, 945f, 700f, 96f);
            focusPrincipal = principal.GetComponent<FocusPeau>();
            libelle = principal.GetComponentInChildren<Text>(true);
            libelle.resizeTextForBestFit = false;
            libelle.fontSize = 40;
            libelle.horizontalOverflow = HorizontalWrapMode.Overflow;
            jeton = DecorPeau.Jeton(principal.transform, Vector2.zero, 44f);
            prix = f.Texte("", principal.transform, 38, Color.black, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(160f, 60f));

            for (int i = 0; i < cartes.Length; i++) cartes[i] = ConstruireCarte(f, i);
            phrase = f.Texte("", transform, 28, Color.white, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(phrase.rectTransform, c, 915f, 968f, 968f, 84f);

            confirmation = ConfirmationPeau.Creer(transform, f);
            vu = Depart();
            Rafraichir();
        }

        // le dernier regardé, sinon celui que le joueur porte, sinon le premier de sa grenouille
        private static Habit Depart()
        {
            if (ContenuSkins.Trouver(dernierVu, out Habit h)) return h;
            Habit porte = ThemePeau.Habit;
            return porte.Skin != null ? porte : ContenuSkins.Pour(porte.Espece)[1];
        }

        private Carte ConstruireCarte(FabriqueMenu f, int i)
        {
            ContenuSkins.Trouver(ReglesSkins.Catalogue[i], out Habit h);
            var carte = new Carte { Habit = h };
            float x = 915f + i % 4 * 248f, y = 170f + i / 4 * 405f;
            Image racine = DecorPeau.Carte("Carte - " + h.Skin, transform, h, new Vector2(224f, 368f), 106f, out RectTransform bas);
            DecorPeau.Poser(racine.rectTransform, DecorPeau.Centre, x, y, 224f, 368f);

            // le skin regardé : un cadre épais, détaché de la carte (une forme, pas seulement une couleur)
            carte.Cadre = AnneauPeau.Poser("Regardé", racine.transform, Color.white, .52f, 11f);

            f.Affiche(h.Nom, bas, 27, h.Ventre, TextAnchor.MiddleCenter, new Vector2(0f, 23f), new Vector2(204f, 44f));
            carte.Etat = f.Texte("", bas, 27, h.Ventre, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(200f, 40f));
            carte.Jeton = DecorPeau.Jeton(bas, Vector2.zero, 30f);

            carte.Bouton = racine.gameObject.AddComponent<Button>();
            carte.Bouton.transition = Selectable.Transition.None;
            carte.Focus = FocusPeau.Poser(carte.Bouton, Color.white, .52f, 11f);   // le même cadre : le focus se voit à la taille
            var suivre = racine.gameObject.AddComponent<AuFocus>();
            suivre.Survol = false;
            suivre.Action = () => Regarder(h);
            carte.Bouton.onClick.AddListener(() =>
            {
                Regarder(h);
                if (EventSystem.current != null && principal.interactable) principal.Select();
            });
            return carte;
        }

        private void OnEnable()
        {
            ProfilJoueur.Change += Rafraichir;
            ChoixSkin.Change += Rafraichir;
            VersionProgression.Change += Rafraichir;
            if (vitrine == null) return;
            message = "";
            Rafraichir();
            vitrine.Montrer(vu);
        }

        private void OnDisable()
        {
            ProfilJoueur.Change -= Rafraichir;
            ChoixSkin.Change -= Rafraichir;
            VersionProgression.Change -= Rafraichir;
            if (confirmation != null) confirmation.gameObject.SetActive(false);
        }

        /// <summary>Regarde ce skin : l'écran prend ses couleurs, la grenouille le porte.</summary>
        public void Regarder(Habit h)
        {
            if (h.Meme(vu)) return;
            vu = h;
            dernierVu = h.Skin;
            message = "";
            Rafraichir();
            vitrine.Montrer(h);
            vitrine.Sauter();
        }

        /// <summary>Ce que le bouton fait de ce skin, d'après le profil connu.</summary>
        public static Geste Pour(Habit h, ReponseProfil r)
        {
            if (AccesSkins.Possede(h.Skin) && AccesEspeces.Possede(h.Espece))
                return ChoixSkin.Porte(h.Espece) == h.Skin && ChoixEspece.Locale == h.Espece ? Geste.Retirer : Geste.Porter;
            if (r?.Profil == null || ReglesSkins.Prix(h.Skin, r.Skins) == null) return Geste.Fermee;
            // pour le serveur, seules comptent les grenouilles vraiment débloquées (pas la bascule « espèces libres »)
            return h.Espece != Espece.Froggy && !r.Profil.Especes.Contains(h.Espece.ToString()) ? Geste.Debloquer : Geste.Acheter;
        }

        private void Agir()
        {
            string grenouille = ContenuEspeces.De(vu.Espece).Nom;
            ReponseProfil r = ProfilJoueur.Actuel;
            switch (Pour(vu, r))
            {
                case Geste.Porter:
                    Habit aMettre = vu;
                    ChoixSkin.Porter(aMettre.Espece, aMettre.Skin);
                    ChoixEspece.Locale = aMettre.Espece;
                    Message = $"{grenouille} porte {aMettre.Nom}.";
                    vitrine.Jouer("Victoire");
                    break;
                case Geste.Retirer:
                    ChoixSkin.Porter(vu.Espece, null);
                    Message = $"{grenouille} reprend son habit d'origine.";
                    break;
                case Geste.Debloquer:
                    Menu.Afficher(Ecran.Especes);
                    break;
                case Geste.Acheter:
                    int cout = ReglesSkins.Prix(vu.Skin, r.Skins).Value, reste = r.Profil.Froggycoins - cout;
                    if (reste < 0)
                    {
                        Message = $"Il te manque {-reste} froggycoins pour {vu.Nom}.";
                        focusPrincipal.Refuser();
                    }
                    else confirmation.Ouvrir($"Acheter {vu.Nom} pour {cout} froggycoins ?\nIl t'en restera {reste}.", "Acheter", () => _ = Acheter());
                    break;
            }
        }

        /// <summary>L'achat confirmé : le serveur décide. Sans réponse, rien n'est dépensé et l'écran le dit.</summary>
        public async Task Acheter()
        {
            if (enCours) return;
            enCours = true;
            Habit h = vu;
            Rafraichir();
            ReponseProfil r = await Achat(h.Skin);
            enCours = false;
            if (this == null) return;   // l'écran est parti pendant l'attente
            if (r == null)
            {
                Message = $"Pas de réseau : {h.Nom} n'est pas acheté, tes froggycoins sont intacts.";
                Reprendre();
                focusPrincipal.Refuser();
                return;
            }
            ProfilJoueur.Recevoir(r);
            if (!string.IsNullOrEmpty(r.Erreur))
            {
                Message = "Achat refusé : " + r.Erreur + ".";
                Reprendre();
                focusPrincipal.Refuser();
            }
            else
            {
                Message = $"{h.Nom} est à toi !";
                Reprendre();
                SonsMenu.Jouer(Audio.IdSon.MenuAchat);
                OndesPeau.Gerbe(vitrine.Milieu, h.Ventre, h.Nuit);
                if (h.Meme(vu)) vitrine.Jouer("Victoire");
            }
        }

        // grisé pendant l'achat, le bouton a perdu le focus : sans ça, la manette ne commande plus rien
        private void Reprendre()
        {
            EventSystem e = EventSystem.current;
            if (e != null && e.currentSelectedGameObject == null && isActiveAndEnabled && principal.IsInteractable()) principal.Select();
        }

        /// <summary>Redessine tout : couleurs du skin regardé, prix, ce qui est à soi, ce que fait le bouton.</summary>
        public void Rafraichir()
        {
            if (confirmation == null) return;
            ReponseProfil r = ProfilJoueur.Actuel;
            FonduPeau.Vers(fond, vu.Ventre);
            FonduPeau.Vers(region, vu.Fond);
            FonduPeau.Vers(ombre, vu.Nuit);
            nom.text = vu.Nom;
            FonduPeau.Vers(nom, vu.Ventre);
            Geste g = Pour(vu, r);
            string grenouille = ContenuEspeces.De(vu.Espece).Nom;
            sousTitre.text = "Skin de " + grenouille + (g == Geste.Retirer ? ", porté" : g == Geste.Porter ? ", à toi" : "");
            FonduPeau.Vers(sousTitre, vu.Nuit);
            FonduPeau.Vers(phrase, vu.Nuit);
            phrase.text = message != "" ? message
                : g != Geste.Fermee ? Promesse
                : r?.Profil != null ? "La boutique n'est pas encore ouverte."
                : ProfilJoueur.Repondu ? "Hors ligne : la boutique rouvre une fois connecté." : ContenuProgression.Connexion;

            foreach (Carte c in cartes)
            {
                Geste etat = Pour(c.Habit, r);
                int? cout = ReglesSkins.Prix(c.Habit.Skin, r?.Skins);
                bool vendu = (etat == Geste.Acheter || etat == Geste.Debloquer) && cout != null;
                c.Etat.text = etat == Geste.Retirer ? "Porté" : etat == Geste.Porter ? "À toi" : vendu ? Nombre(cout.Value) : "Bientôt";
                c.Jeton.gameObject.SetActive(vendu);
                float l = c.Etat.preferredWidth, large = l + (vendu ? 38f : 0f);
                c.Jeton.anchoredPosition = new Vector2(-large * .5f + 15f, -20f);
                c.Etat.rectTransform.sizeDelta = new Vector2(l + 8f, 40f);
                c.Etat.rectTransform.anchoredPosition = new Vector2(large * .5f - l * .5f + 4f, -20f);
                c.Cadre.Couleur = vu.Nuit;
                c.Cadre.Montrer(c.Habit.Meme(vu));
                c.Focus.Teindre(vu.Nuit);
            }

            // clair sur la couleur de la peau ; enfoncé dans la nuit quand c'est lui qu'on porte déjà
            FabriqueMenu.Activer(principal, g != Geste.Fermee && !enCours);
            Color encre = g == Geste.Retirer ? vu.Ventre : vu.Nuit;
            FonduPeau.Vers(principal.image, g == Geste.Retirer ? vu.Nuit : vu.Ventre);
            FonduPeau.Vers(prix, encre);
            FonduPeau.Vers(libelle, new Color(encre.r, encre.g, encre.b, principal.interactable ? 1f : .45f));   // grisé, son texte aussi
            focusPrincipal.Teindre(vu.Nuit);
            libelle.text = enCours ? "Achat en cours…" : g switch
            {
                Geste.Retirer => "Retirer",
                Geste.Porter => "Porter",
                Geste.Debloquer => "Débloquer " + grenouille.Split(' ')[0],
                Geste.Acheter => "Acheter",
                _ => "Indisponible"
            };
            bool avecPrix = g == Geste.Acheter && !enCours;
            jeton.gameObject.SetActive(avecPrix);
            prix.gameObject.SetActive(avecPrix);
            float lt = libelle.preferredWidth, total = lt;
            if (avecPrix)
            {
                prix.text = Nombre(ReglesSkins.Prix(vu.Skin, r.Skins).Value);
                total += 30f + 44f + 12f + prix.preferredWidth;
                jeton.anchoredPosition = new Vector2(-total * .5f + lt + 52f, 0f);
                prix.rectTransform.anchoredPosition = new Vector2(-total * .5f + lt + 86f + 80f, 0f);
            }
            libelle.rectTransform.sizeDelta = new Vector2(lt + 4f, 70f);
            libelle.rectTransform.anchoredPosition = new Vector2((lt - total) * .5f, 0f);
            if (Menu != null) Menu.TeindreLaBarre(vu);
        }

        private static string Nombre(int n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
