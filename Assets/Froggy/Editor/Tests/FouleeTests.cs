using System.Linq;
using System.Reflection;
using Froggy.Especes;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// La course des espèces est une course (12 décembre 2026). Avant, le clip « Course » était une marche rapide : toujours
    /// un pied au sol, le buste à 8°. « Froggy court dès qu'elle bouge » était branché et testé, mais Florent voyait une
    /// marche : aucun test ne regardait le clip. Celui-ci mesure la foulée sur le squelette du modèle.
    /// </summary>
    public class FouleeTests
    {
        private static readonly Espece[] Toutes =
            { Espece.Froggy, Espece.Ouaouaron, Espece.RainetteDuJapon, Espece.Dendrobate };

        private struct Foulee { public float genou, vol, rebond, buste; }

        private static string Fbx(Espece e, string clip) => $"{MenuEspeces.CheminGestes(e)}/Froggy_{e}_{clip}.fbx";

        private static AnimationClip Clip(Espece e, string nom) =>
            AssetDatabase.LoadAllAssetsAtPath(Fbx(e, nom)).OfType<AnimationClip>().FirstOrDefault(c => c.name == nom);

        // genou : flexion la plus forte de la jambe qui revient (degrés) ; vol : la plus grande hauteur du point
        // le plus bas du corps au-dessus du sol (m, modèle de 1 m), donc 0 tant qu'un pied touche le sol ; rebond :
        // montée du bassin, en longueurs de jambe ; buste : inclinaison moyenne vers l'avant (degrés)
        private static Foulee Mesurer(Espece e, string nom)
        {
            var clip = Clip(e, nom);
            Assert.That(clip, Is.Not.Null, $"pas de clip {nom} pour {e}");
            var scene = EditorSceneManager.NewPreviewScene();
            AnimationMode.StartAnimationMode();
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx(e, "Repos")), scene);
                var an = go.GetComponent<Animator>();
                Transform cuisse = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg), tibia = an.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
                    pied = an.GetBoneTransform(HumanBodyBones.LeftFoot), bassin = an.GetBoneTransform(HumanBodyBones.Hips),
                    cou = an.GetBoneTransform(HumanBodyBones.Head);
                float jambe = Vector3.Distance(cuisse.position, tibia.position) + Vector3.Distance(tibia.position, pied.position);
                float solMax = float.MinValue, basMin = float.MaxValue, basMax = float.MinValue;
                var corps = go.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name != ModelesEspeces.NomContour);
                var pose = new Mesh();
                var f = new Foulee();
                const int N = 24;
                for (int i = 0; i < N; i++)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(go, clip, clip.length * i / N);
                    AnimationMode.EndSampling();
                    f.genou = Mathf.Max(f.genou, Vector3.Angle(tibia.position - cuisse.position, pied.position - tibia.position));
                    corps.BakeMesh(pose, true);
                    float sol = pose.vertices.Min(v => corps.transform.TransformPoint(v).y);
                    solMax = Mathf.Max(solMax, sol);
                    basMin = Mathf.Min(basMin, bassin.position.y); basMax = Mathf.Max(basMax, bassin.position.y);
                    Vector3 dos = cou.position - bassin.position;
                    f.buste += Mathf.Atan2(Vector3.Dot(dos, go.transform.forward), dos.y) * Mathf.Rad2Deg / N;
                }
                Object.DestroyImmediate(pose);
                f.vol = solMax - go.transform.position.y;
                f.rebond = (basMax - basMin) / jambe;
                return f;
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCaseSource(nameof(Toutes))]
        public void LaCourseEstUneCourse(Espece e)
        {
            var neuve = Mesurer(e, "Course");
            var avant = Mesurer(e, "CourseAvant");
            string m = $"{e} : genou {neuve.genou:0}° (avant {avant.genou:0}), vol {neuve.vol * 100f:0.0} cm ({avant.vol * 100f:0.0}), "
                       + $"rebond {neuve.rebond:0.00} ({avant.rebond:0.00}), buste {neuve.buste:0}° ({avant.buste:0})";
            TestContext.WriteLine(m);
            Assert.That(neuve.genou, Is.GreaterThan(110f), "le talon ne remonte pas. " + m);
            Assert.That(neuve.vol, Is.GreaterThan(0.03f), "jamais les deux pieds en l'air : c'est une marche. " + m);
            Assert.That(neuve.buste, Is.GreaterThan(avant.buste + 2f), "le buste n'est pas plus penché. " + m);
            Assert.That(Clip(e, "Course").length, Is.EqualTo(0.4f).Within(0.01f), "5 pas par seconde");
        }

        /// <summary>
        /// Chaque appui s'entend, à 60 images par seconde : 5 par seconde, sans pas muet (SonsMouvement reconnaît l'appui à
        /// la descente de la cheville, et refuse deux pas trop proches).
        /// </summary>
        [TestCaseSource(nameof(Toutes))]
        public void ChaquePasDeLaCourseSEntend(Espece e)
        {
            const BindingFlags Prive = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
            var type = typeof(Froggy.Audio.SonsMouvement);
            float intervalle = (float)type.GetField("IntervallePas", Prive).GetRawConstantValue();
            var appui = type.GetNestedType("Appui", Prive);
            var arrive = appui.GetMethod("Arrive", Prive);
            object gauche = System.Activator.CreateInstance(appui), droit = System.Activator.CreateInstance(appui);

            var clip = Clip(e, "Course");
            var scene = EditorSceneManager.NewPreviewScene();
            AnimationMode.StartAnimationMode();
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx(e, "Repos")), scene);
                var an = go.GetComponent<Animator>();
                Transform pg = an.GetBoneTransform(HumanBodyBones.LeftFoot), pd = an.GetBoneTransform(HumanBodyBones.RightFoot);
                int pas = 0;
                float prochain = 0f;
                for (int i = 0; i < 264; i++)   // 4,4 s, la première foulée (0,4 s) ne compte pas
                {
                    float t = i / 60f;
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(go, clip, t % clip.length);
                    AnimationMode.EndSampling();
                    float g = pg.position.y, d = pd.position.y;
                    bool ag = (bool)arrive.Invoke(gauche, new object[] { g }) && g <= d + .013f;
                    bool ad = (bool)arrive.Invoke(droit, new object[] { d }) && d <= g + .013f;
                    if (!(ag || ad) || t < prochain) continue;
                    prochain = t + intervalle;
                    if (t >= 0.4f) pas++;
                }
                Assert.That(pas, Is.InRange(19, 21), $"{e} : {pas} pas entendus en 4 s de course, 20 attendus");
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCaseSource(nameof(Toutes))]
        public void LaCourseDAvantResteAPortee(Espece e)
        {
            var ac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MenuEspeces.CheminControleur(e));
            var noms = ac.animationClips.Select(c => c.name).ToArray();
            Assert.That(noms, Has.Member("Course"));
            Assert.That(noms, Has.Member("CourseAvant"), "la bascule « Course pieds au sol (avant) » n'a rien à remettre");
            Assert.That(Clip(e, "CourseAvant").isLooping, Is.True);
        }
    }
}
