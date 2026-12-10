using System;

namespace Froggy.Progression
{
    /// <summary>
    /// Les niveaux de compte (PROGRESSION.md, section 6). Le profil garde le niveau et l'XP dans ce niveau, jamais un
    /// total : un palier changé ne joue que sur les niveaux à venir, et un niveau atteint ne se perd jamais.
    /// </summary>
    public static class ReglesNiveaux
    {
        /// <summary>L'XP pour passer de ce niveau au suivant ; au-delà de la liste, le dernier palier se répète.</summary>
        public static int Palier(int niveau, int[] xpParNiveau)
        {
            if (xpParNiveau == null || xpParNiveau.Length == 0) return int.MaxValue;
            int i = Math.Min(Math.Max(niveau, 1), xpParNiveau.Length) - 1;
            return Math.Max(1, xpParNiveau[i]);
        }

        /// <summary>Ajoute de l'XP : on monte tant que l'XP dans le niveau atteint le palier ; on ne descend jamais.</summary>
        public static (int niveau, int xpDansNiveau) Ajouter(int niveau, int xpDansNiveau, int xp, int[] xpParNiveau)
        {
            niveau = Math.Max(niveau, 1);
            long dans = (long)Math.Max(xpDansNiveau, 0) + Math.Max(xp, 0);
            for (int palier = Palier(niveau, xpParNiveau); dans >= palier; palier = Palier(niveau, xpParNiveau))
            {
                dans -= palier;
                niveau++;
            }
            return (niveau, (int)dans);
        }
    }
}
