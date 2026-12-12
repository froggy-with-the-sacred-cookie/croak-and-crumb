using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Froggy.Especes;
using Froggy.Personnages;
using Froggy.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Froggy.Outils
{
    /// <summary>
    /// Les outils de la boutique de skins.
    /// Froggy ▸ Progression ▸ Skins libres : tous les skins se portent sans les acheter (décochée par défaut).
    /// Froggy ▸ Progression ▸ Serveur d'essai local : le jeu parle à un service en mémoire (les vraies règles et les vrais
    /// prix de Progression.rc, 1 500 froggycoins au départ), pour essayer la boutique sans les services de Unity ni le
    /// module redéployé. Rien ne s'écrit, ni chez Unity ni sur le disque ; tout s'oublie en quittant le mode Play.
    /// Froggy ▸ Skins ▸ Photographier les portraits : refait les portraits des cartes (Interface/Resources/Skins/Portraits).
    /// </summary>
    public static class MenuSkins
    {
        private const string Libres = "Froggy/Progression/Skins libres";
        private const string Serveur = "Froggy/Progression/Serveur d'essai local";
        private const string CleServeur = "Froggy.Progression.serveurEssai";
        public const string DossierPortraits = "Assets/Froggy/Interface/Resources/Skins/Portraits";
        private const string Valeurs = "Assets/Froggy/Services/Progression.rc";

        [MenuItem(Libres)]
        private static void BasculerLibres() => VersionProgression.SkinsLibres = !VersionProgression.SkinsLibres;

        [MenuItem(Libres, true)]
        private static bool CocherLibres()
        {
            Menu.SetChecked(Libres, VersionProgression.SkinsLibres);
            return true;
        }

        // ---------------------------------------------------------------- Serveur d'essai

        /// <summary>Gardé pour la session de l'éditeur seulement : on ne l'oublie pas allumé d'un jour à l'autre.</summary>
        public static bool ServeurEssai
        {
            get => SessionState.GetBool(CleServeur, false);
            set => SessionState.SetBool(CleServeur, value);
        }

        [MenuItem(Serveur)]
        private static void BasculerServeur() => ServeurEssai = !ServeurEssai;

        [MenuItem(Serveur, true)]
        private static bool CocherServeur()
        {
            Menu.SetChecked(Serveur, ServeurEssai);
            return !EditorApplication.isPlaying;   // se lit au lancement du jeu
        }

        private static Func<string, Dictionary<string, object>, Task<string>> vraiTransport;

        // après les remises à zéro (SubsystemRegistration), avant la première scène : le menu appellera celui-ci
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Brancher()
        {
            if (!ServeurEssai) return;
            vraiTransport = ClientProgression.Transport;
            ClientProgression.Transport = Transport(new Memoire(ProfilEssai()));
            ProfilJoueur.Memoire = new MemoireHorsLigne(null, () => null, "development", () => "essai");
            ChoixSkin.SurDisque = false;
            EditorApplication.playModeStateChanged += Debrancher;
            Debug.Log("[Skins] Serveur d'essai local : rien ne part chez Unity, rien ne s'enregistre.");
        }

        private static void Debrancher(PlayModeStateChange e)
        {
            if (e != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= Debrancher;
            if (vraiTransport != null) ClientProgression.Transport = vraiTransport;
            vraiTransport = null;
            ProfilJoueur.Reinitialiser();
            ChoixSkin.Reinitialiser();
        }

        public static Profil ProfilEssai() => new Profil
        {
            Niveau = 4, XpDansNiveau = 320, Cookies = 2545, Froggycoins = 1500, Parties = 38, Victoires = 14, CookiesRapportes = 612, Sacres = 5,
            BienvenueDonnee = true,
            Especes = new List<string> { "Froggy", "Ouaouaron", "RainetteDuJapon" },
            Skins = new List<string> { "RainetteDuJapon_Givre" },
            PartiesParEspece = new Dictionary<string, int> { ["Ouaouaron"] = 19, ["Froggy"] = 12, ["RainetteDuJapon"] = 7 },
        };

        /// <summary>Le module Cloud Code en local : mêmes fonctions, mêmes règles, sur ce stockage.</summary>
        public static Func<string, Dictionary<string, object>, Task<string>> Transport(IStockageProgression stockage)
        {
            ValeursProgression v = ValeursProgression.DepuisRc(File.ReadAllText(Valeurs));
            return async (fonction, a) =>
            {
                var s = new ServiceProgression(stockage, v, () => DateTime.UtcNow, "development", new System.Random());
                object r = fonction switch
                {
                    "Profil" => await s.Profil(),
                    "CommencerPartie" => await s.CommencerPartie(),
                    "FinirPartie" => await s.FinirPartie(ProgressionJson.Lire<ResumePartie>((string)a["resume"])),
                    "ChangerQuete" => await s.ChangerQuete((int)a["index"]),
                    "DebloquerEspece" => await s.DebloquerEspece((string)a["espece"]),
                    "AcheterSkin" => await s.AcheterSkin((string)a["skin"]),
                    "RecupererHorsLigne" => await s.RecupererHorsLigne(ProgressionJson.Lire<List<PartieHorsLigne>>((string)a["parties"])),
                    "OutilsDev" => await s.OutilsDev((string)a["action"], (int)a["valeur"]),
                    _ => null
                };
                return r == null ? null : ProgressionJson.Ecrire(r);
            };
        }

        /// <summary>Un stockage en mémoire, qui garde du JSON comme Cloud Save.</summary>
        public sealed class Memoire : IStockageProgression
        {
            private string profil, partie, tickets;

            public Memoire(Profil p) => profil = ProgressionJson.Ecrire(p);

            public Task<Profil> LireProfil() => Task.FromResult(ProgressionJson.LireProfil(profil));
            public Task EcrireProfil(Profil p) { profil = ProgressionJson.Ecrire(p); return Task.CompletedTask; }
            public Task<PartieOuverte> LirePartieOuverte() => Task.FromResult(ProgressionJson.Lire<PartieOuverte>(partie));
            public Task EcrirePartieOuverte(PartieOuverte p) { partie = p == null ? null : ProgressionJson.Ecrire(p); return Task.CompletedTask; }
            public Task<List<TicketHorsLigne>> LireTickets() => Task.FromResult(ProgressionJson.Lire<List<TicketHorsLigne>>(tickets));
            public Task EcrireTickets(List<TicketHorsLigne> t) { tickets = ProgressionJson.Ecrire(t); return Task.CompletedTask; }
        }

        // ---------------------------------------------------------------- Portraits

        [MenuItem("Froggy/Skins/Photographier les portraits")]
        private static void Photographier()
        {
            int n = PhotographierPortraits();
            Debug.Log($"[Skins] {n} portraits dans {DossierPortraits}.");
        }

        [MenuItem("Froggy/Skins/Photographier les portraits", true)]
        private static bool PeutPhotographier() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Un portrait en buste par habit, sur fond transparent, dans une scène d'aperçu (la scène ouverte n'est pas touchée).</summary>
        public static int PhotographierPortraits(int taille = 512)
        {
            Directory.CreateDirectory(DossierPortraits);
            int n = 0;
            foreach (Habit h in ContenuSkins.Tous)
            {
                byte[] png = Portrait(h, taille);
                if (png == null) continue;
                File.WriteAllBytes($"{DossierPortraits}/{Path.GetFileName(h.Portrait)}.png", png);
                n++;
            }
            AssetDatabase.Refresh();
            foreach (Habit h in ContenuSkins.Tous)
            {
                if (!(AssetImporter.GetAtPath($"{DossierPortraits}/{Path.GetFileName(h.Portrait)}.png") is TextureImporter t)) continue;
                t.alphaIsTransparency = true;
                t.mipmapEnabled = true;   // les cartes le montrent deux fois plus petit
                t.wrapMode = TextureWrapMode.Clamp;
                t.SaveAndReimport();
            }
            return n;
        }

        private static byte[] Portrait(Habit h, int taille)
        {
            var fiche = ModelesEspeces.Actuels != null ? ModelesEspeces.Actuels.Pour(h.Espece) : null;
            if (fiche == null) return null;
            AnimationClip pose = fiche.animateur != null
                ? fiche.animateur.animationClips.FirstOrDefault(c => c.name.EndsWith("Repos")) ?? fiche.animateur.animationClips.FirstOrDefault()
                : null;
            var scene = EditorSceneManager.NewPreviewScene();
            RenderTexture rt = null;
            Texture2D lu = null;
            var maillages = new List<Mesh>();
            try
            {
                var modele = (GameObject)UnityEngine.Object.Instantiate(fiche.modele);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(modele, scene);
                PeauSkin.Poser(modele, h.Skin);
                if (pose != null)
                {
                    AnimationMode.StartAnimationMode();
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(modele, pose, 0f);
                    AnimationMode.EndSampling();
                }
                // la pose est cuite dans des maillages fixes : une photo prise dans le même appel montre sinon le repos
                var figee = new GameObject("Pose");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(figee, scene);
                Bounds? b = null;
                foreach (var s in modele.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new Mesh();
                    maillages.Add(m);
                    s.BakeMesh(m, false);
                    var go = new GameObject(s.name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(figee.transform, false);
                    go.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
                    go.transform.localScale = s.transform.lossyScale;
                    go.GetComponent<MeshFilter>().sharedMesh = m;
                    go.GetComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
                    Bounds bs = go.GetComponent<MeshRenderer>().bounds;
                    if (s.name == ModelesEspeces.NomContour) continue;
                    if (b.HasValue) { var t = b.Value; t.Encapsulate(bs); b = t; }
                    else b = bs;
                }
                if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
                modele.SetActive(false);
                if (!b.HasValue) return null;
                figee.transform.RotateAround(Vector3.zero, Vector3.up, fiche.lacet - 16f);   // un peu de trois quarts

                foreach (var (angles, force) in new[] { (new Vector3(32f, 150f, 0f), 1.15f), (new Vector3(20f, 235f, 0f), .5f) })
                {
                    var l = new GameObject("Lumière", typeof(Light)).GetComponent<Light>();
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(l.gameObject, scene);
                    l.type = LightType.Directional;
                    l.transform.eulerAngles = angles;
                    l.intensity = force;
                }
                var cam = new GameObject("Caméra", typeof(Camera)).GetComponent<Camera>();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cam.gameObject, scene);
                cam.scene = scene;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(h.Nuit.r, h.Nuit.g, h.Nuit.b, 0f);
                cam.fieldOfView = 16f;
                cam.allowHDR = false;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                // le buste : du haut du crâne (6 % d'air) jusqu'à la taille ; le corps continue sous le cadre
                float haut = b.Value.max.y, cadre = haut * .62f;
                float d = cadre * .5f / Mathf.Tan(8f * Mathf.Deg2Rad);
                cam.transform.position = new Vector3(0f, haut + cadre * .06f - cadre * .5f, d);
                cam.transform.eulerAngles = new Vector3(0f, 180f, 0f);
                cam.nearClipPlane = d * .3f;
                cam.farClipPlane = d * 2f;

                rt = new RenderTexture(taille, taille, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                lu = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
                lu.ReadPixels(new Rect(0, 0, taille, taille), 0, 0);
                lu.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                return lu.EncodeToPNG();
            }
            finally
            {
                if (AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
                RenderTexture.active = null;
                if (rt != null) UnityEngine.Object.DestroyImmediate(rt);
                if (lu != null) UnityEngine.Object.DestroyImmediate(lu);
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (Mesh m in maillages) UnityEngine.Object.DestroyImmediate(m);
            }
        }
    }
}
