using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Froggy.Bots;

namespace Froggy.Equilibrage
{
    /// <summary>
    /// Fait jouer une série de variantes, chacune « parties » fois, sur tous les cœurs de la machine, puis une seconde
    /// fois avec un bot adroit en place 1 (pour la ligne « Victoires d'un bot adroit »). Mêmes graines pour toutes les
    /// variantes : l'écart entre deux colonnes vient de la règle, pas du hasard du tirage.
    /// </summary>
    public static class CampagneEquilibrage
    {
        /// <param name="carte">Fabrique une carte (une par fil : la recherche de chemin garde ses tampons).</param>
        /// <param name="adroit">Le bot adroit (réagit en 0,2 s, ne rate jamais) ; null : pas de ligne « adroit ».</param>
        public static List<BilanParties> Jouer(IReadOnlyList<VarianteEquilibrage> variantes, System.Func<CarteSimulee> carte,
            ReglagesBot bot, ReglagesBot adroit, int parties, System.Action<string> progression = null)
        {
            var cartes = new ThreadLocal<CarteSimulee>(carte);
            var bilans = new List<BilanParties>();
            bool avecAdroit = !ReferenceEquals(adroit, null);   // pas « != null » : hors de Unity, un ScriptableObject se dit nul

            CompteRendu[] Partie(VarianteEquilibrage v)
            {
                var rendus = new CompteRendu[parties];
                Parallel.For(0, parties, i => rendus[i] = new SimulationPartie(cartes.Value, v, bot, adroit, Graine(i)).Jouer());
                return rendus;
            }

            foreach (var v in variantes)
            {
                var b = new BilanParties(v.nom, Partie(v), v.joueurFort);
                if (avecAdroit && v.joueurFort == 0)
                {
                    var a = v.Copier(v.nom + " (adroit)");
                    a.joueurFort = 1;
                    var ba = new BilanParties(a.nom, Partie(a), 1);
                    b.Ajouter("fort", "Victoires d'un bot adroit en place 1 (le hasard : 25 % à 4, 33 % à 3, 50 % à 2 ; en 2v2, son équipe, 50 %)", ba["fort"], "%", true);
                }
                bilans.Add(b);
                progression?.Invoke(v.nom);
            }
            cartes.Dispose();
            return bilans;
        }

        public static int Graine(int partie) => 1000 + partie * 7919;

        /// <summary>Le rapport d'une série : en-tête, tableau, comment le lire.</summary>
        public static string Rapport(string serie, IReadOnlyList<BilanParties> bilans, int parties, string carte, string date)
        {
            var sb = new StringBuilder();
            sb.Append("# Équilibrage simulé : série « ").Append(serie).Append(" »\n\n");
            sb.Append(SeriesEquilibrage.Description(serie)).Append(". ").Append(parties)
              .Append(" parties par colonne, jouées par des bots (ReglesBot), sur ").Append(carte).Append(", le ").Append(date).Append(".\n\n");
            sb.Append(BilanParties.Tableau(bilans));
            sb.Append("\n**À lire avec prudence** : ce sont des bots, pas des humains, sur une arène à plat (sans saut). ")
              .Append("La simulation dit où regarder ; ce qui est amusant se juge en jouant à plusieurs.\n");
            return sb.ToString();
        }
    }
}
