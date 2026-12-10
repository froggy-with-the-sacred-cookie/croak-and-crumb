using System;
using System.Globalization;
using Froggy.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// L'en-tête de l'accueil (PROGRESSION.md, section 5) : le niveau, la barre d'XP, le solde de cookies (avec l'icône du
    /// cookie du HUD) et le bouton « Quêtes (N) » ; hors ligne, le niveau du certificat gardé sur la machine (PROGRESSION.md,
    /// section 13) et un message, ou seulement « Hors ligne : les parties ne rapportent rien » sans certificat. Sous
    /// l'en-tête, ce qu'une reconnexion a récupéré des parties hors ligne. Il suit ProfilJoueur et ne montre que ce que
    /// le serveur a donné (réponse ou certificat signé). Style FabriqueMenu, à faire valider par Julien.
    /// </summary>
    public sealed class EnTeteProgression : MonoBehaviour
    {
        private const float Largeur = 1040f, Hauteur = 76f, LargeurBarre = 220f;

        private RectTransform contenu, remplissage;
        private Text niveau, xp, cookies, horsLigne, recuperation;
        private GameObject iconeCookie;

        /// <summary>« Quêtes (N) » : ouvre l'écran des quêtes ; caché hors ligne.</summary>
        public Button BoutonQuetes { get; private set; }

        public string TexteNiveau => Lu(niveau);
        public string TexteXp => Lu(xp);
        public string TexteCookies => Lu(cookies);
        public string TexteHorsLigne => Lu(horsLigne);
        public string TexteRecuperation => Lu(recuperation);

        /// <summary>
        /// Pose l'en-tête en haut de l'écran, centré sur <paramref name="ancreX"/> (0,69 : au-dessus du tableau du jardin de
        /// l'accueil en variante A ; 0,5 : au milieu).
        /// </summary>
        public static EnTeteProgression Creer(Transform parent, FabriqueMenu f, Action ouvrirQuetes, float ancreX = .5f)
        {
            RectTransform fond = FabriqueMenu.Panneau("En-tête de la progression", parent, Vector2.zero,
                new Vector2(Largeur, Hauteur), FabriqueMenu.NuitProfonde, FabriqueMenu.Turquoise);
            fond.anchorMin = fond.anchorMax = new Vector2(ancreX, 1f);
            fond.anchoredPosition = new Vector2(0f, -110f);
            var tete = fond.gameObject.AddComponent<EnTeteProgression>();
            tete.Construire(f, ouvrirQuetes);
            tete.Suivre();
            return tete;
        }

        private void Construire(FabriqueMenu f, Action ouvrirQuetes)
        {
            contenu = FabriqueMenu.Zone("Contenu", transform, Vector2.zero, new Vector2(Largeur, Hauteur));
            niveau = f.Texte("", contenu, 32, FabriqueMenu.Ivoire, TextAnchor.MiddleLeft, new Vector2(-420f, 0f), new Vector2(150f, 50f));

            Image piste = FabriqueMenu.Arrondi("Barre d'XP", contenu, true, FabriqueMenu.Nuit, 3f);
            FabriqueMenu.Placer(piste.rectTransform, new Vector2(-230f, 0f), new Vector2(LargeurBarre, 22f));
            Image plein = FabriqueMenu.Arrondi("XP", piste.transform, true, FabriqueMenu.Anis, 3f);
            remplissage = plein.rectTransform;
            remplissage.anchorMin = Vector2.zero;
            remplissage.anchorMax = new Vector2(0f, 1f);
            remplissage.pivot = new Vector2(0f, .5f);
            remplissage.anchoredPosition = Vector2.zero;
            remplissage.sizeDelta = Vector2.zero;
            Image bord = FabriqueMenu.Arrondi("Bord", piste.transform, false, FabriqueMenu.Turquoise, 3f);
            FabriqueMenu.Etirer(bord.rectTransform);

            xp = f.Texte("", contenu, 24, FabriqueMenu.Ivoire, TextAnchor.MiddleLeft, new Vector2(-25f, 0f), new Vector2(170f, 40f));

            var objet = new GameObject("Cookie", typeof(RectTransform), typeof(Image));
            objet.transform.SetParent(contenu, false);
            var icone = objet.GetComponent<Image>();
            icone.sprite = Resources.Load<Sprite>(VueHud.DossierIcones + "cookie");
            icone.preserveAspect = true;
            icone.raycastTarget = false;
            if (icone.sprite == null) icone.color = FabriqueMenu.Anis;
            iconeCookie = objet;
            FabriqueMenu.Placer(icone.rectTransform, new Vector2(100f, 0f), new Vector2(46f, 46f));
            cookies = f.Texte("", contenu, 32, FabriqueMenu.Ivoire, TextAnchor.MiddleLeft, new Vector2(185f, 0f), new Vector2(130f, 50f));

            BoutonQuetes = f.Pilule(ContenuProgression.BoutonQuetes(0), transform, new Vector2(385f, 0f), new Vector2(230f, 58f),
                () => ouvrirQuetes?.Invoke());

            horsLigne = f.Texte("", transform, 28, FabriqueMenu.Ivoire, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(Largeur - 60f, 50f));
            recuperation = f.Texte("", transform, 24, FabriqueMenu.Anis, TextAnchor.MiddleCenter, new Vector2(0f, -Hauteur * .5f - 24f),
                new Vector2(Largeur, 36f));
        }

        private void OnEnable()
        {
            ProfilJoueur.Change += Suivre;
            Suivre();
        }

        private void OnDisable() => ProfilJoueur.Change -= Suivre;

        private void Suivre()
        {
            if (niveau == null) return;
            Montrer(ProfilJoueur.Actuel);
            string t = ContenuProgression.Recuperees(ProfilJoueur.Recuperation);
            recuperation.text = t;
            recuperation.gameObject.SetActive(t.Length > 0);
        }

        /// <summary>
        /// Montre ce profil ; null (hors ligne, ou pas encore de réponse) : le niveau du certificat s'il y en a un, sinon le
        /// message hors ligne.
        /// </summary>
        public void Montrer(ReponseProfil r)
        {
            if (niveau == null) return;
            Profil p = r?.Profil;
            bool enLigne = p != null;
            ReponseProfil certifie = enLigne ? null : ProfilJoueur.HorsLigne;
            if (!enLigne && certifie != null)
            {
                r = certifie;
                p = certifie.Profil;
            }
            bool niveauConnu = p != null;
            contenu.gameObject.SetActive(niveauConnu);
            BoutonQuetes.gameObject.SetActive(enLigne);
            iconeCookie.SetActive(enLigne);
            cookies.gameObject.SetActive(enLigne);
            horsLigne.gameObject.SetActive(!enLigne);
            // avec le niveau affiché, le message se range à droite, à la place des cookies et des quêtes
            horsLigne.rectTransform.anchoredPosition = niveauConnu ? new Vector2(265f, 0f) : Vector2.zero;
            horsLigne.rectTransform.sizeDelta = niveauConnu ? new Vector2(480f, 50f) : new Vector2(Largeur - 60f, 50f);
            horsLigne.fontSize = niveauConnu ? 22 : 28;
            horsLigne.text = enLigne ? ""
                : !ProfilJoueur.Repondu ? ContenuProgression.Connexion
                : ProfilJoueur.Memoire.Tickets.Count > 0 ? ContenuProgression.HorsLigneEnAttente : ContenuProgression.HorsLigneAccueil;
            if (!niveauConnu) return;

            int palier = ReglesNiveaux.Palier(p.Niveau, r.XpParNiveau);
            niveau.text = ContenuProgression.Niveau(p.Niveau);
            xp.text = ContenuProgression.Barre(p.XpDansNiveau, palier);
            remplissage.sizeDelta = new Vector2(LargeurBarre * Mathf.Clamp01(p.XpDansNiveau / (float)palier), 0f);
            // sans séparateur de milliers : l'espace fine du français n'est pas dans la police du menu
            if (!enLigne) return;
            cookies.text = p.Cookies.ToString(CultureInfo.InvariantCulture);
            FabriqueMenu.Libeller(BoutonQuetes, ContenuProgression.BoutonQuetes(ContenuProgression.QuetesEnCours(p)));
        }

        private static string Lu(Text t) => t != null && t.gameObject.activeInHierarchy ? t.text : "";
    }
}
