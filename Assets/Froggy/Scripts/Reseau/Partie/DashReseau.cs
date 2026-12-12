using FishNet.Connection;
using FishNet.Object;
using Froggy.Deplacement;
using Froggy.Regles;
using UnityEngine;

namespace Froggy.Reseau
{
    /// <summary>
    /// Le choc du dash en réseau (11 décembre 2026) : chacun lance le dash de sa propre Froggy (le geste et sa position
    /// partent avec elle, comme avant), mais <b>seul l'hôte décide du choc</b> (PartieDash, comme hors ligne).
    ///
    /// - Un joueur qui dashe l'annonce à l'hôte (numéro du salon et direction) ; l'hôte vérifie que la demande vient bien
    ///   du joueur de cette Froggy, la compte en dash (PartieDash.DashExterne) et montre le geste à tous.
    /// - Chaque choc décidé chez l'hôte (bousculade ou double assommement) part à tous, par les numéros du salon ; chacun
    ///   l'applique chez lui (PartieDash.Appliquer) : le dash de celle qui percute s'arrête, le recul ne bouge que la
    ///   Froggy de cette machine, et l'assommement fige la sienne (Modificateurs, entrave).
    /// - Chez un autre joueur, PartieDash passe en Miroir : rien ne s'y décide.
    ///
    /// PartieDash s'installe seul au lancement (DontDestroyOnLoad) : ce script le prend par PartieDash.Actuel et lui rend
    /// son mode hors ligne en s'arrêtant. Sur le préfabriqué de la partie en ligne.
    /// </summary>
    [RequireComponent(typeof(PartieCookies))]
    public class DashReseau : NetworkBehaviour
    {
        private PartieCookies cookies;
        private PartieDash dash;
        private bool coteServeur, coteClient;

        private void Awake() => cookies = GetComponent<PartieCookies>();

        public override void OnStartServer()
        {
            base.OnStartServer();
            dash = PartieDash.Actuel;
            if (dash == null) return;
            dash.Parti += AnnoncerDashLocal;
            dash.Choc += EnvoyerChoc;
            coteServeur = true;
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            if (dash != null && coteServeur)
            {
                dash.Parti -= AnnoncerDashLocal;
                dash.Choc -= EnvoyerChoc;
            }
            coteServeur = false;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (IsServerStarted) return;   // le client de l'hôte décide pour de vrai
            dash = PartieDash.Actuel;
            if (dash == null) return;
            dash.Miroir = true;
            dash.Parti += DemanderDash;
            coteClient = true;
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (dash != null && coteClient)
            {
                dash.Miroir = false;   // PartieDash survit à la partie : le solo d'après décide de nouveau
                dash.Parti -= DemanderDash;
            }
            coteClient = false;
        }

        // ---------------------------------------------------------------- Un dash part

        // chez un joueur : sa Froggy vient de dasher, l'hôte doit le savoir pour les chocs
        private void DemanderDash(DeplacementWow froggy, Vector3 direction)
        {
            int n = Numero(froggy);
            if (n > 0) RecevoirDash(n, direction);
        }

        [ServerRpc(RequireOwnership = false)]
        private void RecevoirDash(int joueur, Vector3 direction, NetworkConnection appelant = null)
        {
            // un joueur n'annonce que le dash de sa propre Froggy
            if (appelant == null || Salon.Local == null || !Salon.Local.NumeroDe(appelant.ClientId, out int numero)
                || numero != joueur || dash == null) return;
            var froggy = Trouver(joueur);
            if (froggy == null) return;
            dash.DashExterne(froggy, direction);
            MontrerDash(joueur, direction);
        }

        // chez l'hôte : sa Froggy (ou un bot) vient de dasher, les autres voient le geste
        private void AnnoncerDashLocal(DeplacementWow froggy, Vector3 direction)
        {
            int n = Numero(froggy);
            if (n > 0) MontrerDash(n, direction);
        }

        [ObserversRpc(ExcludeServer = true)]
        private void MontrerDash(int joueur, Vector3 direction)
        {
            var froggy = Trouver(joueur);
            // la sienne a déjà joué son geste et ses effets
            if (froggy != null && !froggy.enabled && dash != null) dash.MontrerDepart(froggy, direction);
        }

        // ---------------------------------------------------------------- Un choc décidé chez l'hôte

        private void EnvoyerChoc(ChocDash choc, DeplacementWow a, DeplacementWow b, Vector3 sens)
        {
            int na = Numero(a), nb = Numero(b);
            if (na > 0 && nb > 0) AppliquerChoc((byte)choc, na, nb, sens);
        }

        [ObserversRpc(ExcludeServer = true)]
        private void AppliquerChoc(byte choc, int joueurA, int joueurB, Vector3 sens)
        {
            if (dash == null) return;
            dash.Appliquer((ChocDash)choc, Trouver(joueurA), Trouver(joueurB), sens);
        }

        // ---------------------------------------------------------------- Outils

        private static int Numero(DeplacementWow froggy)
        {
            var p = froggy != null ? froggy.GetComponent<PorteurCookies>() : null;
            return p != null ? p.Joueur : 0;
        }

        private DeplacementWow Trouver(int joueur)
        {
            var p = cookies != null ? cookies.Trouver(joueur) : null;
            return p != null ? p.GetComponent<DeplacementWow>() : null;
        }
    }
}
