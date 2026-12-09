using System.Collections.Generic;
using Froggy.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Regles
{
    /// <summary>
    /// Voir les cookies de très loin (8 décembre 2026, PROPOSITION à juger en jeu). Chaque cookie posé ou lâché reçoit :
    /// - une colonne de lumière dorée qui monte au-dessus de lui et dépasse les haies, discrète de près, pleine au loin,
    ///   qui ne devient jamais un fil (largeur apparente minimale) et respire à sa propre phase ;
    /// - au loin, une petite icône de cookie à l'écran, par-dessus le décor (pas au bord de l'écran : le bord est au
    ///   cookie sacré, #152).
    /// Il s'installe seul en jeu, comme le HUD, et ne lit que ce que la scène montre : les enfants actifs de chaque
    /// PartieCookies (ses cookies, posés et lâchés, en solo comme en Miroir). Il n'ajoute rien aux cookies et ne pilote
    /// aucune règle : effet local et cosmétique.
    /// Comparer avec l'état d'avant : menu Froggy ▸ Balises des cookies (Aucune, Colonne, Colonne et icône).
    /// </summary>
    public sealed class BalisesCookies : MonoBehaviour
    {
        public enum Mode { Aucune, Colonne, ColonneEtIcone }

        private const float Periode = .5f;
        private const string CleMode = "Froggy.BalisesCookies.mode";
        private const string DossierIcones = "Hud/Icones/";

        /// <summary>
        /// Ce que montrent les balises. Dans l'éditeur, le choix du menu Froggy ▸ Balises des cookies, gardé d'une session
        /// à l'autre (EditorPrefs) ; dans un build, toujours la colonne et l'icône.
        /// </summary>
        public static Mode Choix
        {
            get
            {
#if UNITY_EDITOR
                return (Mode)UnityEditor.EditorPrefs.GetInt(CleMode, (int)Mode.ColonneEtIcone);
#else
                return Mode.ColonneEtIcone;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetInt(CleMode, (int)value);
#endif
            }
        }

        public static BalisesCookies Actuel { get; private set; }

        [SerializeField] private ReglagesBalises reglages = new ReglagesBalises();

        /// <summary>Pour un test : un mode à soi, sans toucher au choix du menu. Null : le choix du menu.</summary>
        public Mode? ModeImpose { get; set; }

        public ReglagesBalises Reglages => reglages;

        private sealed class Balise
        {
            public Transform Cookie;
            public Vector3 Position;
            public float Debut, Fin = -1f, Phase;
            public LineRenderer Colonne;
            public RectTransform Icone;
            public CanvasGroup Opacite;
        }

        private readonly List<PartieCookies> parties = new List<PartieCookies>();
        private readonly Dictionary<Transform, Balise> suivies = new Dictionary<Transform, Balise>();
        private readonly List<Balise> balises = new List<Balise>();
        private readonly HashSet<Transform> vus = new HashSet<Transform>();
        private readonly List<Transform> cookies = new List<Transform>();
        private MaterialPropertyBlock bloc;
        private Material matiere;
        private Texture2D profil;
        private Canvas canvas;
        private CanvasScaler echelle;
        private Sprite iconeCookie;
        [System.NonSerialized] private float prochaineRecherche;

        /// <summary>
        /// Le matériau de la colonne (Resources) : URP Particles/Unlit en mélange alpha (en addition, elle blanchissait
        /// sur le ciel clair et ne se lisait plus dorée). Un asset, pour que le build garde ce shader. (Sprites/Default s'affiche aussi sur un
        /// LineRenderer : remesuré le 9 décembre 2026 ; la colonne invisible du 8 venait du dégradé à 2 points.)
        /// </summary>
        public const string CheminMatiere = "BaliseCookie";

        /// <summary>Tronçons de la colonne, pour que son dégradé vertical se voie.</summary>
        public const int Segments = 12;

        private static readonly int IdCouleur = Shader.PropertyToID("_BaseColor");
        private static readonly int IdTexture = Shader.PropertyToID("_BaseMap");

        // sans rechargement du domaine à l'entrée en mode Play, celui de la partie d'avant resterait
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider() => Actuel = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var go = new GameObject("Balises des cookies");
            DontDestroyOnLoad(go);
            go.AddComponent<BalisesCookies>();
        }

        private void Awake()
        {
            if (Actuel != null && Actuel != this) { Destroy(this); return; }
            Actuel = this;
        }

        private void OnDestroy()
        {
            if (Actuel == this) Actuel = null;
            foreach (var b in balises) Effacer(b);
            balises.Clear();
            suivies.Clear();
            if (canvas != null) Detruire(canvas.gameObject);
            if (matiere != null) Detruire(matiere);
            if (profil != null) Detruire(profil);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= prochaineRecherche)
            {
                prochaineRecherche = Time.unscaledTime + Periode;
                parties.Clear();
                parties.AddRange(FindObjectsByType<PartieCookies>());
            }
            cookies.Clear();
            foreach (var partie in parties)
            {
                if (partie == null || !partie.isActiveAndEnabled) continue;
                // les seuls enfants de PartieCookies sont ses cookies (PartieCookies.Montrer) ; un cookie ramassé est éteint
                foreach (Transform cookie in partie.transform)
                    if (cookie.gameObject.activeInHierarchy) cookies.Add(cookie);
            }
            Mettre(Camera.main, cookies, Time.unscaledTime);
        }

        /// <summary>
        /// Place les balises de ces cookies pour cette caméra, au temps t (un test l'appelle hors jeu). Un cookie qui
        /// n'est plus dans la liste voit sa balise s'effacer, puis disparaître.
        /// </summary>
        public void Mettre(Camera cam, IReadOnlyList<Transform> visibles, float t)
        {
            Mode mode = ModeImpose ?? Choix;

            vus.Clear();
            foreach (var cookie in visibles)
            {
                if (cookie == null) continue;
                vus.Add(cookie);
                if (suivies.TryGetValue(cookie, out Balise b))
                {
                    if (b.Fin >= 0f) { b.Fin = -1f; b.Debut = t; }   // ramassé puis revenu au même point
                    continue;
                }
                b = new Balise { Cookie = cookie, Position = cookie.position, Debut = t, Phase = ReglesBalises.Phase(cookie.position) };
                suivies[cookie] = b;
                balises.Add(b);
            }

            for (int i = balises.Count - 1; i >= 0; i--)
            {
                Balise b = balises[i];
                bool present = b.Cookie != null && vus.Contains(b.Cookie);
                if (present) b.Position = b.Cookie.position;
                else if (b.Fin < 0f) b.Fin = t;
                if (b.Fin >= 0f && t - b.Fin >= reglages.disparition)
                {
                    Effacer(b);
                    balises.RemoveAt(i);
                    if (b.Cookie != null && suivies.TryGetValue(b.Cookie, out Balise s) && s == b) suivies.Remove(b.Cookie);
                    else RetirerOrpheline(b);
                }
            }

            bool colonnes = mode != Mode.Aucune && cam != null;
            bool icones = mode == Mode.ColonneEtIcone && cam != null;
            if (icones) PreparerCanvas();
            if (canvas != null) canvas.enabled = icones;

            foreach (var b in balises)
            {
                float vie = ReglesBalises.Amorti(t - b.Debut, reglages.apparition);
                if (b.Fin >= 0f) vie *= 1f - ReglesBalises.Amorti(t - b.Fin, reglages.disparition);
                float distance = cam != null ? Vector3.Distance(cam.transform.position, b.Position) : 0f;

                if (colonnes) Dessiner(b, distance, vie, t);
                else if (b.Colonne != null) b.Colonne.enabled = false;

                if (icones) Pointer(b, cam, distance, vie);
                else if (b.Icone != null) b.Icone.gameObject.SetActive(false);
            }
        }

        /// <summary>Le nombre de balises suivies (un test le lit).</summary>
        public int Nombre => balises.Count;

        /// <summary>La colonne de la balise de ce cookie, ou null (un test la lit).</summary>
        public LineRenderer ColonneDe(Transform cookie) => suivies.TryGetValue(cookie, out Balise b) ? b.Colonne : null;

        /// <summary>L'icône de la balise de ce cookie, ou null (un test la lit).</summary>
        public RectTransform IconeDe(Transform cookie) => suivies.TryGetValue(cookie, out Balise b) ? b.Icone : null;

        private void RetirerOrpheline(Balise b)
        {
            Transform cle = null;
            foreach (var paire in suivies) if (paire.Value == b) { cle = paire.Key; break; }
            if (cle != null) suivies.Remove(cle);
        }

        // ---------------------------------------------------------------- Colonne

        private void Dessiner(Balise b, float distance, float vie, float t)
        {
            if (b.Colonne == null) b.Colonne = Colonne();
            float souffle = ReglesBalises.Souffle(reglages, t, b.Phase);
            float opacite = ReglesBalises.Opacite(reglages, distance) * vie;
            // elle sort au-dessus du cookie (qui reste net), monte en entrant et se resserre en sortant
            Vector3 pied = b.Position + Vector3.up * .45f;
            float haut = reglages.hauteur * Mathf.Lerp(.35f, 1f, vie);
            for (int i = 0; i <= Segments; i++) b.Colonne.SetPosition(i, pied + Vector3.up * (haut * i / Segments));
            b.Colonne.widthMultiplier = ReglesBalises.Largeur(reglages, distance) * souffle * Mathf.Lerp(.4f, 1f, vie);

            Color c = reglages.couleur * (reglages.intensite * souffle);
            c.a = Mathf.Clamp01(opacite);
            b.Colonne.GetPropertyBlock(bloc);
            bloc.SetColor(IdCouleur, c);
            b.Colonne.SetPropertyBlock(bloc);
            b.Colonne.enabled = c.a > .001f;
        }

        private LineRenderer Colonne()
        {
            if (bloc == null) bloc = new MaterialPropertyBlock();
            if (matiere == null)
            {
                var modele = Resources.Load<Material>(CheminMatiere);
                if (modele != null) matiere = new Material(modele) { name = "Balise de cookie" };
                else
                {
                    Debug.LogWarning($"Balises des cookies : matériau Resources/{CheminMatiere} introuvable, colonne en URP/Unlit.");
                    var shader = Shader.Find("Universal Render Pipeline/Unlit");
                    matiere = shader != null ? new Material(shader) : null;
                }
                if (matiere != null) matiere.SetTexture(IdTexture, Profil());
            }
            var go = new GameObject("Colonne de cookie");
            go.transform.SetParent(transform, false);
            var ligne = go.AddComponent<LineRenderer>();
            ligne.useWorldSpace = true;
            // un LineRenderer ne lit son dégradé qu'à ses points : à 2 points, seuls les bouts (transparents) comptaient
            // et la colonne entière était invisible (8 décembre 2026)
            ligne.positionCount = Segments + 1;
            ligne.alignment = LineAlignment.View;             // toujours de face, autour de son axe vertical
            ligne.textureMode = LineTextureMode.Stretch;
            ligne.numCapVertices = 0;
            ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ligne.receiveShadows = false;
            ligne.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            ligne.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (matiere != null) ligne.sharedMaterial = matiere;
            // de bas en haut : naissance douce au-dessus du cookie, plein, puis s'efface dans le ciel
            var degrade = new Gradient();
            degrade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .06f), new GradientAlphaKey(.75f, .3f),
                        new GradientAlphaKey(.3f, .7f), new GradientAlphaKey(0f, 1f) });
            ligne.colorGradient = degrade;
            return ligne;
        }

        // en travers de la colonne : un cœur net et un halo doux (la couleur vient du matériau, la texture est blanche)
        private Texture2D Profil()
        {
            if (profil != null) return profil;
            const int n = 64;
            profil = new Texture2D(4, n, TextureFormat.RGBA32, false) { name = "Profil de balise", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[4 * n];
            for (int y = 0; y < n; y++)
            {
                float x = (y + .5f) / n * 2f - 1f;
                float a = Mathf.Exp(-(x / .2f) * (x / .2f)) + .35f * Mathf.Exp(-(x / .55f) * (x / .55f));
                a *= Mathf.Clamp01((1f - Mathf.Abs(x)) * 6f);   // les bords à zéro, sans arête
                byte octet = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
                for (int i = 0; i < 4; i++) pixels[y * 4 + i] = new Color32(255, 255, 255, octet);
            }
            profil.SetPixels32(pixels);
            profil.Apply(false, true);
            return profil;
        }

        // ---------------------------------------------------------------- Icône

        private void Pointer(Balise b, Camera cam, float distance, float vie)
        {
            float opacite = ReglesBalises.OpaciteIcone(reglages, distance) * vie;
            Vector3 vp = cam.WorldToViewportPoint(b.Position + Vector3.up * .5f);
            // à l'écran seulement, hors du haut (HUD) et du coin des capacités ; le bord reste au cookie sacré
            bool visible = opacite > .01f && DansLaZone(vp);
            if (!visible)
            {
                if (b.Icone != null) b.Icone.gameObject.SetActive(false);
                return;
            }
            if (b.Icone == null) Icone(b);
            b.Icone.gameObject.SetActive(true);
            b.Icone.anchorMin = b.Icone.anchorMax = new Vector2(vp.x, vp.y);
            b.Icone.sizeDelta = Vector2.one * reglages.tailleIcone * 1.35f;
            b.Opacite.alpha = opacite;
        }

        /// <summary>
        /// Où une icône de cookie peut paraître (coordonnées d'écran normalisées) : tout l'écran sauf la bande du haut
        /// (joueurs, minuteur, annonces) et le coin bas droit (capacités). Plus haut que la zone du repère du cookie
        /// sacré (BordEcran.ZoneLibre, 0,74) : vus en troisième personne, les cookies lointains sont près de l'horizon,
        /// vers 0,8 de la hauteur (8 décembre 2026, partie solo du jardin).
        /// </summary>
        public static readonly Rect ZoneIcones = Rect.MinMaxRect(.03f, .06f, .97f, .86f);

        private static readonly Rect CoinCapacites = Rect.MinMaxRect(.8f, 0f, 1f, .22f);

        /// <summary>Vrai si ce point (viewport, z = profondeur) peut porter une icône.</summary>
        public static bool DansLaZone(Vector3 vp)
        {
            var p = new Vector2(vp.x, vp.y);
            return vp.z > 0f && ZoneIcones.Contains(p) && !CoinCapacites.Contains(p);
        }

        private void PreparerCanvas()
        {
            if (canvas == null)
            {
                var go = new GameObject("Icônes des cookies", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                go.transform.SetParent(transform, false);
                canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 45;   // sous le HUD (50), le menu (100) et la pause (200)
                echelle = go.GetComponent<CanvasScaler>();
                echelle.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                echelle.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                echelle.matchWidthOrHeight = 1f;
                iconeCookie = Resources.Load<Sprite>(DossierIcones + "cookie");
            }
            // la taille du HUD des Paramètres ; hors jeu (test), on ne lit pas les réglages du joueur
            float taille = Application.isPlaying ? ReglagesJoueur.Actuels.tailleHud : 1f;
            echelle.referenceResolution = new Vector2(1920f, 1080f) / Mathf.Max(.1f, taille);
        }

        private void Icone(Balise b)
        {
            var go = new GameObject("Icône de cookie", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas.transform, false);
            rect.pivot = new Vector2(.5f, 0f);   // posée au-dessus du cookie
            var groupe = go.GetComponent<CanvasGroup>();
            groupe.blocksRaycasts = groupe.interactable = false;

            // un disque sombre derrière : lisible sur le ciel clair comme sur l'herbe (skill accessibilite, règle 8)
            var fond = new GameObject("Fond", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fond.rectTransform.SetParent(rect, false);
            Etirer(fond.rectTransform, 0f);
            fond.sprite = FormesHud.Disque;
            fond.color = new Color(.12f, .08f, .05f, .78f);
            fond.raycastTarget = false;

            var image = new GameObject("Cookie", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(rect, false);
            Etirer(image.rectTransform, .14f);
            image.sprite = iconeCookie;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (iconeCookie == null) { image.sprite = FormesHud.Disque; image.color = reglages.couleur; }

            b.Icone = rect;
            b.Opacite = groupe;
        }

        private static void Etirer(RectTransform r, float marge)
        {
            r.anchorMin = Vector2.one * marge;
            r.anchorMax = Vector2.one * (1f - marge);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static void Effacer(Balise b)
        {
            if (b.Colonne != null) Detruire(b.Colonne.gameObject);
            if (b.Icone != null) Detruire(b.Icone.gameObject);
        }

        private static void Detruire(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
