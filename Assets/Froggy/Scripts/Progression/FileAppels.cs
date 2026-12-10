using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Froggy.Progression
{
    /// <summary>
    /// Les appels au serveur, un à la fois et dans l'ordre. Deux appels en même temps se disputaient le verrou d'écriture
    /// du profil (Cloud Save) : le second échouait, et le jeu se croyait hors ligne. Un appel identique à un appel encore
    /// en attente (même fonction, mêmes arguments : Cle) n'est pas envoyé deux fois, il reçoit la même réponse ; le même
    /// appel après la réponse repart (un rafraîchissement plus tard n'est pas un doublon). Un appel qui échoue ne bloque
    /// pas les suivants.
    /// C# pur, sans Unity. À utiliser depuis un seul fil, celui du jeu.
    /// </summary>
    public sealed class FileAppels
    {
        private Task dernier = Task.CompletedTask;
        private readonly Dictionary<string, Task> enAttente = new Dictionary<string, Task>();

        /// <summary>Le nombre d'appels envoyés ou en file, pas encore répondus.</summary>
        public int EnAttente => enAttente.Count;

        /// <summary>La clé d'un appel : la fonction et ses arguments, triés par nom (l'ordre d'écriture ne compte pas).</summary>
        public static string Cle(string fonction, IDictionary<string, object> args) =>
            fonction + "|" + (args == null || args.Count == 0
                ? ""
                : JsonConvert.SerializeObject(new SortedDictionary<string, object>(args, StringComparer.Ordinal)));

        /// <summary>
        /// Met un appel dans la file. Un appel de même clé encore en attente rend la même tâche, sans rien envoyer.
        /// cle null : jamais regroupé.
        /// </summary>
        public Task<T> Ajouter<T>(string cle, Func<Task<T>> appel)
        {
            if (cle != null && enAttente.TryGetValue(cle, out Task deja) && deja is Task<T> meme) return meme;

            var promesse = new TaskCompletionSource<T>();
            Task precedent = dernier;
            dernier = promesse.Task;
            if (cle != null) enAttente[cle] = promesse.Task;
            _ = Lancer(precedent, appel, cle, promesse);
            return promesse.Task;
        }

        private async Task Lancer<T>(Task precedent, Func<Task<T>> appel, string cle, TaskCompletionSource<T> promesse)
        {
            try
            {
                await precedent;
            }
            catch
            {
                // l'appel d'avant a échoué : celui-ci part quand même (son échec est rendu à qui l'attendait)
            }

            T reponse;
            try
            {
                reponse = await appel();
            }
            catch (Exception e)
            {
                Liberer(cle, promesse.Task);
                promesse.SetException(e);
                return;
            }
            Liberer(cle, promesse.Task);
            promesse.SetResult(reponse);
        }

        // retire la clé avant de répondre : qui reçoit la réponse et rappelle aussitôt est bien envoyé
        private void Liberer(string cle, Task tache)
        {
            if (cle != null && enAttente.TryGetValue(cle, out Task t) && t == tache) enAttente.Remove(cle);
        }
    }
}
