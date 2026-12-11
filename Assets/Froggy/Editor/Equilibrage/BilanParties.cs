using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Froggy.Regles;

namespace Froggy.Equilibrage
{
    /// <summary>
    /// Les chiffres d'une série de parties simulées, pour comparer des variantes. Chaque mesure a un nom court (colonne
    /// d'un tableau) et se lit « par partie » ou « par minute » comme son nom le dit.
    /// </summary>
    public class BilanParties
    {
        public readonly string nom;
        public readonly int parties;
        /// <summary>Les mesures, dans l'ordre où elles s'affichent.</summary>
        public readonly List<(string cle, string libelle, float valeur, string format)> mesures = new List<(string, string, float, string)>();
        public readonly float[] victoiresParPlace;

        public float this[string cle]
        {
            get
            {
                foreach (var m in mesures) if (m.cle == cle) return m.valeur;
                return float.NaN;
            }
        }

        public BilanParties(string nom, IReadOnlyList<CompteRendu> c, int joueurFort = 0)
        {
            this.nom = nom;
            parties = c.Count;
            int n = c.Count > 0 ? c[0].joueurs : 0;
            victoiresParPlace = new float[n];
            if (parties == 0) return;

            float minutes = 0f, sacre = 0f, renverse = 0f, prolong = 0f, changements = 0f, decide = 0f, decideFin = 0f;
            float m60 = 0f, m60n = 0f, m120 = 0f, m120n = 0f, scoreGagnant = 0f, ecart = 0f, ramasses = 0f;
            float rencontres = 0f, torgnoles = 0f, touchees = 0f, laches = 0f, rFrappeur = 0f, rVictime = 0f, rAutre = 0f;
            float dashs = 0f, bouscul = 0f, assom = 0f, objets = 0f, gels = 0f, croass = 0f;
            float attrape = 0f, attrapeN = 0f, jamais = 0f, mains = 0f, sansCookie = 0f, distance = 0f, fort = 0f, aucunPoint = 0f;
            float equipe1 = 0f, coupsAllies = 0f;
            float poursuites = 0f, abouties = 0f, dureeAbouties = 0f, elanPlein = 0f, aspiration = 0f;
            float moyen = 0f;   // cookies d'un joueur en fin de partie (la monnaie de la progression)
            bool enEquipes = c[0].enEquipes;
            foreach (var r in c)
            {
                int vainqueur = r.enEquipes ? r.equipeGagnante : r.gagnant;   // en 2v2, le meneur est une équipe
                if (r.equipeGagnante == 1) equipe1++;
                coupsAllies += r.coupsEntreAllies;
                poursuites += r.poursuites; abouties += r.poursuitesAbouties; dureeAbouties += r.dureePoursuitesAbouties;
                elanPlein += r.secondesElanPlein / n / System.Math.Max(1f, r.duree);
                aspiration += r.secondesAspiration / n / System.Math.Max(1f, r.duree);
                float mn = r.duree / 60f;
                minutes += mn;
                if (r.gagnant >= 1 && r.gagnant <= n) victoiresParPlace[r.gagnant - 1]++;
                if (r.raison == "sacré") sacre++;
                if (r.raison == "sacré" && r.gagnant != r.gagnantAuxCookies) renverse++;
                if (r.prolongation > 0f) prolong++;
                changements += r.changementsDeTete;
                decide += r.decideA;
                if (r.decideA >= r.duree - 30f) decideFin++;
                if (r.meneurA60 != ReglesPartie.Personne) { m60n++; if (r.meneurA60 == vainqueur) m60++; }
                if (r.meneurA120 != ReglesPartie.Personne) { m120n++; if (r.meneurA120 == vainqueur) m120++; }
                int max = int.MinValue, min = int.MaxValue, total = 0;
                foreach (int s in r.scores) { max = System.Math.Max(max, s); min = System.Math.Min(min, s); total += s; }
                if (r.gagnant >= 1 && r.gagnant <= n) scoreGagnant += r.scores[r.gagnant - 1];
                ecart += max - min;
                moyen += total / (float)n;
                ramasses += r.cookiesRamasses;
                rencontres += r.rencontres;
                torgnoles += r.torgnoles;
                touchees += r.torgnolesTouchees;
                laches += r.cookiesLaches;
                rFrappeur += r.reprisParFrappeur; rVictime += r.reprisParVictime; rAutre += r.reprisParAutre;
                dashs += r.dashs; bouscul += r.bousculades; assom += r.doubleAssommes;
                foreach (int u in r.objetsUtilises) objets += u;
                gels += r.gelsTouches; croass += r.croassementsTouches;
                if (r.sacreAttrapeApres >= 0f) { attrape += r.sacreAttrapeApres; attrapeN++; } else jamais++;
                mains += r.sacreChangements;
                foreach (float p in r.partSansCookie) sansCookie += p / n;
                foreach (float d in r.distance) distance += d / n / mn;
                if (joueurFort > 0 && GagneAvec(r, joueurFort)) fort++;
                foreach (int s in r.scores) if (s == 0) aucunPoint += 1f / n;
            }
            float P = parties;
            for (int k = 0; k < n; k++) victoiresParPlace[k] /= P;
            float repris = rFrappeur + rVictime + rAutre;

            Ajouter("parties", "Parties simulées", P, "0");
            Ajouter("sacre", "Gagnées en portant le cookie sacré", sacre / P, "%");
            Ajouter("renverse", "… dont le porteur n'avait pas le plus de cookies", renverse / P, "%");
            Ajouter("prolong", "Prolongations", prolong / P, "%");
            Ajouter("tete", "Changements de tête par partie", changements / P, "0.0");
            Ajouter("decide", "Seconde où le gagnant prend la tête pour de bon", decide / P, "0");
            Ajouter("decideFin", "Parties décidées dans les 30 dernières secondes", decideFin / P, "%");
            Ajouter("m60", "Le meneur à 1:00 gagne", m60n > 0 ? m60 / m60n : float.NaN, "%");
            Ajouter("m120", "Le meneur à 2:00 gagne", m120n > 0 ? m120 / m120n : float.NaN, "%");
            Ajouter("scoreG", "Cookies du gagnant", scoreGagnant / P, "0.0");
            Ajouter("moyen", "Cookies d'un joueur en fin de partie (moyenne)", moyen / P, "0.0");
            Ajouter("ecart", "Écart premier - dernier (cookies)", ecart / P, "0.0");
            Ajouter("zero", "Joueurs finissant à 0 cookie", aucunPoint / P, "%");
            Ajouter("ramasses", "Cookies ramassés par minute (tous)", ramasses / minutes, "0.0");
            Ajouter("rencontres", "Rencontres (< 4 m) par minute (toutes paires)", rencontres / minutes, "0.0");
            Ajouter("torgnoles", "Torgnoles données par joueur et par minute", torgnoles / minutes / n, "0.00");
            Ajouter("touche", "Torgnoles qui touchent", torgnoles > 0 ? touchees / torgnoles : 0f, "%");
            Ajouter("laches", "Cookies lâchés par minute (tous)", laches / minutes, "0.0");
            Ajouter("rFrappeur", "Cookie lâché repris par le frappeur", repris > 0 ? rFrappeur / repris : float.NaN, "%");
            Ajouter("rVictime", "… par la victime", repris > 0 ? rVictime / repris : float.NaN, "%");
            Ajouter("rAutre", "… par un troisième", repris > 0 ? rAutre / repris : float.NaN, "%");
            Ajouter("dashs", "Dashs par joueur et par minute", dashs / minutes / n, "0.0");
            Ajouter("bouscul", "Bousculades par partie", bouscul / P, "0.0");
            Ajouter("objets", "Objets utilisés par joueur et par minute", objets / minutes / n, "0.00");
            Ajouter("gels", "Gels qui touchent par partie", gels / P, "0.0");
            Ajouter("croass", "Joueurs repoussés par un croassement, par partie", croass / P, "0.0");
            Ajouter("attrape", "Secondes pour attraper le gobelin", attrapeN > 0 ? attrape / attrapeN : float.NaN, "0.0");
            Ajouter("mains", "Le cookie sacré change de mains (par partie)", mains / P, "0.0");
            Ajouter("sansCookie", "Part du temps passé sans rien porter", sansCookie / P, "%");
            Ajouter("distance", "Mètres parcourus par joueur et par minute", distance / P, "0");
            Ajouter("poursuites", "Poursuites (rivale visée à plus de 3 m) par joueur et par minute", poursuites / minutes / n, "0.0");
            Ajouter("abouties", "… qui finissent par une torgnole qui la touche", poursuites > 0 ? abouties / poursuites : float.NaN, "%");
            Ajouter("dureePoursuite", "Secondes pour rattraper et toucher (poursuites abouties)", abouties > 0 ? dureeAbouties / abouties : float.NaN, "0.0");
            Ajouter("elanPlein", "Part du temps à élan plein", elanPlein / P, "%");
            Ajouter("aspiration", "Part du temps en aspiration", aspiration / P, "%");
            if (enEquipes)
            {
                Ajouter("equipe1", "Victoires de l'équipe 1 (joueurs 1 et 2)", equipe1 / P, "%");
                Ajouter("allies", "Coups entre alliés (doit rester à 0)", coupsAllies / P, "0.0");
            }
            if (joueurFort > 0) Ajouter("fort", $"Victoires du bot adroit (joueur {joueurFort})", fort / P, "%");
        }

        /// <summary>Le joueur a-t-il gagné ? En 2v2, gagner avec son équipe compte, même si le coéquipier est le
        /// représentant du camp gagnant.</summary>
        private static bool GagneAvec(CompteRendu r, int joueur)
        {
            if (!r.enEquipes || r.equipeDe == null || joueur < 1 || joueur > r.equipeDe.Length) return r.gagnant == joueur;
            return r.equipeGagnante != ReglesEquipes.Aucune && r.equipeGagnante == r.equipeDe[joueur - 1];
        }

        /// <summary>Ajoute une mesure venue d'ailleurs (la même variante jouée avec un bot adroit, par exemple).</summary>
        public void Ajouter(string cle, string libelle, float valeur, string format, bool enTete)
        {
            if (enTete) mesures.Insert(1, (cle, libelle, valeur, format)); else mesures.Add((cle, libelle, valeur, format));
        }

        private void Ajouter(string cle, string libelle, float valeur, string format) => mesures.Add((cle, libelle, valeur, format));

        public static string Format(float valeur, string format)
        {
            if (float.IsNaN(valeur)) return "–";
            var fr = CultureInfo.GetCultureInfo("fr-FR");
            return format == "%" ? (valeur * 100f).ToString("0", fr) + " %" : valeur.ToString(format, fr);
        }

        /// <summary>Un tableau Markdown : une ligne par mesure, une colonne par variante.</summary>
        public static string Tableau(IReadOnlyList<BilanParties> bilans)
        {
            var sb = new StringBuilder();
            sb.Append("| Mesure |");
            foreach (var b in bilans) sb.Append(' ').Append(b.nom).Append(" |");
            sb.Append("\n|---|");
            foreach (var _ in bilans) sb.Append("---:|");
            sb.Append('\n');
            if (bilans.Count == 0) return sb.ToString();
            var lignes = new List<(string cle, string libelle, float valeur, string format)>();
            foreach (var b in bilans)
                foreach (var m in b.mesures)
                    if (!lignes.Exists(x => x.cle == m.cle)) lignes.Add(m);
            foreach (var (cle, libelle, _, format) in lignes)
            {
                sb.Append("| ").Append(libelle).Append(" |");
                foreach (var b in bilans) sb.Append(' ').Append(Format(b[cle], format)).Append(" |");
                sb.Append('\n');
            }
            sb.Append("| Victoires par place de départ |");
            foreach (var b in bilans)
            {
                sb.Append(' ');
                for (int k = 0; k < b.victoiresParPlace.Length; k++)
                    sb.Append(k > 0 ? " / " : "").Append(Format(b.victoiresParPlace[k], "%"));
                sb.Append(" |");
            }
            sb.Append('\n');
            return sb.ToString();
        }
    }
}
