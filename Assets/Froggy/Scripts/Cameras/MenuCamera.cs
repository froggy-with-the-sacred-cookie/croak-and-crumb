using System.Collections.Generic;
using System.Threading.Tasks;
using Froggy.Progression;
using Froggy.Reseau;
using Froggy.Template;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Froggy.Cameras
{
    /// <summary>
    /// Menu de debug de la caméra (éditeur et builds de développement seulement) : la touche au-dessus de Tab (« ² » en
    /// AZERTY sur PC, « @ » en AZERTY sur Mac, « ` » en QWERTY ; pas de touche F, macOS en intercepte) l'ouvre et le ferme.
    /// Sur un Mac à clavier ISO, Key.Backquote tombe sur la touche « < » à côté de Maj (29 octobre 2026, clavier de
    /// Florent) : on écoute donc aussi le caractère tapé. On y change de style de caméra
    /// (WoW, WoW premier essai où tout arrête la caméra, ancienne caméra du Template) et on règle ce qui se juge en jouant.
    /// Les réglages changés ici ne vivent que le temps de la partie. Menu ouvert : le curseur reste libre et la caméra
    /// ignore la souris, pour qu'un clic sur un bouton ne la fasse pas tourner. Si la scène a un ChoixMuraille (vitrines
    /// du jardin), le menu propose aussi de changer le contour de l'arène ; si le joueur a un FroggyApparence, de changer
    /// de Froggy (B, Kawaii, P… ou la forme provisoire) et, juste dessous, de jouer chacun de ses gestes (victoire,
    /// torgnole, croassement, nage…) ; si elle a une VoltigeSakura, d'allumer et d'éteindre les deux versions des pétales
    /// de sakura. Le menu défile quand il dépasse la vue. Section « Progression » : les espèces libres pour la session et,
    /// dans l'environnement de développement, les outils d'essai du profil (cookies, remise à zéro, jour et semaine
    /// suivants), qui passent par le serveur (ServiceProgression.OutilsDev).
    /// </summary>
    public class MenuCamera : MonoBehaviour
    {
        public enum Style { Wow, WowToutBloque, Template }

        private static readonly string[] Noms = { "WoW", "WoW, premier essai (tout arrête la caméra)", "Template (ancienne caméra)" };

        private static readonly string[] Aides =
        {
            "Clic droit : tourner avec Froggy · Clic gauche : regarder autour\nGauche / droite : tourner · Q / E (A / E en AZERTY) : pas de côté\n" +
            "Deux boutons : avancer · Verr. num : course auto · Molette : zoom",
            "Comme WoW, mais chaque pierre, rocher ou bambou rapproche la caméra.",
            "Souris : regarder (curseur verrouillé, Échap le libère)\nZQSD / WASD : courir dans le repère de la caméra",
        };

        /// <summary>Le menu est ouvert : la caméra et le déplacement ignorent la souris.</summary>
        public static bool Ouvert { get; private set; }

        /// <summary>Les outils d'essai de la progression : libellé, action du serveur (ServiceProgression.OutilsDev), valeur.</summary>
        public static readonly (string Libelle, string Action, int Valeur)[] OutilsProgression =
        {
            ("+2000 cookies", "cookies", 2000),
            ("+1000 froggycoins", "froggycoins", 1000),
            ("Profil à zéro", "zero", 0),
            ("Jour suivant", "jour", 0),
            ("Semaine suivante", "semaine", 0),
        };

        /// <summary>Les outils qui écrivent dans le profil ne se montrent qu'en développement : le serveur refuse ailleurs.</summary>
        public static bool OutilsProgressionVisibles(string environnement) => environnement == ServicesFroggy.Developpement;

        [SerializeField] private Key touche = Key.Backquote;
        // les caractères de la touche au-dessus de Tab selon le clavier, en plus de la touche ci-dessus
        [SerializeField] private string caracteres = "²@";

        private CameraOrbitale wow;
        private TemplateCameraRig template;
        private Froggy.Jardin.ChoixMuraille contour;
        private Froggy.Personnages.FroggyApparence apparence;
        private string[] nomsFroggy;
        [System.NonSerialized] private Vector2 defilement;
        private Froggy.Jardin.VoltigeSakura voltige;
        private Froggy.Objets.PartieObjets objets;
        private bool rouvert;
        private Keyboard ecoute;
        private bool tape;
        private float derniereBascule = -1f;
        [System.NonSerialized] private bool outilEnCours;
        [System.NonSerialized] private string messageOutil = "";

        private void Awake()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) enabled = false;
        }

        private void OnDisable()
        {
            Ouvert = false;
            Ecouter(null);
        }

        private void Ecouter(Keyboard clavier)
        {
            if (ecoute == clavier) return;
            if (ecoute != null) ecoute.onTextInput -= Caractere;
            ecoute = clavier;
            if (ecoute != null) ecoute.onTextInput += Caractere;
        }

        private void Caractere(char c)
        {
            if (caracteres.IndexOf(c) >= 0) tape = true;
        }

        private void Update()
        {
            var clavier = Keyboard.current;
            Ecouter(clavier);
            bool appui = tape || clavier != null && clavier[touche].wasPressedThisFrame;
            tape = false;
            // sur PC, « ² » arrive à la fois comme touche et comme caractère : une seule bascule
            if (appui && Time.unscaledTime - derniereBascule > .2f)
            {
                Ouvert = !Ouvert;
                derniereBascule = Time.unscaledTime;
            }
            Trouver();
            // on arrive d'une autre scène par le menu : il se rouvre, pour qu'on voie le choix appliqué
            if (!rouvert && Froggy.Jardin.ChoixMuraille.VientDeChanger) { Ouvert = true; rouvert = true; }
        }

        private void LateUpdate()
        {
            // après les Update : l'ancienne caméra verrouille le curseur au clic
            if (!Ouvert) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public Style Actuel => wow == null || !wow.enabled ? Style.Template : wow.ToutBloque ? Style.WowToutBloque : Style.Wow;

        /// <summary>Passe à un style de caméra (aussi pour une sonde ou un test).</summary>
        public void Choisir(Style style)
        {
            Trouver();
            if (wow == null) return;   // sans CameraOrbitale, seul le Template existe
            wow.enabled = style != Style.Template;
            if (style != Style.Template) wow.ToutBloque = style == Style.WowToutBloque;
        }

        private void Trouver()
        {
            if (wow == null) wow = FindFirstObjectByType<CameraOrbitale>(FindObjectsInactive.Include);
            if (template == null) template = FindFirstObjectByType<TemplateCameraRig>(FindObjectsInactive.Include);
            if (contour == null) contour = FindFirstObjectByType<Froggy.Jardin.ChoixMuraille>(FindObjectsInactive.Include);
            if (voltige == null) voltige = FindFirstObjectByType<Froggy.Jardin.VoltigeSakura>(FindObjectsInactive.Include);
            if (objets == null) objets = FindFirstObjectByType<Froggy.Objets.PartieObjets>();
            if (apparence == null)
            {
                apparence = FindFirstObjectByType<Froggy.Personnages.FroggyApparence>();
                nomsFroggy = null;
            }
            if (apparence != null && nomsFroggy == null)
            {
                // la première case est la forme provisoire du template (index -1 de FroggyApparence)
                nomsFroggy = new string[apparence.Nombre + 1];
                nomsFroggy[0] = "Forme provisoire (template)";
                for (int i = 0; i < apparence.Nombre; i++) nomsFroggy[i + 1] = apparence.Nom(i);
            }
        }

        private void OnGUI()
        {
            float e = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(e, e, 1f));
            if (!Ouvert)
            {
                GUI.Label(new Rect(12f, 8f, 420f, 22f), "Touche au-dessus de Tab : menu de debug");
                return;
            }
            // les gestes lus une fois par passe : choisir un autre Froggy en cours de passe ne change pas le nombre de
            // boutons entre la mise en page et le dessin (IMGUI l'exige)
            var gestes = apparence != null ? apparence.Gestes : null;
            int rangees = gestes != null && gestes.Count > 0 ? Mathf.CeilToInt(gestes.Count / 3f) + 2 : 0;
            float hauteur = 585f + 150f +(contour != null ? 160f : 0f) + (voltige != null ? 120f : 0f) + (objets != null ? 110f : 0f)
                            + (apparence != null ? 70f + 22f * nomsFroggy.Length + 26f * rangees : 0f);
            // fenêtre plus basse que le menu (#99) : le cadre s'arrête au bas de l'écran et son contenu défile, à la
            // molette ou à la barre. Menu ouvert, la caméra ne lit plus la molette : pas de zoom en même temps.
            float visible = HauteurVisible(hauteur, Screen.height / e, 16f);
            GUILayout.BeginArea(new Rect(16f, 16f, 400f, visible), GUI.skin.box);
            defilement = GUILayout.BeginScrollView(defilement, false, visible < hauteur);
            GUILayout.Label("Caméra (debug) · la même touche pour fermer");
            var actuel = Actuel;
            int choix = GUILayout.SelectionGrid((int)actuel, Noms, 1);
            if (choix != (int)actuel) Choisir((Style)choix);
            GUILayout.Space(6f);
            GUILayout.Label(Aides[(int)Actuel]);

            if (wow != null && wow.enabled)
            {
                GUILayout.Space(8f);
                wow.SensibiliteSouris = Curseur("Sensibilité de la souris (°/pixel)", wow.SensibiliteSouris, 0.03f, 0.5f, "0.00");
                wow.VitesseVirage = Curseur("Virage au clavier (°/s)", wow.VitesseVirage, 60f, 360f, "0");
                wow.ChampTroisiemePersonne = Curseur("Champ de vision (°)", wow.ChampTroisiemePersonne, 40f, 90f, "0");
                wow.DistanceFixe = GUILayout.Toggle(wow.DistanceFixe, " Distance fixe (décoché : la molette d'avant)");
                if (wow.DistanceFixe) wow.DistanceFixee = Curseur("Distance fixe (m)", wow.DistanceFixee, 1f, 8f, "0.0");
                else wow.DistanceMax = Curseur("Distance max (m)", wow.DistanceMax, 4f, 30f, "0.0");
                wow.InverserY = GUILayout.Toggle(wow.InverserY, " Inverser l'axe vertical");
                wow.VoirAtterrissage = GUILayout.Toggle(wow.VoirAtterrissage, " Voir où l'on atterrit (cadre posé en l'air, regard vers la chute)");
                GUILayout.Label($"Distance actuelle : {wow.Distance:0.0} m{(wow.PremierePersonne ? " (première personne)" : "")}");
            }
            if (contour != null)
            {
                GUILayout.Space(12f);
                GUILayout.Label("Contour de l'arène");
                var c = contour.Actuel;
                int choixContour = GUILayout.SelectionGrid((int)c, Froggy.Jardin.ChoixMuraille.Noms, 1);
                if (choixContour != (int)c) contour.Choisir((Froggy.Jardin.ChoixMuraille.Contour)choixContour);
            }
            if (voltige != null)
            {
                GUILayout.Space(12f);
                GUILayout.Label("Pétales de sakura (kit de Codex)");
                bool auVent = GUILayout.Toggle(voltige.AuVent, " Voltige au vent (particules)");
                if (auVent != voltige.AuVent) voltige.AuVent = auVent;
                if (voltige.AuVent) voltige.Densite = Curseur("Densité (pétales par seconde et par m²)", voltige.Densite, 0f, 0.08f, "0.000");
                // une boucle rallumée repart de son départ : on ne la touche que si la case change
                bool boucle = GUILayout.Toggle(voltige.Boucle, " Boucle précalculée de 8 s (ne suit pas le vent)");
                if (boucle != voltige.Boucle) voltige.Boucle = boucle;
            }
            if (objets != null) Objets();
            Progression();
            if (apparence != null)
            {
                GUILayout.Space(12f);
                GUILayout.Label("Froggy");
                int f = apparence.Courant + 1;
                int choixFroggy = GUILayout.SelectionGrid(f, nomsFroggy, 1);
                if (choixFroggy != f) apparence.Afficher(choixFroggy - 1);
                if (gestes != null && gestes.Count > 0) Gestes(gestes);
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label("Les réglages changés ici s'oublient à la fin de la partie.");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>
        /// Les boîtes à objets (9 décembre 2026) : boîtes mystère (le jeu) ou objets visibles (8 décembre), et le coup de
        /// pouce aux derniers, à essayer pendant le développement. En ligne, seul l'hôte décide : ailleurs, rien à changer.
        /// </summary>
        private void Objets()
        {
            GUILayout.Space(12f);
            GUILayout.Label("Boîtes à objets");
            if (objets.Miroir)
            {
                GUILayout.Label("En ligne, l'hôte tire les objets : à changer dans son menu.");
                return;
            }
            bool mystere = GUILayout.Toggle(objets.BoitesMystere, " Boîtes mystère (décoché : objets visibles, 8 décembre)");
            if (mystere != objets.BoitesMystere) objets.BoitesMystere = mystere;
            bool pouce = GUILayout.Toggle(objets.CoupDePouce, " Coup de pouce : les derniers reçoivent plus d'objets forts");
            if (pouce != objets.CoupDePouce) objets.CoupDePouce = pouce;
            if (objets.CoupDePouce && !objets.BoitesMystere)
                GUILayout.Label("Le coup de pouce n'agit que sur les boîtes mystère.");
        }

        /// <summary>
        /// La progression (PROGRESSION.md, section 8) : les espèces libres pour la session (n'écrit rien), et en
        /// développement les outils d'essai du profil. Toujours les mêmes contrôles d'une passe à l'autre (IMGUI l'exige) :
        /// la réponse du serveur arrive entre deux passes.
        /// </summary>
        private void Progression()
        {
            GUILayout.Space(12f);
            GUILayout.Label("Progression");
            bool libres = GUILayout.Toggle(VersionProgression.EspecesLibresSession, " Espèces libres (session)");
            if (libres != VersionProgression.EspecesLibresSession) VersionProgression.EspecesLibresSession = libres;
            GUILayout.Label(ProfilJoueur.Memoire.Etat());   // aussi dans un build de sortie : le certificat s'y vérifie
            if (!OutilsProgressionVisibles(ServicesFroggy.Environnement)) return;

            Profil p = ProfilJoueur.Actuel?.Profil;
            GUILayout.Label(p != null ? $"Niveau {p.Niveau} · {p.Cookies} cookies" : "Pas de profil lu (hors ligne ?)");
            for (int i = 0; i < OutilsProgression.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 2, OutilsProgression.Length); j++)
                    if (GUILayout.Button(OutilsProgression[j].Libelle, GUILayout.Width(180f)) && !outilEnCours)
                        _ = Outil(OutilsProgression[j].Action, OutilsProgression[j].Valeur);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label(outilEnCours ? "Le serveur répond…" : messageOutil);
        }

        private async Task Outil(string action, int valeur)
        {
            outilEnCours = true;
            ReponseProfil r = await ClientProgression.OutilsDev(action, valeur);
            outilEnCours = false;
            messageOutil = r == null ? "Hors ligne : le serveur n'a pas répondu" : r.Erreur ?? "Fait";
            ProfilJoueur.Recevoir(r);
        }

        /// <summary>Les gestes du Froggy affiché (torgnole, croassement, nage…), un bouton chacun, sous son nom.</summary>
        private void Gestes(IReadOnlyList<string> gestes)
        {
            GUILayout.Label($"Gestes de {apparence.NomCourant} : un clic les joue");
            for (int i = 0; i < gestes.Count; i += 3)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(i + 3, gestes.Count); j++)
                    if (GUILayout.Button(gestes[j], GUILayout.Width(112f))) apparence.Jouer(gestes[j]);
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("Revenir au déplacement (après une boucle)")) apparence.Jouer("Deplacement");
        }

        /// <summary>La hauteur du cadre du menu : la sienne, ou ce que l'écran laisse sous et sur la marge s'il est plus bas.</summary>
        public static float HauteurVisible(float hauteurMenu, float hauteurEcran, float marge) =>
            Mathf.Min(hauteurMenu, Mathf.Max(120f, hauteurEcran - 2f * marge));

        private static float Curseur(string nom, float valeur, float min, float max, string format)
        {
            GUILayout.Label($"{nom} : {valeur.ToString(format)}");
            return GUILayout.HorizontalSlider(valeur, min, max);
        }
    }
}
