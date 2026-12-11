using System.Collections.Generic;
using Froggy.Objets;
using Froggy.Regles;
using Froggy.Socle;
using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Branche les gestes de Froggy P sur les mécaniques (P7-04 animations de jeu, P7-08 victoire et défaite), sans rien
    /// poser dans les scènes ni dans PlayerTemplate. Il s'installe seul au lancement, comme le HUD et les sons, et :
    /// - donne GestesFroggy à chaque Froggy (joueur, bots, Froggy en ligne), avec le cookie de PartieCookies pour la pile ;
    /// - écoute les événements du socle : la cible d'une torgnole et qui lâche un cookie jouent « touché », qui utilise un
    ///   objet joue le geste de sa fiche (FicheObjet.geste), la fin de partie fait jouer victoire et défaite ;
    /// - fait arriver la torgnole au contact de la main (11 décembre 2026, ReglesImpact) : « touché », l'éclair, l'éclat,
    ///   le gel et la secousse (RetourCoup, qu'il pose aussi sur chaque Froggy) partent à ce moment-là, et le cookie
    ///   lâché tombe alors de la tête (GestesFroggy.LacherDeLaTete), caché au sol jusqu'à son arrivée
    ///   (PartieCookies.RetenirAuSol) ;
    /// - écoute le gel éclair (gelé, puis libéré) et le super croassement (les repoussés jouent « repoussé ») ;
    /// - pose CartoonCoup sur chaque Froggy, et lance les traits de vitesse du frappeur à « coup donné », touché ou raté
    ///   (éléments cartoon du 11 décembre 2026 ; ceux de la cible partent au contact, par RetourCoup).
    /// La torgnole et le dash jouent leur geste eux-mêmes (PartieTorgnoles, PartieDash). En ligne, ces événements
    /// arrivent sur chaque machine (PartieReseau les relaie, cible comprise ; le gel et l'onde jouent partout) : chacun
    /// voit les gestes de tous.
    /// </summary>
    public sealed class GestesPartie : MonoBehaviour
    {
        private const float Periode = .5f;

        public static GestesPartie Actuel { get; private set; }

        /// <summary>La défaite jouée en fin de partie : comique par défaut, déçue si cochée (VersionGestes).</summary>
        public static string Defaite => VersionGestes.DefaiteDecue ? ReglesGestes.DefaiteDecue : ReglesGestes.DefaiteComique;

        private readonly List<EffetGelEclair> geles = new List<EffetGelEclair>();
        private readonly List<EffetSuperCroassement> croassements = new List<EffetSuperCroassement>();
        private float prochaineRecherche;
        private DeroulementPartie deroulement;
        private PartieCookies partieCookies;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider() => Actuel = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuel != null) return;
            var go = new GameObject("Gestes");
            DontDestroyOnLoad(go);
            go.AddComponent<GestesPartie>();
        }

        private void Awake()
        {
            if (Actuel != null && Actuel != this) { Destroy(this); return; }
            Actuel = this;
        }

        private void OnEnable() => EvenementsPartie.Emis += Reagir;

        private void OnDisable()
        {
            EvenementsPartie.Emis -= Reagir;
            foreach (var g in geles) if (g != null) { g.Gele -= QuandGele; g.Libere -= QuandLibere; }
            foreach (var c in croassements) if (c != null) c.Repousse -= QuandRepousse;
            geles.Clear();
            croassements.Clear();
        }

        private void OnDestroy()
        {
            if (Actuel == this) Actuel = null;
        }

        private void Update()
        {
            if (Time.unscaledTime < prochaineRecherche) return;
            prochaineRecherche = Time.unscaledTime + Periode;
            Rechercher();
        }

        private void Rechercher()
        {
            var cookies = FindAnyObjectByType<PartieCookies>();
            partieCookies = cookies;
            if (cookies != null && cookies.Visuel != null) GestesFroggy.ModeleDeCookie = cookies.Visuel;

            foreach (var apparence in FindObjectsByType<FroggyApparence>())
            {
                if (apparence.GetComponent<GestesFroggy>() == null) apparence.gameObject.AddComponent<GestesFroggy>();
                if (apparence.GetComponent<RetourCoup>() == null) apparence.gameObject.AddComponent<RetourCoup>();
                if (apparence.GetComponent<CartoonCoup>() == null) apparence.gameObject.AddComponent<CartoonCoup>();
            }

            geles.RemoveAll(g => g == null);
            foreach (var g in FindObjectsByType<EffetGelEclair>())
                if (!geles.Contains(g)) { geles.Add(g); g.Gele += QuandGele; g.Libere += QuandLibere; }
            croassements.RemoveAll(c => c == null);
            foreach (var c in FindObjectsByType<EffetSuperCroassement>())
                if (!croassements.Contains(c)) { croassements.Add(c); c.Repousse += QuandRepousse; }

            // « Rejouer » relance la partie sans attendre « partie commencée » : on sort des poses de fin dès le compte à rebours
            if (deroulement == null) deroulement = FindAnyObjectByType<DeroulementPartie>();
            if (deroulement != null && deroulement.Regles != null && deroulement.Regles.Phase != Phase.Finie)
                foreach (var g in FindObjectsByType<GestesFroggy>())
                    if (g.EnPoseDeFin) g.Reprendre();
        }

        /// <summary>Écoute les événements du socle (un test l'appelle directement : hors jeu, OnEnable ne tourne pas).</summary>
        public void Reagir(EvenementPartie e)
        {
            switch (e.Type)
            {
                case TypeEvenement.CoupDonne:
                    // le bras du frappeur trace ses traits de vitesse, qu'il touche ou non (rien avec la torgnole d'avant)
                    if (!ReglesImpact.Avant) Cartoon(e.Auteur)?.Elan(ReglesImpact.ContactTorgnole);
                    // le coup est parti : au contact de la main, le frappé joue « touché » (raté ou intouchable : rien)
                    if (e.Objet != null && !Intouchable(e.Objet)) Toucher(e.Auteur, e.Objet);
                    break;
                case TypeEvenement.CookieLache:
                    Lacher(e.Auteur, e.Position);
                    break;
                case TypeEvenement.ObjetUtilise:
                    var porteur = e.Auteur != null ? e.Auteur.GetComponent<PorteurObjet>() : null;
                    var fiche = porteur != null ? porteur.DernierUtilise : null;
                    if (fiche != null && !string.IsNullOrEmpty(fiche.geste)) Gestes(e.Auteur)?.Faire(fiche.geste);
                    break;
                case TypeEvenement.PartieFinie:
                    Finir(e.Auteur);
                    break;
                case TypeEvenement.PartieCommencee:
                    foreach (var g in FindObjectsByType<GestesFroggy>()) g.Reprendre();
                    break;
            }
        }

        // la torgnole touche au contact de la main ; d'ici là, rien ne bouge chez la cible (TorgnoleAvant : tout de suite)
        private static void Toucher(GameObject frappeur, GameObject cible)
        {
            bool avant = ReglesImpact.Avant;
            float contact = ReglesImpact.Contact(avant);
            Impacts.Noter(cible, contact);
            Gestes(cible)?.FaireDans(ReglesGestes.Touche, contact);
            if (avant) return;
            Vector3 sens = Sens(frappeur, cible);
            Retour(cible)?.Encaisser(contact, sens, frappeur);
            if (frappeur != null) Retour(frappeur)?.Donner(contact, sens);
        }

        // le cookie lâché tombe de la tête : au contact du coup s'il y en a un en route, sinon tout de suite (un malus)
        private void Lacher(GameObject porteur, Vector3 chute)
        {
            var gestes = Gestes(porteur);
            if (gestes == null) return;
            float attente = Impacts.AvantCoup(porteur);
            // les bras sautent quand le cookie part (le clip « Touche » a été fait pour ça) ; un coup en route le joue au contact
            if (attente <= 0f) gestes.Faire(ReglesGestes.Touche);
            if (ReglesImpact.Avant || !gestes.LacherDeLaTete(chute, attente, ReglesImpact.VolCookie)) return;
            if (partieCookies == null) partieCookies = FindAnyObjectByType<PartieCookies>();
            if (partieCookies != null) partieCookies.RetenirAuSol(chute, attente + ReglesImpact.VolCookie);
        }

        private static Vector3 Sens(GameObject frappeur, GameObject cible)
        {
            Vector3 d = frappeur != null ? cible.transform.position - frappeur.transform.position : -cible.transform.forward;
            d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? d.normalized : -cible.transform.forward;
        }

        /// <summary>La victoire pour le gagnant et ses alliés, la défaite pour les autres ; rien sans gagnant.</summary>
        public static void Finir(GameObject gagnant)
        {
            foreach (var g in FindObjectsByType<GestesFroggy>())
            {
                bool lui = gagnant != null && (g.gameObject == gagnant || PorteurCookies.Allies(g.gameObject, gagnant));
                g.PoseDeFin(ReglesGestes.GesteDeFin(gagnant != null, lui, Defaite));
            }
        }

        public void QuandGele(GameObject joueur) => Gestes(joueur)?.Geler();

        public void QuandLibere(GameObject joueur) => Gestes(joueur)?.Liberer();

        public void QuandRepousse(GameObject joueur) => Gestes(joueur)?.Faire(ReglesGestes.Repousse);

        private static bool Intouchable(GameObject joueur) =>
            joueur.TryGetComponent(out PorteurCookies p) && p.Intouchable;

        // son retour de coup, posé tout de suite comme ses gestes
        private static RetourCoup Retour(GameObject joueur)
        {
            if (joueur == null) return null;
            var r = joueur.GetComponent<RetourCoup>();
            if (r == null && joueur.GetComponent<FroggyApparence>() != null) r = joueur.AddComponent<RetourCoup>();
            return r;
        }

        // ses éléments cartoon, posés tout de suite comme ses gestes
        private static CartoonCoup Cartoon(GameObject joueur)
        {
            if (joueur == null) return null;
            var c = joueur.GetComponent<CartoonCoup>();
            if (c == null && joueur.GetComponent<FroggyApparence>() != null) c = joueur.AddComponent<CartoonCoup>();
            return c;
        }

        // ses gestes, posés tout de suite si la recherche n'est pas encore passée sur cette Froggy
        private static GestesFroggy Gestes(GameObject joueur)
        {
            if (joueur == null) return null;
            var g = joueur.GetComponent<GestesFroggy>();
            if (g == null && joueur.GetComponent<FroggyApparence>() != null) g = joueur.AddComponent<GestesFroggy>();
            return g;
        }
    }
}
