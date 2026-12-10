using System;
using System.Collections.Generic;
using Froggy.Especes;
using Froggy.Regles;

namespace Froggy.Progression
{
    /// <summary>
    /// Le résumé qu'une machine envoie pour son joueur à la fin d'une partie (PROGRESSION.md, section 8). Du C# pur côté
    /// jeu : il connaît les énums du jeu, pas le module.
    /// Place : 1 + le nombre de joueurs qui ont strictement plus de points (ex aequo : la meilleure place) ; en 2v2 et en
    /// 1v1, 1 pour une victoire, sinon 2. Score : les points du joueur local.
    /// </summary>
    public static class ConstructeurResume
    {
        public static ResumePartie Construire(string numero, ModeDeJeu mode, IReadOnlyList<(int joueur, int points)> scores,
            int local, bool victoire, int bots, Espece espece, int sacres)
        {
            int joueurs = scores?.Count ?? 0;
            int points = 0;
            bool trouve = false;
            if (scores != null)
                foreach (var s in scores)
                    if (s.joueur == local)
                    {
                        points = s.points;
                        trouve = true;
                    }

            int place;
            if (mode == ModeDeJeu.DeuxContreDeux || mode == ModeDeJeu.UnContreUn)
                place = victoire ? 1 : 2;
            else
            {
                place = 1;
                if (scores != null)
                    foreach (var s in scores)
                        if (s.joueur != local && (!trouve || s.points > points))
                            place++;
            }

            return new ResumePartie
            {
                Numero = numero,
                Mode = mode.ToString(),
                Espece = espece.ToString(),
                Joueurs = joueurs,
                Bots = Math.Max(0, Math.Min(bots, joueurs - 1)),
                Place = Math.Max(1, Math.Min(place, Math.Max(joueurs, 1))),
                Score = Math.Max(0, points),
                Sacres = Math.Max(0, sacres),
                Victoire = victoire,
            };
        }
    }
}
