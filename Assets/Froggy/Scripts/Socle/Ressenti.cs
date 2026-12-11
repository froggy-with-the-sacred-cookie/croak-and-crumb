using System;
using Froggy.Interface;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Froggy.Socle
{
    /// <summary>
    /// Le seul chemin de la secousse et de la vibration (skill impact-feedback § 1, 11 décembre 2026) : une fonction fait
    /// les deux, dosées par les réglages du joueur (Paramètres : secousses, vibrations) lus au moment du coup. Jamais un
    /// appel direct à la caméra ou à la manette ailleurs.
    /// - Seul le joueur de cette machine ressent ce qui lui arrive (la Froggy au PlayerInput allumé) : un coup entre
    ///   deux autres joueurs, ou sur un bot, ne secoue rien.
    /// - La secousse est posée tout de suite dans le sens du coup, puis elle oscille et s'amortit au temps du jeu ; deux
    ///   secousses ne s'ajoutent pas, la plus forte l'emporte. CameraOrbitale ajoute Decalage à sa position, réduit en
    ///   première personne (skill camera § 4).
    /// - La vibration va à la dernière manette utilisée et s'arrête seule (temps réel, même en pause).
    /// </summary>
    public static class Ressenti
    {
        private static Vector3 sens;
        private static float amplitude, debut = float.NegativeInfinity, duree, frequence;

        private static Gamepad manette;
        private static float finVibration;
        private static bool ecoute;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Oublier()
        {
            amplitude = 0f;
            debut = float.NegativeInfinity;
            Arreter();
        }

        /// <summary>
        /// Un coup pour « joueur » : secousse (en m) et vibration (de 0 à 1), dosées par « reglages » (vide : ceux du
        /// joueur). Rend faux si ce joueur n'est pas celui de cette machine, ou si tout est coupé.
        /// </summary>
        public static bool Coup(GameObject joueur, Vector3 direction, float secousse, float vibration, float dureeSecousse,
            float frequenceSecousse, float dureeVibration, ReglagesJoueur reglages = null)
        {
            if (!EstLocal(joueur)) return false;
            var r = reglages ?? ReglagesJoueur.Actuels;
            var (s, v) = Doses(secousse, vibration, r);
            bool secoue = Secouer(direction, s, dureeSecousse, frequenceSecousse, Time.time);
            bool vibre = Vibrer(v, dureeVibration);
            return secoue || vibre;
        }

        /// <summary>La secousse et la vibration après les réglages du joueur (0 coupe, 1 tel quel).</summary>
        public static (float secousse, float vibration) Doses(float secousse, float vibration, ReglagesJoueur r) =>
            r == null ? (secousse, vibration)
                : (secousse * Mathf.Clamp01(r.secousses), vibration * Mathf.Clamp01(r.vibrations));

        /// <summary>Le joueur de cette machine : une Froggy au PlayerInput allumé (un bot garde le sien éteint).</summary>
        public static bool EstLocal(GameObject joueur)
        {
            if (joueur == null) return false;
            var entree = joueur.GetComponent<PlayerInput>();
            return entree != null && entree.enabled;
        }

        /// <summary>
        /// Lance une secousse de « force » mètres (déjà dosée) au temps « maintenant ». Ignorée si celle en cours est
        /// encore plus forte.
        /// </summary>
        public static bool Secouer(Vector3 direction, float force, float dureeSecousse, float frequenceSecousse, float maintenant)
        {
            if (force <= 0f || dureeSecousse <= 0f) return false;
            float encore = amplitude * Reste(maintenant - debut, duree);
            if (encore >= force) return false;
            // un peu de hauteur : un coup reçu dans l'axe de la caméra se verrait à peine
            Vector3 d = new Vector3(direction.x, 0f, direction.z);
            d = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.zero;
            sens = (d + Vector3.up * 0.5f).normalized;
            amplitude = force;
            debut = maintenant;
            duree = dureeSecousse;
            frequence = frequenceSecousse;
            return true;
        }

        /// <summary>Le décalage de la caméra en ce moment, en m (zéro sans secousse ou quand le jeu est figé).</summary>
        public static Vector3 Decalage => Time.timeScale <= 0f ? Vector3.zero : DecalageA(Time.time);

        public static Vector3 DecalageA(float maintenant) =>
            amplitude <= 0f ? Vector3.zero
                : sens * (amplitude * Secousse(maintenant - debut, duree, frequence));

        /// <summary>
        /// La secousse au temps t (s) depuis le coup, de -1 à 1 : posée tout de suite dans le sens du coup, puis elle
        /// oscille et s'amortit (skill camera § 4). 0 avant et après.
        /// </summary>
        public static float Secousse(float t, float duree, float frequence)
        {
            if (t < 0f || duree <= 0f || t >= duree) return 0f;
            float u = 1f - t / duree;
            return u * u * Mathf.Cos(2f * Mathf.PI * frequence * t);
        }

        /// <summary>Ce qui reste de la force d'une secousse au temps t, de 0 à 1 (la plus forte l'emporte).</summary>
        public static float Reste(float t, float duree)
        {
            if (t < 0f || duree <= 0f || t >= duree) return 0f;
            float u = 1f - t / duree;
            return u * u;
        }

        // la manette : vibre, puis s'arrête seule après la durée (temps réel), et toujours en quittant le jeu
        private static bool Vibrer(float force, float dureeVibration)
        {
            if (force <= 0f || dureeVibration <= 0f || !Application.isPlaying) return false;
            var pad = Gamepad.current;
            if (pad == null) return false;
            if (manette != null && manette != pad) manette.SetMotorSpeeds(0f, 0f);
            manette = pad;
            float f = Mathf.Clamp01(force);
            pad.SetMotorSpeeds(f, 0.5f * f);   // le moteur lourd porte le coup, le léger le claquement
            finVibration = Mathf.Max(finVibration, Time.unscaledTime + dureeVibration);
            if (!ecoute)
            {
                ecoute = true;
                InputSystem.onAfterUpdate += Verifier;
                Application.quitting += Arreter;
            }
            return true;
        }

        private static void Verifier()
        {
            if (Time.unscaledTime >= finVibration) Arreter();
        }

        private static void Arreter()
        {
            if (manette != null)
            {
                try { manette.SetMotorSpeeds(0f, 0f); }
                catch (Exception) { /* manette débranchée */ }
            }
            manette = null;
            finVibration = 0f;
            if (!ecoute) return;
            ecoute = false;
            InputSystem.onAfterUpdate -= Verifier;
            Application.quitting -= Arreter;
        }
    }
}
