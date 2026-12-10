using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Froggy.Bots;
using Froggy.Especes;
using Froggy.Interface;
using Froggy.Regles;
using Froggy.Reseau;
using Froggy.Socle;
using UnityEngine;

namespace Froggy.Progression
{
    /// <summary>Ce que l'écran de fin montre des gains : rien, le calcul en cours, la réponse du serveur, ou hors ligne.</summary>
    public enum EtatGains
    {
        Aucun,
        Calcul,
        Recus,
        HorsLigne,
        /// <summary>Hors ligne, mais la partie est notée avec un ticket : son XP comptera à la reconnexion.</summary>
        HorsLigneNotee,
    }

    /// <summary>
    /// Suit une partie pour la progression (PROGRESSION.md, section 8). Il s'installe seul en jeu, comme EquipeurSons.
    /// Au début de la partie, il demande un numéro au serveur ; pendant, il compte les cookies sacrés que prend le
    /// joueur de cette machine ; à la fin, il envoie le résumé et garde la réponse pour l'écran de fin (VueHud).
    ///
    /// Scores, joueur local, gagnant et porteur du cookie sacré se lisent dans l'état photographié par HudPartie : la
    /// même source que le HUD, en solo comme en ligne (chez un joueur qui n'est pas l'hôte, il vient de l'hôte).
    /// Rien ne se décide ici : le serveur vérifie le résumé et calcule les gains.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SuiviPartie : MonoBehaviour
    {
        public static SuiviPartie Actuel { get; private set; }
        public static EtatGains Etat { get; private set; }
        /// <summary>La dernière réponse du serveur (null : hors ligne, ou pas encore de partie).</summary>
        public static GainsPartie Derniers { get; private set; }
        public static event Action Change;

        private Task<string> numero;   // la demande de numéro de la partie en cours
        private int partie;            // change à chaque partie : une réponse en retard ne touche pas la suivante
        private bool enCours, finAttendue;
        private int sacres;
        private float debut;           // l'heure (réelle) du début, pour la durée d'une partie notée hors ligne
        private int porteurAvant = ReglesPartie.Personne;
        private Phase phaseAvant = Phase.Attente;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider()
        {
            Actuel = null;
            Etat = EtatGains.Aucun;
            Derniers = null;
            Change = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var go = new GameObject("Suivi de partie");
            DontDestroyOnLoad(go);
            go.AddComponent<SuiviPartie>();
        }

        // ---------------------------------------------------------------- Règles pures (testées)

        /// <summary>Ce que montre l'écran de fin : sans numéro ou sans réponse, hors ligne ; sinon la réponse.</summary>
        public static EtatGains EtatFin(string numero, GainsPartie reponse, bool noteeHorsLigne = false) =>
            !string.IsNullOrEmpty(numero) && reponse != null ? EtatGains.Recus
            : noteeHorsLigne ? EtatGains.HorsLigneNotee : EtatGains.HorsLigne;

        /// <summary>
        /// 1 quand le cookie sacré passe au joueur local (pris au gobelin, ramassé, repris à un autre), 0 sinon. On suit le
        /// porteur plutôt que l'événement CookieSacre, émis aussi quand le porteur le lâche.
        /// </summary>
        public static int Prise(int porteurAvant, int porteur, int local) =>
            local != ReglesPartie.Personne && porteur == local && porteurAvant != local ? 1 : 0;

        /// <summary>
        /// Le mode de la partie : en solo, celui choisi à l'écran Solo ; en ligne (le salon ne choisit pas encore de mode)
        /// ou sans choix, d'après les équipes et le nombre de joueurs.
        /// </summary>
        public static ModeDeJeu ModeDeLaPartie(ModeDeJeu? choisi, bool enLigne, bool parEquipes, int joueurs)
        {
            if (!enLigne && choisi.HasValue) return choisi.Value;
            if (parEquipes) return ModeDeJeu.DeuxContreDeux;
            return joueurs <= 2 ? ModeDeJeu.UnContreUn : joueurs == 3 ? ModeDeJeu.TroisJoueurs : ModeDeJeu.QuatreJoueurs;
        }

        /// <summary>Le résumé du joueur local d'après l'état du HUD : scores cookie sacré compris, victoire en 2v2 comprise.</summary>
        public static ResumePartie Resume(EtatHud e, string numero, ModeDeJeu mode, int bots, Espece espece, int sacres)
        {
            var scores = new List<(int joueur, int points)>();
            foreach (var j in e.Joueurs) scores.Add((j.Joueur, ContenuHud.Points(e, j.Joueur)));
            return ConstructeurResume.Construire(numero, mode, scores, e.Local, ContenuHud.Gagne(e), bots, espece, sacres);
        }

        // ---------------------------------------------------------------- En jeu

        private void Awake()
        {
            if (Actuel != null && Actuel != this)
            {
                Destroy(this);
                return;
            }
            Actuel = this;
        }

        private void OnEnable() => EvenementsPartie.Emis += Reagir;

        private void OnDisable() => EvenementsPartie.Emis -= Reagir;

        private void OnDestroy()
        {
            if (Actuel == this) Actuel = null;
        }

        private void Reagir(EvenementPartie e)
        {
            if (e.Type == TypeEvenement.PartieCommencee) Commencer();
            else if (e.Type == TypeEvenement.PartieFinie && enCours) finAttendue = true;
        }

        private void Commencer()
        {
            partie++;
            enCours = true;
            finAttendue = false;
            sacres = 0;
            debut = Time.realtimeSinceStartup;
            porteurAvant = ReglesPartie.Personne;
            Poser(EtatGains.Aucun, null);
            numero = ClientProgression.CommencerPartie();
        }

        // après les Update : HudPartie a photographié la partie de cette image (la fin est émise au pas physique, avant)
        private void LateUpdate()
        {
            var hud = HudPartie.Actuel;
            EtatHud e = hud != null ? hud.Etat : null;
            if (e == null || !e.PartieConnue) return;

            if (enCours)
            {
                sacres += Prise(porteurAvant, e.PorteurSacre, e.Local);
                porteurAvant = e.PorteurSacre;
                if (finAttendue && e.Phase == Phase.Finie)
                {
                    finAttendue = false;
                    enCours = false;
                    _ = Finir(e, partie);
                }
            }
            // « Rejouer » (ou la relance du salon) : l'écran de fin s'en va, ses gains aussi
            else if (phaseAvant == Phase.Finie && e.Phase != Phase.Finie && Etat != EtatGains.Aucun)
                Poser(EtatGains.Aucun, Derniers);
            phaseAvant = e.Phase;
        }

        private async Task Finir(EtatHud e, int laPartie)
        {
            Poser(EtatGains.Calcul, null);
            if (e.Local == ReglesPartie.Personne)
            {
                Poser(EtatGains.Recus, new GainsPartie { Comptee = false, Refus = "joueur de cette machine inconnu" });
                return;
            }

            // le résumé se prend tout de suite : l'état du HUD change à chaque image
            bool enLigne = PartieReseau.Actuelle != null;
            ModeDeJeu mode = ModeDeLaPartie(Modes.Choisi, enLigne, e.ParEquipes, e.Joueurs.Count);
            int bots = enLigne ? 0 : FindObjectsByType<CerveauBot>().Length;
            ResumePartie resume = Resume(e, null, mode, bots, ChoixEspece.Locale, sacres);

            string n = numero != null ? await numero : null;
            GainsPartie gains = null;
            if (!string.IsNullOrEmpty(n))
            {
                resume.Numero = n;
                gains = await ClientProgression.FinirPartie(resume);
            }
            if (gains != null) ProfilJoueur.RecevoirGains(gains);

            // hors ligne dès le début, en solo : la partie est notée avec un ticket, son XP comptera à la reconnexion
            // (PROGRESSION.md, section 13). Une partie partie en ligne dont la fin échoue n'est pas notée : elle
            // pourrait avoir été comptée sans que la réponse arrive.
            bool notee = false;
            if (string.IsNullOrEmpty(n) && !enLigne)
            {
                int duree = Mathf.Clamp(Mathf.RoundToInt(Time.realtimeSinceStartup - debut), 0, ControleResume.AgeMaxPartieS);
                notee = ProfilJoueur.NoterHorsLigne(resume, duree);
            }
            if (laPartie != partie) return;   // une autre partie a commencé entre-temps
            Poser(EtatFin(n, gains, notee), gains);
        }

        private static void Poser(EtatGains etat, GainsPartie gains)
        {
            Etat = etat;
            Derniers = gains;
            Change?.Invoke();
        }
    }
}
