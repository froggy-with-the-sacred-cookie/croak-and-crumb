using System;
using System.IO;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

namespace Froggy.Reseau
{
    /// <summary>
    /// Une seule connexion aux services de Unity pour tout le jeu (PROGRESSION.md, section 8) : le relais du salon et la
    /// progression passent par ici. Elle choisit l'environnement (garde-fou n° 4 : l'éditeur et les builds de
    /// développement visent « development », seuls les builds de sortie visent « production », les vrais joueurs) et le
    /// profil de la fenêtre (Multiplayer Play Mode : chaque fenêtre de joueur est un joueur différent), puis se connecte
    /// anonymement.
    /// API lues dans les paquets installés le 10/12/2026 : InitializationOptions.SetEnvironmentName (services.core 1.18,
    /// Unity.Services.Core.Environments) et SetProfile (authentication 3.8).
    /// </summary>
    public static class ServicesFroggy
    {
        public const string Developpement = "development", Production = "production";

        /// <summary>true (éditeur ou build de développement) : « development » ; false (build de sortie) : « production ».</summary>
        public static string EnvironnementPour(bool buildDeDeveloppement) => buildDeDeveloppement ? Developpement : Production;

        /// <summary>L'environnement de cette exécution (Debug.isDebugBuild est vrai dans l'éditeur).</summary>
        public static string Environnement => EnvironnementPour(Debug.isDebugBuild);

        /// <summary>Le dernier problème, en une phrase pour le joueur.</summary>
        public static string Erreur { get; private set; } = "";

        private static Task<bool> tentative;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser()
        {
            Erreur = "";
            tentative = null;
        }

        /// <summary>
        /// Initialise les services une fois (environnement et profil de la fenêtre), puis se connecte anonymement.
        /// Deux appels en même temps partagent la même tentative. Faux en cas d'échec (voir Erreur), sans exception.
        /// </summary>
        public static Task<bool> Connecter()
        {
            if (tentative == null || tentative.IsCompleted) tentative = Essayer();
            return tentative;
        }

        private static async Task<bool> Essayer()
        {
            Erreur = "";
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    var options = new InitializationOptions().SetEnvironmentName(Environnement);
                    string profil = ProfilDeCetteFenetre();
                    if (!string.IsNullOrEmpty(profil)) options.SetProfile(profil);
                    await UnityServices.InitializeAsync(options);
                }
                while (UnityServices.State == ServicesInitializationState.Initializing) await Task.Yield();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                return true;
            }
            catch (Exception e)
            {
                Erreur = MessageErreur(Application.cloudProjectId, Environnement, e.Message);
                Debug.LogWarning($"[Services] {Erreur} (environnement « {Environnement} » ; {e.GetType().Name} : {e.Message})");
                return false;
            }
        }

        /// <summary>
        /// Le problème en une phrase. Unity répond « invalid environment name » quand l'environnement n'existe pas dans le
        /// projet Unity Cloud relié (vu le 10/12/2026 : on croyait à une coupure d'internet).
        /// </summary>
        public static string MessageErreur(string cloudProjectId, string environnement, string message)
        {
            if (string.IsNullOrEmpty(cloudProjectId)) return "Le projet n'est pas relié à Unity Cloud (voir le guide réseau).";
            if (message != null && message.IndexOf("environment", StringComparison.OrdinalIgnoreCase) >= 0)
                return $"L'environnement « {environnement} » n'existe pas dans le projet Unity Cloud relié (guide Unity Cloud, étape 2).";
            return "Connexion aux services de Unity impossible : internet coupé ?";
        }

        /// <summary>
        /// L'identifiant du joueur connu de cette machine, même hors ligne s'il est dans le cache de l'authentification
        /// (hypothèse : l'initialisation des services marche sans réseau) ; null sinon. Sert à vérifier le certificat.
        /// </summary>
        public static string JoueurEnCache
        {
            get
            {
                try
                {
                    if (UnityServices.State != ServicesInitializationState.Initialized) return null;
                    string id = AuthenticationService.Instance.PlayerId;
                    return string.IsNullOrEmpty(id) ? null : id;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Un profil par fenêtre de Multiplayer Play Mode (son dossier « mppm… »), « principal » sinon dans l'éditeur, le
        /// profil par défaut dans un build. Règle de Unity : lettres, chiffres, « - » et « _ », 30 caractères au plus.
        /// </summary>
        public static string ProfilDeCetteFenetre()
        {
            if (!Application.isEditor) return null;
            string dossier = Path.GetFileName(Path.GetDirectoryName(Application.dataPath)) ?? "";
            return dossier.StartsWith("mppm", StringComparison.Ordinal)
                ? dossier.Length > 30 ? dossier.Substring(0, 30) : dossier
                : "principal";
        }
    }
}
