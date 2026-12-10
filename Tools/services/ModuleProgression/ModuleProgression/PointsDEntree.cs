using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace Froggy.Progression.Module
{
    /// <summary>
    /// Les points d'entrée du module (PROGRESSION.md, section 8), appelés par le jeu (ClientProgression). Chacun
    /// construit un ServiceProgression neuf (heure du serveur, environnement de l'appel, valeurs de Remote Config) et
    /// rend sa réponse en JSON texte (ProgressionJson).
    /// </summary>
    public class PointsDEntree
    {
        private readonly IGameApiClient api;
        private readonly ILogger<PointsDEntree> journal;

        public PointsDEntree(IGameApiClient api, ILogger<PointsDEntree> journal)
        {
            this.api = api;
            this.journal = journal;
        }

        [CloudCodeFunction("Profil")]
        public async Task<string> Profil(IExecutionContext ctx) =>
            ProgressionJson.Ecrire(await (await Service(ctx)).Profil());

        [CloudCodeFunction("CommencerPartie")]
        public async Task<string> CommencerPartie(IExecutionContext ctx) =>
            ProgressionJson.Ecrire(await (await Service(ctx)).CommencerPartie());

        [CloudCodeFunction("FinirPartie")]
        public async Task<string> FinirPartie(IExecutionContext ctx, string resume)
        {
            var g = await (await Service(ctx)).FinirPartie(ProgressionJson.Lire<ResumePartie>(resume));
            if (!g.Comptee) journal.LogWarning("Partie non comptée pour {Joueur} : {Refus}", ctx.PlayerId, g.Refus);
            return ProgressionJson.Ecrire(g);
        }

        [CloudCodeFunction("ChangerQuete")]
        public async Task<string> ChangerQuete(IExecutionContext ctx, int index) =>
            ProgressionJson.Ecrire(await (await Service(ctx)).ChangerQuete(index));

        [CloudCodeFunction("DebloquerEspece")]
        public async Task<string> DebloquerEspece(IExecutionContext ctx, string espece) =>
            ProgressionJson.Ecrire(await (await Service(ctx)).DebloquerEspece(espece));

        [CloudCodeFunction("OutilsDev")]
        public async Task<string> OutilsDev(IExecutionContext ctx, string action, int valeur)
        {
            var r = await (await Service(ctx)).OutilsDev(action, valeur);
            if (r.Erreur != null) journal.LogWarning("Outils d'essai refusés pour {Joueur} : {Erreur}", ctx.PlayerId, r.Erreur);
            return ProgressionJson.Ecrire(r);
        }

        private async Task<ServiceProgression> Service(IExecutionContext ctx)
        {
            var v = await ValeursRemoteConfig.Lire(ctx, api, journal);
            return new ServiceProgression(new StockageCloudSave(ctx, api), v, () => DateTime.UtcNow, ctx.EnvironmentName,
                new Random());
        }
    }
}
