using System.Collections.Generic;
using UnityEngine;

namespace Froggy.Equilibrage
{
    /// <summary>
    /// L'arène vue par la simulation d'équilibrage : une grille à plat (où le corps d'une Froggy passe, où est l'eau) et
    /// les repères du Bâtisseur (cookies, boîtes, joueurs, gobelin, centre). Du C# pur : elle se fabrique depuis une scène
    /// (éditeur) ou depuis un fichier, et les chemins se calculent ici (A*), sans NavMesh ni physique.
    /// </summary>
    public class CarteSimulee
    {
        /// <summary>Ce qu'il y a sur une case.</summary>
        public enum Case : byte { Bloque = 0, Sol = 1, Eau = 2, Nenuphar = 3 }

        private readonly Case[] cases;
        private readonly string source;
        public readonly float minX, minZ, pas;
        public readonly int nx, nz;

        public readonly List<Vector3> cookies = new List<Vector3>();
        public readonly List<Vector3> boites = new List<Vector3>();
        /// <summary>Les apparitions des joueurs, par numéro (1 à 4).</summary>
        public readonly SortedDictionary<int, Vector3> joueurs = new SortedDictionary<int, Vector3>();
        public Vector3 gobelin, centre;

        /// <param name="codes">Une lettre par case, ligne après ligne (z puis x) : '0' bloqué, '1' sol, '2' eau, '3' nénuphar.</param>
        public CarteSimulee(float minX, float minZ, float pas, int nx, int nz, string codes)
        {
            this.minX = minX; this.minZ = minZ; this.pas = pas; this.nx = nx; this.nz = nz;
            source = codes;
            cases = new Case[nx * nz];
            for (int i = 0; i < cases.Length && i < codes.Length; i++) cases[i] = (Case)(codes[i] - '0');
            GarderLaPlusGrandeZone();
        }

        /// <summary>Le nombre de cases libres coupées du reste (des poches qu'aucun chemin n'atteint), bloquées à la lecture.</summary>
        public int CasesIsolees { get; private set; }

        // seules comptent les cases reliées à la plus grande zone : une poche entre deux rochers piégerait un joueur
        private void GarderLaPlusGrandeZone()
        {
            var zone = new int[cases.Length];
            var pile = new Stack<int>();
            int numero = 0, meilleure = 0, taille = 0;
            var tailles = new List<int> { 0 };
            for (int depart = 0; depart < cases.Length; depart++)
            {
                if (cases[depart] == Case.Bloque || zone[depart] != 0) continue;
                numero++;
                int n = 0;
                zone[depart] = numero;
                pile.Push(depart);
                while (pile.Count > 0)
                {
                    int c = pile.Pop();
                    n++;
                    int x = c % nx, z = c / nx;
                    for (int d = 0; d < 4; d++)
                    {
                        int vx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), vz = z + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (!Dedans(vx, vz)) continue;
                        int v = vz * nx + vx;
                        if (cases[v] == Case.Bloque || zone[v] != 0) continue;
                        zone[v] = numero;
                        pile.Push(v);
                    }
                }
                tailles.Add(n);
                if (n > taille) { taille = n; meilleure = numero; }
            }
            for (int i = 0; i < cases.Length; i++)
                if (cases[i] != Case.Bloque && zone[i] != meilleure) { cases[i] = Case.Bloque; CasesIsolees++; }
        }

        /// <summary>Une copie indépendante (même grille, mêmes repères) : une par fil quand on joue en parallèle.</summary>
        public CarteSimulee Dupliquer()
        {
            var c = new CarteSimulee(minX, minZ, pas, nx, nz, source) { gobelin = gobelin, centre = centre };
            c.cookies.AddRange(cookies);
            c.boites.AddRange(boites);
            foreach (var j in joueurs) c.joueurs[j.Key] = j.Value;
            return c;
        }

        public int Compter(Case c)
        {
            int n = 0;
            foreach (var x in cases) if (x == c) n++;
            return n;
        }

        public Case En(Vector3 p)
        {
            int i = Mathf.FloorToInt((p.x - minX) / pas), k = Mathf.FloorToInt((p.z - minZ) / pas);
            return Dedans(i, k) ? cases[k * nx + i] : Case.Bloque;
        }

        public bool Libre(Vector3 p) => En(p) != Case.Bloque;

        private bool Dedans(int i, int k) => i >= 0 && k >= 0 && i < nx && k < nz;
        private Vector3 Milieu(int i, int k) => new Vector3(minX + (i + 0.5f) * pas, 0f, minZ + (k + 0.5f) * pas);

        /// <summary>La case libre la plus proche (un repère posé contre un arbre, un joueur repoussé dans une haie).</summary>
        public Vector3 Recaler(Vector3 p)
        {
            if (Libre(p)) return p;
            int ci = Mathf.FloorToInt((p.x - minX) / pas), ck = Mathf.FloorToInt((p.z - minZ) / pas);
            for (int r = 1; r < 12; r++)
            {
                float meilleur = float.MaxValue;
                Vector3 choisi = p;
                for (int k = ck - r; k <= ck + r; k++)
                    for (int i = ci - r; i <= ci + r; i++)
                    {
                        if (!Dedans(i, k) || cases[k * nx + i] == Case.Bloque) continue;
                        var m = Milieu(i, k);
                        float d = (m - p).sqrMagnitude;
                        if (d < meilleur) { meilleur = d; choisi = m; }
                    }
                if (meilleur < float.MaxValue) { choisi.y = 0f; return choisi; }
            }
            return p;
        }

        /// <summary>Peut-on aller tout droit de a à b sans traverser de case bloquée ?</summary>
        public bool Ligne(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; d.y = 0f;
            float l = d.magnitude;
            int n = Mathf.CeilToInt(l / (pas * 0.4f));
            for (int s = 1; s <= n; s++)
                if (!Libre(a + d * (s / (float)n))) return false;
            return true;
        }

        // A* : 8 voisins, sans couper les coins ; le coût d'une case dépend de la vitesse qu'on y a
        private float[] cout;
        private int[] parent;
        private bool[] ferme;
        private readonly List<int> tasIdx = new List<int>();
        private readonly List<float> tasF = new List<float>();

        // tas binaire (le plus petit f en haut)
        private void Pousser(int idx, float f)
        {
            tasIdx.Add(idx); tasF.Add(f);
            int i = tasIdx.Count - 1;
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (tasF[p] <= tasF[i]) break;
                Echanger(i, p);
                i = p;
            }
        }

        private int Extraire()
        {
            int haut = tasIdx[0];
            int dernier = tasIdx.Count - 1;
            Echanger(0, dernier);
            tasIdx.RemoveAt(dernier); tasF.RemoveAt(dernier);
            int i = 0;
            while (true)
            {
                int g = 2 * i + 1, d = g + 1, m = i;
                if (g < tasIdx.Count && tasF[g] < tasF[m]) m = g;
                if (d < tasIdx.Count && tasF[d] < tasF[m]) m = d;
                if (m == i) break;
                Echanger(i, m);
                i = m;
            }
            return haut;
        }

        private void Echanger(int a, int b)
        {
            int ti = tasIdx[a]; tasIdx[a] = tasIdx[b]; tasIdx[b] = ti;
            float tf = tasF[a]; tasF[a] = tasF[b]; tasF[b] = tf;
        }

        /// <summary>
        /// Le chemin de « depuis » à « vers », en points à suivre (le dernier est « vers »), raccourci là où la ligne droite
        /// est libre. « lenteurEau » : le coût d'une case d'eau (1 : comme le sol ; 1 / 0,6 : on y nage à 60 %).
        /// Vide si rien ne mène là.
        /// </summary>
        public bool Chemin(Vector3 depuis, Vector3 vers, float lenteurEau, List<Vector3> sortie)
        {
            sortie.Clear();
            if (Ligne(depuis, vers) && (lenteurEau <= 1.001f || (En(depuis) != Case.Eau && En(vers) != Case.Eau)))
            {
                sortie.Add(vers);
                return true;
            }
            int n = nx * nz;
            if (cout == null) { cout = new float[n]; parent = new int[n]; ferme = new bool[n]; }
            for (int i = 0; i < n; i++) { cout[i] = float.MaxValue; parent[i] = -1; ferme[i] = false; }
            Vector3 a = Recaler(depuis), b = Recaler(vers);
            int si = Mathf.FloorToInt((a.x - minX) / pas), sk = Mathf.FloorToInt((a.z - minZ) / pas);
            int bi = Mathf.FloorToInt((b.x - minX) / pas), bk = Mathf.FloorToInt((b.z - minZ) / pas);
            if (!Dedans(si, sk) || !Dedans(bi, bk)) return false;
            int depart = sk * nx + si, but = bk * nx + bi;
            tasIdx.Clear(); tasF.Clear();
            cout[depart] = 0f;
            Pousser(depart, 0f);
            bool trouve = false;
            while (tasIdx.Count > 0)
            {
                int courant = Extraire();
                if (ferme[courant]) continue;
                ferme[courant] = true;
                if (courant == but) { trouve = true; break; }
                int x = courant % nx, z = courant / nx;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int vx = x + dx, vz = z + dz;
                        if (!Dedans(vx, vz)) continue;
                        int v = vz * nx + vx;
                        if (ferme[v] || cases[v] == Case.Bloque) continue;
                        if (dx != 0 && dz != 0 && (cases[z * nx + vx] == Case.Bloque || cases[vz * nx + x] == Case.Bloque)) continue;
                        float pasCout = (dx != 0 && dz != 0 ? 1.4142f : 1f) * (cases[v] == Case.Eau ? lenteurEau : 1f);
                        float c = cout[courant] + pasCout;
                        if (c + 1e-4f >= cout[v]) continue;
                        cout[v] = c;
                        parent[v] = courant;
                        Pousser(v, c + Mathf.Sqrt((vx - bi) * (vx - bi) + (vz - bk) * (vz - bk)));
                    }
            }
            if (!trouve) return false;

            var brut = new List<Vector3>();
            for (int c = but; c != -1 && c != depart; c = parent[c]) brut.Add(Milieu(c % nx, c / nx));
            brut.Reverse();
            if (brut.Count > 0) brut[brut.Count - 1] = Libre(vers) ? vers : brut[brut.Count - 1];
            else brut.Add(vers);

            // raccourcir : du point courant, le plus loin qu'on voit en ligne droite (seulement sur sol si l'eau ralentit)
            Vector3 ici = depuis;
            int idx = 0;
            while (idx < brut.Count)
            {
                int loin = idx;
                for (int j = brut.Count - 1; j > idx; j--)
                    if (Ligne(ici, brut[j])) { loin = j; break; }
                sortie.Add(brut[loin]);
                ici = brut[loin];
                idx = loin + 1;
            }
            return true;
        }
    }
}
