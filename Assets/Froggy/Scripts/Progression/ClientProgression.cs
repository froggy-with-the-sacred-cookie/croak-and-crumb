using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Froggy.Reseau;
using Unity.Services.CloudCode;
using UnityEngine;

namespace Froggy.Progression
{
    /// <summary>
    /// Les appels du jeu au module Cloud Code de la progression (PROGRESSION.md, section 8). Le jeu n'appelle que le
    /// module, par la connexion commune (ServicesFroggy), et échange du JSON en texte (ProgressionJson). Chaque appel
    /// rend null s'il échoue (hors ligne, module absent, panne) : une ligne au journal, jamais d'exception.
    /// API lue dans com.unity.services.cloudcode 2.10.4 installé (CloudCodeService.Instance.CallModuleEndpointAsync).
    /// </summary>
    public static class ClientProgression
    {
        public const string Module = "ModuleProgression";

        public static Task<ReponseProfil> Profil() => Appeler<ReponseProfil>("Profil", null);

        public static Task<string> CommencerPartie() => Appeler<string>("CommencerPartie", null);

        public static Task<GainsPartie> FinirPartie(ResumePartie r) =>
            Appeler<GainsPartie>("FinirPartie", new Dictionary<string, object> { ["resume"] = ProgressionJson.Ecrire(r) });

        public static Task<ReponseProfil> ChangerQuete(int index) =>
            Appeler<ReponseProfil>("ChangerQuete", new Dictionary<string, object> { ["index"] = index });

        public static Task<ReponseProfil> DebloquerEspece(string espece) =>
            Appeler<ReponseProfil>("DebloquerEspece", new Dictionary<string, object> { ["espece"] = espece });

        public static Task<ReponseProfil> OutilsDev(string action, int valeur) =>
            Appeler<ReponseProfil>("OutilsDev", new Dictionary<string, object> { ["action"] = action, ["valeur"] = valeur });

        private static async Task<T> Appeler<T>(string fonction, Dictionary<string, object> args) where T : class
        {
            try
            {
                if (!await ServicesFroggy.Connecter()) return null;
                string texte = await CloudCodeService.Instance.CallModuleEndpointAsync<string>(Module, fonction,
                    args ?? new Dictionary<string, object>());
                return ProgressionJson.Lire<T>(texte);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Progression] {fonction} : {e.GetType().Name} : {e.Message}");
                return null;
            }
        }
    }
}
