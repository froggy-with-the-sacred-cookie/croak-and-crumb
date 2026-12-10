using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Core;

namespace Froggy.Progression.Module
{
    /// <summary>
    /// Enregistre le client des services de Unity (Cloud Save, Remote Config) pour les points d'entrée. GameApiClient.Create()
    /// est obsolète dans le paquet 0.0.29 : AddGameApiClient le remplace.
    /// </summary>
    public class ModuleConfig : ICloudCodeSetup
    {
        public void Setup(ICloudCodeConfig config)
        {
            config.AddGameApiClient();
        }
    }
}
