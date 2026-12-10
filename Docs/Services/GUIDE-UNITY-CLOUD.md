# Mettre la progression en ligne : le guide pas à pas

Pour qui a les droits sur le projet Froggy dans Unity Cloud (Florent). On suit les étapes dans l'ordre. Chacune dit
ce qu'on doit voir ; si on ne le voit pas, on regarde « Si ça coince », à la fin. Le pourquoi est dans
`Docs/Design/PROGRESSION.md`, le reste du mode d'emploi dans `Docs/Services/PROGRESSION.md`.

On ne touche qu'à l'environnement **`development`**. `production`, celui des vrais joueurs, attend que tout marche ici.

Le **tableau de bord**, c'est le site de Unity Cloud, https://cloud.unity.com, avec le compte Unity du Hub : on y
choisit le projet Froggy (son nom est dans l'éditeur, **Edit ▸ Project Settings ▸ Services**), puis le menu de gauche
**Development** donne Environments, Secrets, etc.

Les chemins de l'éditeur ont été lus dans les paquets installés (Cloud Code 2.10.4, Deployment 1.7.2). Ceux du
tableau de bord viennent de la documentation de Unity, et ont été vus par Florent le 10 décembre pour les étapes 2
et 5 bis : s'ils ont changé de nom, chercher le mot en gras.

## Avant de commencer

- Ouvrir le projet **depuis le Unity Hub**, connecté avec le compte qui a les droits sur le projet Unity Cloud. Sinon,
  les pages de services de l'éditeur restent « signed out ».
- Être sur la branche `feature/progression`, ou sur `experimental` une fois la pull request fusionnée.
- Avoir le SDK .NET (8 ou plus récent). Dans un terminal, `dotnet --list-sdks` doit afficher une ligne. Sur le Mac de
  Florent : `10.0.202`, c'est bon.

## 1. Vérifier que le projet est relié à Unity Cloud

Dans l'éditeur : **Edit ▸ Project Settings ▸ Services**.

On doit voir : le projet « Froggy à la recherche du cookie sacré » et l'organisation **studioflow** (choisie par
Florent le 10 décembre). S'il propose de créer un projet, ne pas le faire : relier au projet qui existe (le relais en
ligne s'en sert aussi). Ce projet a remplacé le premier (81a96fcf-…) : vérifier que **Relay** y est activé, sinon le
salon en ligne ne marche plus (`Docs/Reseau/GUIDE.md`, « Relier le projet à Unity Cloud »).

## 2. Créer l'environnement `development`

1. Ouvrir https://cloud.unity.com, puis le projet Froggy.
2. **Development ▸ Environments**, puis **Add Environment**.
3. Nom : `development`, en minuscules, exactement. Puis **Add**.

On doit voir : `production` et `development` dans la liste. Attention : un nom d'environnement ne se change plus
ensuite. Le jeu le cherche sous ce nom exact (`ServicesFroggy`).

## 3. Ouvrir les trois services

Dans le tableau de bord, **Development ▸ Products**, ouvrir l'un après l'autre :

1. **Cloud Code** ;
2. **Remote Config** ;
3. **Cloud Save**.

Si une page propose **Get started** ou d'activer le service, accepter. **Hypothèse :** Unity active certains services à
la première ouverture. Rien à régler dedans : le déploiement de l'étape 5 apporte tout.

## 4. Régler l'éditeur

1. **Unity ▸ Settings…** (sur Windows : Edit ▸ Preferences), section **Cloud Code**, champ **.NET Path** : mettre le
   chemin que donne `which dotnet` dans un terminal (sur le Mac de Florent : `/usr/local/share/dotnet/dotnet`).
2. **Edit ▸ Project Settings ▸ Services ▸ Environments** : choisir `development`.

On doit voir : `development` choisi. Le jeu, lui, choisit tout seul : l'éditeur et les builds de développement visent
`development`, les builds de sortie `production`.

## 5. Déployer

1. D'abord, vérifier sans rien envoyer que le module compile. Dans un terminal, à la racine du projet :

   ```sh
   dotnet publish Tools/services/ModuleProgression/ModuleProgression/ModuleProgression.csproj -c Release -r linux-x64 -p:PublishReadyToRun=true --disable-build-servers
   ```

   On doit voir, à la fin : la génération a réussi (« Build succeeded » en anglais).
2. Dans l'éditeur : **Services ▸ Deployment**.
3. En haut de la fenêtre, l'environnement : **`development`**.
4. Cocher `Progression.rc` et `ModuleProgression.ccmr` (dans `Assets/Froggy/Services/`), puis **Deploy**.

On doit voir : les deux lignes passent au vert. Dans le tableau de bord :

- **Cloud Code ▸ Modules** montre `ModuleProgression` ;
- **Remote Config** montre les clés du fichier, par exemple `xp_partie_finie` à 50.

## 5 bis. Ranger la clé du hors-ligne

Le serveur signe un certificat du profil (espèces et niveau), que le jeu garde pour jouer hors ligne sans rien perdre
(design, section 13). Sans cette clé, tout le reste marche, mais sans certificat.

1. La paire de `development` est déjà tirée (10 décembre, sur le Mac de Florent : la clé privée est dans
   `~/Dev/_cles/froggy/`, la publique dans `Assets/Froggy/Scripts/Progression/ClesProgression.cs`). Dans un terminal,
   à la racine du projet :

   ```sh
   dotnet run --project Tools/services/ClesProgression -- copier development
   ```

   On doit voir : « copiée dans le presse-papiers (1631 caractères) ». La clé ne s'affiche jamais.
2. Tableau de bord, menu de gauche : **Environments**, puis `development`, puis l'onglet **Environment Secrets**, puis
   **Add secret**. Pas la page **Secrets** du menu de gauche (**Add project secret**) : un secret du projet vaudrait
   aussi pour `production`, qui doit avoir sa propre clé.
3. Clé : `PROGRESSION_CLE_PRIVEE`. Valeur : coller. Dans la liste des services qui peuvent la lire, cocher **Cloud
   Code**. Puis **Add**. Le tableau de bord ne remontrera plus la valeur : c'est normal.
4. Copier autre chose, pour vider le presse-papiers.

On doit voir, après l'étape 6 : plus d'avertissement « Secret PROGRESSION_CLE_PRIVEE absent » dans **Cloud Code ▸
Logs**. Cloud Code garde un secret en mémoire jusqu'à 5 minutes : une clé ajoutée ou changée peut mettre ce temps à
servir.

Sur une autre machine (pas de fichier dans `~/Dev/_cles/froggy/`) : tirer une nouvelle paire avec
`dotnet run --project Tools/services/ClesProgression -- development --remplacer`, commiter `ClesProgression.cs`, et
remplacer la valeur du secret. Les certificats déjà donnés deviennent caducs ; chaque joueur en reçoit un neuf à sa
prochaine connexion.

## 6. Le premier essai, seul

1. Menu **Froggy ▸ Progression ▸ Espèces libres** : la décocher, pour voir les cadenas comme dans un build.
2. **Play**. Le jeu démarre sur l'écran de chargement, puis l'accueil. Son en-tête doit montrer `Niveau 1`, la barre,
   `0 / 300 XP` et les cookies. Le premier lancement après 15 minutes sans appel peut rester plusieurs secondes sur
   l'écran de chargement : c'est le démarrage à froid du module, normal. S'il dit « Hors ligne », voir « Si ça coince ».
3. **Solo**, puis jouer la partie jusqu'au bout. L'écran de fin doit dire « Calcul des gains… », puis montrer les gains,
   et la barre d'XP doit monter.
4. Retour au menu : l'en-tête doit avoir pris l'XP de la partie.
5. Dans le tableau de bord, **Player Management**, choisir le joueur (le plus récent), puis **Cloud Save**. On doit voir
   la clé `profil`, en classe **Protected**.
6. Menu de debug (la touche au-dessus de Tab : « ² » ou « @ » sur un clavier français), section « Progression » :
   **+2000 cookies**. Puis « Choisis ta grenouille » : débloquer une espèce. Elle doit s'ouvrir, et les cookies doivent
   baisser du prix.
7. Quitter Unity, le rouvrir, Play : on doit retrouver le même niveau, les mêmes cookies, la même espèce.
8. Menu de debug, **Jour suivant** : une quête du jour doit s'ajouter (écran « Quêtes »).

## 7. Le premier essai, à deux

Deux fenêtres sur la même machine (skill `test-multijoueur-local`, ou demander à une IA). Une partie en ligne jusqu'au
bout : chaque joueur doit recevoir **ses** gains, et la quête des cookies sacrés doit compter juste chez celui qui
n'est pas l'hôte. Chaque fenêtre de joueur est un joueur différent, donc un profil différent.

## 8. Après l'essai

Dire à l'équipe (ou à l'IA) ce qui a marché et ce qui a coincé, avec le message de la console Unity ou des journaux
Cloud Code. Restent à juger par un humain : le rythme ressenti, la lisibilité de l'écran de fin, et le style des
écrans (Julien).

## Si ça coince

| Ce qu'on voit | Ce que c'est, probablement | Quoi faire |
|---|---|---|
| L'accueil dit « Hors ligne » | Pas de connexion, ou l'environnement `development` manque, ou il est mal écrit | Étape 2 ; lire la console Unity (les lignes `[Progression]` ou `[Services]`) |
| Le déploiement échoue à la compilation | Le chemin .NET n'est pas réglé | Étape 4.1, puis la commande de l'étape 5.1 |
| Le module ne se déploie pas : « Could not find a Publish Profile » | Le `.pubxml` du module manque, ou il y en a plusieurs (le `.rc` et le `.ccmr` passent tels quels, vu le 10 décembre) | `Tools/services/ModuleProgression/ModuleProgression/Properties/PublishProfiles/FolderProfile.pubxml` doit exister, seul |
| Le lancement reste longtemps (jusqu'à 15 s) sur l'écran de chargement | Démarrage à froid : le module n'a reçu aucun appel depuis 15 minutes | Rien : le lancement suivant prend environ 1 s. Au-delà de 15 s, l'accueil s'affiche et l'en-tête dit « Connexion aux serveurs… » |
| L'écran de fin reste sur « Hors ligne » après la partie | Le module a planté ou a été refusé | Tableau de bord, **Cloud Code ▸ Logs** ; copier l'erreur à l'IA |
| Les journaux disent que l'écriture est refusée (« Forbidden ») | Cloud Save refuse au module d'écrire en Protected | C'est la première chose à corriger (`StockageCloudSave`) : copier l'erreur à l'IA |
| Les journaux disent « Secret PROGRESSION_CLE_PRIVEE absent ou illisible » | Le secret manque, n'est pas dans `development`, ou Cloud Code n'y a pas accès | Étape 5 bis |
| Le salon en ligne ne marche plus dans l'éditeur | Le relais passe par le même environnement (hypothèse) | Vérifier l'étape 2, puis le dire à l'IA |

## Plus tard, seulement si c'est validé

- **`production`** : mêmes étapes 2 à 5 bis, avec `production` à la place, quand tout marche en `development` et que
  Florent le décide. Sa paire de clés est à tirer d'abord (`dotnet run --project Tools/services/ClesProgression --
  production`, puis commiter `ClesProgression.cs`) : une clé par environnement, jamais la même. Les outils d'essai du
  menu de debug y sont refusés par le serveur.
