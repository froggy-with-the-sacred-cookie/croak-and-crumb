using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;

namespace Froggy.Progression.Module
{
    /// <summary>
    /// Les chiffres de la progression, lus dans Remote Config à chaque appel (un changement compte tout de suite). Une
    /// clé absente ou mal écrite prend la valeur du .rc du dépôt, embarqué dans le module ; si Remote Config ne répond
    /// pas, tout le .rc sert.
    /// </summary>
    public static class ValeursRemoteConfig
    {
        private static readonly Lazy<ValeursProgression> Depot = new Lazy<ValeursProgression>(() =>
        {
            using var flux = typeof(ValeursRemoteConfig).Assembly.GetManifestResourceStream("Progression.rc")
                             ?? throw new InvalidOperationException("Progression.rc absent du module");
            using var lecteur = new StreamReader(flux);
            return ValeursProgression.DepuisRc(lecteur.ReadToEnd());
        });

        /// <summary>Les valeurs du dépôt (le .rc embarqué).</summary>
        public static ValeursProgression Repli => Depot.Value;

        public static async Task<ValeursProgression> Lire(IExecutionContext ctx, IGameApiClient api, ILogger journal)
        {
            try
            {
                var r = await api.RemoteConfigSettings.AssignSettingsGetAsync(ctx, ctx.AccessToken, ctx.ProjectId,
                    ctx.EnvironmentId, null, null, null).ConfigureAwait(false);
                var reglages = r.Data?.Configs?.Settings;
                var entrees = new JObject();
                if (reglages != null)
                    foreach (var kv in reglages)
                        entrees[kv.Key] = kv.Value == null ? JValue.CreateNull() : JToken.FromObject(kv.Value);
                return ValeursProgression.Lire(entrees, Repli);
            }
            catch (ApiException e)
            {
                journal?.LogWarning("Remote Config ne répond pas, valeurs du dépôt : {Erreur}", e.Message);
                return Repli;
            }
        }
    }
}
