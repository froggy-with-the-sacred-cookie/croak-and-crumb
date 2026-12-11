using System.Collections.Generic;
using Froggy.Objets;
using Froggy.Regles;
using Froggy.Socle;
using UnityEngine;
using UnityEngine.Rendering;

namespace Froggy.Deplacement
{
    /// <summary>
    /// L'élan dans le jeu (11 décembre 2026, choix de Florent : « un jeu dynamique, comme une course »). Il s'installe
    /// seul au lancement, comme le dash : partout où il y a une Froggy, sans toucher à aucune scène.
    ///
    /// - Les règles sont dans ReglesElan (les mêmes que le simulateur), les valeurs dans ReglagesElan
    ///   (Resources/ReglagesElan).
    /// - À chaque pas physique, chaque Froggy pilotée sur cette machine (le joueur, les bots ; pas la copie d'un autre
    ///   joueur en ligne, cinématique) gagne ou perd de l'élan selon sa vitesse, et le facteur part dans ses
    ///   Modificateurs « au sol seulement » : la course au sol s'accélère, les sauts ne s'allongent pas.
    /// - Elle le perd d'un coup quand une torgnole la touche (CoupDonne), quand elle réapparaît, quand elle est gelée ou
    ///   assommée (Modificateurs.Entrave) ; doucement à l'arrêt, au demi-tour et dans l'eau.
    /// - Ce qui se voit : VueElan (traits de vitesse autour du corps, poussière aux pieds), aussi visible que le corps
    ///   (un camouflé ne se trahit pas). Les deux traits provisoires d'avant reviennent par Froggy ▸ Course ▸ Traits
    ///   d'élan provisoires (VersionCourse.TraitsProvisoires). Pas encore de son.
    /// - En ligne : chacun calcule l'élan de sa propre Froggy (elle est à lui) et l'envoie (FroggyReseau) ; chez les
    ///   autres, la part reçue arrive par FixerPartExterne et se dessine pareil. Elle ne change rien aux règles.
    /// - Froggy ▸ Course ▸ Course d'avant le coupe (VersionCourse).
    /// </summary>
    public class PartieElan : MonoBehaviour
    {
        private const float Recherche = 0.5f;

        /// <summary>L'élan de cette partie (celui qui s'est installé au lancement).</summary>
        public static PartieElan Actuel { get; private set; }

        private ReglagesElan reglages;
        private readonly List<DeplacementWow> froggys = new List<DeplacementWow>();
        private readonly Dictionary<DeplacementWow, int> ids = new Dictionary<DeplacementWow, int>();
        private readonly Dictionary<DeplacementWow, Traits> traits = new Dictionary<DeplacementWow, Traits>();
        private readonly Dictionary<DeplacementWow, float> externes = new Dictionary<DeplacementWow, float>();
        private readonly Dictionary<DeplacementWow, VueElan> vues = new Dictionary<DeplacementWow, VueElan>();
        private readonly List<DeplacementWow> aDessiner = new List<DeplacementWow>();
        private readonly List<DeplacementWow> aRetirer = new List<DeplacementWow>();
        private int prochainId = 1000;
        private bool listeFixe;
        private float prochaineRecherche;
        private EffetCamouflage camouflage;
        private static Material matiere;

        private class Traits { public TrailRenderer gauche, droite; }

        public ReglesElan Regles { get; private set; }
        public ReglagesElan Reglages => reglages;

        /// <summary>L'élan joue (réglage coché, et pas la course d'avant).</summary>
        public bool Actif
        {
            get
            {
                Preparer();
                return reglages.actif && !VersionCourse.Avant;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser()
        {
            Actuel = null;
            matiere = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var objet = new GameObject("Élan");
            DontDestroyOnLoad(objet);
            objet.AddComponent<PartieElan>();
        }

        private void Awake()
        {
            if (Actuel == null) Actuel = this;
            Preparer();
            EvenementsPartie.Emis += QuandEvenement;
        }

        private void OnDestroy()
        {
            EvenementsPartie.Emis -= QuandEvenement;
            foreach (var f in froggys) RetirerPose(f);
            foreach (var t in traits.Values) Detruire(t);
            traits.Clear();
            foreach (var v in vues.Values) if (v != null) Destroy(v);
            vues.Clear();
            if (Actuel == this) Actuel = null;
        }

        private void Preparer()
        {
            if (Regles != null) return;
            if (reglages == null) reglages = Resources.Load<ReglagesElan>("ReglagesElan");
            if (reglages == null) reglages = ScriptableObject.CreateInstance<ReglagesElan>();
            Regles = new ReglesElan(reglages.bonus, reglages.montee, reglages.seuil, reglages.chute);
        }

        /// <summary>Pour un test : des réglages à soi et une liste de Froggy fixe (pas de recherche dans les scènes).</summary>
        public void Regler(ReglagesElan r, IEnumerable<DeplacementWow> liste)
        {
            reglages = r;
            Regles = null;
            Preparer();
            froggys.Clear();
            froggys.AddRange(liste);
            listeFixe = true;
        }

        /// <summary>Le numéro d'une Froggy pour les règles : son numéro de joueur, sinon un numéro à elle.</summary>
        public int Cle(DeplacementWow froggy)
        {
            var porteur = froggy.GetComponent<PorteurCookies>();
            if (porteur != null && porteur.Joueur > 0) return porteur.Joueur;
            if (!ids.TryGetValue(froggy, out int id)) ids[froggy] = id = prochainId++;
            return id;
        }

        /// <summary>
        /// La part d'élan de cette Froggy, de 0 à 1 (HUD, son, effet). Pour la copie d'un autre joueur en ligne : celle
        /// que son propriétaire a envoyée (FixerPartExterne).
        /// </summary>
        public float Part(DeplacementWow froggy)
        {
            Preparer();
            if (froggy == null) return 0f;
            if (externes.TryGetValue(froggy, out float recue)) return recue;
            return Regles.Part(Cle(froggy));
        }

        /// <summary>
        /// En ligne : la part d'élan d'une Froggy pilotée ailleurs, telle que son propriétaire l'a envoyée (FroggyReseau).
        /// Elle ne sert qu'à la dessiner ; la vitesse, elle, arrive déjà par sa position.
        /// </summary>
        public void FixerPartExterne(DeplacementWow froggy, float part)
        {
            if (froggy == null) return;
            externes[froggy] = Mathf.Clamp01(part);
        }

        /// <summary>Cette Froggy redevient pilotée ici (ou disparaît) : on oublie la part reçue.</summary>
        public void OublierPartExterne(DeplacementWow froggy)
        {
            if (froggy != null) externes.Remove(froggy);
        }

        /// <summary>Cette Froggy perd tout son élan (un coup qu'un autre poste donne).</summary>
        public void Perdre(DeplacementWow froggy)
        {
            Preparer();
            if (froggy == null) return;
            Regles.Perdre(Cle(froggy));
            RetirerPose(froggy);
        }

        private void QuandEvenement(EvenementPartie e)
        {
            switch (e.Type)
            {
                case TypeEvenement.PartieCommencee:
                    Regles?.Vider();
                    foreach (var f in froggys) RetirerPose(f);
                    break;
                case TypeEvenement.CoupDonne:   // la torgnole : Objet est la Froggy touchée
                    if (e.Objet != null) Perdre(e.Objet.GetComponent<DeplacementWow>());
                    break;
                case TypeEvenement.JoueurReapparu:
                    if (e.Auteur != null) Perdre(e.Auteur.GetComponent<DeplacementWow>());
                    break;
            }
        }

        private void Update()
        {
            if (!listeFixe && Time.unscaledTime >= prochaineRecherche)
            {
                prochaineRecherche = Time.unscaledTime + Recherche;
                froggys.Clear();
                froggys.AddRange(FindObjectsByType<DeplacementWow>(FindObjectsInactive.Exclude));
                camouflage = FindAnyObjectByType<EffetCamouflage>();
            }
            Dessiner(Time.deltaTime);
        }

        private void FixedUpdate() => Pas(Time.fixedDeltaTime);

        /// <summary>Un pas, au pas physique (un test l'appelle hors jeu) : l'élan de chaque Froggy pilotée ici.</summary>
        public void Pas(float dt)
        {
            Preparer();
            bool actif = Actif;
            foreach (var f in froggys)
            {
                if (f == null) continue;
                var m = f.GetComponent<Modificateurs>();
                var corps = f.GetComponent<Rigidbody>();
                // la copie d'un autre joueur en ligne est cinématique et son contrôleur éteint : c'est chez lui que ça se joue
                if (!actif || m == null || corps == null || corps.isKinematic || !f.isActiveAndEnabled)
                {
                    if (m != null) m.Retirer(this);
                    if (!actif && Regles.Part(Cle(f)) > 0f) Regles.Perdre(Cle(f));
                    continue;
                }
                int cle = Cle(f);
                if (m.Entrave)   // gelée, assommée
                {
                    Regles.Perdre(cle);
                    m.Retirer(this);
                    continue;
                }
                float course = f.VitesseCourse * m.Vitesse;   // sans l'élan, qui est « au sol seulement »
                Vector3 v = corps.linearVelocity;
                v.y = 0f;
                var nage = f.GetComponent<NageFroggy>();
                Regles.Pas(cle, dt, course > 0f ? v.magnitude / course : 0f, f.AuSol, nage != null && nage.DansLEau);
                float facteur = Regles.Facteur(cle);
                if (facteur > 1.0001f) m.Poser(this, vitesse: facteur, solSeulement: true);
                else m.Retirer(this);
            }
        }

        private void RetirerPose(DeplacementWow froggy)
        {
            if (froggy == null) return;
            var m = froggy.GetComponent<Modificateurs>();
            if (m != null) m.Retirer(this);
        }

        /// <summary>La force de l'effet pour une part d'élan : rien sous un tiers, pleine à l'élan plein.</summary>
        public static float ForceVisuelle(float part) => Mathf.InverseLerp(0.35f, 1f, part);

        /// <summary>
        /// Une image du dessin (un test l'appelle hors jeu) : les Froggy d'ici, et les copies des autres joueurs dont la
        /// part est arrivée.
        /// </summary>
        public void Dessiner(float dt)
        {
            aDessiner.Clear();
            aDessiner.AddRange(froggys);
            aRetirer.Clear();
            foreach (var f in externes.Keys)
            {
                if (f == null) aRetirer.Add(f);
                else if (!froggys.Contains(f)) aDessiner.Add(f);
            }
            foreach (var f in aRetirer) externes.Remove(f);

            bool voir = Actif && reglages.visuel;
            bool provisoires = VersionCourse.TraitsProvisoires;
            foreach (var f in aDessiner)
            {
                if (f == null || !f.gameObject.activeInHierarchy) continue;
                float force = voir ? ForceVisuelle(Part(f)) : 0f;
                if (force > 0f && camouflage != null) force *= camouflage.Opacite(f.gameObject);
                DessinerProvisoire(f, provisoires ? force : 0f);
                vues.TryGetValue(f, out var vue);
                if (vue == null && !provisoires && force > 0.01f) vues[f] = vue = f.gameObject.AddComponent<VueElan>();
                if (vue != null)
                {
                    var nage = f.GetComponent<NageFroggy>();
                    vue.Montrer(provisoires ? 0f : force, nage != null && nage.isActiveAndEnabled && nage.DansLEau, dt);
                }
            }
            aRetirer.Clear();
            foreach (var kv in traits) if (kv.Key == null) aRetirer.Add(kv.Key);
            foreach (var f in aRetirer)
            {
                Detruire(traits[f]);
                traits.Remove(f);
            }
            aRetirer.Clear();
            foreach (var kv in vues) if (kv.Key == null) aRetirer.Add(kv.Key);
            foreach (var f in aRetirer) vues.Remove(f);
        }

        // AVANT (provisoire) : deux traits de vitesse aux épaules, nets à partir d'un tiers d'élan
        private void DessinerProvisoire(DeplacementWow f, float force)
        {
            traits.TryGetValue(f, out var t);
            if (force <= 0.01f)
            {
                if (t != null) { t.gauche.emitting = false; t.droite.emitting = false; }
                return;
            }
            if (t == null) traits[f] = t = new Traits { gauche = Trait(f.transform, -0.3f), droite = Trait(f.transform, 0.3f) };
            var couleur = new Color(1f, 1f, 1f, 0.55f * force);
            foreach (var trait in new[] { t.gauche, t.droite })
            {
                trait.emitting = true;
                trait.startColor = couleur;
                trait.endColor = new Color(1f, 1f, 1f, 0f);
            }
        }

        /// <summary>L'effet d'élan posé sur cette Froggy, ou null (pour un test ou une sonde).</summary>
        public VueElan Vue(DeplacementWow froggy) => froggy != null && vues.TryGetValue(froggy, out var v) ? v : null;

        private static TrailRenderer Trait(Transform froggy, float cote)
        {
            var objet = new GameObject("Trait d'élan (provisoire)");
            objet.transform.SetParent(froggy, false);
            objet.transform.localPosition = new Vector3(cote, 0.85f, -0.1f);
            var t = objet.AddComponent<TrailRenderer>();
            t.time = 0.22f;
            t.minVertexDistance = 0.05f;
            t.widthCurve = AnimationCurve.Linear(0f, 0.05f, 1f, 0f);
            t.numCapVertices = 2;
            t.shadowCastingMode = ShadowCastingMode.Off;
            t.receiveShadows = false;
            t.emitting = false;
            if (matiere == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null) matiere = new Material(shader);
            }
            if (matiere != null) t.sharedMaterial = matiere;
            return t;
        }

        private static void Detruire(Traits t)
        {
            if (t == null) return;
            if (t.gauche != null) Destroy(t.gauche.gameObject);
            if (t.droite != null) Destroy(t.droite.gameObject);
        }
    }
}
