using Froggy.Especes;
using Froggy.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// « Choisis ta grenouille » dans l'interface « La peau » (onglet « Grenouilles », ou « Changer d'espèce » dans un
    /// salon) : quatre grandes cartes, chacune à la couleur de sa grenouille et dans l'habit qu'elle porte. Sous les
    /// cartes, le don, le geste et le défaut de celle qui a le focus (ou la souris), verrouillée ou non. La logique (choix,
    /// déblocage, salon) est celle d'EcranEspeces, partagée avec l'ancien style.
    /// </summary>
    public sealed partial class EcranEspeces
    {
        private readonly Text[] details = new Text[3];
        private Text nomDetail;
        private Espece montree;
        private bool peau;

        private void ConstruirePeau(FabriqueMenu f)
        {
            peau = true;
            Habit moi = ThemePeau.Habit;
            Color n = moi.Nuit;
            Vector2 c = DecorPeau.Centre;

            FicheEspece[] fiches = ContenuEspeces.Toutes;
            for (int i = 0; i < fiches.Length; i++) cartes[i] = CartePeau(f, fiches[i], 60f + i * 455f);

            nomDetail = Ecrire(f, 36, n, 60f, 702f, 560f, 60f);
            nomDetail.font = f.PoliceTitre;
            string[] titres = { "Don", "Geste", "Défaut" };
            for (int i = 0; i < 3; i++)
            {
                float x = 60f + i * 400f;
                Ecrire(f, 27, n, x, 770f, 370f, 44f).text = titres[i];
                details[i] = Ecrire(f, 27, n, x, 812f, 370f, 120f);
                details[i].alignment = TextAnchor.UpperLeft;
                details[i].lineSpacing = .95f;
            }
            Ecrire(f, 26, n, 60f, 984f, 1300f, 44f).text = ContenuEspeces.CapacitesAVenir;
            message = Ecrire(f, 28, n, 60f, 934f, 1260f, 48f);

            principal = f.Plein("Jouer", transform, n, moi.Ventre, true, Vector2.zero, new Vector2(400f, 116f), Valider);
            DecorPeau.Poser((RectTransform)principal.transform, c, 1460f, 770f, 400f, 116f);
            retour = f.Plein("Retour", transform, moi.Ventre, n, false, Vector2.zero, new Vector2(400f, 84f), Revenir);
            DecorPeau.Poser((RectTransform)retour.transform, c, 1460f, 912f, 400f, 84f);
            ConstruireConfirmation(f);
        }

        private Button retour;

        private Text Ecrire(FabriqueMenu f, int taille, Color couleur, float x, float y, float l, float h)
        {
            Text t = f.Texte("", transform, taille, couleur, TextAnchor.MiddleLeft, Vector2.zero, Vector2.zero);
            DecorPeau.Poser(t.rectTransform, DecorPeau.Centre, x, y, l, h);
            return t;
        }

        private Carte CartePeau(FabriqueMenu f, FicheEspece fiche, float x)
        {
            Habit h = ContenuSkins.De(fiche.Espece, ChoixSkin.Porte(fiche.Espece));
            var c = new Carte { Espece = fiche.Espece };
            var taille = new Vector2(435f, 530f);
            c.Fond = DecorPeau.Carte("Carte - " + fiche.Nom, transform, h, taille, 128f, out RectTransform bas);
            DecorPeau.Poser(c.Fond.rectTransform, DecorPeau.Centre, x, 152f, taille.x, taille.y);

            Text nom = f.Affiche(fiche.Nom, bas, 33, h.Ventre, TextAnchor.MiddleCenter, new Vector2(0f, 26f), new Vector2(400f, 56f));
            nom.name = "Nom";
            Text role = f.Texte(fiche.Role, bas, 28, h.Ventre, TextAnchor.MiddleCenter, new Vector2(0f, -26f), new Vector2(400f, 44f));

            // la carte choisie porte l'étiquette « Choisie » ; l'anneau, lui, dit seulement où est le focus
            c.Choisie = f.Puce("Choisie", c.Fond.transform, new Vector2(0f, -105f), new Vector2(180f, 52f), h.Fond, h.Nuit, 28)
                .transform.parent.GetComponent<Image>();
            ArriveePeau.Poser(c.Choisie, .5f, auReveil: true);

            c.Bouton = c.Fond.gameObject.AddComponent<Button>();
            c.Bouton.transition = Selectable.Transition.None;
            FocusPeau.Poser(c.Bouton, ThemePeau.Habit.Nuit, .51f, 12f);
            Espece espece = fiche.Espece;
            c.Bouton.onClick.AddListener(() => Choisir(espece));
            c.Fond.gameObject.AddComponent<AuFocus>().Action = () => Detailler(espece);

            // verrouillée : un voile, le cadenas, et son prix à la place du rôle ; toute la carte la débloque
            Image voile = FabriqueMenu.Arrondi("Voile", c.Fond.transform, true, new Color(h.Nuit.r, h.Nuit.g, h.Nuit.b, .6f), .68f);
            voile.rectTransform.SetSiblingIndex(bas.GetSiblingIndex());
            FabriqueMenu.Etirer(voile.rectTransform);
            c.Voile = voile.gameObject;
            c.Verrou = DecorPeau.Cadenas(c.Fond.transform, new Vector2(0f, 70f), 110f, h.Ventre, h.Nuit).gameObject;
            c.Role = role;
            c.TexteRole = fiche.Role;
            return c;
        }

        private void Detailler(Espece espece)
        {
            montree = espece;
            FicheEspece fiche = ContenuEspeces.De(espece);
            nomDetail.text = fiche.Nom;
            details[0].text = fiche.Don;
            details[1].text = fiche.Geste;
            details[2].text = fiche.Defaut;
        }

        private void RafraichirPeau(bool enLigne, ReponseProfil r)
        {
            foreach (Carte c in cartes)
            {
                bool verrou = !Acces(c.Espece);
                c.Choisie.gameObject.SetActive(c.Espece == ChoixEspece.Locale);
                c.Voile.SetActive(verrou);
                c.Verrou.SetActive(verrou);
                c.Role.text = !verrou ? c.TexteRole : enLigne && r.PrixEspece > 0 ? $"Débloquer, {r.PrixEspece} cookies" : "Verrouillée";
            }
            FabriqueMenu.Libeller(principal, DansUnSalon ? "Valider" : "Jouer");
            retour.gameObject.SetActive(!DansUnSalon);
            if (string.IsNullOrEmpty(nomDetail.text)) Detailler(ChoixEspece.Locale);
        }
    }
}
