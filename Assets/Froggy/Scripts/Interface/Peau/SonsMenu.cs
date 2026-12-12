using System;
using Froggy.Audio;
using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>
    /// Les sons de « La peau » : une goutte au survol, un bouton de caoutchouc au clic, un plouf quand l'interface change de
    /// couleur (Tools/sons/sons_menu.py). Ils passent par le lecteur des effets : Paramètres ▸ Effets les règle. Aucun ne dit
    /// quelque chose qui ne se voie pas aussi. Le survol ne sonne que si le joueur a bougé (souris, flèches, manette),
    /// jamais quand un écran s'ouvre sous le pointeur ou donne lui-même le focus.
    /// </summary>
    public static class SonsMenu
    {
        /// <summary>Un son vient d'être demandé (tests).</summary>
        public static event Action<IdSon> Demande;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reinitialiser() => Demande = null;

        public static void Jouer(IdSon son, float intensite = 1f)
        {
            if (!MouvementPeau.Actif || !ThemePeau.Actif) return;
            Demande?.Invoke(son);
            if (SonsPartie.Actif != null) SonsPartie.Actif.Jouer(son, Vector3.zero, intensite);   // non spatialisé : partout pareil
        }

        /// <summary>Le son d'un bouton d'après son nom : ceux qui ramènent en arrière descendent.</summary>
        public static IdSon DuBouton(string texte) =>
            texte != null && (texte.StartsWith("Retour") || texte.StartsWith("Annuler") || texte.StartsWith("Quitter")) ? IdSon.MenuRetour : IdSon.MenuClic;
    }
}
