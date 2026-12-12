using System.Collections.Generic;
using Froggy.Bots;
using Froggy.Deplacement;
using Froggy.Meteo;
using Froggy.Objets;
using Froggy.Regles;
using UnityEngine;

namespace Froggy.Equilibrage
{
    /// <summary>Ce qu'une partie simulée a donné : le résultat et ce qui s'y est passé.</summary>
    public class CompteRendu
    {
        public int joueurs;
        public int gagnant = ReglesPartie.Personne;
        /// <summary>« sacré » : gagnée en portant le cookie sacré ; « cookies » : au nombre ; « prolongation ».</summary>
        public string raison = "";
        public int[] scores;
        /// <summary>Qui aurait gagné en ne comptant que les cookies (Personne : égalité).</summary>
        public int gagnantAuxCookies = ReglesPartie.Personne;
        public float prolongation;
        public float duree;

        /// <summary>Combien de fois la tête (règle de fin appliquée) a changé de main, égalités non comptées.</summary>
        public int changementsDeTete;
        /// <summary>À quelle seconde de jeu le gagnant a pris la tête pour de bon.</summary>
        public float decideA;
        /// <summary>Qui menait, seul, à ces secondes de jeu (Personne : égalité).</summary>
        public int meneurA60 = ReglesPartie.Personne, meneurA120 = ReglesPartie.Personne;

        public int rencontres, torgnoles, torgnolesTouchees, cookiesLaches;
        public int reprisParFrappeur, reprisParVictime, reprisParAutre;
        public int dashs, bousculades, doubleAssommes;
        public int cookiesRamasses;
        public readonly int[] objetsPris = new int[3], objetsUtilises = new int[3];
        public int gelsTouches, croassementsTouches;
        /// <summary>Secondes entre l'arrivée du gobelin et sa capture (-1 : jamais attrapé).</summary>
        public float sacreAttrapeApres = -1f;
        public int sacreChangements;
        public int porteurFinal = ReglesPartie.Personne;
        /// <summary>Par joueur : la part du temps passé à ne rien porter.</summary>
        public float[] partSansCookie;
        /// <summary>Par joueur : la distance parcourue, en m.</summary>
        public float[] distance;
        /// <summary>Le plus petit écart vu entre deux Froggy, en m (les corps ne se superposent pas : environ 0,8).</summary>
        public float plusPetitEcart = float.MaxValue;

        /// <summary>Partie en équipes (2v2) : le meneur à 1:00 et 2:00 est alors une équipe.</summary>
        public bool enEquipes;
        /// <summary>En 2v2 : l'équipe de chaque joueur (index : joueur − 1) ; null hors équipes.</summary>
        public int[] equipeDe;
        /// <summary>En 2v2 : l'équipe du gagnant (ReglesEquipes.Aucune hors équipes ou sans gagnant).</summary>
        public int equipeGagnante = ReglesEquipes.Aucune;
        /// <summary>Garde : coups (torgnole, gel, onde, dash) qui auraient touché un allié. Doit rester à 0.</summary>
        public int coupsEntreAllies;

        /// <summary>Poursuites (un bot vise une rivale à plus de 3 m) et celles qui finissent par une torgnole qui la
        /// touche ; durée totale de ces dernières, en s (11 décembre 2026 : « on ne rattrape jamais »).</summary>
        public int poursuites, poursuitesAbouties;
        public float dureePoursuitesAbouties;
        /// <summary>Secondes passées (tous joueurs) à élan plein, et en aspiration.</summary>
        public float secondesElanPlein, secondesAspiration;
    }

    /// <summary>
    /// Une partie entière, jouée par des bots, sans scène ni réseau ni affichage, au pas de 50 ms. Elle assemble les vraies
    /// règles du jeu (ReglesPartie, ReglesCookies, ReglesTorgnole, ReglesDash, ReglesObjets, ReglesGelEclair,
    /// ReglesSuperCroassement, ReglesCamouflage, ReglesMeteo, ReglesCookieSacre) et le vrai cerveau des bots
    /// (ReglesBot.Decider), comme CerveauBot le fait dans la scène. Ce qui est simplifié (et donc à vérifier en jeu) :
    /// les Froggy se déplacent à plat sur une grille, sans saut ni collision entre elles ; les reculs sont des glissades
    /// qui s'amortissent ; le gobelin fuit comme FuiteGobelin, mais avec un bruit maison à la place de PerlinNoise.
    /// </summary>
    public class SimulationPartie
    {
        public const float Pas = 0.05f;
        private const int Gel = 0, Croassement = 1, Camouflage = 2;

        private class Agent
        {
            public int j;
            public Vector3 pos;
            public float cap;   // en degrés, 0 : vers +z
            public ReglagesBot r;
            public System.Random alea;
            public IntentionBot intention;
            public float prochaine;
            public readonly List<Vector3> chemin = new List<Vector3>();
            public int etape;
            public Vector3 butChemin;
            public float recalcul;
            public float dashReste;
            public Vector3 dashDir;
            public Vector3 recul;
            public float croasseDans = -1f;
            public readonly SituationBot situation = new SituationBot();
            // la course (11 décembre 2026) : vitesse du dernier pas, aspiration, poursuite en cours
            public Vector3 vitesse, posAvant;
            public float aspCharge, aspGrace, aspFacteur = 1f;
            public int poursuiteCible;
            public float poursuiteDebut;
            public bool poursuiteValide;
            public Vector3 elanGlace;   // la vitesse gardée sur le verglas
            public Vector3 Avant => new Vector3(Mathf.Sin(cap * Mathf.Deg2Rad), 0f, Mathf.Cos(cap * Mathf.Deg2Rad));
        }

        /// <summary>Tourne un vecteur à plat de « degres » autour de la verticale (sens de Quaternion.Euler(0, degres, 0)).</summary>
        public static Vector3 Tourner(Vector3 v, float degres)
        {
            float r = degres * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
        }

        private class Projectile { public int auteur; public Vector3 pos, dir; public float parcouru; }

        private readonly CarteSimulee carte;
        private readonly VarianteEquilibrage v;
        private readonly ReglesEquipes equipes;
        private readonly int nombre;   // joueurs dans la partie (4 en 2v2)
        private readonly List<Agent> agents = new List<Agent>();
        private readonly List<Projectile> projectiles = new List<Projectile>();

        private readonly ReglesPartie partie;
        private readonly ReglesCookies cookies;
        private readonly ReglesTorgnole torgnole;
        private readonly ReglesDash dash;
        private readonly ReglesObjets objets;
        private readonly ReglesGelEclair gel = new ReglesGelEclair();
        private readonly ReglesSuperCroassement croassement;
        private readonly ReglesCamouflage camouflage = new ReglesCamouflage();
        private readonly ReglesMeteo meteo;
        private readonly ReglesCookieSacre sacre;
        private readonly ReglesElan elan;

        private readonly List<(int, Vector3)> positions = new List<(int, Vector3)>();
        private readonly List<(int, int)> scores = new List<(int, int)>();
        private readonly List<ReglesCookies.Prise> prises = new List<ReglesCookies.Prise>();
        private readonly List<ReglesObjets.Prise> boitesPrises = new List<ReglesObjets.Prise>();
        private readonly List<(ReglesCookieSacre.Changement, int)> changementsSacre = new List<(ReglesCookieSacre.Changement, int)>();
        private readonly List<(ChangementMeteo, int)> changementsMeteo = new List<(ChangementMeteo, int)>();
        private readonly List<int> tampon = new List<int>();
        private readonly Dictionary<int, (int victime, int frappeur)> laches = new Dictionary<int, (int, int)>();
        private readonly bool[,] proches;

        // le gobelin
        private Vector3 gobelin, gobelinDir = Vector3.forward;
        private float gobelinTemps, gobelinArrive = -1f;

        private float temps, facteurMeteo = 1f;
        private bool pluie, verglas;
        private int graineVerglas;
        private readonly List<Vector4> plaques = new List<Vector4>();
        private readonly int[] objetDe;   // objet → rang dans la variante (Gel, Croassement, Camouflage)
        public readonly CompteRendu bilan = new CompteRendu();
        private readonly List<int> tetes = new List<int>();   // le meneur à chaque seconde de jeu
        private float prochaineSeconde, prochainJournal;
        /// <summary>Pour déboguer : reçoit l'état des joueurs toutes les 5 s.</summary>
        public System.Action<string> Journal;

        public SimulationPartie(CarteSimulee carte, VarianteEquilibrage variante, ReglagesBot bot, ReglagesBot botFort, int graine)
        {
            this.carte = carte;
            v = variante;
            var alea = new System.Random(graine);
            // la règle du jeu elle-même : le cookie sacré gagne d'office (valeur 0) ou vaut des cookies (ReglagesPartie.valeurCookieSacre)
            nombre = v.deuxContreDeux ? 4 : v.joueurs;
            equipes = v.deuxContreDeux ? ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux) : ReglesEquipes.ChacunPourSoi;
            partie = new ReglesPartie(v.decompte, v.duree, v.sacre == RegleSacre.Bonus ? v.valeurSacre : 0, equipes);

            var points = new List<Vector3>();
            foreach (var p in carte.cookies)
                if (v.rayonCookies <= 0f || ReglesBot.Distance(p, carte.centre) <= v.rayonCookies) points.Add(carte.Recaler(p));
            cookies = new ReglesCookies(points, v.rayonRamassage, v.delaiCookie, 0, v.delaiRepriseLacheur, v.cookiesEnJeu,
                alea.Next(1, int.MaxValue), v.ecartJoueurs);

            torgnole = new ReglesTorgnole(v.torgnoleRecharge, v.torgnolePortee, v.torgnoleDemiAngle, 1.2f,
                v.torgnoleRechargeRate, v.torgnoleDistanceRate);
            dash = new ReglesDash(v.dashRecharge, v.dureeAssomme);
            croassement = new ReglesSuperCroassement(v.croassementRayon);

            var poids = new List<float>();
            var recharges = new List<float>();
            var rangs = new List<int>();
            var enTete = new List<float>();
            var dernier = new List<float>();
            void Objet(int rang, float p, float t, float d)
            {
                if (p <= 0f) return;
                poids.Add(p); recharges.Add(v.rechargeObjet); rangs.Add(rang); enTete.Add(t); dernier.Add(d);
            }
            Objet(Gel, v.poidsGel, v.gelEnTete, v.gelDernier);
            Objet(Croassement, v.poidsCroassement, v.croassementEnTete, v.croassementDernier);
            Objet(Camouflage, v.poidsCamouflage, v.camouflageEnTete, v.camouflageDernier);
            objetDe = rangs.ToArray();
            var boites = new List<Vector3>();
            if (v.objets) foreach (var b in carte.boites) boites.Add(carte.Recaler(b));
            objets = new ReglesObjets(boites, poids, recharges, 1.2f, v.delaiBoite, alea.Next(1, int.MaxValue), v.boitesEnJeu, 10f);
            // comme PartieObjets : boîtes mystère, coup de pouce selon le retard en cookies portés
            objets.BoitesMystere = v.boitesMystere;
            objets.FixerCoupDePouce(enTete, dernier);
            objets.CoupDePouce = v.coupDePouce;
            objets.Retard = RetardEnCookies;

            // comme ReglagesMeteo_Jardin : pluie, neige, orage (les règles de la pluie), verglas (la neige et ses plaques)
            meteo = new ReglesMeteo(new List<float> { 1f, 1f, 1f, 1f }, new List<float> { v.pluieDuree, v.neigeDuree, v.pluieDuree, v.neigeDuree },
                v.meteoAnnonce, v.meteoPauseMin, v.meteoPauseMax, alea.Next());
            graineVerglas = graine;
            sacre = new ReglesCookieSacre(v.sacreMoment, v.sacreRayonCapture, v.sacreRayonRamassage, v.sacreDelaiReprise);
            elan = new ReglesElan(v.elanBonus, v.elanMontee, v.elanSeuil, v.elanChute);

            for (int j = 1; j <= nombre; j++)
            {
                Vector3 depart = carte.joueurs.TryGetValue(j, out var d) ? d : carte.centre;
                depart = carte.Recaler(depart);
                Vector3 versCentre = carte.centre - depart;
                agents.Add(new Agent
                {
                    j = j, pos = depart, cap = Mathf.Atan2(versCentre.x, versCentre.z) * Mathf.Rad2Deg,
                    r = j == v.joueurFort && !ReferenceEquals(botFort, null) ? botFort : bot,   // pas « != null » : un ScriptableObject fait hors de Unity se dit nul
                    alea = new System.Random(alea.Next()),
                });
            }
            proches = new bool[nombre + 1, nombre + 1];
            bilan.joueurs = nombre;
            bilan.enEquipes = equipes.ParEquipes;
            if (equipes.ParEquipes)
            {
                bilan.equipeDe = new int[nombre];
                for (int j = 1; j <= nombre; j++) bilan.equipeDe[j - 1] = equipes.Equipe(j);
            }
            bilan.scores = new int[nombre];
            bilan.partSansCookie = new float[nombre];
            bilan.distance = new float[nombre];
            partie.Lancer();
        }

        /// <summary>Joue la partie jusqu'au bout (au plus 10 minutes de prolongation) et rend le compte rendu.</summary>
        public CompteRendu Jouer()
        {
            float limite = v.decompte + v.duree + 600f;
            while (partie.Phase != Phase.Finie && temps < limite) Avancer();
            Conclure();
            return bilan;
        }

        private bool EnJeu => partie.Phase == Phase.EnJeu || partie.Phase == Phase.Prolongation;

        private void Avancer()
        {
            float dt = Pas;
            temps += dt;
            if (!EnJeu)
            {
                Scores(out _);
                partie.Pas(dt, scores, ReglesPartie.Personne);
                return;
            }

            // météo
            if (v.meteo)
            {
                changementsMeteo.Clear();
                meteo.Pas(dt, changementsMeteo);
                bool actif = meteo.Phase == PhaseMeteo.Actif;
                facteurMeteo = !actif ? 1f : meteo.Courant % 2 == 0 ? v.pluieVitesse : v.neigeVitesse;
                bool pluieAvant = pluie;
                pluie = actif && meteo.Courant % 2 == 0;
                bool verglasAvant = verglas;
                verglas = actif && meteo.Courant == 3 && v.verglasPlaques > 0;
                if (verglas && !verglasAvant)
                    ReglesVerglas.Placer(graineVerglas++, v.verglasPlaques, v.verglasRayonMin, v.verglasRayonMax,
                        new Rect(carte.minX, carte.minZ, carte.nx * carte.pas, carte.nz * carte.pas), SolVerglas, plaques);
                if (pluie && !pluieAvant) foreach (var a in agents) camouflage.Reveler(a.j);   // la pluie dessine les camouflés
            }

            Positions();
            if (v.aspiration) Aspirer(dt);
            foreach (var a in agents)
            {
                a.posAvant = a.pos;
                if (temps >= a.prochaine)
                {
                    Lire(a);
                    a.intention = ReglesBot.Decider(a.situation, a.r, a.alea);
                    a.prochaine = temps + a.r.tempsReaction + (float)(a.alea.NextDouble() * 2.0 - 1.0) * a.r.variationReaction;
                }
                Agir(a, dt);
            }
            Ecarter();
            Course(dt);
            for (int x = 0; x < agents.Count; x++)
                for (int y = x + 1; y < agents.Count; y++)
                    bilan.plusPetitEcart = Mathf.Min(bilan.plusPetitEcart, ReglesBot.Distance(agents[x].pos, agents[y].pos));
            Chocs();
            Projectiles(dt);
            Croassements(dt);

            // règles
            Positions();
            prises.Clear();
            cookies.Pas(dt, positions, prises);
            foreach (var p in prises)
            {
                bilan.cookiesRamasses++;
                if (p.Lache >= 0 && laches.TryGetValue(p.Lache, out var qui))
                {
                    if (p.Joueur == qui.frappeur) bilan.reprisParFrappeur++;
                    else if (p.Joueur == qui.victime) bilan.reprisParVictime++;
                    else bilan.reprisParAutre++;
                    laches.Remove(p.Lache);
                }
            }
            boitesPrises.Clear();
            objets.Pas(dt, positions, boitesPrises);
            foreach (var b in boitesPrises) if (b.Objet >= 0) bilan.objetsPris[objetDe[b.Objet]]++;
            torgnole.Pas(dt);
            dash.Pas(dt);
            gel.Pas(dt, tampon);
            camouflage.Pas(dt, tampon);

            if (v.sacre != RegleSacre.Aucun)
            {
                if (sacre.Etat == EtatCookieSacre.Gobelin) Gobelin(dt);
                changementsSacre.Clear();
                var avant = sacre.Etat;
                sacre.Pas(dt, partie.Phase, partie.Reste, gobelin, positions, changementsSacre);
                if (avant == EtatCookieSacre.Absent && sacre.Etat == EtatCookieSacre.Gobelin)
                {
                    gobelin = carte.Recaler(carte.gobelin);
                    gobelinArrive = temps;
                    gobelinTemps = 0f;
                }
                foreach (var (quoi, _) in changementsSacre)
                {
                    if (quoi == ReglesCookieSacre.Changement.Attrape) bilan.sacreAttrapeApres = temps - gobelinArrive;
                    if (quoi == ReglesCookieSacre.Changement.Attrape || quoi == ReglesCookieSacre.Changement.Ramasse) bilan.sacreChangements++;
                }
            }

            Mesurer(dt);
            if (Journal != null && temps >= prochainJournal)
            {
                prochainJournal = temps + 5f;
                foreach (var a in agents)
                    Journal($"{temps - v.decompte,6:0.0} J{a.j} ({a.pos.x,6:0.0},{a.pos.z,6:0.0}) cookies {cookies.Portes(a.j)} r={a.r.tempsReaction} prochaine {a.prochaine - temps:0.00} : {a.intention.sorte} {a.intention.raison}");
            }
            int porteur = Scores(out _);
            partie.Pas(dt, scores, porteur);
        }

        /// <summary>Les cookies de chacun (ReglesPartie ajoute ce que vaut le cookie sacré) ; rend son porteur.</summary>
        private int Scores(out int porteur)
        {
            porteur = v.sacre != RegleSacre.Aucun && sacre.Etat == EtatCookieSacre.Porte ? sacre.Porteur : ReglesPartie.Personne;
            scores.Clear();
            foreach (var a in agents)
            {
                scores.Add((a.j, cookies.Portes(a.j)));
            }
            return porteur;
        }

        private void Positions()
        {
            positions.Clear();
            foreach (var a in agents) positions.Add((a.j, a.pos));
        }

        private Agent DeJoueur(int j) => agents[j - 1];

        /// <summary>Le retard en cookies portés d'un joueur (de son équipe en 2v2), comme PartieObjets.Retard (coup de pouce
        /// des boîtes).</summary>
        private float RetardEnCookies(int j)
        {
            var scores = new List<(int joueur, int cookies)>(agents.Count);
            foreach (var a in agents) scores.Add((a.j, cookies.Portes(a.j)));
            return ReglesObjets.RetardDe(j, scores, equipes);
        }

        private bool Entrave(Agent a) => gel.EstGele(a.j) || dash.Assomme(a.j);

        // la course avec élan et aspiration (au sol : le simulateur ne saute pas)
        private float Vitesse(Agent a)
        {
            float f = VitesseBase(a);
            if (v.elan) f *= elan.Facteur(a.j);
            if (v.aspiration) f *= a.aspFacteur;
            return f;
        }

        // la course sans élan ni aspiration (ce qui se compare d'une Froggy à l'autre)
        private float VitesseBase(Agent a)
        {
            float f = v.vitesse * facteurMeteo;
            if (v.ralentissementParCookie > 0f)
                f *= Mathf.Max(v.vitesseMinPorteur, Mathf.Pow(1f - v.ralentissementParCookie, cookies.Portes(a.j)));
            if (v.sacre != RegleSacre.Aucun && sacre.Etat == EtatCookieSacre.Porte && sacre.Porteur == a.j) f *= v.facteurPorteurSacre;
            if (carte.En(a.pos) == CarteSimulee.Case.Eau) f *= v.facteurEau;
            return f;
        }

        // ce que voit un bot, comme CerveauBot.Lire
        private void Lire(Agent a)
        {
            var s = a.situation;
            s.Vider();
            s.position = a.pos;
            s.avant = a.Avant;
            s.cookies = cookies.Portes(a.j);
            s.enJeu = EnJeu;
            s.porteSacre = v.sacre != RegleSacre.Aucun && sacre.Etat == EtatCookieSacre.Porte && sacre.Porteur == a.j;
            foreach (var b in agents)
            {
                if (!ReglesBot.EstRival(a.j, b.j, equipes)) continue;   // comme CerveauBot.Lire
                if (v.camouflageTrompeLesBots && camouflage.EstCamoufle(b.j) && ReglesBot.Distance(a.pos, b.pos) > 3f) continue;
                s.rivaux.Add(new RivalVu
                {
                    joueur = b.j, position = b.pos, cookies = cookies.Portes(b.j), intouchable = false,
                    porteSacre = v.sacre != RegleSacre.Aucun && sacre.Etat == EtatCookieSacre.Porte && sacre.Porteur == b.j,
                });
            }
            for (int i = 0; i < cookies.NombrePoints; i++) if (cookies.Present(i)) s.cookiesVisibles.Add(cookies.Point(i));
            for (int i = 0; i < cookies.NombreAuSol; i++) s.cookiesVisibles.Add(cookies.CookieAuSol(i).position);
            s.torgnolePrete = torgnole.Prete(a.j);
            s.dashPret = v.dash && dash.Pret(a.j) && !Entrave(a);
            s.aUnObjet = objets.Objet(a.j) != ReglesObjets.Aucun;
            s.objetPret = s.aUnObjet && objets.Recharge(a.j) <= 0f;
            for (int i = 0; i < objets.NombrePoints; i++) if (objets.Present(i)) s.boites.Add(objets.Point(i));
            if (v.sacre != RegleSacre.Aucun)
            {
                if (sacre.Etat == EtatCookieSacre.Gobelin) s.gobelin = gobelin;
                else if (sacre.Etat == EtatCookieSacre.AuSol) s.sacreAuSol = sacre.PositionAuSol;
            }
        }

        // ce que fait un bot, comme CerveauBot.Agir (le contrôleur est remplacé par une glissade à plat)
        private void Agir(Agent a, float dt)
        {
            Vector3 avant = a.pos;
            Glisser(a, dt);
            if (Entrave(a)) { a.dashReste = 0f; Compter(a, avant); return; }

            if (a.dashReste > 0f)
            {
                a.dashReste -= dt;
                Vector3 suivant = a.pos + a.dashDir * (v.dashDistance / v.dashDuree) * dt;
                if (carte.Libre(suivant)) a.pos = suivant; else a.dashReste = 0f;
                Compter(a, avant);
                return;
            }

            var i = a.intention;
            bool face = false;
            if (i.sorte != IntentionBot.Sorte.Attendre)
            {
                Vector3 but = i.sorte == IntentionBot.Sorte.Fuir ? ReglesBot.PointDeFuite(a.pos, i.but) : i.but;
                Vector3 vers = Suivre(a, but, dt);
                vers.y = 0f;
                if (vers.sqrMagnitude > 0.09f)
                {
                    float voulu = Mathf.Atan2(vers.x, vers.z) * Mathf.Rad2Deg;
                    float ecart = Mathf.DeltaAngle(a.cap, voulu);
                    a.cap += Mathf.Clamp(ecart, -a.r.vitesseRotation * dt, a.r.vitesseRotation * dt);
                    float entree = Mathf.Abs(ecart) < 60f ? 1f : 0.2f;
                    face = Mathf.Abs(ecart) < 25f;
                    float pas = Vitesse(a) * entree * dt;
                    Vector3 suivant = a.pos + a.Avant * Mathf.Min(pas, vers.magnitude + 0.05f);
                    if (SurGlace(a))
                    {
                        // sur le verglas : la vitesse rejoint lentement celle qu'on demande
                        a.elanGlace = Vector3.MoveTowards(a.elanGlace, a.Avant * (Vitesse(a) * entree), v.accelerationAuSol * v.verglasAdherence * dt);
                        suivant = a.pos + a.elanGlace * dt;
                    }
                    else a.elanGlace = a.Avant * (Vitesse(a) * entree);
                    if (carte.Libre(suivant)) a.pos = suivant;
                    else
                    {
                        // contre un obstacle : glisser le long (un axe à la fois), puis refaire le chemin
                        Vector3 sx = new Vector3(suivant.x, 0f, a.pos.z), sz = new Vector3(a.pos.x, 0f, suivant.z);
                        if (carte.Libre(sx)) a.pos = sx; else if (carte.Libre(sz)) a.pos = sz;
                        a.recalcul = 0f;
                    }
                }
            }

            if (face && i.dash && v.dash && (v.facteurEau >= 1f || carte.En(a.pos) != CarteSimulee.Case.Eau) && dash.Dasher(a.j, ReglesDash.FacteurPile(cookies.Portes(a.j), v.dashRechargeParCookie, v.dashRechargeMax)))
            {
                a.dashReste = v.dashDuree;
                a.dashDir = a.Avant;
                bilan.dashs++;
                i.dash = false;
            }
            if (i.frapper) Frapper(a, ref i);
            if (i.utiliserObjet) Utiliser(a);
            a.intention = i;
            Compter(a, avant);
        }

        private void Compter(Agent a, Vector3 avant) => bilan.distance[a.j - 1] += ReglesBot.Distance(avant, a.pos);

        private void Glisser(Agent a, float dt)
        {
            if (a.recul.sqrMagnitude < 0.01f) { a.recul = Vector3.zero; return; }
            Vector3 suivant = a.pos + a.recul * dt;
            if (carte.Libre(suivant)) a.pos = suivant; else a.recul = Vector3.zero;
            a.recul *= Mathf.Exp(-8f * (SurGlace(a) ? v.verglasAdherence : 1f) * dt);   // HYPOTHÈSE : le frottement du sol, ~v/8 mètres de glissade
        }

        private bool SurGlace(Agent a) => verglas && ReglesVerglas.Dessus(a.pos, plaques);

        // comme PlacesVerglas, sur la grille : du sol tout autour, loin des départs
        private float SolVerglas(float x, float z, float r)
        {
            var c = new Vector3(x, 0f, z);
            foreach (var d in carte.joueurs.Values) if (ReglesBot.Distance(c, d) < r + 3f) return float.NaN;
            if (carte.En(c) != CarteSimulee.Case.Sol) return float.NaN;
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI / 6f, rayon = i < 12 ? r : r + 1.5f;
                var k = carte.En(c + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * rayon);
                if (i < 12 ? k != CarteSimulee.Case.Sol : k == CarteSimulee.Case.Eau) return float.NaN;
            }
            return 0f;
        }

        /// <summary>Le prochain point vers « but » : le chemin de la grille, refait deux fois par seconde ou si le but bouge.</summary>
        private Vector3 Suivre(Agent a, Vector3 but, float dt)
        {
            a.recalcul -= dt;
            if (a.recalcul <= 0f || ReglesBot.Distance(but, a.butChemin) > 1.5f || a.etape >= a.chemin.Count)
            {
                a.recalcul = 0.5f;
                a.butChemin = but;
                a.etape = 0;
                if (!carte.Chemin(a.pos, but, 1f / Mathf.Max(0.1f, v.facteurEau), a.chemin)) { a.chemin.Clear(); a.chemin.Add(but); }
            }
            while (a.etape < a.chemin.Count - 1 && ReglesBot.Distance(a.pos, a.chemin[a.etape]) < 0.5f) a.etape++;
            return a.chemin[Mathf.Min(a.etape, a.chemin.Count - 1)] - a.pos;
        }

        private readonly List<(int, Vector3)> autres = new List<(int, Vector3)>();

        // comme CerveauBot.Frapper puis PartieTorgnoles.Frapper
        private void Frapper(Agent a, ref IntentionBot i)
        {
            Vector3 vers = i.but - a.pos;
            vers.y = 0f;
            if (vers.sqrMagnitude > 1e-4f && Vector3.Angle(a.Avant, vers) > 45f) return;
            if (!torgnole.Prete(a.j)) return;
            autres.Clear();
            foreach (var b in agents) if (b != a && !equipes.Allies(a.j, b.j)) autres.Add((b.j, b.pos));   // comme PartieTorgnoles
            if (!torgnole.Frapper(a.j, a.pos, a.Avant, autres, out int cible)) return;
            i.frapper = false;
            bilan.torgnoles++;
            if (cible == ReglesTorgnole.Personne) return;
            if (equipes.Allies(a.j, cible)) bilan.coupsEntreAllies++;
            bilan.torgnolesTouchees++;
            elan.Perdre(cible);
            if (a.poursuiteCible == cible)
            {
                if (a.poursuiteValide)
                {
                    bilan.poursuites++;
                    bilan.poursuitesAbouties++;
                    bilan.dureePoursuitesAbouties += temps - a.poursuiteDebut;
                }
                a.poursuiteCible = 0;
            }
            var c = DeJoueur(cible);
            Vector3 direction = c.pos - a.pos;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) direction = a.Avant;
            direction.Normalize();
            gel.Briser(cible);
            for (int n = 0; n < v.lacherParCoup; n++)
            {
                Vector3 chute = v.lacherVersFrappeur
                    ? c.pos - direction * v.distanceLacher + Tourner(Vector3.right, 50f * n) * 0.2f * n
                    : c.pos + Tourner(direction, 35f * n) * v.distanceLacher;
                int numero = cookies.Lacher(cible, carte.Recaler(chute));
                if (numero < 0) break;
                laches[numero] = (cible, a.j);
                bilan.cookiesLaches++;
            }
            c.recul = direction * v.reculTorgnole;
            LacherSacre(cible, direction);
        }

        private void LacherSacre(int joueur, Vector3 direction)
        {
            if (v.sacre == RegleSacre.Aucun || sacre.Etat != EtatCookieSacre.Porte || sacre.Porteur != joueur) return;
            var c = DeJoueur(joueur);
            Vector3 d = Tourner(direction, 40f);
            sacre.Lacher(joueur, carte.Recaler(c.pos + d.normalized * v.sacreDistanceLacher));
        }

        private void Utiliser(Agent a)
        {
            int objet = objets.Utiliser(a.j);
            if (objet == ReglesObjets.Aucun) return;
            int rang = objetDe[objet];
            bilan.objetsUtilises[rang]++;
            switch (rang)
            {
                case Gel:
                    projectiles.Add(new Projectile { auteur = a.j, pos = a.pos + a.Avant * 0.6f, dir = a.Avant });
                    break;
                case Croassement:
                    a.croasseDans = v.croassementElan;
                    break;
                case Camouflage:
                    camouflage.Camoufler(a.j, v.camouflageDuree, pluie);
                    break;
            }
        }

        private readonly List<(int, Vector3, bool)> cibles = new List<(int, Vector3, bool)>();

        private void Projectiles(float dt)
        {
            for (int k = projectiles.Count - 1; k >= 0; k--)
            {
                var p = projectiles[k];
                float pas = v.gelVitesse * dt;
                cibles.Clear();
                foreach (var b in agents) if (!equipes.Allies(p.auteur, b.j)) cibles.Add((b.j, b.pos, false));   // le gel traverse l'allié
                int touche = ReglesGelEclair.Toucher(p.pos, p.dir, pas, v.gelRayon, cibles, out _);
                if (touche >= 0 && equipes.Allies(p.auteur, touche)) bilan.coupsEntreAllies++;
                p.pos += p.dir * pas;
                p.parcouru += pas;
                if (touche >= 0)
                {
                    if (gel.Geler(touche, v.gelDuree))
                    {
                        bilan.gelsTouches++;
                        elan.Perdre(touche);
                        LacherSacre(touche, p.dir);
                    }
                    projectiles.RemoveAt(k);
                }
                else if (p.parcouru >= v.gelPortee || !carte.Libre(p.pos)) projectiles.RemoveAt(k);
            }
        }

        private readonly List<(int, Vector3, bool)> auSol = new List<(int, Vector3, bool)>();
        private readonly List<ReglesSuperCroassement.Pousse> pousses = new List<ReglesSuperCroassement.Pousse>();

        private void Croassements(float dt)
        {
            foreach (var a in agents)
            {
                if (a.croasseDans < 0f) continue;
                a.croasseDans -= dt;
                if (a.croasseDans > 0f) continue;
                a.croasseDans = -1f;
                if (gel.EstGele(a.j)) continue;
                auSol.Clear();
                foreach (var b in agents)
                    if (b == a || !equipes.Allies(a.j, b.j)) auSol.Add((b.j, b.pos, b.dashReste <= 0f));   // l'onde ne pousse pas l'allié
                pousses.Clear();
                croassement.Cibles(a.j, a.pos, a.Avant, auSol, pousses);
                foreach (var p in pousses)
                {
                    if (p.Joueur != a.j && equipes.Allies(a.j, p.Joueur)) bilan.coupsEntreAllies++;
                    DeJoueur(p.Joueur).recul = p.Direction * v.croassementPoussee;
                    elan.Perdre(p.Joueur);
                    camouflage.Reveler(p.Joueur);
                    bilan.croassementsTouches++;
                }
            }
        }

        /// <summary>Le rayon du corps d'une Froggy, en m : deux Froggy ne se superposent pas (capsules du jeu).</summary>
        public const float RayonCorps = 0.4f;

        // les corps se repoussent : sans ça, deux bots collés ne se tournent plus l'un vers l'autre et ne se frappent jamais
        private void Ecarter()
        {
            for (int passe = 0; passe < 3; passe++)
                for (int x = 0; x < agents.Count; x++)
                    for (int y = x + 1; y < agents.Count; y++)
                    {
                        Agent a = agents[x], b = agents[y];
                        Vector3 entre = b.pos - a.pos;
                        entre.y = 0f;
                        float d = entre.magnitude, min = 2f * RayonCorps;
                        if (d >= min) continue;
                        Vector3 sens = d > 1e-3f ? entre / d : Tourner(Vector3.forward, 90f * (x + y));
                        Vector3 tout = sens * (min - d), moitie = tout * 0.5f;
                        // chacune la moitié ; contre un mur, l'autre fait tout le chemin
                        bool aLibre = carte.Libre(a.pos - moitie), bLibre = carte.Libre(b.pos + moitie);
                        if (aLibre && bLibre) { a.pos -= moitie; b.pos += moitie; }
                        else if (bLibre && carte.Libre(b.pos + tout)) b.pos += tout;
                        else if (aLibre && carte.Libre(a.pos - tout)) a.pos -= tout;
                        else
                        {
                            // coincées toutes les deux : glisser de côté le long du mur
                            Vector3 cote = new Vector3(-sens.z, 0f, sens.x) * (min - d);
                            if (carte.Libre(b.pos + cote)) b.pos += cote;
                            else if (carte.Libre(a.pos - cote)) a.pos -= cote;
                        }
                    }
        }

        // comme PartieDash.Pas : une Froggy en dash bouscule ce qu'elle percute devant elle
        private void Chocs()
        {
            foreach (var a in agents)
            {
                if (a.dashReste <= 0f) continue;
                foreach (var b in agents)
                {
                    if (b == a || equipes.Allies(a.j, b.j)) continue;   // comme PartieDash : un dash ne bouscule pas l'allié
                    Vector3 entre = b.pos - a.pos;
                    entre.y = 0f;
                    if (entre.magnitude > v.rayonChoc) continue;
                    if (entre.sqrMagnitude > 1e-4f && Vector3.Dot(entre.normalized, a.dashDir) < 0.2f) continue;
                    var choc = ReglesDash.Choc(b.dashReste > 0f, false);
                    if (choc == ChocDash.DoubleAssomme)
                    {
                        a.dashReste = b.dashReste = 0f;
                        dash.Assommer(a.j);
                        dash.Assommer(b.j);
                        elan.Perdre(a.j);
                        elan.Perdre(b.j);
                        bilan.doubleAssommes++;
                    }
                    else if (choc == ChocDash.Bouscule)
                    {
                        a.dashReste = 0f;
                        b.recul = a.dashDir * v.reculDash;
                        elan.Perdre(b.j);
                        bilan.bousculades++;
                    }
                    break;
                }
            }
        }

        // comme FuiteGobelin.Courir, sur la grille
        private static readonly float[] Detours = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 125f, -125f, 180f };

        private void Gobelin(float dt)
        {
            gobelinTemps += dt;
            if (gobelinTemps < 1.3f) return;   // l'animation d'apparition
            Vector3 fuite = Vector3.zero;
            foreach (var a in agents)
            {
                Vector3 ecart = gobelin - a.pos;
                ecart.y = 0f;
                float d = ecart.magnitude;
                if (d < 1e-3f || d > v.gobelinPeur) continue;
                fuite += ecart / d * (1f - d / v.gobelinPeur);
            }
            bool apeure = fuite.sqrMagnitude > 1e-4f;
            float bruit = Mathf.Sin(gobelinTemps * 0.9f) * 0.6f + Mathf.Sin(gobelinTemps * 2.3f + 1.7f) * 0.4f;
            Vector3 voulue = apeure ? fuite.normalized : Tourner(gobelinDir, 70f * bruit);
            Vector3 dehors = gobelin - carte.gobelin;
            dehors.y = 0f;
            float r = dehors.magnitude / v.gobelinRayonArene;
            if (r > 0.75f) voulue += -dehors.normalized * Mathf.Lerp(0f, 2.5f, (r - 0.75f) / 0.25f);
            voulue.y = 0f;
            if (voulue.sqrMagnitude < 1e-4f) voulue = gobelinDir;
            voulue.Normalize();
            float vitesse = v.gobelinVitesse * (apeure ? 1f : 0.45f);
            float portee = Mathf.Max(1.2f, vitesse * 0.3f);
            Vector3 libre = voulue;
            foreach (float angle in Detours)
            {
                Vector3 essai = Tourner(voulue, angle);
                if (carte.Ligne(gobelin, gobelin + essai * portee)) { libre = essai; break; }
            }
            gobelinDir = Vector3.Lerp(gobelinDir, libre, 1f - Mathf.Exp(-10f * dt)).normalized;
            Vector3 suivant = gobelin + gobelinDir * vitesse * dt;
            if (carte.Libre(suivant)) gobelin = suivant;
        }

        // après les déplacements : la vitesse de chacun, son élan, ses poursuites
        private void Course(float dt)
        {
            foreach (var a in agents)
            {
                Vector3 d = a.pos - a.posAvant;
                d.y = 0f;
                a.vitesse = d / dt;
                if (Entrave(a)) elan.Perdre(a.j);
                else
                {
                    float base_ = VitesseBase(a);
                    bool eau = v.facteurEau < 1f && carte.En(a.pos) == CarteSimulee.Case.Eau;
                    elan.Pas(a.j, dt, base_ > 0f ? a.vitesse.magnitude / base_ : 0f, true, eau);
                }
                if (v.elan && elan.Plein(a.j)) bilan.secondesElanPlein += dt;
                if (v.aspiration && a.aspFacteur > 1f) bilan.secondesAspiration += dt;

                // une poursuite : le bot vise une rivale ; elle compte si elle commence à plus de 3 m
                var i = a.intention;
                int c = i.sorte == IntentionBot.Sorte.Aller && i.cible > 0 && !equipes.Allies(a.j, i.cible) ? i.cible : 0;
                if (c == a.poursuiteCible) continue;
                if (a.poursuiteCible > 0 && a.poursuiteValide) bilan.poursuites++;
                a.poursuiteCible = c;
                a.poursuiteDebut = temps;
                a.poursuiteValide = c > 0 && ReglesBot.Distance(a.pos, DeJoueur(c).pos) > 3f;
            }
        }

        // l'aspiration (pour comparer) : derrière une rivale qui court, dans sa direction, on finit par aller plus vite qu'elle
        private void Aspirer(float dt)
        {
            float cosCone = Mathf.Cos(v.aspirationDemiAngle * Mathf.Deg2Rad), cosDirection = Mathf.Cos(45f * Mathf.Deg2Rad);
            foreach (var a in agents)
            {
                Agent suivie = null;
                float meilleure = float.MaxValue;
                if (!Entrave(a) && a.vitesse.magnitude > 2f)
                    foreach (var b in agents)
                    {
                        if (b == a || equipes.Allies(a.j, b.j) || b.vitesse.magnitude < 2f) continue;
                        Vector3 d = b.pos - a.pos;
                        d.y = 0f;
                        float dist = d.magnitude;
                        if (dist > v.aspirationDistance || dist < 1e-3f || dist >= meilleure) continue;
                        Vector3 sens = b.vitesse.normalized;
                        if (Vector3.Dot(d / dist, sens) < cosCone || Vector3.Dot(a.vitesse.normalized, sens) < cosDirection) continue;
                        suivie = b;
                        meilleure = dist;
                    }
                if (suivie != null)
                {
                    a.aspCharge += dt;
                    a.aspGrace = 0.3f;
                    a.aspFacteur = a.aspCharge >= v.aspirationCharge
                        ? Mathf.Clamp(VitesseBase(suivie) * (1f + v.aspirationBonus) / Mathf.Max(0.01f, VitesseBase(a)), 1f, 1.6f)
                        : 1f;
                }
                else if ((a.aspGrace -= dt) <= 0f)
                {
                    a.aspCharge = 0f;
                    a.aspFacteur = 1f;
                }
            }
        }

        private void Mesurer(float dt)
        {
            for (int x = 0; x < agents.Count; x++)
            {
                if (cookies.Portes(agents[x].j) == 0) bilan.partSansCookie[x] += dt;
                for (int y = x + 1; y < agents.Count; y++)
                {
                    bool pres = ReglesBot.Distance(agents[x].pos, agents[y].pos) < 4f;
                    if (pres && !proches[x, y]) bilan.rencontres++;
                    proches[x, y] = pres;
                }
            }
            if (temps < prochaineSeconde) return;
            prochaineSeconde = temps + 1f;
            int porteur = Scores(out _);
            int tete = ReglesPartie.EnTete(scores, porteur, partie.ValeurSacre, equipes, out bool egalite);
            tetes.Add(egalite ? ReglesPartie.Personne : Camp(tete));
            float jeu = temps - v.decompte;
            if (Mathf.Abs(jeu - 60f) < 0.5f || Mathf.Abs(jeu - 120f) < 0.5f)
            {
                // le meneur aux cookies seulement
                int meneur = ReglesPartie.Personne, meilleur = -1;
                bool eg = false;
                foreach (var a in agents)
                {
                    int n = cookies.Portes(a.j);
                    if (n > meilleur) { meilleur = n; meneur = a.j; eg = false; }
                    else if (n == meilleur) eg = true;
                }
                if (equipes.ParEquipes)
                {
                    // en 2v2 : l'équipe qui a le plus de cookies (ReglesEquipes.Former : équipes 1 et 2)
                    int e1 = 0, e2 = 0;
                    foreach (var a in agents)
                        if (equipes.Equipe(a.j) == 1) e1 += cookies.Portes(a.j); else e2 += cookies.Portes(a.j);
                    meneur = e1 > e2 ? 1 : 2;
                    eg = e1 == e2;
                }
                if (jeu < 90f) bilan.meneurA60 = eg ? ReglesPartie.Personne : meneur;
                else bilan.meneurA120 = eg ? ReglesPartie.Personne : meneur;
            }
        }

        private void Conclure()
        {
            bilan.gagnant = partie.Gagnant;
            if (equipes.ParEquipes && bilan.gagnant != ReglesPartie.Personne) bilan.equipeGagnante = equipes.Equipe(bilan.gagnant);
            bilan.prolongation = partie.Prolonge;
            bilan.duree = temps - v.decompte;
            int porteur = Scores(out _);
            bilan.porteurFinal = porteur;
            for (int k = 0; k < agents.Count; k++)
            {
                bilan.scores[k] = cookies.Portes(agents[k].j);
                bilan.partSansCookie[k] /= Mathf.Max(1f, bilan.duree);
            }
            int meneur = ReglesPartie.Personne, meilleur = -1;
            bool egalite = false;
            foreach (var a in agents)
            {
                int n = cookies.Portes(a.j);
                if (n > meilleur) { meilleur = n; meneur = a.j; egalite = false; }
                else if (n == meilleur) egalite = true;
            }
            bilan.gagnantAuxCookies = egalite ? ReglesPartie.Personne : meneur;
            bilan.raison = v.sacre == RegleSacre.GagneDOffice && porteur == bilan.gagnant && porteur != ReglesPartie.Personne ? "sacré"
                : partie.Prolonge > 0f ? "prolongation" : "cookies";

            int precedent = ReglesPartie.Personne;
            int campGagnant = Camp(bilan.gagnant);
            bilan.decideA = 0f;
            for (int s = 0; s < tetes.Count; s++)
            {
                int t = tetes[s];
                if (t != ReglesPartie.Personne && precedent != ReglesPartie.Personne && t != precedent) bilan.changementsDeTete++;
                if (t != ReglesPartie.Personne) precedent = t;
                if (t != campGagnant) bilan.decideA = s + 1;
            }
        }

        /// <summary>En 2v2, la tête se suit par équipe ; sinon, par joueur.</summary>
        private int Camp(int joueur) =>
            joueur == ReglesPartie.Personne || !equipes.ParEquipes ? joueur : equipes.Equipe(joueur);
    }
}
