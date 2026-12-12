using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Froggy.Progression
{
    /// <summary>
    /// Où le profil est gardé. LireProfil rend null si le joueur n'a pas de profil, et lève une exception en cas de
    /// panne : jamais null pour une panne, sinon un profil illisible serait remplacé par un profil neuf.
    /// </summary>
    public interface IStockageProgression
    {
        Task<Profil> LireProfil();
        Task EcrireProfil(Profil p);
        Task<PartieOuverte> LirePartieOuverte();

        /// <summary>null efface la partie ouverte.</summary>
        Task EcrirePartieOuverte(PartieOuverte p);

        /// <summary>Les tickets hors ligne émis et pas encore servis (données Private) ; null s'il n'y en a pas.</summary>
        Task<List<TicketHorsLigne>> LireTickets();

        Task EcrireTickets(List<TicketHorsLigne> tickets);
    }

    /// <summary>
    /// Le service de la progression (PROGRESSION.md, section 8) : il enchaîne les règles sur le profil gardé, à l'heure
    /// du serveur. C'est lui que les points d'entrée du module Cloud Code appellent ; les tests le font tourner sur un
    /// faux stockage. Un appel construit un service (valeurs de Remote Config lues à chaque appel).
    /// </summary>
    public sealed class ServiceProgression
    {
        public const string Production = "production";

        private readonly IStockageProgression stockage;
        private readonly ValeursProgression v;
        private readonly Func<DateTime> maintenantUtc;
        private readonly string environnement;
        private readonly Random alea;

        public ServiceProgression(IStockageProgression stockage, ValeursProgression v, Func<DateTime> maintenantUtc,
            string environnement, Random alea)
        {
            this.stockage = stockage;
            this.v = v;
            this.maintenantUtc = maintenantUtc;
            this.environnement = environnement;
            this.alea = alea;
        }

        /// <summary>L'identifiant du joueur, écrit dans le certificat (le module le prend dans le contexte de l'appel).</summary>
        public string Joueur { get; set; }

        /// <summary>
        /// La clé privée qui signe le certificat du profil (secret PROGRESSION_CLE_PRIVEE du module). null : pas de
        /// certificat, le reste marche comme avant.
        /// </summary>
        public CleRsa ClePrivee { get; set; }

        /// <summary>
        /// Crée le profil s'il n'existe pas, ajoute les quêtes dues, l'écrit s'il a changé, puis le rend, avec les tickets
        /// hors ligne (la réserve complétée).
        /// </summary>
        public async Task<ReponseProfil> Profil()
        {
            var maintenant = maintenantUtc();
            var (p, avant) = await LireOuCreer().ConfigureAwait(false);
            var tickets = await LireTickets().ConfigureAwait(false);
            ReglesQuetes.Echoir(p, v, maintenant, alea);
            await EcrireSiChange(p, avant).ConfigureAwait(false);
            if (ReglesHorsLigne.Completer(tickets, v.TicketsHorsLigne, maintenant))
                await stockage.EcrireTickets(tickets).ConfigureAwait(false);
            var r = Reponse(p, maintenant, null);
            r.Tickets = tickets.Select(t => t.Id).ToArray();
            return r;
        }

        /// <summary>
        /// Ajoute l'XP des parties jouées hors ligne (PROGRESSION.md, section 13, option B) : seules celles notées avec un
        /// ticket émis et pas encore servi, plausibles, et qui tiennent dans le temps écoulé (ReglesHorsLigne). Leurs
        /// tickets sont consommés, puis la réserve est complétée ; ceux des parties refusées restent. Ni cookies, ni
        /// quêtes, ni compteurs.
        /// </summary>
        public async Task<ReponseProfil> RecupererHorsLigne(List<PartieHorsLigne> parties)
        {
            var maintenant = maintenantUtc();
            var (p, avant) = await LireOuCreer().ConfigureAwait(false);
            var tickets = await LireTickets().ConfigureAwait(false);
            ReglesQuetes.Echoir(p, v, maintenant, alea);

            var refus = new List<string>();
            var acceptees = ReglesHorsLigne.Trier(parties, tickets, maintenant, v, refus);
            int xp = ReglesHorsLigne.Appliquer(acceptees, p, v);
            var servis = new HashSet<string>(acceptees.Select(a => a.Ticket));
            bool changes = tickets.RemoveAll(t => servis.Contains(t.Id)) > 0;
            changes |= ReglesHorsLigne.Completer(tickets, v.TicketsHorsLigne, maintenant);

            // Le profil d'abord, comme FinirPartie : une panne entre les deux ne fait rien perdre au joueur.
            await EcrireSiChange(p, avant).ConfigureAwait(false);
            if (changes) await stockage.EcrireTickets(tickets).ConfigureAwait(false);

            var r = Reponse(p, maintenant, null);
            r.Tickets = tickets.Select(t => t.Id).ToArray();
            r.XpRecuperee = xp;
            r.PartiesRecuperees = acceptees.Count;
            r.PartiesRefusees = refus.Count;
            return r;
        }

        /// <summary>Ouvre une partie (données Private) et rend son numéro.</summary>
        public async Task<string> CommencerPartie()
        {
            var numero = Guid.NewGuid().ToString("N");
            await stockage.EcrirePartieOuverte(new PartieOuverte { Numero = numero, DebutUtc = maintenantUtc() })
                .ConfigureAwait(false);
            return numero;
        }

        /// <summary>
        /// Vérifie le résumé, calcule les gains, avance les quêtes, écrit le profil, efface la partie ouverte. Un résumé
        /// refusé ne rapporte rien et n'écrit pas le profil (son numéro, s'il était le bon, est consommé).
        /// </summary>
        public async Task<GainsPartie> FinirPartie(ResumePartie r)
        {
            var maintenant = maintenantUtc();
            var ouverte = await stockage.LirePartieOuverte().ConfigureAwait(false);
            var (p, _) = await LireOuCreer().ConfigureAwait(false);

            var refus = ControleResume.Refus(r, ouverte, maintenant, v);
            if (refus != null)
            {
                if (ouverte != null && r != null && r.Numero == ouverte.Numero)
                    await stockage.EcrirePartieOuverte(null).ConfigureAwait(false);
                return new GainsPartie
                {
                    Comptee = false, Refus = refus, Profil = p, NiveauAvant = p.Niveau, NiveauApres = p.Niveau,
                    XpDansNiveauAvant = p.XpDansNiveau, XpParNiveau = v.XpParNiveau,
                    Certificat = Certificat(p, maintenant),
                };
            }

            var resume = ControleResume.Normaliser(r, p);
            ReglesQuetes.Echoir(p, v, maintenant, alea);
            string jour = ReglesCalendrier.Jour(maintenant, v.HeureRemiseUtc);
            var g = ReglesGains.Calculer(resume, p, v, jour);
            ReglesGains.Appliquer(g, p, jour, v);
            g.Quetes = ReglesQuetes.Avancer(p, resume, v);
            g.CookiesQuetes = g.Quetes.Where(q => q.Finie).Sum(q => q.Recompense);
            Compter(p, resume);
            g.Profil = p;
            g.XpParNiveau = v.XpParNiveau;
            g.Certificat = Certificat(p, maintenant);

            // Le profil d'abord : si l'effacement échoue ensuite, un nouvel essai serait compté deux fois (rare) ;
            // dans l'autre ordre, une panne entre les deux ferait perdre la partie au joueur.
            await stockage.EcrireProfil(p).ConfigureAwait(false);
            await stockage.EcrirePartieOuverte(null).ConfigureAwait(false);
            return g;
        }

        /// <summary>Le changement du jour. Erreur s'il a déjà servi aujourd'hui ou si la réserve est épuisée.</summary>
        public async Task<ReponseProfil> ChangerQuete(int index)
        {
            var maintenant = maintenantUtc();
            var (p, avant) = await LireOuCreer().ConfigureAwait(false);
            ReglesQuetes.Echoir(p, v, maintenant, alea);
            string jour = ReglesCalendrier.Jour(maintenant, v.HeureRemiseUtc);
            string erreur = null;
            if (!ReglesQuetes.Changer(p, index, v, jour, alea))
                erreur = p.ChangementDuJour == jour ? "changement du jour déjà utilisé" : "aucune autre quête à tirer";
            await EcrireSiChange(p, avant).ConfigureAwait(false);
            return Reponse(p, maintenant, erreur);
        }

        /// <summary>Débloque une espèce contre des cookies. Erreur : la raison du refus (rien n'est écrit).</summary>
        public async Task<ReponseProfil> DebloquerEspece(string espece)
        {
            var maintenant = maintenantUtc();
            var (p, avant) = await LireOuCreer().ConfigureAwait(false);
            ReglesQuetes.Echoir(p, v, maintenant, alea);
            var refus = ReglesBoutique.Refus(p, espece, v);
            if (refus == null) ReglesBoutique.Debloquer(p, espece, v);
            await EcrireSiChange(p, avant).ConfigureAwait(false);
            return Reponse(p, maintenant, refus);
        }

        /// <summary>La boutique de skins : fermée en production tant que l'argent réel n'est pas branché (design, 6 bis).</summary>
        public bool BoutiqueOuverte => !string.IsNullOrEmpty(environnement) && environnement != Production;

        /// <summary>Achète un skin contre des froggycoins. Erreur : la raison du refus (rien n'est écrit).</summary>
        public async Task<ReponseProfil> AcheterSkin(string skin)
        {
            var maintenant = maintenantUtc();
            var (p, avant) = await LireOuCreer().ConfigureAwait(false);
            ReglesQuetes.Echoir(p, v, maintenant, alea);
            var refus = BoutiqueOuverte ? ReglesSkins.Refus(p, skin, v) : "la boutique n'est pas encore ouverte";
            if (refus == null) ReglesSkins.Acheter(p, skin, v);
            await EcrireSiChange(p, avant).ConfigureAwait(false);
            return Reponse(p, maintenant, refus);
        }

        // les compteurs de l'écran « Profil », sur un résumé déjà borné par ControleResume
        private static void Compter(Profil p, ResumePartie r)
        {
            p.CookiesRapportes += Math.Max(0, r.Score);
            p.Sacres += Math.Max(0, r.Sacres);
            p.PartiesParEspece ??= new Dictionary<string, int>();
            p.PartiesParEspece.TryGetValue(r.Espece ?? "Froggy", out int n);
            p.PartiesParEspece[r.Espece ?? "Froggy"] = n + 1;
        }

        /// <summary>
        /// Les outils d'essai (design, section 8) : « cookies » et « froggycoins » (+valeur), « zero » (profil neuf), « jour » (comme si
        /// un nouveau jour commençait), « semaine » (nouvelle quête de la semaine). Refusés hors de development et des
        /// environnements d'essai : en production (ou sans environnement), rien n'est lu ni écrit.
        /// </summary>
        public async Task<ReponseProfil> OutilsDev(string action, int valeur)
        {
            var maintenant = maintenantUtc();
            if (string.IsNullOrEmpty(environnement) || environnement == Production)
                return Reponse(null, maintenant, "outils d'essai refusés dans l'environnement « " + (environnement ?? "?") + " »");

            var (p, avant) = await LireOuCreer().ConfigureAwait(false);
            string jour = ReglesCalendrier.Jour(maintenant, v.HeureRemiseUtc);
            string erreur = null;
            switch (action)
            {
                case "cookies":
                    p.Cookies = (int)Math.Max(0, Math.Min(int.MaxValue, (long)p.Cookies + valeur));
                    break;
                case "froggycoins":
                    p.Froggycoins = (int)Math.Max(0, Math.Min(int.MaxValue, (long)p.Froggycoins + valeur));
                    break;
                case "zero":
                    p = new Profil();
                    avant = null;
                    break;
                case "jour":
                    p.DernierJour = ReglesCalendrier.Decaler(jour, -1);
                    if (p.ChangementDuJour == jour) p.ChangementDuJour = null;
                    if (p.PremiereVictoire == jour) p.PremiereVictoire = null;
                    break;
                case "semaine":
                    p.DerniereSemaine = null;
                    break;
                default:
                    erreur = "action inconnue : " + action;
                    break;
            }
            ReglesQuetes.Echoir(p, v, maintenant, alea);
            await EcrireSiChange(p, avant).ConfigureAwait(false);
            return Reponse(p, maintenant, erreur);
        }

        /// <summary>Le profil gardé, ou un profil neuf ; avant : son JSON tel que lu (null s'il est neuf).</summary>
        private async Task<(Profil p, string avant)> LireOuCreer()
        {
            var p = await stockage.LireProfil().ConfigureAwait(false);
            return p == null ? (new Profil(), null) : (p, ProgressionJson.Ecrire(p));
        }

        private async Task<List<TicketHorsLigne>> LireTickets() =>
            (await stockage.LireTickets().ConfigureAwait(false))?.Where(t => t?.Id != null).ToList()
            ?? new List<TicketHorsLigne>();

        /// <summary>Le certificat du profil, signé à l'heure du serveur ; null sans clé ou sans profil.</summary>
        private CertificatSigne Certificat(Profil p, DateTime maintenant) =>
            ClePrivee == null || p == null ? null
            : Certificats.Signer(Certificats.Contenu(p, v.XpParNiveau, Joueur, environnement, maintenant), ClePrivee);

        private Task EcrireSiChange(Profil p, string avant) =>
            avant != null && avant == ProgressionJson.Ecrire(p) ? Task.CompletedTask : stockage.EcrireProfil(p);

        private ReponseProfil Reponse(Profil p, DateTime maintenant, string erreur) => new ReponseProfil
        {
            Profil = p,
            XpParNiveau = v.XpParNiveau,
            PrixEspece = v.PrixEspece,
            HeureRemiseUtc = v.HeureRemiseUtc,
            QuetesJourMax = v.QuetesJourMax,
            Fiches = v.ToutesLesFiches(),
            Skins = BoutiqueOuverte ? v.Skins : null,
            MaintenantUtc = maintenant,
            Erreur = erreur,
            Certificat = Certificat(p, maintenant),
        };
    }
}
