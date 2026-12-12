using System.Collections.Generic;
using System.Globalization;
using Froggy.Regles;
using UnityEngine;

namespace Froggy.Interface
{
    /// <summary>Un joueur tel que le HUD le montre.</summary>
    public struct JoueurHud
    {
        public int Joueur;
        public int Cookies;
        public Color Couleur;
        /// <summary>Son équipe en 2v2 (1 : Nénuphar, 2 : Lotus) ; ReglesEquipes.Aucune sinon.</summary>
        public int Equipe;
        /// <summary>Sa grenouille et son skin (null : d'origine), pour sa carte à l'écran de fin.</summary>
        public Especes.Espece Espece;
        public string Skin;
    }

    /// <summary>
    /// Ce que le HUD lit de la partie à un instant (P6-02) : une photo, sans scène ni réseau. HudPartie la remplit à
    /// chaque image depuis les composants de la scène ; un test la remplit à la main. Une partie absente (pas d'objets,
    /// pas de torgnole dans cette scène) a son drapeau « …Connu » à faux : le HUD n'en montre rien.
    /// </summary>
    public class EtatHud
    {
        /// <summary>Le joueur de cette machine, ou ReglesPartie.Personne si on ne le connaît pas.</summary>
        public int Local = ReglesPartie.Personne;

        // déroulement (DeroulementPartie)
        public bool PartieConnue;
        public Phase Phase = Phase.Attente;
        public float Reste;
        /// <summary>La durée de la partie (hors prolongation), en s ; 0 si on ne la connaît pas.</summary>
        public float Duree;
        public int Gagnant = ReglesPartie.Personne;
        public bool RejouerPermis;

        /// <summary>Les joueurs de la partie (PartieCookies), dans l'ordre de leur numéro.</summary>
        public readonly List<JoueurHud> Joueurs = new List<JoueurHud>();

        /// <summary>Les équipes de la partie (ReglesEquipes.Actuelles) : ChacunPourSoi hors 2v2.</summary>
        public ReglesEquipes Equipes = ReglesEquipes.ChacunPourSoi;

        /// <summary>Vrai en 2v2.</summary>
        public bool ParEquipes => Equipes != null && Equipes.ParEquipes;

        // cookie sacré (PartieCookieSacre, ou le porteur reçu de l'hôte)
        public EtatCookieSacre Sacre = EtatCookieSacre.Absent;
        public int PorteurSacre = ReglesPartie.Personne;
        /// <summary>Ce que vaut le cookie sacré à la fin (ReglesPartie.ValeurSacre) : 0, il fait gagner d'office.</summary>
        public int ValeurSacre;

        // objet du joueur local (PartieObjets)
        public bool ObjetsConnus;
        /// <summary>Le nom de l'objet tenu ; vide : pas d'objet.</summary>
        public string Objet;
        public float RechargeObjet, DureeRechargeObjet;
        public string ToucheObjet = "";

        // torgnole du joueur local (PartieTorgnoles)
        public bool TorgnoleConnue;
        public float RechargeTorgnole, DureeRechargeTorgnole;
        public string ToucheTorgnole = "";

        // dash du joueur local (PartieDash, #134), assommement compris
        public bool DashConnu, Assomme;
        public float RechargeDash, DureeRechargeDash;
        public string ToucheDash = "";

        // météo (GestionnaireMeteo) : vide quand le temps est calme
        public string Meteo;
        public bool MeteoAnnoncee;
        public float MeteoReste;
        public string MeteoEffets = "";

        /// <summary>Le nombre de cookies de ce joueur (0 s'il n'est pas de la partie).</summary>
        public int CookiesDe(int joueur)
        {
            foreach (var j in Joueurs)
                if (j.Joueur == joueur) return j.Cookies;
            return 0;
        }
    }

    /// <summary>
    /// Ce que le HUD écrit (P6-02), en C# pur : les textes et les jauges, tirés d'un EtatHud. Tout le jugement est ici
    /// (qui est en tête, comment se dit le temps, quoi dire du cookie sacré) pour être vérifié par des tests ; HudPartie
    /// ne fait que dessiner. Les formulations sont des PROPOSITIONS de l'IA, à reprendre avec l'habillage (jalon 2).
    /// </summary>
    public static class ContenuHud
    {
        /// <summary>À partir de combien de secondes restantes le minuteur dit « Dernière minute » (le gobelin arrive).</summary>
        public const float DerniereMinute = 60f;

        /// <summary>Le minuteur : le chiffre du compte à rebours, le temps de jeu, ou « Prolongation ». Vide sinon.</summary>
        public static string Minuteur(EtatHud e)
        {
            switch (e.Phase)
            {
                case Phase.Decompte: return Mathf.Max(1, Mathf.CeilToInt(e.Reste)).ToString(CultureInfo.InvariantCulture);
                case Phase.EnJeu: return DeroulementPartie.Temps(e.Reste);
                case Phase.Prolongation: return "Prolongation";
                default: return "";
            }
        }

        /// <summary>Combien de temps « Partez ! » reste à l'écran, en s.</summary>
        public const float DureePartez = .9f;

        /// <summary>
        /// Le grand texte au centre : 3, 2, 1, puis « Partez ! » au début de la partie (il double le signal sonore de
        /// l'Annonceur : jamais une information par le son seul). Vide ensuite.
        /// </summary>
        public static string Decompte(EtatHud e)
        {
            if (e.Phase == Phase.Decompte) return Minuteur(e);
            return e.Phase == Phase.EnJeu && e.Duree > 0f && e.Duree - e.Reste < DureePartez ? "Partez !" : "";
        }

        /// <summary>La ligne sous le minuteur : ce que le temps veut dire. Le texte double la couleur (accessibilité).</summary>
        public static string SousMinuteur(EtatHud e)
        {
            switch (e.Phase)
            {
                case Phase.Decompte: return "Prêts…";
                case Phase.EnJeu: return e.Reste <= DerniereMinute ? "Dernière minute" : "";
                case Phase.Prolongation: return "Le premier seul en tête gagne";
                default: return "";
            }
        }

        /// <summary>Le minuteur doit-il attirer l'œil (dernière minute, prolongation) ?</summary>
        public static bool MinuteurPresse(EtatHud e) =>
            (e.Phase == Phase.EnJeu && e.Reste <= DerniereMinute) || e.Phase == Phase.Prolongation;

        /// <summary>
        /// Qui est en tête, selon la règle de fin de partie (ReglesPartie.EnTete) : le porteur du cookie sacré, sinon le
        /// plus de cookies. Personne à égalité ou sans joueur.
        /// </summary>
        public static int EnTete(EtatHud e)
        {
            var scores = new List<(int, int)>(e.Joueurs.Count);
            foreach (var j in e.Joueurs) scores.Add((j.Joueur, j.Cookies));
            int meneur = ReglesPartie.EnTete(scores, PorteurSacreConnu(e), e.ValeurSacre, out bool egalite);
            return egalite ? ReglesPartie.Personne : meneur;
        }

        /// <summary>
        /// Le score à afficher pour un joueur : ses cookies, plus ce que vaut le cookie sacré s'il le porte et que la
        /// règle lui donne une valeur (ReglesPartie.Points). Avec la règle V1, ses cookies seulement.
        /// </summary>
        public static int Points(EtatHud e, int joueur) =>
            ReglesPartie.Points(e.CookiesDe(joueur), joueur == PorteurSacreConnu(e), e.ValeurSacre);

        private static int PorteurSacreConnu(EtatHud e) =>
            e.Sacre == EtatCookieSacre.Porte ? e.PorteurSacre : ReglesPartie.Personne;

        /// <summary>« 0 cookie », « 1 cookie », « 3 cookies ».</summary>
        public static string Cookies(int n) => n + (n > 1 ? " cookies" : " cookie");

        /// <summary>Le nom d'un joueur à l'écran : « Joueur 2 », « Joueur 1 (toi) ».</summary>
        public static string Nom(EtatHud e, int joueur) => $"Joueur {joueur}" + (joueur == e.Local ? " (toi)" : "");

        /// <summary>
        /// Ce qui suit le score d'un joueur : « cookie sacré », « en tête », ou rien. Pendant le jeu seulement.
        /// </summary>
        public static string Marque(EtatHud e, int joueur)
        {
            if (e.Phase != Phase.EnJeu && e.Phase != Phase.Prolongation) return "";
            if (joueur == PorteurSacreConnu(e)) return "cookie sacré";
            if (e.ParEquipes)
            {
                int equipe = EquipeEnTete(e);
                return equipe != ReglesEquipes.Aucune && e.Equipes.Equipe(joueur) == equipe ? "en tête" : "";
            }
            return joueur == EnTete(e) ? "en tête" : "";
        }

        // ---------------------------------------------------------------- Équipes (2v2)

        /// <summary>Le nom d'une équipe : « Nénuphar » (1), « Lotus » (2). PROPOSITION, à valider par l'équipe.</summary>
        public static string NomEquipe(int equipe) => equipe == 1 ? "Nénuphar" : equipe == 2 ? "Lotus" : "";

        /// <summary>
        /// La couleur d'une équipe : bleu pour Nénuphar, orange pour Lotus (PROPOSITION). Jamais seule : l'équipe Lotus a
        /// aussi un jeton en losange (skill accessibilite).
        /// </summary>
        public static Color CouleurEquipe(int equipe) =>
            equipe == 1 ? new Color(0.25f, 0.55f, 0.95f) : equipe == 2 ? new Color(0.95f, 0.55f, 0.20f) : Color.white;

        /// <summary>L'équipe en tête (ReglesPartie.EnTete par équipes) ; Aucune à égalité ou hors 2v2.</summary>
        public static int EquipeEnTete(EtatHud e)
        {
            if (!e.ParEquipes) return ReglesEquipes.Aucune;
            int meneur = ReglesPartie.EnTete(Scores(e), PorteurSacreConnu(e), e.ValeurSacre, e.Equipes, out bool egalite);
            return egalite || meneur == ReglesPartie.Personne ? ReglesEquipes.Aucune : e.Equipes.Equipe(meneur);
        }

        /// <summary>Les points d'une équipe (ReglesPartie.PointsEquipe).</summary>
        public static int PointsEquipe(EtatHud e, int equipe) =>
            ReglesPartie.PointsEquipe(Scores(e), PorteurSacreConnu(e), e.ValeurSacre, e.Equipes, equipe);

        /// <summary>« Nénuphar 6 – 5 Lotus » ; vide hors 2v2.</summary>
        public static string ScoreEquipes(EtatHud e) =>
            e.ParEquipes ? $"{NomEquipe(1)} {PointsEquipe(e, 1)} – {PointsEquipe(e, 2)} {NomEquipe(2)}" : "";

        /// <summary>
        /// Le joueur de cette machine a-t-il gagné ? En 2v2, l'allié du gagnant a gagné aussi
        /// (ReglesEquipes.Allies(local, gagnant)).
        /// </summary>
        public static bool Gagne(EtatHud e)
        {
            if (e.Phase != Phase.Finie || e.Gagnant == ReglesPartie.Personne || e.Local == ReglesPartie.Personne) return false;
            return (e.Equipes ?? ReglesEquipes.ChacunPourSoi).Allies(e.Local, e.Gagnant);
        }

        // les cookies de toute une équipe (sans le cookie sacré)
        private static int CookiesEquipe(EtatHud e, int equipe)
        {
            int n = 0;
            foreach (var j in e.Joueurs)
                if (e.Equipes.Equipe(j.Joueur) == equipe) n += j.Cookies;
            return n;
        }

        private static List<(int, int)> Scores(EtatHud e)
        {
            var scores = new List<(int, int)>(e.Joueurs.Count);
            foreach (var j in e.Joueurs) scores.Add((j.Joueur, j.Cookies));
            return scores;
        }

        /// <summary>
        /// La bannière du cookie sacré, ou vide quand il n'est pas là. Il gagne s'il est porté à la fin (Notion, V1) :
        /// le « temps de garde » est donc le temps de jeu qui reste. S'il vaut des cookies (proposition d'équilibrage),
        /// la bannière le dit : « (+5) ».
        /// </summary>
        public static string CookieSacre(EtatHud e)
        {
            if (e.Phase != Phase.EnJeu && e.Phase != Phase.Prolongation) return "";
            switch (e.Sacre)
            {
                case EtatCookieSacre.Gobelin:
                    return "Le gobelin s'enfuit avec le cookie sacré : attrapez-le !";
                case EtatCookieSacre.AuSol:
                    return "Le cookie sacré est tombé : ramassez-le !";
                case EtatCookieSacre.Porte:
                    string garde = e.Phase == Phase.EnJeu ? $" : encore {DeroulementPartie.Temps(e.Reste)} à le garder" : "";
                    string vaut = e.ValeurSacre > 0 ? $" (+{e.ValeurSacre})" : "";
                    return e.PorteurSacre == e.Local
                        ? "Tu portes le cookie sacré" + vaut + garde
                        : $"Joueur {e.PorteurSacre} porte le cookie sacré" + vaut + garde;
                default:
                    return "";
            }
        }

        /// <summary>L'emplacement d'objet du joueur local, ou vide si la scène n'a pas d'objets.</summary>
        public static string Objet(EtatHud e)
        {
            if (!e.ObjetsConnus) return "";
            string nom = string.IsNullOrEmpty(e.Objet) ? "aucun" : e.Objet;
            if (e.RechargeObjet > 0f) return $"Objet : {nom} · recharge {Secondes(e.RechargeObjet)}";
            if (string.IsNullOrEmpty(e.Objet)) return "Objet : aucun";
            return $"Objet : {nom}" + (e.ToucheObjet.Length > 0 ? $" · {e.ToucheObjet} pour l'utiliser" : "");
        }

        /// <summary>La torgnole du joueur local, ou vide si la scène n'en a pas.</summary>
        public static string Torgnole(EtatHud e)
        {
            if (!e.TorgnoleConnue) return "";
            string touche = e.ToucheTorgnole.Length > 0 ? $" ({e.ToucheTorgnole})" : "";
            return e.RechargeTorgnole > 0f
                ? $"Torgnole{touche} : {Secondes(e.RechargeTorgnole)}"
                : $"Torgnole{touche} : prête";
        }

        /// <summary>Le dash du joueur local (#134), ou vide si la scène n'en a pas ; « assommé » prime sur la recharge.</summary>
        public static string Dash(EtatHud e)
        {
            if (!e.DashConnu) return "";
            if (e.Assomme) return "Assommé !";
            string touche = e.ToucheDash.Length > 0 ? $" ({e.ToucheDash})" : "";
            return e.RechargeDash > 0f ? $"Dash{touche} : {Secondes(e.RechargeDash)}" : $"Dash{touche} : prêt";
        }

        /// <summary>
        /// La météo, ou vide par temps calme. Comme l'affichage provisoire de GestionnaireMeteo : l'effet s'écrit en
        /// toutes lettres, un changement de jeu ne se devine pas.
        /// </summary>
        public static string Meteo(EtatHud e)
        {
            if (string.IsNullOrEmpty(e.Meteo)) return "";
            int s = Mathf.CeilToInt(Mathf.Max(0f, e.MeteoReste));
            string texte = e.MeteoAnnoncee ? $"Dans {s} s : {e.Meteo}" : $"{e.Meteo} : encore {s} s";
            return texte + (e.MeteoEffets.Length > 0 ? " · " + e.MeteoEffets : "");
        }

        /// <summary>Où en est une recharge, de 0 (vient de partir) à 1 (prête).</summary>
        public static float Jauge(float reste, float duree) =>
            reste <= 0f || duree <= 0f ? 1f : Mathf.Clamp01(1f - reste / duree);

        /// <summary>
        /// L'écran de fin : le titre (« Tu as gagné ! », « Joueur 2 gagne », « Partie finie ») et la raison. Sans le
        /// porteur du cookie sacré (il n'arrive pas encore chez les autres joueurs en réseau), on le déduit : un gagnant
        /// qui n'a pas seul le plus de cookies ne peut avoir gagné qu'avec le cookie sacré.
        /// </summary>
        public static (string titre, string raison) Fin(EtatHud e)
        {
            if (e.Phase != Phase.Finie) return ("", "");
            if (e.Gagnant == ReglesPartie.Personne) return ("Partie finie", "");
            if (e.ParEquipes)
            {
                int equipe = e.Equipes.Equipe(e.Gagnant);
                string titreEquipe = Gagne(e) ? "Ton équipe a gagné !" : $"L'équipe {NomEquipe(equipe)} gagne";
                int cookiesEquipe = CookiesEquipe(e, equipe);
                if (!GagneParLeSacre(e)) return (titreEquipe, "avec " + Cookies(cookiesEquipe));
                return (titreEquipe, e.ValeurSacre > 0
                    ? $"avec {Cookies(cookiesEquipe)} et le cookie sacré (+{e.ValeurSacre})"
                    : "avec le cookie sacré");
            }
            string titre = e.Gagnant == e.Local ? "Tu as gagné !" : $"Joueur {e.Gagnant} gagne";

            int sesCookies = e.CookiesDe(e.Gagnant);
            if (!GagneParLeSacre(e)) return (titre, "avec " + Cookies(sesCookies));
            return (titre, e.ValeurSacre > 0
                ? $"avec {Cookies(sesCookies)} et le cookie sacré (+{e.ValeurSacre})"
                : "avec le cookie sacré");
        }

        /// <summary>
        /// Le gagnant a-t-il eu besoin du cookie sacré ? Oui s'il le portait, ou s'il n'avait pas seul le plus de cookies
        /// (chez un joueur qui n'est pas l'hôte, le porteur peut ne pas être connu : on le déduit).
        /// </summary>
        public static bool GagneParLeSacre(EtatHud e)
        {
            if (e.Phase != Phase.Finie || e.Gagnant == ReglesPartie.Personne) return false;
            if (e.PorteurSacre == e.Gagnant) return true;
            if (e.ParEquipes)
            {
                // même règle entre équipes : l'équipe du gagnant n'avait pas seule le plus de cookies
                int equipe = e.Equipes.Equipe(e.Gagnant);
                if (e.PorteurSacre != ReglesPartie.Personne && e.Equipes.Equipe(e.PorteurSacre) == equipe) return true;
                int lesSiens = CookiesEquipe(e, equipe);
                foreach (var j in e.Joueurs)
                {
                    int autre = e.Equipes.Equipe(j.Joueur);
                    if (autre != equipe && CookiesEquipe(e, autre) >= lesSiens) return true;
                }
                return false;
            }
            int sesCookies = e.CookiesDe(e.Gagnant);
            foreach (var j in e.Joueurs)
                if (j.Joueur != e.Gagnant && j.Cookies >= sesCookies) return true;
            return false;
        }

        /// <summary>
        /// « 3,2 s » : une décimale arrondie vers le haut (jamais « 0,0 s » tant que ça recharge), virgule française,
        /// quelle que soit la langue de la machine.
        /// </summary>
        public static string Secondes(float s)
        {
            float t = Mathf.Ceil(s * 10f - 1e-3f) / 10f;
            if (t <= 0f) t = 0f;   // ni négatif ni « -0,0 »
            return t.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " s";
        }

        /// <summary>« 1er », « 2e », « 3e », « 4e » : le rang d'un joueur au classement.</summary>
        public static string Rang(int rang) => rang <= 1 ? "1er" : rang + "e";

        /// <summary>
        /// Le classement de fin (maquette de Julien, P6-03) : le gagnant d'abord (il peut avoir gagné avec le cookie
        /// sacré sans avoir le plus de cookies), puis le plus de cookies, puis le plus petit numéro.
        /// </summary>
        public static List<JoueurHud> Classement(EtatHud e, List<JoueurHud> dans = null)
        {
            var liste = dans ?? new List<JoueurHud>(e.Joueurs.Count);
            liste.Clear();
            liste.AddRange(e.Joueurs);
            int gagnant = e.Gagnant;
            // en 2v2 : toute l'équipe gagnante d'abord
            int equipe = e.ParEquipes && gagnant != ReglesPartie.Personne ? e.Equipes.Equipe(gagnant) : ReglesEquipes.Aucune;
            bool Devant(JoueurHud j) => equipe != ReglesEquipes.Aucune ? e.Equipes.Equipe(j.Joueur) == equipe : j.Joueur == gagnant;
            liste.Sort((a, b) =>
            {
                if (Devant(a) != Devant(b)) return Devant(a) ? -1 : 1;
                int c = b.Cookies.CompareTo(a.Cookies);
                return c != 0 ? c : a.Joueur.CompareTo(b.Joueur);
            });
            return liste;
        }

        /// <summary>
        /// La clé d'une icône du HUD habillé (Resources/Hud/Icones) d'après un nom affiché : « Gel éclair » → « gel_eclair »,
        /// « Pluie tropicale » → « pluie_tropicale ». Minuscules, sans accents, tout ce qui n'est ni lettre ni chiffre
        /// devient un seul « _ ». Un objet ou une météo nouveaux ont ainsi leur icône en déposant « &lt;clé&gt;.png ».
        /// </summary>
        public static string CleIcone(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return "";
            var cle = new System.Text.StringBuilder(nom.Length);
            foreach (char brut in nom.Trim().ToLowerInvariant())
            {
                if (brut == 'œ') { cle.Append("oe"); continue; }
                if (brut == 'æ') { cle.Append("ae"); continue; }
                char c = SansAccent(brut);
                if (char.IsLetterOrDigit(c)) cle.Append(c);
                else if (cle.Length > 0 && cle[cle.Length - 1] != '_') cle.Append('_');
            }
            return cle.ToString().TrimEnd('_');
        }

        // à la main plutôt que par string.Normalize, que les builds IL2CPP ne garantissent pas
        private static char SansAccent(char c)
        {
            switch (c)
            {
                case 'à': case 'â': case 'ä': return 'a';
                case 'é': case 'è': case 'ê': case 'ë': return 'e';
                case 'î': case 'ï': return 'i';
                case 'ô': case 'ö': return 'o';
                case 'ù': case 'û': case 'ü': return 'u';
                case 'ç': return 'c';
                default: return c;
            }
        }
    }
}
