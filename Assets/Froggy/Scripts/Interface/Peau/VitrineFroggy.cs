using Froggy.Especes;
using Froggy.Personnages;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// La grenouille en 3D dans un écran du menu, avec son skin et ses gestes. Elle pose dans un petit studio loin sous la
    /// scène : sa caméra la dessine sur une image transparente, montrée par l'écran. On la tourne à la souris ; elle suit des
    /// yeux le pointeur ou le bouton qui a le focus, et répond quand on la touche. Le studio
    /// n'existe que tant que l'écran est affiché, et jamais hors du jeu (tests) : l'image est alors cachée.
    /// </summary>
    public sealed class VitrineFroggy : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        // l'image est un carré : 1,6 fois la hauteur du modèle (un bras levé ne sort pas), les pieds à 12 % du bas
        private const float Cadre = 1.6f, Pieds = .12f, Champ = 18f;
        private static readonly Vector3 Studio = new Vector3(0f, -300f, 0f);
        private static readonly int Vitesse = Animator.StringToHash("Vitesse"), AuSol = Animator.StringToHash("AuSol");

        private RawImage image;
        private RenderTexture rendu;
        private GameObject studio, modele;
        private Camera cam;
        private Animator animator;
        private Habit habit;
        private bool choisi, fige;
        private float tour, prochaine;
        private string geste;
        private Vector2 sol;              // où sont ses pieds dans l'écran
        private float saut = -1f, elan;
        private Transform tete;
        private Ressort versX, versY;     // son regard, de -1 à 1
        private float sourisBougee = -10f;
        private int reponse;

        /// <summary>Pose la vitrine : les pieds à ce point (depuis l'ancre), le modèle de cette hauteur à l'écran.</summary>
        public static VitrineFroggy Creer(Transform parent, Vector2 ancre, Vector2 pieds, float hauteur)
        {
            var i = new GameObject("Vitrine", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            i.transform.SetParent(parent, false);
            RectTransform r = i.rectTransform;
            r.anchorMin = r.anchorMax = ancre;
            r.pivot = new Vector2(.5f, Pieds);
            r.anchoredPosition = pieds;
            r.sizeDelta = Vector2.one * hauteur * Cadre;
            i.enabled = false;
            var v = i.gameObject.AddComponent<VitrineFroggy>();
            v.image = i;
            v.sol = pieds;
            return v;
        }

        /// <summary>Le milieu de la grenouille à l'écran, en pixels.</summary>
        public Vector2 Milieu => (Vector2)image.rectTransform.position
            + Vector2.up * (image.rectTransform.rect.height / Cadre * .5f * image.rectTransform.lossyScale.y);

        /// <summary>Montre cette grenouille ; un geste (« Victoire ») l'accueille s'il est donné.</summary>
        public void Montrer(Habit h, string accueil = null)
        {
            if (fige) return;
            if (choisi && h.Meme(habit) && modele != null)
            {
                if (accueil != null) Jouer(accueil);
                return;
            }
            bool memeEspece = choisi && h.Espece == habit.Espece;
            habit = h;
            choisi = true;
            if (!memeEspece) tour = 0f;
            if (isActiveAndEnabled) Habiller(accueil);
        }

        private void OnEnable()
        {
            if (choisi) Habiller(null);
        }

        private void OnDisable()
        {
            if (studio != null) Destroy(studio);
            if (rendu != null)
            {
                image.texture = null;
                image.enabled = false;
                rendu.Release();
                Destroy(rendu);
            }
            studio = modele = null;
            rendu = null;
            animator = null;
            tete = null;
            cam = null;
            saut = -1f;
            Poser(0f, 0f);
        }

        /// <summary>
        /// Garde une dernière image et ferme le studio, pour de bon : l'écran qui s'en va ne double pas les lumières du
        /// nouveau. Cette image se redessine à part : celle de la caméra perd son contenu dès que la caméra part (mesuré).
        /// </summary>
        public void Figer()
        {
            fige = true;
            if (cam != null && modele != null)
            {
                var photo = new RenderTexture(rendu.width * 2, rendu.height * 2, 24, RenderTextureFormat.ARGB32) { name = "Vitrine figée" };
                cam.targetTexture = photo;
                cam.Render();
                cam.targetTexture = null;
                rendu.Release();
                Destroy(rendu);
                rendu = photo;
                image.texture = photo;
            }
            if (studio != null)
            {
                studio.SetActive(false);   // ses lampes tout de suite : Destroy attend la fin de l'image
                Destroy(studio);
            }
            studio = modele = null;
            animator = null;
            tete = null;
            cam = null;
            choisi = false;
        }

        private void Habiller(string accueil)
        {
            if (!Application.isPlaying) return;
            var fiche = ModelesEspeces.Actuels != null ? ModelesEspeces.Actuels.Pour(habit.Espece) : null;
            if (fiche == null) return;
            if (studio == null) MonterStudio();
            if (modele != null) Destroy(modele);
            modele = Instantiate(fiche.modele, studio.transform);
            modele.transform.localPosition = Vector3.zero;
            PeauSkin.Poser(modele, habit.Skin);

            animator = modele.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = fiche.animateur;
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.SetFloat(Vitesse, 0f);
                animator.SetBool(AuSol, true);
            }
            tete = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            foreach (var s in modele.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            Cadrer(Hauteur(modele));
            Tourner();
            geste = null;
            prochaine = Time.unscaledTime + Random.Range(6f, 10f);
            if (accueil != null) Jouer(accueil);
            image.enabled = true;
        }

        // la hauteur du modèle au repos, par ses maillages : les gestes ne la changent pas
        private static float Hauteur(GameObject m)
        {
            float h = 0f;
            foreach (var s in m.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (s.sharedMesh == null || s.name == ModelesEspeces.NomContour) continue;
                Bounds b = s.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    h = Mathf.Max(h, s.transform.TransformPoint(coin).y - m.transform.position.y);
                }
            }
            return h > .01f ? h : 1f;
        }

        private void MonterStudio()
        {
            studio = new GameObject("Studio de la vitrine");
            studio.transform.position = Studio + Vector3.right * (Place() * 30f);

            cam = new GameObject("Caméra", typeof(Camera)).GetComponent<Camera>();
            cam.transform.SetParent(studio.transform, false);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = Champ;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.useOcclusionCulling = false;
            UniversalAdditionalCameraData d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = false;
            d.renderShadows = false;
            d.antialiasing = AntialiasingMode.None;
            d.requiresColorOption = CameraOverrideOption.Off;
            d.requiresDepthOption = CameraOverrideOption.Off;

            // une clé chaude de trois quarts, un contre-jour doux de l'autre côté
            Lumiere("Clé", new Vector3(32f, 150f, 0f), new Color(1f, .96f, .9f), 1.15f);
            Lumiere("Contre", new Vector3(20f, 235f, 0f), new Color(.86f, .92f, 1f), .5f);
        }

        // deux vitrines ne se voient pas : chacune a sa place
        private int Place() => transform.GetSiblingIndex() + 1;

        private void Lumiere(string nom, Vector3 angles, Color couleur, float force)
        {
            var l = new GameObject(nom, typeof(Light)).GetComponent<Light>();
            l.transform.SetParent(studio.transform, false);
            l.transform.localEulerAngles = angles;
            l.type = LightType.Directional;
            l.color = couleur;
            l.intensity = force;
            l.shadows = LightShadows.None;
        }

        private void Cadrer(float hauteur)
        {
            float cadre = hauteur * Cadre, distance = cadre * .5f / Mathf.Tan(Champ * .5f * Mathf.Deg2Rad);
            cam.transform.localPosition = new Vector3(0f, cadre * (.5f - Pieds), distance);
            cam.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            cam.nearClipPlane = distance * .3f;
            cam.farClipPlane = distance * 2f;
            // le bord lissé se mélange à ce fond, jamais au noir
            cam.backgroundColor = new Color(habit.Nuit.r, habit.Nuit.g, habit.Nuit.b, 0f);
            Dimensionner();
        }

        private void Dimensionner()
        {
            Canvas c = image.canvas;
            float echelle = c != null && c.rootCanvas != null ? c.rootCanvas.scaleFactor : 1f;
            int cote = Mathf.Clamp(Mathf.RoundToInt(image.rectTransform.rect.height * echelle), 256, 2048);
            if (rendu != null && Mathf.Abs(rendu.height - cote) < cote / 10) return;
            if (rendu != null)
            {
                cam.targetTexture = null;
                rendu.Release();
                Destroy(rendu);
            }
            rendu = new RenderTexture(cote, cote, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Vitrine" };
            cam.targetTexture = rendu;
            image.texture = rendu;
        }

        private void Tourner()
        {
            var fiche = ModelesEspeces.Actuels.Pour(habit.Espece);
            modele.transform.localEulerAngles = new Vector3(0f, (fiche != null ? fiche.lacet : 0f) + tour - 9f * Face * versX.Valeur, 0f);
        }

        public void OnDrag(PointerEventData e)
        {
            if (modele == null) return;
            tour = Mathf.Repeat(tour - e.delta.x * .5f, 360f);
            Tourner();
        }

        private static readonly string[] reponses = { "Croassement", "Victoire" };

        /// <summary>On la touche (pas on la tourne, et pas à côté) : elle sursaute et coasse.</summary>
        public void OnPointerClick(PointerEventData e)
        {
            if (modele == null || e.dragging || e.button != PointerEventData.InputButton.Left) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform, e.position, e.pressEventCamera, out Vector2 p);
            float h = image.rectTransform.rect.height / Cadre;
            if (Mathf.Abs(p.x) > h * .42f || p.y < -.03f * h || p.y > 1.05f * h) return;
            SonsMenu.Jouer(Audio.IdSon.MenuCroa);
            OndesPeau.Goutte(e.position, habit.Ventre, habit.Nuit);
            Sauter();
            if (MouvementPeau.Actif) Jouer(reponses[reponse++ % reponses.Length]);
        }

        /// <summary>Un petit saut sur place ; « duHaut » : elle tombe dans l'écran et se reçoit.</summary>
        public void Sauter(bool duHaut = false)
        {
            if (MouvementPeau.Dose <= 0f || !isActiveAndEnabled) return;
            saut = duHaut ? ReglesMouvement.Appel + ReglesMouvement.Vol * .5f : 0f;
            elan = duHaut ? 170f : 64f;
        }

        // l'image s'écrase depuis les pieds : c'est là qu'est son pivot
        private void Poser(float hauteur, float ecrase)
        {
            image.rectTransform.anchoredPosition = sol + Vector2.up * hauteur;
            image.rectTransform.localScale = new Vector3(1f + ecrase * .8f, 1f - ecrase, 1f);
        }

        /// <summary>Joue un geste une fois, puis revient au repos.</summary>
        public void Jouer(string nom)
        {
            if (animator == null || animator.runtimeAnimatorController == null || !animator.HasState(0, Animator.StringToHash(nom))) return;
            animator.CrossFadeInFixedTime(nom, .15f);
            geste = nom;
        }

        // de face : 1 ; tournée de dos par le joueur, elle ne se dévisse pas la tête
        private float Face => Mathf.Max(0f, Mathf.Cos(tour * Mathf.Deg2Rad));

        private void LateUpdate()
        {
            float dose = MouvementPeau.Dose, dt = MouvementPeau.Dt;
            if (saut >= 0f)
            {
                saut += dt;
                ReglesMouvement.Saut(saut, out float hauteur, out float ecrase);
                Poser(hauteur * elan * dose, ecrase * dose);
                if (saut >= ReglesMouvement.DureeSaut) saut = -1f;
            }
            if (modele == null || tete == null) return;
            Vector2 but = dose > 0f && geste == null ? Regard() * dose : Vector2.zero;
            versX.Avancer(but.x, 1.7f, .85f, dt);
            versY.Avancer(but.y, 1.7f, .85f, dt);
            if (versX.Pose(0f) && versY.Pose(0f)) return;
            Tourner();
            // par-dessus l'animation, qui réécrit la tête à chaque image
            tete.rotation = Quaternion.AngleAxis(-15f * Face * versX.Valeur, Vector3.up)
                * Quaternion.AngleAxis(-9f * Face * versY.Valeur, Vector3.right) * tete.rotation;
        }

        // vers la souris tant qu'elle sert, sinon vers le bouton qui a le focus : de -1 à 1, depuis sa tête
        private Vector2 Regard()
        {
            Mouse souris = Mouse.current;
            if (souris != null && souris.delta.ReadValue().sqrMagnitude > 0f) sourisBougee = Time.unscaledTime;
            GameObject focus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            Vector2 quoi;
            if (souris != null && Time.unscaledTime - sourisBougee < 4f) quoi = souris.position.ReadValue();
            else if (focus != null) quoi = focus.transform.position;
            else return Vector2.zero;
            Vector2 d = quoi - (Vector2)image.rectTransform.position
                - Vector2.up * (image.rectTransform.rect.height / Cadre * .75f * image.rectTransform.lossyScale.y);
            float loin = Mathf.Max(1f, Screen.height * .7f);
            return new Vector2(Mathf.Clamp(d.x / loin, -1f, 1f), Mathf.Clamp(d.y / loin, -1f, 1f));
        }

        private void Update()
        {
            if (modele == null) return;
            Dimensionner();
            if (animator == null) return;
            if (geste != null)
            {
                AnimatorStateInfo s = animator.GetCurrentAnimatorStateInfo(0);
                if (animator.IsInTransition(0)) return;
                if (s.IsName(geste) && s.normalizedTime < .97f) return;
                if (s.IsName(geste)) animator.CrossFadeInFixedTime("Deplacement", .25f);
                geste = null;
                prochaine = Time.unscaledTime + Random.Range(6f, 10f);
            }
            else if (Time.unscaledTime > prochaine) Jouer("Attente");
        }
    }
}
