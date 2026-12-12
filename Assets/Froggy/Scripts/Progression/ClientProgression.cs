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
    /// Les appels passent un à un par une file (FileAppels) : deux appels en même temps se disputaient le verrou
    /// d'écriture du profil, et un appel identique à un appel encore en attente n'est pas envoyé deux fois.
    /// API lue dans com.unity.services.cloudcode 2.10.4 installé (CloudCodeService.Instance.CallModuleEndpointAsync).
    /// </summary>
    public static class ClientProgression
    {
        public const string Module = "ModuleProgression";

        /// <summary>
        /// L'envoi d'un appel au module : rend le JSON de la réponse, ou null si les services ne sont pas joignables. Un
        /// test le remplace (aucun test n'appelle les services de Unity).
        /// </summary>
        public static Func<string, Dictionary<string, object>, Task<string>> Transport = AppelerLeModule;

        private static FileAppels file = new FileAppels();

        /// <summary>Une file neuve (au lancement du jeu, et après un test).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reinitialiser() => file = new FileAppels();

        public static Task<ReponseProfil> Profil() => Mettre<ReponseProfil>("Profil", null);

        public static Task<string> CommencerPartie() => Mettre<string>("CommencerPartie", null);

        public static Task<GainsPartie> FinirPartie(ResumePartie r) =>
            Mettre<GainsPartie>("FinirPartie", new Dictionary<string, object> { ["resume"] = ProgressionJson.Ecrire(r) });

        public static Task<ReponseProfil> ChangerQuete(int index) =>
            Mettre<ReponseProfil>("ChangerQuete", new Dictionary<string, object> { ["index"] = index });

        public static Task<ReponseProfil> DebloquerEspece(string espece) =>
            Mettre<ReponseProfil>("DebloquerEspece", new Dictionary<string, object> { ["espece"] = espece });

        public static Task<ReponseProfil> AcheterSkin(string skin) =>
            Mettre<ReponseProfil>("AcheterSkin", new Dictionary<string, object> { ["skin"] = skin });

        /// <summary>Les parties jouées hors ligne (PROGRESSION.md, section 13) : la réponse porte le profil à jour.</summary>
        public static Task<ReponseProfil> RecupererHorsLigne(List<PartieHorsLigne> parties) =>
            Mettre<ReponseProfil>("RecupererHorsLigne",
                new Dictionary<string, object> { ["parties"] = ProgressionJson.Ecrire(parties) });

        public static Task<ReponseProfil> OutilsDev(string action, int valeur) =>
            Mettre<ReponseProfil>("OutilsDev", new Dictionary<string, object> { ["action"] = action, ["valeur"] = valeur });

        private static Task<T> Mettre<T>(string fonction, Dictionary<string, object> args) where T : class
        {
            args ??= new Dictionary<string, object>();
            return file.Ajouter(FileAppels.Cle(fonction, args), () => Appeler<T>(fonction, args));
        }

        private static async Task<T> Appeler<T>(string fonction, Dictionary<string, object> args) where T : class
        {
            try
            {
                string texte = await Transport(fonction, args);
                return texte == null ? null : ProgressionJson.Lire<T>(texte);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Progression] {fonction} : {e.GetType().Name} : {e.Message}");
                return null;
            }
        }

        private static async Task<string> AppelerLeModule(string fonction, Dictionary<string, object> args)
        {
            if (!await ServicesFroggy.Connecter()) return null;
            return await CloudCodeService.Instance.CallModuleEndpointAsync<string>(Module, fonction, args);
        }
    }
}
