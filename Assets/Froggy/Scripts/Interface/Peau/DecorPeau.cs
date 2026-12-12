using System.Collections.Generic;
using Froggy.Especes;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// Les dessins de « La peau » : grandes formes souples, motif de la grenouille (taches, rayures, bande, joues), jeton du
    /// froggycoin, roue des réglages, cadenas. Tout est dessiné par code, donc net à toute taille et à la couleur voulue.
    /// Les positions sont celles des maquettes : 1920 × 1080 depuis le coin haut gauche, y vers le bas. Chaque dessin
    /// s'accroche à un bord (ancre) : sur un écran plus large ou plus haut, il suit ce bord.
    /// </summary>
    public static class DecorPeau
    {
        public static readonly Vector2 HautGauche = new Vector2(0f, 1f), HautDroite = Vector2.one, BasGauche = Vector2.zero,
            BasDroite = new Vector2(1f, 0f), Centre = new Vector2(.5f, .5f), Haut = new Vector2(.5f, 1f), Bas = new Vector2(.5f, 0f),
            Gauche = new Vector2(0f, .5f), Droite = new Vector2(1f, .5f);

        /// <summary>L'image d'une grenouille dans sa carte : FocusPeau la redresse au survol.</summary>
        public const string NomPortrait = "Portrait";

        /// <summary>Un point de la maquette, vu depuis cette ancre.</summary>
        public static Vector2 P(Vector2 ancre, float x, float y) =>
            new Vector2(x - ancre.x * 1920f, (1f - ancre.y) * 1080f - y);

        /// <summary>Une zone de la maquette (coin haut gauche, taille), accrochée à cette ancre.</summary>
        public static RectTransform Zone(string nom, Transform parent, Vector2 ancre, float x, float y, float l, float h)
        {
            RectTransform r = FabriqueMenu.Zone(nom, parent, Vector2.zero, new Vector2(l, h));
            Poser(r, ancre, x, y, l, h);
            return r;
        }

        public static void Poser(RectTransform r, Vector2 ancre, float x, float y, float l, float h)
        {
            r.anchorMin = r.anchorMax = ancre;
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(l, h);
            r.anchoredPosition = P(ancre, x + l * .5f, y + h * .5f);
        }

        /// <summary>Une forme souple par ses points de maquette (x, y, x, y…).</summary>
        public static FormePeau Forme(string nom, Transform parent, Vector2 ancre, Color couleur, params float[] xy)
        {
            var pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = P(ancre, xy[i * 2], xy[i * 2 + 1]);
            return FormePeau.Creer(nom, parent, ancre, couleur, pts);
        }

        public static FormePeau Tache(Transform parent, Vector2 ancre, Color couleur, float x, float y, float rx, float ry,
            float ecart = .16f) =>
            FormePeau.Tache("Tache", parent, ancre, couleur, P(ancre, x, y), new Vector2(rx, ry), (int)(x * 7 + y), ecart);

        // une tache du motif : elle respire (SoufflePeau). Jamais une tache sur laquelle on lit ou on marche.
        private static void Motif(Transform parent, Vector2 ancre, Habit h, (float x, float y, float rx, float ry)[] taches)
        {
            foreach (var t in taches)
                SoufflePeau.Poser(Tache(parent, ancre, h.Nuit, t.x, t.y, t.rx, t.ry).rectTransform, P(ancre, t.x, t.y), .05f);
        }

        private static void Rayures(Transform parent, Vector2 ancre, Habit h, float epaisseur, (float x, float y, float l)[] traits)
        {
            foreach (var t in traits)
                SoufflePeau.Poser(Trait("Rayure", parent, ancre, h.Nuit, t.x, t.y, t.l, epaisseur).rectTransform, Vector2.zero, .035f);
        }

        private static void JoueVivante(Transform parent, Vector2 ancre, Habit h, float x, float y, float diametre)
        {
            Image j = Disque("Joue", parent, Vector2.zero, diametre, Joue(h));
            Poser(j.rectTransform, ancre, x, y, diametre, diametre);
            SoufflePeau.Poser(j.rectTransform, Vector2.zero, .07f);
        }

        /// <summary>Un disque, au centre donné dans son parent.</summary>
        public static Image Disque(string nom, Transform parent, Vector2 position, float diametre, Color couleur)
        {
            Image i = FabriqueMenu.Arrondi(nom, parent, true, couleur, FabriqueMenu.FinessePilule(diametre));
            FabriqueMenu.Placer(i.rectTransform, position, new Vector2(diametre, diametre));
            return i;
        }

        private static Image Trait(string nom, Transform parent, Vector2 ancre, Color couleur, float x, float y, float l, float h)
        {
            Image i = FabriqueMenu.Arrondi(nom, parent, true, couleur, FabriqueMenu.FinessePilule(h));
            Poser(i.rectTransform, ancre, x, y, l, h);
            return i;
        }

        /// <summary>Le ventre de l'accueil, en bas à gauche, avec le motif de la peau sur son bord.</summary>
        public static void VentreAccueil(Transform parent, Habit h)
        {
            ArriveePeau.Poser(Forme("Ventre", parent, BasGauche, h.Ventre,
                -60, 560, 160, 520, 400, 545, 590, 620, 680, 790, 650, 940, 690, 1140, -60, 1140), .9f);
            Vector2 a = BasGauche;
            switch (h.Motif)
            {
                case MotifPeau.Taches:
                    Motif(parent, a, h, new[] { (40f, 620f, 44f, 26f), (590f, 1050f, 46f, 28f), (655f, 800f, 20f, 34f), (470f, 1040f, 24f, 15f),
                        (600f, 690f, 16f, 22f), (30f, 1030f, 30f, 44f), (330f, 1062f, 30f, 15f) });
                    break;
                case MotifPeau.Rayures:
                    Rayures(parent, a, h, 24f, new[] { (-20f, 600f, 90f), (-20f, 650f, 60f), (560f, 1040f, 110f), (590f, 990f, 80f) });
                    break;
                case MotifPeau.Joues:
                    JoueVivante(parent, a, h, 570f, 900f, 120f);
                    break;
                default:
                    Forme("Bande", parent, a, h.Nuit,
                        -40, 560, 160, 520, 380, 535, 600, 600, 690, 760, 660, 770, 560, 640, 370, 575, 160, 562, -40, 610);
                    break;
            }
        }

        /// <summary>Le motif en petit dans le coin du haut à droite : le décor des écrans faits d'un panneau.</summary>
        public static void CoinHaut(Transform parent, Habit h)
        {
            Vector2 a = HautDroite;
            Forme("Coin", parent, a, h.Nuit, 1620, -80, 1690, 70, 1790, 150, 1850, 290, 2000, 330, 2000, -80);
            switch (h.Motif)
            {
                case MotifPeau.Taches:
                    Motif(parent, a, h, new[] { (1600f, 70f, 24f, 16f), (1720f, 200f, 18f, 26f), (1870f, 400f, 32f, 22f) });
                    break;
                case MotifPeau.Rayures:
                    Rayures(parent, a, h, 26f, new[] { (1820f, 370f, 130f), (1860f, 425f, 90f) });
                    break;
                case MotifPeau.Joues:
                    JoueVivante(parent, a, h, 1650f, 130f, 110f);
                    break;
                default:
                    Forme("Bande", parent, a, h.Ventre,
                        1560, -80, 1640, 95, 1755, 190, 1810, 320, 2000, 375, 2000, 340, 1840, 290, 1785, 160, 1675, 70, 1605, -80);
                    break;
            }
        }

        /// <summary>Le même décor dans le coin du bas à gauche.</summary>
        public static void CoinBas(Transform parent, Habit h)
        {
            Vector2 a = BasGauche;
            Forme("Coin", parent, a, h.Nuit, -80, 760, 60, 800, 130, 920, 260, 980, 320, 1160, -80, 1160);
            switch (h.Motif)
            {
                case MotifPeau.Taches:
                    Motif(parent, a, h, new[] { (300f, 900f, 26f, 18f), (200f, 830f, 18f, 24f), (60f, 700f, 30f, 20f), (400f, 1030f, 34f, 20f) });
                    break;
                case MotifPeau.Rayures:
                    Rayures(parent, a, h, 26f, new[] { (-30f, 590f, 130f), (-30f, 645f, 90f), (-30f, 700f, 115f) });
                    break;
                case MotifPeau.Joues:
                    JoueVivante(parent, a, h, 190f, 820f, 110f);
                    break;
                default:
                    Forme("Bande", parent, a, h.Ventre,
                        -80, 715, 80, 755, 165, 880, 300, 940, 375, 1160, 335, 1160, 270, 970, 135, 910, 60, 790, -80, 750);
                    break;
            }
        }

        /// <summary>La joue : rose, plus foncée quand la peau est déjà rose.</summary>
        private static Color Joue(Habit h) => h.Skin == "Froggy_Sakura" ? new Color32(220, 34, 80, 255) : new Color32(238, 138, 158, 255);

        /// <summary>Le jeton du froggycoin : trois disques.</summary>
        public static RectTransform Jeton(Transform parent, Vector2 position, float diametre)
        {
            Image bord = Disque("Froggycoin", parent, position, diametre, new Color32(47, 84, 16, 255));
            Disque("Or vert", bord.transform, Vector2.zero, diametre * .86f, new Color32(184, 232, 84, 255));
            Disque("Pupille", bord.transform, Vector2.zero, diametre * .5f, new Color32(95, 148, 32, 255));
            return bord.rectTransform;
        }

        public static Image Cookie(Transform parent, Vector2 position, float taille, string icone = "cookie")
        {
            var i = new GameObject("Cookie", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            i.transform.SetParent(parent, false);
            i.sprite = Resources.Load<Sprite>(VueHud.DossierIcones + icone);
            i.preserveAspect = true;
            i.raycastTarget = false;
            i.enabled = i.sprite != null;
            FabriqueMenu.Placer(i.rectTransform, position, new Vector2(taille, taille));
            return i;
        }

        /// <summary>La roue des réglages ; rend ce qui se teinte : les dents et le disque, puis le trou en dernier.</summary>
        public static List<Graphic> Roue(Transform parent, float diametre, Color couleur, Color trou)
        {
            var l = new List<Graphic>();
            for (int i = 0; i < 4; i++)
            {
                Image d = FabriqueMenu.Arrondi("Dents", parent, true, couleur, 24f / (diametre * .06f));
                FabriqueMenu.Placer(d.rectTransform, Vector2.zero, new Vector2(diametre, diametre * .2f));
                d.rectTransform.localEulerAngles = new Vector3(0f, 0f, i * 45f);
                l.Add(d);
            }
            l.Add(Disque("Roue", parent, Vector2.zero, diametre * .74f, couleur));
            l.Add(Disque("Trou", parent, Vector2.zero, diametre * .3f, trou));
            return l;
        }

        /// <summary>Un cadenas en trois formes : la police n'en a pas.</summary>
        public static RectTransform Cadenas(Transform parent, Vector2 position, float taille, Color couleur, Color serrure)
        {
            RectTransform c = FabriqueMenu.Zone("Cadenas", parent, position, new Vector2(taille, taille));
            Image anse = FabriqueMenu.Arrondi("Anse", c, false, couleur, 2.2f);
            anse.sprite = FabriqueMenu.AnneauEpais;
            FabriqueMenu.Placer(anse.rectTransform, new Vector2(0f, taille * .2f), new Vector2(taille * .56f, taille * .66f));
            Image corps = FabriqueMenu.Arrondi("Corps", c, true, couleur, 3f);
            FabriqueMenu.Placer(corps.rectTransform, new Vector2(0f, -taille * .18f), new Vector2(taille * .82f, taille * .58f));
            Image trou = FabriqueMenu.Arrondi("Serrure", corps.transform, true, serrure, 8f);
            FabriqueMenu.Placer(trou.rectTransform, Vector2.zero, new Vector2(taille * .14f, taille * .24f));
            return c;
        }

        /// <summary>Une barre de progression, remplie de 0 à 1 ; rend le remplissage (Remplir).</summary>
        public static RectTransform Barre(Transform parent, Vector2 ancre, float x, float y, float l, float h, Color piste, Color plein)
        {
            Image p = Trait("Barre", parent, ancre, piste, x, y, l, h);
            Image r = FabriqueMenu.Arrondi("Rempli", p.transform, true, plein, FabriqueMenu.FinessePilule(h));
            RectTransform t = r.rectTransform;
            t.anchorMin = Vector2.zero;
            t.anchorMax = new Vector2(0f, 1f);
            t.pivot = new Vector2(0f, .5f);
            t.anchoredPosition = Vector2.zero;
            t.sizeDelta = new Vector2(h, 0f);
            return t;
        }

        public static void Remplir(RectTransform plein, float part)
        {
            var piste = (RectTransform)plein.parent;
            plein.gameObject.SetActive(part > 0f);
            plein.sizeDelta = new Vector2(Mathf.Max(piste.sizeDelta.y, piste.sizeDelta.x * Mathf.Clamp01(part)), 0f);
        }

        /// <summary>
        /// Une carte à la couleur d'un habit : le portrait en buste en haut, un bandeau de nuit en bas. La racine est
        /// transparente mais se clique partout. Les coins ronds sont peints, jamais rognés : un masque les crénellerait.
        /// </summary>
        public static Image Carte(string nom, Transform parent, Habit h, Vector2 taille, float bandeau, out RectTransform bas)
        {
            const float finesse = .68f;
            var racine = new GameObject(nom, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            racine.transform.SetParent(parent, false);
            racine.color = Color.clear;
            racine.rectTransform.sizeDelta = taille;
            float haut = taille.y - bandeau;

            Buste(racine.transform, h, finesse, taille.x, haut);
            bas = Bande("Bandeau", racine.transform, h.Nuit, finesse, 0f, bandeau, true);
            return racine;
        }

        /// <summary>Une case à la couleur d'un habit, avec son buste, ronde en haut : un joueur dans la carte d'un mode.</summary>
        public static RectTransform Vignette(string nom, Transform parent, Habit h, Vector2 taille)
        {
            RectTransform r = FabriqueMenu.Zone(nom, parent, Vector2.zero, taille);
            Buste(r, h, 1.1f, taille.x, taille.y);
            return r;
        }

        // Le fond et le portrait. Le portrait couvre toujours la largeur (les bras y sont coupés net au bord de l'image) ;
        // plus haut que la case, il garde sa tête et c'est le bas qui dépasse.
        private static void Buste(Transform parent, Habit h, float finesse, float largeur, float haut)
        {
            Bande("Fond", parent, h.Fond, finesse, 1f, haut, false);
            RectTransform cadre = FabriqueMenu.Zone("Cadre", parent, Vector2.zero, Vector2.zero);
            Coller(cadre, 1f, haut);
            cadre.gameObject.AddComponent<RectMask2D>();
            var portrait = new GameObject(NomPortrait, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            portrait.transform.SetParent(cadre, false);
            portrait.raycastTarget = false;
            Portrait(portrait, h);
            float cote = Mathf.Max(largeur, Mathf.Min(haut, largeur * 1.75f));
            RectTransform rp = portrait.rectTransform;
            rp.anchorMin = rp.anchorMax = rp.pivot = new Vector2(.5f, 0f);
            rp.anchoredPosition = new Vector2(0f, Mathf.Min(0f, haut - cote));
            rp.sizeDelta = Vector2.one * cote;
        }

        // une moitié de carte : ronde d'un côté (image arrondie), droite de l'autre (un rectangle par-dessus)
        private static RectTransform Bande(string nom, Transform parent, Color couleur, float finesse, float bord, float hauteur, bool enBas)
        {
            Image rond = FabriqueMenu.Arrondi(nom, parent, true, couleur, finesse);
            Coller(rond.rectTransform, bord, hauteur);
            var droit = new GameObject("Bord droit", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            droit.transform.SetParent(rond.transform, false);
            droit.color = couleur;
            droit.raycastTarget = false;
            Coller(droit.rectTransform, enBas ? 1f : 0f, hauteur * .5f);
            return rond.rectTransform;
        }

        // étiré en largeur, collé en haut (1) ou en bas (0) de son parent
        private static void Coller(RectTransform r, float bord, float hauteur)
        {
            r.anchorMin = new Vector2(0f, bord);
            r.anchorMax = new Vector2(1f, bord);
            r.pivot = new Vector2(.5f, bord);
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(0f, hauteur);
        }

        public static void Portrait(RawImage image, Habit h)
        {
            image.texture = Resources.Load<Texture2D>(h.Portrait);
            image.enabled = image.texture != null;
        }

        /// <summary>Un lien : un mot souligné d'un trait, cliquable, avec son anneau de focus.</summary>
        public static Button Lien(FabriqueMenu f, string texte, Transform parent, Vector2 ancre, float droite, float y, int taille,
            Color couleur, Color trait, UnityEngine.Events.UnityAction action)
        {
            Text t = f.Texte(texte, parent, taille, couleur, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float l = Mathf.Ceil(t.preferredWidth);
            Poser(t.rectTransform, ancre, droite - l, y - 24f, l, 48f);
            t.raycastTarget = true;
            Trait("Souligné", t.transform, Centre, trait, 960f - l * .5f, 540f + 20f, l, 4f);
            var b = t.gameObject.AddComponent<Button>();
            b.name = "Lien - " + texte;
            b.targetGraphic = t;
            b.colors = FabriqueMenu.TeintesPleines;
            FocusPeau.Poser(b, couleur, 1.4f, 12f);
            if (action != null) b.onClick.AddListener(action);
            return b;
        }
    }
}
