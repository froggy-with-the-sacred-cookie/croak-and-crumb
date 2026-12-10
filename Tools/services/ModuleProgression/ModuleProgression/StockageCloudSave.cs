using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace Froggy.Progression.Module
{
    /// <summary>
    /// Le profil dans Cloud Save (PROGRESSION.md, section 8) : élément Protected « profil » (le joueur le lit, seul le
    /// serveur l'écrit, avec le jeton du service), partie ouverte en Private « partieOuverte » (le joueur ne la voit
    /// pas), tickets hors ligne en Private « ticketsHorsLigne » (section 13). L'écriture du profil reprend le writeLock
    /// reçu à la lecture : un appel concurrent échoue au lieu d'écraser (c'est aussi ce qui empêche deux récupérations
    /// simultanées de compter deux fois le même ticket : la seconde n'écrit pas le profil).
    /// Une panne de lecture lève une exception (jamais null) : un profil illisible n'est jamais remplacé par un neuf.
    /// </summary>
    public sealed class StockageCloudSave : IStockageProgression
    {
        public const string CleProfil = "profil";
        public const string ClePartie = "partieOuverte";
        public const string CleTickets = "ticketsHorsLigne";

        private readonly IExecutionContext ctx;
        private readonly IGameApiClient api;
        private string verrouProfil;

        public StockageCloudSave(IExecutionContext ctx, IGameApiClient api)
        {
            this.ctx = ctx;
            this.api = api;
        }

        public async Task<Profil> LireProfil()
        {
            var r = await api.CloudSaveData.GetProtectedItemsAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId,
                new List<string> { CleProfil }).ConfigureAwait(false);
            var item = r.Data?.Results?.FirstOrDefault(i => i.Key == CleProfil);
            if (item == null) return null;
            verrouProfil = item.WriteLock;
            return ProgressionJson.LireProfil(EnTexte(item.Value));
        }

        public async Task EcrireProfil(Profil p)
        {
            var valeur = JObject.Parse(ProgressionJson.Ecrire(p));
            var r = await api.CloudSaveData.SetProtectedItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId,
                new SetItemBody(CleProfil, valeur, verrouProfil)).ConfigureAwait(false);
            verrouProfil = r.Data?.WriteLock;
        }

        public async Task<PartieOuverte> LirePartieOuverte()
        {
            var r = await api.CloudSaveData.GetPrivateItemsAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId,
                new List<string> { ClePartie }).ConfigureAwait(false);
            var item = r.Data?.Results?.FirstOrDefault(i => i.Key == ClePartie);
            return item == null ? null : ProgressionJson.Lire<PartieOuverte>(EnTexte(item.Value));
        }

        public async Task EcrirePartieOuverte(PartieOuverte p)
        {
            if (p == null)
            {
                try
                {
                    await api.CloudSaveData.DeletePrivateItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId,
                        ClePartie, null).ConfigureAwait(false);
                }
                catch (ApiException e) when (e.Response?.StatusCode == HttpStatusCode.NotFound)
                {
                    // Déjà effacée.
                }
                return;
            }
            await api.CloudSaveData.SetPrivateItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId,
                new SetItemBody(ClePartie, JObject.Parse(ProgressionJson.Ecrire(p)))).ConfigureAwait(false);
        }

        public async Task<List<TicketHorsLigne>> LireTickets()
        {
            var r = await api.CloudSaveData.GetPrivateItemsAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId,
                new List<string> { CleTickets }).ConfigureAwait(false);
            var item = r.Data?.Results?.FirstOrDefault(i => i.Key == CleTickets);
            return item == null ? null : ProgressionJson.Lire<List<TicketHorsLigne>>(EnTexte(item.Value));
        }

        public Task EcrireTickets(List<TicketHorsLigne> tickets) =>
            api.CloudSaveData.SetPrivateItemAsync(ctx, ctx.ServiceToken, ctx.ProjectId, ctx.PlayerId,
                new SetItemBody(CleTickets, JArray.Parse(ProgressionJson.Ecrire(tickets))));

        private static string EnTexte(object valeur) => valeur switch
        {
            null => null,
            string s => s,
            JToken t => t.ToString(Formatting.None),
            _ => JsonConvert.SerializeObject(valeur),
        };
    }
}
