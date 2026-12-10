namespace Froggy.Especes
{
    /// <summary>
    /// Les grenouilles jouables de l'accès anticipé (Docs/Design/RETENTION.md, section 4, décidé par Florent le
    /// 9 décembre 2026). L'ordre est celui de l'écran de choix et la valeur voyage sur le réseau (un octet, dans le
    /// salon) : une espèce nouvelle s'ajoute à la fin, sans renuméroter les autres.
    /// </summary>
    public enum Espece : byte
    {
        Froggy,
        Ouaouaron,
        RainetteDuJapon,
        Dendrobate,
    }
}
