using System.Collections.Generic;
using Froggy.Personnages;
using Froggy.Regles;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// La minimap du HUD (11 décembre 2026, décision de l'équipe : elle remplace les flèches au bord de l'écran), en haut
    /// à droite, le seul coin libre : l'arène vue d'en haut (PhotoMinimap), les cookies au sol, le cookie sacré, et chaque
    /// Froggy par son jeton (couleur, numéro, losange pour l'équipe 2 : jamais la couleur seule). La sienne est cerclée
    /// de blanc, avec une pointe qui dit où regarde la caméra. Une rivale camouflée n'y est pas (FroggyHud.Cache). Nord
    /// de l'arène en haut (ReglesMinimap). Coupée dans Froggy ▸ Repérage des joueurs ▸ Sans minimap.
    /// </summary>
    public partial class VueHud
    {
        private class PointCarte
        {
            public RectTransform Rect, Axe;
            public Image Jeton, Anneau;
            public Text Numero;
        }

        private RectTransform minimap, minimapCarte, coucheCookies, coucheJoueurs, minimapSacre;
        private RawImage minimapPhoto;
        private readonly List<Image> pointsCookies = new List<Image>();
        private readonly List<PointCarte> pointsJoueurs = new List<PointCarte>();
        private Rect empriseMinimap;
        private bool empriseConnue, empriseParSol;
        private Renderer solMinimap;
        private RenderTexture photoMinimap;
        private float prochaineEmprise, debutRecherche = -1f;

        /// <summary>La minimap est affichée (pour les tests).</summary>
        public bool MinimapVisible => minimap != null && minimap.gameObject.activeInHierarchy;
        /// <summary>Les jetons de joueurs et les cookies posés sur la minimap, et le cookie sacré (pour les tests).</summary>
        public int MinimapJoueurs { get; private set; }
        public int MinimapCookies { get; private set; }
        public bool MinimapSacre => minimapSacre != null && minimapSacre.gameObject.activeSelf;

        /// <summary>Pour un test : l'emprise de l'arène (x, z en mètres), sans la chercher ni la photographier.</summary>
        public void FixerEmpriseMinimap(Rect emprise)
        {
            empriseMinimap = emprise;
            empriseConnue = true;
            empriseParSol = false;
            prochaineEmprise = float.PositiveInfinity;
            Dimensionner();
        }

        private void ConstruireMinimap()
        {
            minimap = Rect("Minimap", haut, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-Marge, -Marge),
                new Vector2(ReglesMinimap.Largeur + 12f, ReglesMinimap.Largeur + 12f));
            Cadre("Fond", minimap, habit.HasValue ? FondSombre : new Color(.07f, .15f, .1f, .94f), true);
            minimapCarte = Rect("Carte", minimap, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero,
                new Vector2(ReglesMinimap.Largeur, ReglesMinimap.Largeur));
            var photo = new GameObject("Photo", typeof(RectTransform), typeof(RawImage));
            photo.transform.SetParent(minimapCarte, false);
            minimapPhoto = photo.GetComponent<RawImage>();
            minimapPhoto.raycastTarget = false;
            minimapPhoto.color = new Color(1f, 1f, 1f, .92f);
            FabriqueMenu.Etirer(minimapPhoto.rectTransform);
            Cadre("Bord", minimap, Creme, false);

            coucheCookies = Couche("Cookies");
            coucheJoueurs = Couche("Joueurs");
            for (int i = 0; i < 4; i++)
            {
                var p = new PointCarte();
                p.Rect = Rect("Joueur " + (i + 1), coucheJoueurs, Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(26f, 26f));
                p.Axe = Rect("Regard", p.Rect, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
                Pointe("Bord", p.Axe, Encre, new Vector2(11f, 0f), new Vector2(15f, 18f));
                Pointe("Pointe", p.Axe, Creme, new Vector2(13f, 0f), new Vector2(10f, 12f));
                p.Anneau = Disque("Toi", p.Rect, Creme, 32f);
                p.Jeton = Jeton(p.Rect, new Vector2(13f, -13f), 13f, out p.Numero, 16);
                p.Rect.gameObject.SetActive(false);
                pointsJoueurs.Add(p);
            }

            minimapSacre = Rect("Cookie sacré", Couche("Sacré"), Vector2.zero, new Vector2(.5f, .5f), Vector2.zero, new Vector2(30f, 30f));
            Disque("Bord", minimapSacre, Encre, 30f);
            Disque("Or", minimapSacre, Or, 26f);
            Image sacre = Icone("Icône", minimapSacre, new Vector2(.5f, .5f), Vector2.zero, 22f);
            sacre.sprite = IconeHud("cookie_sacre");
            minimapSacre.gameObject.SetActive(false);
            minimap.gameObject.SetActive(false);
        }

        // un rectangle aux coins arrondis (≈ 12 px) qui épouse son parent : une pilule couperait les coins de la carte
        private static void Cadre(string nom, RectTransform parent, Color couleur, bool plein)
        {
            Image i = FabriqueMenu.Arrondi(nom, parent, plein, couleur, 2f);
            FabriqueMenu.Etirer(i.rectTransform);
        }

        // une couche de la carte (les cookies sous les joueurs, le cookie sacré au-dessus)
        private RectTransform Couche(string nom)
        {
            var r = Rect(nom, minimapCarte, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            FabriqueMenu.Etirer(r);
            return r;
        }

        // la carte aux proportions de l'arène
        private void Dimensionner()
        {
            if (minimap == null) return;
            Vector2 t = ReglesMinimap.Taille(empriseMinimap);
            minimapCarte.sizeDelta = t;
            minimap.sizeDelta = t + new Vector2(12f, 12f);
        }

        private void CacherMinimap()
        {
            if (minimap != null) minimap.gameObject.SetActive(false);
            MinimapJoueurs = MinimapCookies = 0;
        }

        private void MontrerMinimap(EtatHud e, DonneesVueHud d)
        {
            if (minimap == null) return;
            bool enJeu = !e.PartieConnue || e.Phase == Phase.EnJeu || e.Phase == Phase.Prolongation || e.Phase == Phase.Decompte;
            ChercherEmprise();
            if (!enJeu || !empriseConnue || VersionReperage.SansMinimap)
            {
                CacherMinimap();
                return;
            }
            minimap.gameObject.SetActive(true);
            Vector2 taille = minimapCarte.sizeDelta;

            // les cookies au sol
            int nc = 0;
            foreach (Vector3 c in d.CookiesAuSol)
            {
                if (nc >= pointsCookies.Count)
                {
                    Image i = Icone("Cookie", coucheCookies, Vector2.zero, Vector2.zero, 16f);
                    i.sprite = IconeHud("cookie");
                    pointsCookies.Add(i);
                }
                Image point = pointsCookies[nc++];
                point.gameObject.SetActive(true);
                point.rectTransform.anchoredPosition = Vers(c, taille);
            }
            for (int i = nc; i < pointsCookies.Count; i++) pointsCookies[i].gameObject.SetActive(false);
            MinimapCookies = nc;

            // les Froggy : la sienne cerclée, avec le regard de la caméra ; une rivale camouflée n'y est pas
            Camera cam = Camera.main;
            int nj = 0;
            foreach (var f in d.Froggy)
            {
                if (f.Cache || nj >= pointsJoueurs.Count) continue;
                var p = pointsJoueurs[nj++];
                bool moi = f.Joueur == e.Local;
                p.Rect.gameObject.SetActive(true);
                p.Rect.anchoredPosition = Vers(f.Tete, taille);
                p.Jeton.color = f.Couleur;
                Former(p.Jeton, e.ParEquipes && f.Equipe == 2);
                Texte(p.Numero, f.Joueur.ToString());
                p.Anneau.gameObject.SetActive(moi);
                p.Axe.gameObject.SetActive(moi && cam != null);
                if (moi && cam != null)
                    p.Axe.localEulerAngles = new Vector3(0f, 0f, ReglesMinimap.AngleRegard(cam.transform.eulerAngles.y));
                if (moi) p.Rect.SetAsLastSibling();   // la sienne par-dessus les autres
            }
            for (int i = nj; i < pointsJoueurs.Count; i++) pointsJoueurs[i].Rect.gameObject.SetActive(false);
            MinimapJoueurs = nj;

            // le cookie sacré (sur le gobelin, au sol ou sur une autre Froggy ; sur la sienne, son jeton et l'annonce suffisent)
            bool sacre = d.SacreVisible && !d.SacreChezMoi;
            minimapSacre.gameObject.SetActive(sacre);
            if (sacre)
            {
                minimapSacre.anchoredPosition = Vers(d.SacreIci, taille);
                minimapSacre.localScale = Vector3.one * (1f + .08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));
            }
        }

        private Vector2 Vers(Vector3 monde, Vector2 taille)
        {
            Vector2 uv = ReglesMinimap.VersCarte(monde, empriseMinimap);
            return new Vector2(uv.x * taille.x, uv.y * taille.y);
        }

        // l'arène chargée : son emprise et sa photo, une fois son sol là (le jardin arrive en différé, après le HUD) ; de
        // nouveau si ce sol disparaît (autre scène). Sans sol au bout de ReglesMinimap.AttenteSol, les repères, et le sol
        // se cherche encore (toutes les 3 s) pour prendre sa place
        private void ChercherEmprise()
        {
            if (empriseConnue && empriseParSol && solMinimap == null)
            {
                empriseConnue = false;
                debutRecherche = -1f;
            }
            if ((empriseConnue && empriseParSol) || !Application.isPlaying || Time.unscaledTime < prochaineEmprise) return;
            float t = Time.unscaledTime;
            prochaineEmprise = t + (empriseConnue ? 3f : 1f);
            if (debutRecherche < 0f) debutRecherche = t;

            if (PhotoMinimap.TrouverSol(out Rect emprise, out Renderer sol, out float hauteur))
                Prendre(emprise, hauteur, sol);
            else if (!empriseConnue && ReglesMinimap.SeRabattre(t - debutRecherche) && PhotoMinimap.TrouverReperes(out emprise, out hauteur))
                Prendre(emprise, hauteur, null);
        }

        private void Prendre(Rect emprise, float hauteur, Renderer sol)
        {
            empriseMinimap = emprise;
            solMinimap = sol;
            empriseParSol = sol != null;
            empriseConnue = true;
            LibererPhotoMinimap();
            photoMinimap = PhotoMinimap.Photographier(emprise, hauteur);
            minimapPhoto.texture = photoMinimap;
            Dimensionner();
        }

        private void LibererPhotoMinimap()
        {
            if (photoMinimap == null) return;
            if (minimapPhoto != null && minimapPhoto.texture == photoMinimap) minimapPhoto.texture = null;
            photoMinimap.Release();
            if (Application.isPlaying) Destroy(photoMinimap);
            else DestroyImmediate(photoMinimap);
            photoMinimap = null;
        }

        private void OnDestroy() => LibererPhotoMinimap();
    }
}
