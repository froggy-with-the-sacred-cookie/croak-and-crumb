using Froggy.Reseau;

namespace Froggy.Progression
{
    /// <summary>
    /// Les skins que ce joueur peut porter : ceux achetés (Profil.Skins), ou tous par la bascule « Skins libres »
    /// (éditeur). Hors ligne, le certificat ne les porte pas encore : la grenouille reprend son habit d'origine.
    /// </summary>
    public static class AccesSkins
    {
        public static bool Possede(string skin) => Possede(skin, ProfilJoueur.Connu, VersionProgression.SkinsLibres);

        public static bool Possede(string skin, Profil p, bool libres) =>
            skin == null || libres || (p?.Skins != null && p.Skins.Contains(skin));

        /// <summary>L'onglet « Boutique » : caché aux vrais joueurs tant que le serveur la garde fermée.</summary>
        public static bool BoutiqueVisible(string environnement, ReponseProfil r) =>
            environnement != ServicesFroggy.Production || r?.Skins != null;

        public static bool BoutiqueVisible() => BoutiqueVisible(ServicesFroggy.Environnement, ProfilJoueur.Actuel);
    }
}
