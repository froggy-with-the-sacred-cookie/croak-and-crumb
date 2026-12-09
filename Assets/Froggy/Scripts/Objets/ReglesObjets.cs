using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Objets
{
    /// <summary>
    /// Les règles des objets (P4-01), sans réseau ni scène : des boîtes mystère à des points, un joueur assez proche et
    /// sans objet en prend une et reçoit un objet tiré au hasard, il l'utilise, puis attend le temps de recharge. La
    /// boîte revient après un délai. Un seul emplacement d'objet par joueur.
    /// Du C# pur, comme ReglesCookies : l'hôte le fera tourner tel quel en réseau. À entrées égales (graine, positions,
    /// pas de temps, demandes d'utilisation), le résultat est le même partout : le tirage a son propre générateur, il ne
    /// dépend ni de la machine ni de UnityEngine.Random. Un client n'annonce jamais « j'ai eu tel objet ».
    /// Les objets sont des numéros (leur rang dans la liste des fiches) : ce que fait un objet n'est pas ici.
    /// 8 décembre 2026 (Florent : « un modèle par objet », « même chose pour les items ») : l'objet est tiré quand la
    /// place se garnit, et se voit (Contenu) : on sait ce qu'on va prendre. Avec « enJeu » plus petit que le nombre de
    /// places, seules enJeu places sont garnies à la fois, tirées au hasard comme les cookies (ReglesCookies).
    /// </summary>
    public class ReglesObjets
    {
        /// <summary>Pas d'objet dans l'emplacement (ou une place garnie sans objet à donner).</summary>
        public const int Aucun = -1;

        /// <summary>Etat(point) d'une place vide.</summary>
        public const int Vide = -2;

        /// <summary>Une boîte prise pendant un pas : à quel point, par quel joueur, quel objet il a reçu.</summary>
        public readonly struct Prise
        {
            public readonly int Point, Joueur, Objet;
            public Prise(int point, int joueur, int objet) { Point = point; Joueur = joueur; Objet = objet; }
        }

        private readonly Vector3[] points;
        private readonly bool[] present;
        private readonly float[] attente;
        private readonly float[] poids, recharges;
        private readonly int[] contenu;
        private readonly float totalPoids, rayon, delai, ecart;
        private readonly int enJeu;
        private readonly List<float> aVenir = new List<float>();
        private readonly List<int> libres = new List<int>(), loin = new List<int>();
        private int dernierVide = -1;
        private readonly SortedDictionary<int, int> emplacements = new SortedDictionary<int, int>();
        private readonly SortedDictionary<int, float> enRecharge = new SortedDictionary<int, float>();
        private readonly List<int> finis = new List<int>();
        private uint hasard;

        /// <param name="points">Où sont les boîtes (leur centre). Une boîte par point au départ.</param>
        /// <param name="poids">La part de chaque objet dans le tirage (0 : ne sort jamais).</param>
        /// <param name="recharges">Le temps de recharge de chaque objet après utilisation, en s (même rang que « poids »).</param>
        /// <param name="rayonRamassage">Distance à laquelle un joueur prend une boîte, en m.</param>
        /// <param name="delaiReapparition">Temps avant qu'une boîte revienne, en s. 0 : jamais.</param>
        /// <param name="graine">Graine du tirage : même graine, même suite d'objets.</param>
        /// <param name="enJeu">Places garnies à la fois, tirées au hasard. 0, ou au moins le nombre de places : toutes.</param>
        /// <param name="ecartJoueurs">Une place se garnit de préférence à plus de cette distance de chaque joueur, en m.</param>
        public ReglesObjets(IReadOnlyList<Vector3> points, IReadOnlyList<float> poids, IReadOnlyList<float> recharges,
            float rayonRamassage, float delaiReapparition, int graine, int enJeu = 0, float ecartJoueurs = 0f)
        {
            this.points = new Vector3[points.Count];
            present = new bool[points.Count];
            attente = new float[points.Count];
            contenu = new int[points.Count];
            for (int i = 0; i < points.Count; i++) { this.points[i] = points[i]; contenu[i] = Aucun; }

            this.poids = new float[poids.Count];
            this.recharges = new float[poids.Count];
            for (int i = 0; i < poids.Count; i++)
            {
                this.poids[i] = Mathf.Max(0f, poids[i]);
                this.recharges[i] = recharges != null && i < recharges.Count ? Mathf.Max(0f, recharges[i]) : 0f;
                totalPoids += this.poids[i];
            }
            rayon = Mathf.Max(0f, rayonRamassage);
            delai = Mathf.Max(0f, delaiReapparition);
            hasard = graine != 0 ? (uint)graine : 0x9E3779B9u;   // un xorshift ne sort jamais de 0
            this.enJeu = enJeu > 0 && enJeu < points.Count ? enJeu : 0;
            ecart = Mathf.Max(0f, ecartJoueurs);
            if (EnTirage) for (int k = 0; k < this.enJeu; k++) Apparaitre(null);
            else for (int i = 0; i < points.Count; i++) Garnir(i);
        }

        /// <summary>Vrai : seules quelques places sont garnies à la fois, tirées au hasard.</summary>
        public bool EnTirage => enJeu > 0;

        /// <summary>L'objet qui attend à cette place (Aucun : vide, ou rien à donner).</summary>
        public int Contenu(int point) => present[point] ? contenu[point] : Aucun;

        /// <summary>Ce qu'on voit à une place : Vide, Aucun (une boîte sans objet à donner) ou le rang de l'objet.</summary>
        public int Etat(int point) => present[point] ? contenu[point] : Vide;

        public int NombrePoints => points.Length;
        public int NombreObjets => poids.Length;
        public Vector3 Point(int i) => points[i];

        /// <summary>Y a-t-il une boîte à ce point en ce moment ?</summary>
        public bool Present(int point) => present[point];

        /// <summary>L'objet dans l'emplacement d'un joueur, ou Aucun.</summary>
        public int Objet(int joueur) => emplacements.TryGetValue(joueur, out int o) ? o : Aucun;

        /// <summary>Le temps de recharge qui reste à un joueur, en s. 0 : il peut utiliser un objet.</summary>
        public float Recharge(int joueur) => enRecharge.TryGetValue(joueur, out float t) ? t : 0f;

        /// <summary>
        /// Un pas de la partie : les recharges avancent, les boîtes attendues reviennent, puis chaque boîte présente va au
        /// joueur sans objet le plus proche à portée (à égalité, au plus petit numéro), qui reçoit un objet tiré au
        /// hasard. Les boîtes prises s'ajoutent à « prises ».
        /// </summary>
        public void Pas(float dt, IReadOnlyList<(int joueur, Vector3 position)> joueurs, List<Prise> prises)
        {
            if (enRecharge.Count > 0)
            {
                finis.Clear();
                foreach (var recharge in enRecharge) finis.Add(recharge.Key);
                foreach (int joueur in finis)
                {
                    float reste = enRecharge[joueur] - dt;
                    if (reste <= 0f) enRecharge.Remove(joueur);
                    else enRecharge[joueur] = reste;
                }
            }

            if (EnTirage)
            {
                for (int k = 0; k < aVenir.Count; k++)
                {
                    aVenir[k] -= dt;
                    if (aVenir[k] > 0f) continue;
                    aVenir.RemoveAt(k--);
                    Apparaitre(joueurs);
                }
            }
            else if (delai > 0f)
                for (int i = 0; i < points.Length; i++)
                {
                    if (present[i]) continue;
                    attente[i] -= dt;
                    if (attente[i] <= 0f) Garnir(i);
                }

            if (totalPoids <= 0f) return;   // aucun objet à donner : les boîtes restent
            float rayon2 = rayon * rayon;
            for (int i = 0; i < points.Length; i++)
            {
                if (!present[i]) continue;
                int gagnant = 0;
                float meilleure = float.MaxValue;
                bool trouve = false;
                foreach (var (joueur, position) in joueurs)
                {
                    if (Objet(joueur) != Aucun) continue;   // un seul emplacement : il laisse la boîte
                    float d2 = (position - points[i]).sqrMagnitude;
                    if (d2 > rayon2) continue;
                    if (trouve && (d2 > meilleure || (d2 == meilleure && joueur >= gagnant))) continue;
                    trouve = true;
                    gagnant = joueur;
                    meilleure = d2;
                }
                if (!trouve) continue;
                int objet = contenu[i] != Aucun ? contenu[i] : Tirer();
                present[i] = false;
                contenu[i] = Aucun;
                attente[i] = delai;
                if (EnTirage)
                {
                    dernierVide = i;
                    if (delai > 0f) aVenir.Add(delai);   // une autre place se garnira ailleurs
                }
                emplacements[gagnant] = objet;
                prises?.Add(new Prise(i, gagnant, objet));
            }
        }

        /// <summary>
        /// Le joueur utilise son objet. Renvoie l'objet utilisé (son emplacement se vide, sa recharge commence), ou Aucun
        /// s'il n'a pas d'objet ou s'il est encore en recharge.
        /// </summary>
        public int Utiliser(int joueur)
        {
            int objet = Objet(joueur);
            if (objet == Aucun || Recharge(joueur) > 0f) return Aucun;
            emplacements.Remove(joueur);
            if (recharges[objet] > 0f) enRecharge[joueur] = recharges[objet];
            return objet;
        }

        /// <summary>Vide l'emplacement et la recharge d'un joueur (réapparition, départ).</summary>
        public void Vider(int joueur)
        {
            emplacements.Remove(joueur);
            enRecharge.Remove(joueur);
        }

        /// <summary>La place se garnit : l'objet qu'elle donnera est tiré maintenant (Aucun s'il n'y a rien à donner).</summary>
        private void Garnir(int i)
        {
            present[i] = true;
            contenu[i] = totalPoids > 0f ? Tirer() : Aucun;
        }

        /// <summary>Tirage : une place vide au hasard se garnit, pas celle qu'on vient de vider s'il y a le choix, et de
        /// préférence loin de chaque joueur.</summary>
        private void Apparaitre(IReadOnlyList<(int joueur, Vector3 position)> joueurs)
        {
            libres.Clear();
            loin.Clear();
            for (int i = 0; i < points.Length; i++)
                if (!present[i] && i != dernierVide) libres.Add(i);
            if (libres.Count == 0 && dernierVide >= 0 && !present[dernierVide]) libres.Add(dernierVide);
            if (libres.Count == 0) return;
            float ecart2 = ecart * ecart;
            foreach (int i in libres)
            {
                bool assezLoin = true;
                if (joueurs != null && ecart > 0f)
                    foreach (var (_, position) in joueurs)
                        if ((position - points[i]).sqrMagnitude < ecart2) { assezLoin = false; break; }
                if (assezLoin) loin.Add(i);
            }
            var choix = loin.Count > 0 ? loin : libres;
            Garnir(choix[(int)(Suivant() >> 8) % choix.Count]);
        }

        private uint Suivant()
        {
            hasard ^= hasard << 13;
            hasard ^= hasard >> 17;
            hasard ^= hasard << 5;
            return hasard;
        }

        // tirage pondéré ; xorshift32 : la même suite sur toutes les machines
        private int Tirer()
        {
            Suivant();
            float cible = (hasard >> 8) / 16777216f * totalPoids;   // 24 bits : exact en float, dans [0, total[
            int dernier = Aucun;
            for (int i = 0; i < poids.Length; i++)
            {
                if (poids[i] <= 0f) continue;
                dernier = i;
                if (cible < poids[i]) return i;
                cible -= poids[i];
            }
            return dernier;   // arrondi : le dernier objet qui peut sortir
        }
    }
}
