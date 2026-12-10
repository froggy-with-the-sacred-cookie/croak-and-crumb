using System;
using UnityEngine;

namespace Froggy.Especes
{
    /// <summary>
    /// L'espèce choisie par le joueur de cette machine, avant la partie (écran « Choisis ta grenouille »). Le solo la
    /// donne à la Froggy du joueur ; en ligne, la salle d'attente l'envoie à l'hôte (Salon.ChoisirEspece).
    /// Gardée le temps de la session seulement : PROVISOIRE, en attendant le profil du joueur (RETENTION.md, P5).
    /// </summary>
    public static class ChoixEspece
    {
        private static Espece locale;

        /// <summary>L'espèce a changé.</summary>
        public static event Action Change;

        public static Espece Locale
        {
            get => locale;
            set
            {
                if (!ContenuEspeces.Existe(value) || value == locale) return;
                locale = value;
                Change?.Invoke();
            }
        }

        // sans rechargement du domaine à l'entrée en Play, le choix et les abonnés d'avant resteraient
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Oublier()
        {
            locale = Espece.Froggy;
            Change = null;
        }
    }
}
