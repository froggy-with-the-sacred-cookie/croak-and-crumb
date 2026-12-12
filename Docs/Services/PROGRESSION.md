# Progression : les services de Unity, mode d'emploi

Pour qui déploie la progression, change un chiffre, ajoute une quête ou l'essaie en ligne. Le pourquoi est dans le
design (`Docs/Design/PROGRESSION.md`, validé par Florent le 10 décembre 2026), l'ordre de construction dans
`Docs/Design/PROGRESSION-PLAN.md`.

## En bref

- **Le profil** (niveau, XP, cookies, espèces, quêtes) est gardé chez Unity, dans Cloud Save, sous la clé `profil`, en
  classe d'accès **Protected** : le joueur le lit, seul le serveur l'écrit. La partie en cours (numéro, heure de début)
  est dans les données Private du joueur.
- **Seul le module Cloud Code `ModuleProgression` décide et écrit.** Le jeu ne fait que l'appeler
  (`ClientProgression`) et afficher ce qu'il rend (`ProfilJoueur.Actuel`).
- **Les chiffres et les quêtes** sont dans Remote Config. Le module les lit **à chaque appel** : un changement compte
  tout de suite pour les gains, sans nouvelle version du jeu. Le dépôt garde les valeurs dans
  `Assets/Froggy/Services/Progression.rc`, la seule source.
- **Deux environnements** (`ServicesFroggy.Environnement`) : l'éditeur et les builds de développement visent
  `development` ; seuls les builds de sortie visent `production`, les vrais joueurs. Un test le vérifie
  (`EnvironnementServicesTests`).
- Hors ligne (design, section 13) : le **certificat** signé par le serveur, gardé sur la machine
  (`MemoireHorsLigne`, `progression_hors_ligne*.json` dans `persistentDataPath`), donne les espèces et le niveau ; une
  partie solo jouée hors ligne est notée avec un **ticket** et son XP comptée à la reconnexion
  (`RecupererHorsLigne`). Sans certificat ni ticket, rien ne se gagne : l'accueil et l'écran de fin le disent. Les
  clés : `Tools/services/ClesProgression` (la privée jamais dans le dépôt, dans le Secret Manager).

| Quoi | Où |
|---|---|
| Règles en C# pur, compilées dans Unity **et** dans le module | `Assets/Froggy/Scripts/Progression/Regles/` |
| Côté jeu : connexion, profil, suivi de la partie, accès aux espèces | `Assets/Froggy/Scripts/Progression/`, `Scripts/Reseau/ServicesFroggy.cs` |
| Écrans : en-tête de l'accueil, quêtes, cadenas, gains de fin | `EnTeteProgression`, `EcranQuetes`, `EcranEspeces`, `VueHud` ; textes dans `ContenuProgression` |
| Le module (projet .NET 8, hors d'`Assets`) | `Tools/services/ModuleProgression/` |
| Valeurs du dépôt (Remote Config) | `Assets/Froggy/Services/Progression.rc` |
| Référence du module, pour la fenêtre *Deployment* | `Assets/Froggy/Services/ModuleProgression.ccmr` |

## 1. Une fois, avant le premier essai en ligne

**Le pas à pas, avec ce qu'on doit voir à chaque étape : `Docs/Services/GUIDE-UNITY-CLOUD.md`.** En résumé, à faire
par quelqu'un qui a accès au projet Unity Cloud, **avec l'accord de Florent** :

1. Dans le tableau de bord du projet, créer l'environnement **`development`**.
2. Activer **Cloud Save**, **Cloud Code** et **Remote Config** pour le projet.
3. Sur la machine qui déploie : un SDK .NET 8 ou plus récent (le module a été compilé avec le SDK 10, cible
   `net8.0`), et son chemin dans **Edit ▸ Preferences ▸ Cloud Code ▸ .NET path** (documentation du paquet Cloud Code
   installé).
4. Déployer vers `development` (section 2).

Tant que `development` n'existe pas, l'éditeur ne peut ni gagner de progression ni, probablement, ouvrir un salon en
ligne : le relais passe par la même connexion, donc par le même environnement (hypothèse, à vérifier).

## 2. Déployer

1. Ouvrir **Services ▸ Deployment** dans l'éditeur.
2. Choisir l'environnement en haut de la fenêtre : **`development`**.
3. Cocher `Progression.rc` et `ModuleProgression.ccmr`, puis **Deploy**. La fenêtre compile la solution
   (`Tools/services/ModuleProgression/ModuleProgression.sln`) en Release, puis l'envoie.

Quoi redéployer :

| Changement | `.rc` | Module |
|---|---|---|
| Un chiffre, une quête d'un genre qui existe | oui | non (conseillé : le module embarque le `.rc` comme valeurs de repli) |
| Un fichier de `Progression/Regles/` ou du module | non | oui |
| Un genre de quête ou une espèce nouvelle | si une fiche change | oui |
| Un skin nouveau (section 5 bis) | oui | oui |

**La boutique de skins (12 décembre 2026) attend ce déploiement, `.rc` et module.** Tant qu'il n'est pas fait, le serveur
n'envoie aucun prix : l'onglet s'ouvre dans l'éditeur, mais rien ne s'achète. Pour l'essayer sans attendre : **Froggy ▸
Progression ▸ Serveur d'essai local** (section 6).

- Vérifier d'abord que le module compile, sans rien envoyer :
  `dotnet publish Tools/services/ModuleProgression/ModuleProgression/ModuleProgression.csproj -c Release -r linux-x64 -p:PublishReadyToRun=true --disable-build-servers`
- Le déploiement vers **`production`** se fait par la même fenêtre, et seulement avec l'accord de Florent.
- Le paquet Cloud Code sait déployer à chaque entrée en mode Play : on le laisse éteint (proposé), un déploiement
  reste un geste voulu.

## 3. Changer un chiffre

1. Changer la valeur dans `Progression.rc` (les clés sont expliquées dans le design, section 7).
2. Le test `ProgressionValeursTests.FichierDuDepot_DonneLesValeursDuDesign` échoue alors **exprès** : le chiffre change
   aussi dans le design et dans ce test, dans le même commit.
3. Un chiffre du rythme (paliers d'XP, cookies, prix, quêtes) se mesure d'abord avec `RythmeProgressionTests` (joueur
   moyen : niveau 10 en 90 à 110 parties, 1ʳᵉ espèce en 45 à 75 min, les suivantes en 4 à 6 h).
4. Déployer le `.rc` vers `development`.

Le serveur compte le nouveau chiffre dès l'appel suivant. Le jeu affiche les paliers, le prix et les quêtes que le
serveur lui rend : au lancement, au retour au menu et à l'ouverture de l'écran des quêtes.

Monter un palier ne fait perdre aucun niveau : le joueur garde son niveau et son XP, il lui faut seulement plus d'XP
pour le suivant (`NiveauxTests.Palier_ChangePlusHaut_AucunNiveauPerdu`).

> **Le piège du `.rc`.** Une valeur changée dans le tableau de bord de Unity est **écrasée au prochain déploiement**
> du fichier. On ne change donc que le `.rc` du dépôt. Un essai rapide dans le tableau de bord se recopie dans le
> `.rc` le jour même, ou se perd.

Une clé absente ou mal écrite dans Remote Config prend la valeur du `.rc` embarqué dans le module, et si Remote Config
ne répond pas, tout le `.rc` embarqué sert (`ValeursRemoteConfig`).

## 4. Ajouter une quête

Si son genre existe déjà (`parties`, `victoires`, `podiums`, `cookies`, `sacres`), il suffit d'une fiche de plus dans
`quetes_bienvenue`, `quetes_jour` ou `quetes_semaine`, puis de déployer le `.rc`. Aucune nouvelle version du jeu : le
serveur envoie les fiches avec chaque réponse.

```json
{ "id": "jour_sacres_2v2", "genre": "sacres", "objectif": 2, "recompense": 60, "mode": "DeuxContreDeux",
  "texte": "Attrape {n} cookies sacrés en 2v2" }
```

- `id` : unique, et il commence par `bienvenue_`, `jour_` ou `semaine_`
  (`ProgressionValeursTests.FichierDuDepot_QuetesBienFormees`).
- `texte` : `{n}` devient l'objectif, `{espece}` le nom de l'espèce. Seulement des signes que la police du menu
  (Nunito) possède : ni ✔, ni →, ni ʳᵉ, ni 🔒 (on écrit « 1re », « réussie ! »).
- `mode` (facultatif) : un nom de l'énum `ModeDeJeu` (`UnContreUn`, `DeuxContreDeux`, `TroisJoueurs`,
  `QuatreJoueurs`).
- `espece` (facultatif) : un nom de l'énum `Espece`, ou `"*"` pour une espèce que le joueur possède, tirée au sort.

**Ne pas retirer ni renommer une fiche** qu'un joueur peut tenir : sa quête resterait dans son profil sans pouvoir
avancer (`ReglesQuetes.Compte` rend 0 pour une fiche inconnue). Il n'y a pas encore de moyen propre de retirer une
quête.

**Un genre nouveau** demande du code : un `case` dans `ReglesQuetes.Compte` avec son test, le genre dans
`FichierDuDepot_QuetesBienFormees`, le design (section 6), puis le module à redéployer. Le jeu ne change que si le
résumé de partie (`ResumePartie`) doit porter une donnée de plus.

## 5. Ajouter une espèce à débloquer

Son nom s'ajoute à `ReglesBoutique.Especes`, puis le module se redéploie. Le reste de ce qu'une espèce demande (énum,
portrait, modèle) est dans `AGENTS.md`, paragraphe « Espèces ». Le prix est le même pour toutes (`prix_espece`).

## 5 bis. Ajouter un skin

1. Ses couleurs dans `Tools/skins_textures.py`, à lancer (gratuit) : il écrit la texture dans
   `Assets/Froggy/Personnages/Resources/Skins/`.
2. Son identifiant (`Espece_Nom`) **à la fin** de `ReglesSkins.Catalogue` : son rang voyage sur le réseau.
3. Sa fiche dans `ContenuSkins` (nom et couleurs de l'interface) et son prix dans `Progression.rc`, clé `skins`.
4. **Froggy ▸ Skins ▸ Photographier les portraits**.
5. Déployer le `.rc` et le module.

`SkinsTests` échoue s'il manque un morceau, ou si le texte n'est pas assez contrasté sur ses couleurs (4,5 au moins).

## 6. Les outils d'essai

- **Froggy ▸ Progression ▸ Serveur d'essai local** (éditeur, éteint par défaut, à cocher avant Play) : les règles du
  module tournent sur la machine, en mémoire, avec un profil d'exemple (niveau 4, 1 500 froggycoins). Rien n'est envoyé ni enregistré. **Skins libres**, à côté, laisse
  tout porter sans acheter.

- **Froggy ▸ Progression ▸ Espèces libres** (menu de l'éditeur) : toutes les espèces se choisissent sans cadenas,
  comme avant. Cochée par défaut dans l'éditeur, toujours éteinte dans un build. Décochée, l'éditeur montre les
  cadenas comme un build. N'écrit rien dans le profil.
- **Menu de debug** (touche au-dessus de Tab), section « Progression » :
  - « Espèces libres (session) », la même bascule pour la session ;
  - dans `development` seulement : **+2000 cookies**, **+1000 froggycoins**, **Profil à zéro**, **Jour suivant** (une quête du jour de plus,
    changement et première victoire du jour rendus), **Semaine suivante** ;
  - le niveau et les cookies lus, et la réponse du serveur (« Fait », l'erreur, ou hors ligne) ;
  - toujours, même dans un build de sortie : l'état du hors-ligne (certificat valide ou refusé, tickets, parties en
    attente).
- Le module **refuse ces outils en `production`** (`ServiceProgression.OutilsDev`, testé).
- Avec Multiplayer Play Mode, chaque fenêtre de joueur est un joueur différent, donc un profil différent.

## 7. Tests

- **Aucun test n'appelle les services de Unity.** Le service est testé dans Unity avec un faux stockage
  (`ServiceProgressionTests.FauxStockage`) ; règles, textes et écrans ont leurs tests EditMode.
- Ce qui n'est **pas** testé : `StockageCloudSave` et `ValeursRemoteConfig` (le module chez Unity). Le premier
  déploiement est leur test.

## 8. À vérifier au premier déploiement

Vu le 10 décembre 2026 (projet studioflow, `development`) : la fenêtre *Deployment* accepte le `.rc` et le `.ccmr`,
une fois le `.pubxml` ajouté au module ; l'accueil montre le profil venu du serveur (niveau 1, 0 / 300 XP, 9 quêtes).
Reste à voir :

- L'écriture du profil en Protected avec le jeton du service (`ServiceToken`). Si Cloud Save la refuse, c'est la
  première chose à corriger (`StockageCloudSave`).
- Que le profil apparaît dans le tableau de bord (Cloud Save ▸ Player data), en Protected.
- Que le salon en ligne de l'éditeur marche dans `development`.
- Que le module lit le secret `PROGRESSION_CLE_PRIVEE` (guide, étape 5 bis) : le menu de debug doit dire « certificat
  valide » après une connexion.
- Dans un build IL2CPP : que le certificat se vérifie (même ligne du menu de debug).

L'essai complet, avec un humain, est la tâche 16 du plan.

**Démarrage à froid** (vu le 10 décembre 2026, juste après le premier déploiement) : un module Cloud Code qui n'a reçu
aucun appel depuis 15 minutes redémarre au premier appel, qui prend alors plusieurs secondes de plus (20 s mesurées
au total ce jour-là, 6 à 15 s d'après les forums de Unity) ; chaud, le profil arrive en 1,1 à 1,3 s (identification
0,65 s, serveur 0,4 à 0,6 s). C'est fréquent en `development`, rare en production s'il y a du trafic. Au lancement,
l'écran de chargement couvre l'accueil jusqu'à la réponse (15 s au plus, la limite d'une fonction Cloud Code), puis
l'en-tête dit « Connexion aux serveurs… » tant qu'elle n'est pas arrivée.
