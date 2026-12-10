// Écrit par Tools/services/ClesProgression (dotnet run -- <environnement>) : ne pas modifier à la main.
namespace Froggy.Progression
{
    /// <summary>
    /// Les clés publiques qui vérifient le certificat du profil hors ligne (PROGRESSION.md, section 13), une par
    /// environnement de Unity Cloud. Elles ne servent qu'à vérifier : les clés privées, qui signent, vivent hors du
    /// dépôt et dans le Secret Manager de chaque environnement.
    /// </summary>
    public static class ClesProgression
    {
        /// <summary>La clé publique de l'environnement ; null s'il n'en a pas (aucun certificat n'y est accepté).</summary>
        public static CleRsa Pour(string environnement)
        {
            switch (environnement)
            {
                case "development": return new CleRsa { Modulus = "suLyQ/JHJQ1G7uYdpauHrnul3YGbbrahk0aV45AlxbL+8qTeWoWefKQdYnAXlurd+ZPhpVobOgycSBePPcdFd18diF00S6qejGC5lrk0YfRDPoNCzW8KhZZb4X2ZO9vdv08iRSA3a+xuwkHMDGCIdOs8B9EdjGCZJZPnCnMk3qmSHzJQofZqWmrEg0d+7C6xrVJA5ls5YpPD5U+Zm7jpHWuZarQleHO/sXes0jKODfm2GUrKO2JWyBlEJZbJURxl5uNnlKhPkECBGUDO4+WAnYwqnvR2KNfQCx6T6RX4fO9ZDeszDgqVIWgI5nvksQlRRLxhs83S2Wn6AMezXgrZOQ==", Exponent = "AQAB" };
                default: return null;
            }
        }
    }
}
