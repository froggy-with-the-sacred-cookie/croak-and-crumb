# Progression du joueur : plan de construction

> **Pour les agents :** sous-skill requis : superpowers:subagent-driven-development (recommandé) ou
> superpowers:executing-plans, tâche par tâche. Les étapes se cochent (`- [ ]`).

**But :** faire gagner de l'XP, des niveaux et des cookies (la monnaie) à chaque partie, et donner des quêtes, des
espèces à débloquer et un écran de fin qui montre les gains. Le profil est gardé et décidé par les serveurs de Unity.

**Architecture :**

- Les règles sont en C# pur (`Assets/Froggy/Scripts/Progression/Regles/`), sans `UnityEngine`. Elles sont compilées
  deux fois : dans Unity, pour les tests et l'affichage, et dans un module Cloud Code (`Tools/services/ModuleProgression/`)
  qui décide.
- Le module lit les chiffres dans Remote Config et écrit le profil dans Cloud Save, en classe d'accès « Protected »
  (le joueur lit, seul le serveur écrit).
- Le jeu n'appelle que le module, par Cloud Code, et échange du JSON en texte.

**Technique :**

- Unity 6000.6.7f1 ; `com.unity.services.cloudcode` 2.10.4 ; `com.unity.remote-config` 4.3.1 (pour déployer le `.rc`) ;
  Newtonsoft.Json (déjà dans le projet, paquet 3.2.1).
- Module : .NET 8 ; NuGet `Com.Unity.Services.CloudCode.Core` 0.0.9, `Com.Unity.Services.CloudCode.Apis` 0.0.29,
  `Newtonsoft.Json` 13.0.3.

**Design :** `Docs/Design/PROGRESSION.md`, validé par Florent le 10 décembre 2026. Celui qui exécute ce plan lit aussi
le design.

## Contraintes globales

- **Branche :** `feature/progression`, partie d'`origin/experimental`. La pull request se fait vers `experimental`, sans
  relecture, et seulement sur demande.
- **Garde-fou n° 1 :** un commit par tâche, **seulement si Florent a donné son accord pour les commits de ce plan**.
  Sinon, on laisse les fichiers en l'état et on le signale. Jamais de push sans demande.
- **Garde-fou n° 3 :** avant d'écrire un `.cs` ou d'installer un paquet, on vérifie **seul, dans un appel à part**,
  que Unity n'est pas en mode Play (skill `unity-mcp`).
- **Garde-fou n° 4 :**
  - aucun test n'appelle Unity Gaming Services ;
  - l'éditeur et les builds de développement visent l'environnement `development`, jamais `production`.
- **Règles partagées :**
  - tout fichier sous `Assets/Froggy/Scripts/Progression/Regles/` n'a ni `using UnityEngine` ni `UnityEditor` ;
  - il est écrit en C# 9, et n'utilise que la bibliothèque standard (.NET Standard 2.1) et `Newtonsoft.Json` ;
  - son espace de noms est `Froggy.Progression`.
- **Noms :**
  - le code et les textes sont en français, comme le reste du projet ;
  - la monnaie s'appelle « cookies » à l'écran et `Cookies` dans le profil (`monnaie.cookies`) ;
  - une espèce s'écrit avec le nom de l'énum `Espece` (« Froggy », « Ouaouaron », « RainetteDuJapon », « Dendrobate ») ;
  - un mode s'écrit avec le nom de l'énum `ModeDeJeu` (« UnContreUn », « DeuxContreDeux », « TroisJoueurs »,
    « QuatreJoueurs »).
- **Valeurs du dépôt** (fichier `Assets/Froggy/Services/Progression.rc`, copiées du design, section 7) :

  | Clé | Valeur |
  |---|---|
  | `xp_par_niveau` | `[300,450,600,700,800,900,1000,1100,1150]` |
  | `xp_partie_finie` / `xp_premiere_victoire` | 50 / 100 |
  | `xp_bonus_place` | `[50,25,10,0]` |
  | `cookies_par_cookie_gagne` | 1 |
  | `cookies_partie_finie` / `cookies_victoire` / `cookies_premiere_victoire` | 5 / 10 / 50 |
  | `prix_espece` / `gains_contre_bots` | 2000 / 1.0 |
  | `quetes_par_jour` / `quetes_jour_max` / `heure_remise_utc` | 1 / 3 / 4 |
  | `duree_min_partie_s` / `cookies_max_par_partie` / `sacres_max_par_partie` | 90 / 40 / 6 |
  | `quetes_bienvenue` / `quetes_jour` / `quetes_semaine` | les quêtes du design, section 6 (JSON) |

- **Tests :**
  - ils vont dans `Assets/Froggy/Editor/Tests/`, espace de noms `Froggy.Outils.Tests`, avec NUnit ;
  - on les lance par `unity command test run --mode EditMode --filter Froggy.Outils.Tests.<Classe> --result-only`,
    dans l'éditeur ouvert ;
  - avant de dire qu'une tâche est finie, on lance toute la suite (`--mode EditMode --result-only`) : 0 échec.

## Points à surveiller à la relecture

Ce sont les cas les plus susceptibles de faire perdre quelque chose à un joueur. Chacun a son test dans la tâche
indiquée.

1. **Un profil illisible à cause d'une panne passagère** ne doit jamais être remplacé par un profil neuf. « Absent » et
   « erreur » ne se confondent pas (tâche 6, `PanneDeLecture_NeRemplacePasLeProfil`).
2. **Le même numéro de partie envoyé deux fois** (« Rejouer » rapide, nouvel essai du réseau) ne rapporte qu'une fois
   (tâche 6, `NumeroDejaUtilise_EstRefuse`).
3. **Une partie commencée avant l'heure de remise et finie après** compte pour le nouveau jour : quête du jour ajoutée,
   première victoire du nouveau jour (tâche 6, `FinApresRemise_CompteLeNouveauJour`).
4. **Une clé de Remote Config absente ou mal écrite** dans le tableau de bord reprend la valeur du dépôt, sans planter et
   sans mettre zéro (tâche 1, `CleMalEcrite_ReprendLaValeurDuDepot`).
5. **Le jeu hors ligne pendant une partie** n'affiche aucune erreur : l'écran de fin dit « Hors ligne », et « Rejouer »
   marche (tâche 11, `SansNumero_EtatHorsLigne`).

---

### Tâche 1 : les valeurs et les données

**Fichiers :**
- Créer : `Assets/Froggy/Services/Progression.rc`, par le menu **Assets ▸ Create ▸ Services ▸ Remote Config** (le format
  exact est écrit par le paquet, qu'on installe ici), puis remplir les clés des contraintes globales.
- Modifier : `Packages/manifest.json`, pour ajouter `com.unity.services.cloudcode` 2.10.4 et `com.unity.remote-config`
  4.3.1.
- Créer : `Assets/Froggy/Scripts/Progression/Regles/ValeursProgression.cs`, `FicheQuete.cs`, `Profil.cs`,
  `ResumePartie.cs`, `GainsPartie.cs`, `ProgressionJson.cs`.
- Test : `Assets/Froggy/Editor/Tests/ProgressionValeursTests.cs`.

**Interfaces produites :**

```csharp
public sealed class FicheQuete { public string Id, Genre, Texte, Mode, Espece; public int Objectif, Recompense; }
// Genre : "parties" | "victoires" | "podiums" | "cookies" | "sacres".
// Espece : null, un nom d'espèce, ou "*" (une espèce possédée, tirée au sort).
// Texte : modèle à afficher, avec {n} (objectif) et {espece}.

public sealed class ValeursProgression
{
    public int[] XpParNiveau, XpBonusPlace;
    public int XpPartieFinie, XpPremiereVictoire, CookiesParCookieGagne, CookiesPartieFinie, CookiesVictoire,
               CookiesPremiereVictoire, PrixEspece, QuetesParJour, QuetesJourMax, HeureRemiseUtc, DureeMinPartieS,
               CookiesMaxParPartie, SacresMaxParPartie;
    public float GainsContreBots;
    public FicheQuete[] QuetesBienvenue, QuetesJour, QuetesSemaine;
    public static ValeursProgression Lire(JObject entrees, ValeursProgression repli = null); // une clé absente ou mal écrite prend la valeur de repli
    public static ValeursProgression DepuisRc(string texteRc);  // lit l'objet des entrées du fichier .rc
}

public sealed class QueteEnCours { public string Id; public int Progres; public string Espece; }
public sealed class PartieOuverte { public string Numero; public DateTime DebutUtc; }

public sealed class Profil
{
    public const int VersionActuelle = 1;
    public int Version = VersionActuelle, Niveau = 1, XpDansNiveau, Cookies, Parties, Victoires;
    public List<string> Especes = new List<string> { "Froggy" };
    public bool BienvenueDonnee;
    public List<QueteEnCours> Bienvenue = new(), Jour = new();
    public QueteEnCours Semaine;
    public string DernierJour, DerniereSemaine, ChangementDuJour, PremiereVictoire; // "yyyy-MM-dd"
}

public sealed class ResumePartie
{ public string Numero, Mode, Espece; public int Joueurs, Bots, Place, Score, Sacres; public bool Victoire; }

public sealed class AvanceeQuete { public string Id, Texte; public int Progres, Objectif, Recompense; public bool Finie; }

public sealed class GainsPartie
{
    public bool Comptee; public string Refus;
    public int XpPartie, XpPlace, XpPremiereVictoire, CookiesGagnes, CookiesPartie, CookiesVictoire,
               CookiesPremiereVictoire, CookiesQuetes, NiveauAvant, NiveauApres;
    public int XpTotal => XpPartie + XpPlace + XpPremiereVictoire;
    public int CookiesTotal => CookiesGagnes + CookiesPartie + CookiesVictoire + CookiesPremiereVictoire + CookiesQuetes;
    public List<AvanceeQuete> Quetes = new();
    public Profil Profil;
}

public sealed class ReponseProfil
{ public Profil Profil; public int[] XpParNiveau; public int PrixEspece, HeureRemiseUtc; public FicheQuete[] Fiches;
  public DateTime MaintenantUtc; public string Erreur; }

public static class ProgressionJson
{
    public static string Ecrire(Profil p);  public static Profil LireProfil(string json); // null ou vide → null
    public static string Ecrire(object o);  public static T Lire<T>(string json);        // résumé, gains, réponse
}
```

Le JSON du profil suit **exactement** le schéma du design (section 8) : `monnaie.cookies`, `quetes.bienvenue`,
`quetes.jour`, `quetes.semaine`, etc. `LireProfil` convertit un profil plus ancien que `VersionActuelle`.

- [ ] **Étape 1 :** vérifier seul que Unity n'est pas en mode Play. Ajouter les deux paquets au manifeste, laisser Unity
      les importer, puis lire la console : 0 erreur de compilation.
- [ ] **Étape 2 :** créer `Progression.rc` par le menu, puis le remplir. Les trois réserves de quêtes reprennent le
      design mot pour mot :
  - le genre ;
  - l'objectif ;
  - la récompense ;
  - le filtre de mode ou d'espèce ;
  - le texte (« Joue {n} parties en 2v2 », « Gagne {n} cookies », « Joue {n} parties en {espece} »…).

  Les identifiants sont stables, préfixés `bienvenue_`, `jour_` ou `semaine_`.
- [ ] **Étape 3 : écrire les tests qui échouent.**

```csharp
[Test] public void FichierDuDepot_DonneLesValeursDuDesign()
{   var v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
    Assert.AreEqual(new[] { 300, 450, 600, 700, 800, 900, 1000, 1100, 1150 }, v.XpParNiveau);
    Assert.AreEqual(2000, v.PrixEspece); Assert.AreEqual(5, v.CookiesPartieFinie); Assert.AreEqual(1, v.QuetesParJour);
    Assert.AreEqual(5, v.QuetesBienvenue.Length); Assert.AreEqual(9, v.QuetesJour.Length); Assert.AreEqual(3, v.QuetesSemaine.Length);
    Assert.AreEqual(1500, v.QuetesBienvenue.Sum(q => q.Recompense)); }
[Test] public void CleMalEcrite_ReprendLaValeurDuDepot()   // xp_par_niveau = "pas du json", prix_espece absent
{ /* Lire(entrees, repli) → XpParNiveau et PrixEspece == ceux du repli */ }
[Test] public void Profil_AllerRetour_GardeTout()          // tous les champs, dont les quêtes avec espèce
[Test] public void Profil_JsonSuitLeSchemaDuDesign()      // JObject.Parse(Ecrire(p))["monnaie"]["cookies"] == p.Cookies, ["quetes"]["jour"][0]["progres"]
[Test] public void ProfilVide_RendNull()                  // LireProfil(null) et LireProfil("") == null
[Test] public void ProfilSansVersion_EstConvertiEnVersion1()
```

- [ ] **Étape 4 :** lancer `--filter Froggy.Outils.Tests.ProgressionValeursTests`. Attendu : ÉCHEC, les classes
      n'existent pas.
- [ ] **Étape 5 :** écrire les classes. Pour le JSON, utiliser `JObject` ou des attributs `[JsonProperty]`, ce qui garde
      les noms du schéma.
- [ ] **Étape 6 :** relancer. Attendu : tout passe.
- [ ] **Étape 7 :** commit (voir les contraintes globales), avec le message « Progression : valeurs du dépôt et format
      du profil ».

### Tâche 2 : le calendrier et les niveaux

**Fichiers :** `Regles/ReglesCalendrier.cs` et `Regles/ReglesNiveaux.cs`. Test : `NiveauxTests.cs`.

**Interfaces produites :**

```csharp
public static class ReglesCalendrier
{
    public static string Jour(DateTime utc, int heureRemiseUtc);      // date du jour de jeu, "yyyy-MM-dd"
    public static string Semaine(DateTime utc, int heureRemiseUtc);   // le lundi de ce jour de jeu
    public static int JoursEntre(string avant, string apres);
    public static TimeSpan AvantProchainJour(DateTime utc, int heureRemiseUtc);
}
public static class ReglesNiveaux
{
    public static int Palier(int niveau, int[] xpParNiveau);           // XP pour passer de niveau à niveau + 1 ; au-delà de la liste, le dernier palier
    public static (int niveau, int xpDansNiveau) Ajouter(int niveau, int xpDansNiveau, int xp, int[] xpParNiveau);
}
```

- [ ] **Étape 1 : tests.**
  - `Jour(2026-12-10 03:59 UTC, 4) == "2026-12-09"` ;
  - `Jour(… 04:00 UTC, 4) == "2026-12-10"` ;
  - `Semaine` d'un dimanche à 23 h UTC rend le lundi précédent ;
  - `Palier(1) == 300`, `Palier(9) == 1150`, `Palier(40) == 1150` ;
  - `Ajouter(1, 250, 100) == (2, 50)` ;
  - `Ajouter(1, 0, 7000) == (10, 0)` ;
  - `Palier_ChangePlusBas_LeJoueurMonteSansRienPerdre` : `Ajouter(3, 500, 0, paliers où Palier(3) == 400) == (4, 100)`.
- [ ] **Étape 2 :** lancer. Attendu : ÉCHEC.
- [ ] **Étape 3 :** écrire le code. `Ajouter` boucle tant que l'XP dans le niveau atteint le palier ; il ne descend
      jamais de niveau.
- [ ] **Étape 4 :** lancer. Attendu : tout passe. Commit « Progression : jours de jeu et niveaux ».

### Tâche 3 : les gains d'une partie

**Fichier :** `Regles/ReglesGains.cs`. Test : `GainsTests.cs`.

**Interfaces :**
- Utilise : `ReglesNiveaux.Ajouter`.
- Produit :

```csharp
public static class ReglesGains
{
    public static bool ParEquipesOuDuel(string mode);                  // "DeuxContreDeux" ou "UnContreUn"
    public static GainsPartie Calculer(ResumePartie r, Profil p, ValeursProgression v, string jour); // ne modifie rien
    public static void Appliquer(GainsPartie g, Profil p, string jour, ValeursProgression v); // XP et niveau, cookies, PremiereVictoire, Parties, Victoires ; g.NiveauAvant et g.NiveauApres
}
```

**Les règles :**
- XP : `XpPartieFinie`, plus un bonus de place, plus la première victoire.
- Bonus de place :
  - en chacun pour soi : `XpBonusPlace[Place - 1]` ;
  - en 2v2 et en 1v1 : `XpBonusPlace[0]` pour une victoire, sinon 0.
- Cookies : `Score × CookiesParCookieGagne`, plus `CookiesPartieFinie`, plus `CookiesVictoire` en cas de victoire,
  plus la première victoire du jour.
- La première victoire compte si `r.Victoire` est vrai et que `p.PremiereVictoire` n'est pas le jour en cours.
- Si `r.Bots > 0`, tout est multiplié par `GainsContreBots` et arrondi à l'entier le plus proche (0,5 vers le haut).

- [ ] **Étape 1 : tests.**
  - `Premier_A4_SansBots` : place 1, score 8, victoire, première du jour → XP 50 + 50 + 100 = 200 ; cookies
    8 + 5 + 10 + 50 = 73.
  - `Quatrieme_A4` : place 4, score 0 → XP 50, cookies 5.
  - `DeuxContreDeux_Perdant` : place 2, pas de victoire → bonus de place 0.
  - `Duel_Gagnant` : bonus de place de 50.
  - `DeuxiemeVictoireDuJour_SansBonus` : `p.PremiereVictoire == jour`, donc pas de +100 XP ni de +50 cookies.
  - `ContreBots_Multiplicateur` : `GainsContreBots = 0.5`, place 1, score 3 → XP 100 (au lieu de 200), cookies
    `round(0.5 × 68) = 34`.
  - `Appliquer_FaitMonterDeNiveau` : niveau 1 à 250 XP, gain de 100 → niveau 2, `NiveauAvant 1`, `NiveauApres 2`, et
    `Cookies` augmente de `CookiesTotal`.
- [ ] **Étape 2 :** lancer. Attendu : ÉCHEC. **Étape 3 :** écrire le code. **Étape 4 :** lancer. Attendu : tout passe.
      Commit « Progression : gains d'une partie ».

### Tâche 4 : les quêtes

**Fichier :** `Regles/ReglesQuetes.cs`. Test : `QuetesTests.cs`.

**Interfaces :**
- Utilise : `ReglesCalendrier`, `ReglesGains.ParEquipesOuDuel`.
- Produit :

```csharp
public static class ReglesQuetes
{
    public static FicheQuete Fiche(string id, ValeursProgression v);   // cherche dans les trois réserves
    public static void Echoir(Profil p, ValeursProgression v, DateTime utc, Random alea);
    public static int Compte(FicheQuete f, QueteEnCours q, ResumePartie r);
    public static List<AvanceeQuete> Avancer(Profil p, ResumePartie r, ValeursProgression v); // les quêtes finies sont retirées et leur récompense ajoutée à p.Cookies
    public static bool Changer(Profil p, int index, ValeursProgression v, string jour, Random alea);
    public static QueteEnCours Tirer(FicheQuete[] reserve, Profil p, ICollection<string> idsExclus, Random alea); // null si plus rien à tirer
}
```

**Les règles d'`Echoir`** (design, section 6) :
- Bienvenue :
  - si `!BienvenueDonnee`, toute la réserve de bienvenue est donnée, puis `BienvenueDonnee = true`.
- Jour :
  - si `DernierJour == null` (nouveau profil), on tire des quêtes jusqu'à `QuetesJourMax` ;
  - sinon, on ajoute `min(JoursEntre × QuetesParJour, QuetesJourMax − Jour.Count)` quêtes ;
  - dans les deux cas, `DernierJour` passe au jour en cours.
- Semaine :
  - si la semaine a changé, ou si `Semaine == null`, on tire une nouvelle quête de la semaine (l'ancienne est
    remplacée, finie ou non).

**Les règles de `Compte`** : on renvoie 0 si le filtre de mode ou d'espèce ne correspond pas au résumé. Sinon, selon le
genre :
- `parties` : 1 ;
- `victoires` : 1 en cas de victoire ;
- `podiums` : 1 si la place est au plus 2 en chacun pour soi, ou si c'est une victoire en 2v2 ou en 1v1 ;
- `cookies` : le score ;
- `sacres` : le nombre de cookies sacrés attrapés.

**Les règles de `Tirer`** :
- une fiche dont l'espèce n'est pas possédée est exclue ;
- une fiche avec l'espèce `"*"` reçoit une espèce possédée tirée au sort ;
- deux quêtes de même id ne se tiennent jamais en même temps.

- [ ] **Étape 1 : tests.**
  - `NouveauProfil_Recoit5Bienvenue3Jour1Semaine`.
  - `UnJourPlusTard_UneQueteDePlus_JusquA3` : 3 quêtes du jour, on en finit 2, on avance d'un jour → 2 ; avancer de
    trois jours → 3, jamais plus.
  - `ModeleReglable_TroisParJour` : avec `QuetesParJour = 3`, après un jour, on revient à 3.
  - `NouvelleSemaine_RemplaceLaQueteDeLaSemaine`.
  - `EspeceEtoile_AvecSeulementFroggy_DonneFroggy`.
  - `EspeceNonPossedee_JamaisTiree` : une fiche « Dendrobate » n'est jamais tirée par un profil qui ne la possède pas
    (200 tirages).
  - `Changer_UneFoisParJour` : le deuxième appel du même jour rend `false`, et la quête ne change pas.
  - `Changer_ReserveEpuisee_RendFalse`.
  - `Avancer_QueteFinie_RapporteEtLibere` : « Joue 3 parties » à 2/3, une partie → finie, +50 cookies, retirée de
    `Jour`, et une `AvanceeQuete` avec `Finie = true`.
  - `Avancer_FiltreDeMode` : une quête 2v2 n'avance pas pour une partie à 4.
- [ ] **Étapes 2 à 4 :** échec, code (le tirage passe par `alea` seulement), succès. Commit « Progression : quêtes de
      bienvenue, du jour et de la semaine ».

### Tâche 5 : la boutique et le contrôle du résumé

**Fichiers :** `Regles/ReglesBoutique.cs` et `Regles/ControleResume.cs`. Test : `BoutiqueControleTests.cs`.

**Interfaces produites :**

```csharp
public static class ReglesBoutique
{
    public static readonly string[] Especes = { "Froggy", "Ouaouaron", "RainetteDuJapon", "Dendrobate" };
    public static string Refus(Profil p, string espece, ValeursProgression v); // null si permis, sinon "inconnue", "déjà possédée" ou "pas assez de cookies"
    public static void Debloquer(Profil p, string espece, ValeursProgression v); // retire PrixEspece, ajoute l'espèce
}
public static class ControleResume
{
    public const int AgeMaxPartieS = 600;
    public static string Refus(ResumePartie r, PartieOuverte ouverte, DateTime utc, ValeursProgression v); // null si accepté
    public static ResumePartie Normaliser(ResumePartie r, Profil p); // une espèce non possédée devient "Froggy"
}
```

Une espèce ajoutée à l'énum `Espece` doit aussi l'être à `ReglesBoutique.Especes`. Un test le vérifie, en comparant
avec `Enum.GetNames(typeof(Espece))`.

`Refus` rejette :
- un numéro absent ou différent de celui de la partie ouverte ;
- une partie de moins de `DureeMinPartieS` secondes, ou de plus de `AgeMaxPartieS` ;
- un nombre de joueurs hors de 2 à 4, ou un nombre de bots hors de 0 à `Joueurs − 1` ;
- une place hors de 1 à `Joueurs` ;
- un score hors de 0 à `CookiesMaxParPartie`, ou des cookies sacrés hors de 0 à `SacresMaxParPartie`.

- [ ] **Étape 1 : tests.**
  - `Debloquer_2000_RetireEtAjoute`.
  - `PasAssezDeCookies` : 1 999 cookies → refusé.
  - `DejaPossedee`.
  - `EspecesDeLaBoutique_SuiventLEnum`.
  - Un test par cas de refus.
  - `ResumeCorrect_Accepte`.
  - `EspeceNonPossedee_DevientFroggy`.
- [ ] **Étapes 2 à 4 :** échec, code, succès. Commit « Progression : déblocage des espèces et bornes du résumé ».

### Tâche 6 : le service, qui enchaîne les règles

**Fichier :** `Regles/ServiceProgression.cs`. Test : `ServiceProgressionTests.cs`, avec un faux stockage en mémoire.

**Interfaces :**
- Utilise : tout ce qui précède.
- Produit :

```csharp
public interface IStockageProgression
{   // LireProfil rend null si le joueur n'a pas de profil, et lève une exception en cas de panne (jamais null pour une panne)
    Task<Profil> LireProfil(); Task EcrireProfil(Profil p);
    Task<PartieOuverte> LirePartieOuverte(); Task EcrirePartieOuverte(PartieOuverte p); // null efface
}
public sealed class ServiceProgression
{
    public const string Production = "production";
    public ServiceProgression(IStockageProgression stockage, ValeursProgression v, Func<DateTime> maintenantUtc, string environnement, Random alea);
    public Task<ReponseProfil> Profil();                       // crée le profil si absent, Echoir, écrit, rend la réponse
    public Task<string> CommencerPartie();                     // nouveau numéro (Guid "N"), écrit la partie ouverte
    public Task<GainsPartie> FinirPartie(ResumePartie r);      // Refus → Comptee=false ; sinon Normaliser, Echoir, Calculer, Appliquer, Avancer, écrire, effacer la partie ouverte
    public Task<ReponseProfil> ChangerQuete(int index);
    public Task<ReponseProfil> DebloquerEspece(string espece); // Erreur = la raison du refus
    public Task<ReponseProfil> OutilsDev(string action, int valeur); // "cookies" (+valeur), "zero", "jour", "semaine" ; en production : Erreur, sans rien écrire
}
```

La réponse porte le profil, les valeurs d'affichage (`XpParNiveau`, `PrixEspece`, `HeureRemiseUtc`) et **toutes** les
fiches (`Fiches`), pour écrire les textes des quêtes.

- [ ] **Étape 1 : tests.**
  - `PremierAppel_CreeEtEcritLeProfil`.
  - `PanneDeLecture_NeRemplacePasLeProfil` : le faux stockage lève une exception → l'exception remonte, et
    `EcrireProfil` n'a jamais été appelé.
  - `PartieComplete` : `CommencerPartie`, on avance l'horloge de 150 s, puis `FinirPartie` → `Comptee`, profil écrit,
    partie ouverte effacée.
  - `NumeroDejaUtilise_EstRefuse` : un deuxième `FinirPartie` avec le même numéro → `Comptee == false`, et le profil
    reste le même.
  - `PartieTropCourte_EstRefusee` : 30 s.
  - `FinApresRemise_CompteLeNouveauJour` : on commence à 03:58 UTC et on finit à 04:01 UTC ; le jour d'avant avait
    déjà sa première victoire → la victoire rapporte la première victoire du nouveau jour, et une quête du jour s'est
    ajoutée.
  - `Debloquer_SansAssez_Erreur`.
  - `OutilsDev_EnProduction_Refuse` : rien n'est écrit.
  - `OutilsDev_Jour_AjouteUneQuete`.
- [ ] **Étapes 2 à 4 :** échec, code, succès. Commit « Progression : service qui enchaîne les règles ».

### Tâche 7 : le rythme, et la colonne du simulateur

**Fichiers :**
- Test : `RythmeProgressionTests.cs`.
- Modifier : `Assets/Froggy/Editor/Equilibrage/BilanParties.cs` (dans la boucle des parties et dans les `Ajouter`) et
  `Docs/Equilibrage/EQUILIBRAGE.md` (une ligne dans le tableau des mesures).
- Test : ajouter une assertion à `EquilibrageTests.cs`.

**Le joueur moyen** passe par `ServiceProgression` (tâche 6), avec un faux stockage et une fausse horloge :
- 20 parties par heure, soit 3 min par partie, sans bots ;
- quatre parties sur cinq à 4 joueurs, la cinquième en 2v2 (gagnée une fois sur deux). Sans 2v2, la quête de
  bienvenue « joue une partie en 2v2 » ne se finirait jamais ;
- à 4 joueurs, les places reviennent dans l'ordre 1, 2, 3, 4, avec un score de 8, 5, 3, puis 2 (moyenne 4,5,
  l'hypothèse du design) ;
- un cookie sacré attrapé toutes les 4 parties ;
- une heure de jeu par jour.

- [ ] **Étape 1 : tests.**
  - `Niveau10_Entre90Et110Parties`.
  - `PremiereEspece_Entre45Et75Minutes` : c'est la première partie après laquelle `Cookies >= 2000`.
  - `EspecesSuivantes_Entre4Et6Heures` : on débloque, on rejoue, on mesure.
- [ ] **Étape 2 :** lancer.
  - Si un test échoue alors que le code est juste, ce sont les **valeurs** du `.rc` qui sont en cause, pas le test.
    On le signale à Florent avant de toucher à un chiffre (contraintes globales).
  - Si tout passe, on continue.
- [ ] **Étape 3 :** dans `BilanParties`, ajouter la ligne
      `Ajouter("moyen", "Cookies d'un joueur en fin de partie (moyenne)", moyen / P, "0.0")`, avec
      `moyen += total / (float)n` par partie. Le test vérifie que la valeur est comprise entre 0 et « Cookies du
      gagnant ».
- [ ] **Étape 4 :** lancer `dotnet run -c Release` dans `Tools/equilibrage`, sur la série par défaut.
  - Noter la moyenne mesurée dans `EQUILIBRAGE.md`.
  - **Si elle s'écarte de 4,5 de plus de 1**, le dire à Florent : le rythme du design se recalcule, mais un chiffre
    ne se change pas sans son accord.
- [ ] **Étape 5 :** commit « Progression : test du rythme, cookies moyens en fin de partie au simulateur ».

### Tâche 8 : le module Cloud Code

**Fichiers à créer :**
- `Tools/services/ModuleProgression/ModuleProgression.sln`.
- `Tools/services/ModuleProgression/ModuleProgression/ModuleProgression.csproj`. Il contient :
  - `net8.0`, `LangVersion 9` ;
  - les références NuGet des contraintes globales ;
  - `<Compile Include="../../../../Assets/Froggy/Scripts/Progression/Regles/*.cs" />` ;
  - `<EmbeddedResource Include="../../../../Assets/Froggy/Services/Progression.rc" LogicalName="Progression.rc" />`.
- `ModuleConfig.cs` : il implémente `ICloudCodeSetup` et enregistre `GameApiClient.Create()`.
- `StockageCloudSave.cs` : `IStockageProgression`.
- `ValeursRemoteConfig.cs`.
- `PointsDEntree.cs`.
- `Assets/Froggy/Services/ModuleProgression.ccmr`, créé par le menu **Assets ▸ Create ▸ Services ▸ Cloud Code C# Module
  Reference** et pointé sur le `.sln`.

**Les API, lues dans les DLL du NuGet 0.0.29 le 10 décembre 2026** (une sonde par réflexion) :

```csharp
// api.CloudSaveData (ICloudSaveDataApi)
GetProtectedItemsAsync(IExecutionContext ctx, string accessToken, string projectId, string playerId, List<string> keys = null, string after = null, CancellationToken ct = default)
SetProtectedItemAsync (IExecutionContext ctx, string accessToken, string projectId, string playerId, SetItemBody body = null, CancellationToken ct = default)
GetPrivateItemsAsync / SetPrivateItemAsync : mêmes paramètres
// api.RemoteConfigSettings (IRemoteConfigSettingsApi)
AssignSettingsGetAsync(IExecutionContext ctx, string accessToken, string projectId, string environmentId = null, string configType = null, List<string> key = null, List<string> type = null, CancellationToken ct = default)
// IExecutionContext : ProjectId, PlayerId, EnvironmentId, EnvironmentName, AccessToken, ServiceToken
```

**Les choix :**
- **Le profil :** élément Protected `profil`. On le lit et on l'écrit avec `ctx.ServiceToken`, car seul le serveur
  écrit en Protected (à confirmer au premier déploiement).
- **La partie ouverte :** élément Private `partieOuverte`, effacé en écrivant `null`.
- **L'écriture concurrente :** on écrit avec le `writeLock` reçu à la lecture, pour qu'un appel concurrent échoue au
  lieu d'écraser l'autre.
- **Les valeurs :** les entrées de Remote Config passent dans `ValeursProgression.Lire(entrees, repli)`, avec comme
  repli le `.rc` embarqué.
- **Les points d'entrée** sont `[CloudCodeFunction("Profil")]`, `CommencerPartie`, `FinirPartie(string resume)`,
  `ChangerQuete(int index)`, `DebloquerEspece(string espece)` et `OutilsDev(string action, int valeur)`.
  - Chacun construit un `ServiceProgression` avec `ctx.EnvironmentName`, `DateTime.UtcNow` et un `Random` neuf.
  - Chacun rend `ProgressionJson.Ecrire(…)` en texte.
  - La classe des points d'entrée reçoit `IGameApiClient` dans son constructeur. Vérifier, dans la doc des modules,
    comment injecter `IExecutionContext` dans une fonction.

- [ ] **Étape 1 :** `dotnet build Tools/services/ModuleProgression/ModuleProgression.sln`. Attendu : 0 erreur.
- [ ] **Étape 2 :** `dotnet publish Tools/services/ModuleProgression/ModuleProgression/ModuleProgression.csproj -c Release -r linux-x64 -p:PublishReadyToRun=true`.
      Attendu : réussite. C'est la forme qu'exige Cloud Code.
- [ ] **Étape 3 :** vérifier qu'aucun fichier de `Regles/` ne fait échouer la compilation du module : un `UnityEngine`
      oublié échoue ici. Ajouter `Tools/services/**/bin/` et `obj/` au `.gitignore`.
- [ ] **Étape 4 :** commit « Progression : module Cloud Code ».

### Tâche 9 : une seule connexion aux services, et son environnement

**Fichiers :**
- Créer : `Assets/Froggy/Scripts/Reseau/ServicesFroggy.cs`.
- Modifier : `Assets/Froggy/Scripts/Reseau/Salon/RelaisSalon.cs`. `Connecter` délègue à `ServicesFroggy`, et
  `ProfilDeCetteFenetre` y déménage.
- Test : `EnvironnementServicesTests.cs`.

**Interfaces produites :**

```csharp
public static class ServicesFroggy
{
    public const string Developpement = "development", Production = "production";
    public static string EnvironnementPour(bool buildDeDeveloppement); // true (éditeur ou build de développement) → "development"
    public static string Environnement => EnvironnementPour(Debug.isDebugBuild);
    public static string Erreur { get; }
    public static Task<bool> Connecter(); // InitializeAsync une fois (SetEnvironmentName + profil de fenêtre), puis connexion anonyme
}
```

- [ ] **Étape 1 : tests.**
  - `Editeur_ViseDevelopment` : `EnvironnementPour(true) == "development"`.
  - `BuildDeSortie_ViseProduction`.
  - `DansLEditeur_JamaisProduction` : `Assert.AreNotEqual("production", ServicesFroggy.Environnement)`.
- [ ] **Étapes 2 à 4 :** échec, code, succès.
- [ ] **Étape 5 :** relancer les tests du salon (`--filter Froggy.Outils.Tests.SalonTests`). Attendu : tout passe.
      Commit « Services : une connexion pour tout le jeu, dans l'environnement development hors des builds de sortie ».

### Tâche 10 : le client de la progression

**Fichiers :**
- `Assets/Froggy/Scripts/Progression/ClientProgression.cs` ;
- `ProfilJoueur.cs` ;
- `ConstructeurResume.cs` (C# pur, mais côté jeu : il peut utiliser `Espece`, `ModeDeJeu` et `ReglesEquipes`).

Test : `ConstructeurResumeTests.cs`.

**Interfaces :**
- Utilise : `ServicesFroggy.Connecter`, `ProgressionJson`.
- Produit :

```csharp
public static class ClientProgression
{
    public const string Module = "ModuleProgression";
    // chacun appelle CloudCodeService.Instance.CallModuleEndpointAsync<string>(Module, fonction, args) et rend null s'il échoue (journal, sans exception)
    public static Task<ReponseProfil> Profil();  public static Task<string> CommencerPartie();
    public static Task<GainsPartie> FinirPartie(ResumePartie r);  public static Task<ReponseProfil> ChangerQuete(int index);
    public static Task<ReponseProfil> DebloquerEspece(string espece);  public static Task<ReponseProfil> OutilsDev(string action, int valeur);
}
public static class ProfilJoueur
{
    public static ReponseProfil Actuel { get; }    // null tant qu'aucune réponse
    public static bool EnLigne { get; }
    public static event Action Change;
    public static Task Rafraichir();               // appelé au lancement du menu et à chaque retour au menu
    public static void Recevoir(ReponseProfil r);  // aussi après FinirPartie (avec g.Profil)
}
public static class ConstructeurResume
{
    public static ResumePartie Construire(string numero, ModeDeJeu mode, IReadOnlyList<(int joueur, int points)> scores,
        int local, bool victoire, int bots, Espece espece, int sacres);
    // place = 1 + le nombre de joueurs qui ont strictement plus de points (ex aequo : la meilleure place) ;
    // en 2v2 et en 1v1 : 1 en cas de victoire, sinon 2 ; Score = les points du joueur local
}
```

Vérifier la signature de `CallModuleEndpointAsync` dans le paquet 2.10.4 installé, avant d'écrire l'appel.

- [ ] **Étape 1 : tests.**
  - `ChacunPourSoi_PlaceParPoints` : scores (1:8, 2:5, 3:5, 4:2), le joueur 3 → place 2.
  - `DeuxContreDeux_Victoire_Place1`.
  - `ScoreDuLocal`.
- [ ] **Étapes 2 à 4 :** échec, code, succès. Commit « Progression : client, profil du joueur et résumé de partie ».

### Tâche 11 : le suivi de la partie et le panneau des gains

**Fichiers :**
- Créer : `Assets/Froggy/Scripts/Progression/SuiviPartie.cs`. Il s'installe seul en jeu, comme `EquipeurSons`.
- Créer : `Assets/Froggy/Scripts/Interface/ContenuProgression.cs`, en C# pur, qui écrit tous les textes de la
  progression.
- Modifier : `Assets/Froggy/Scripts/Interface/VueHud.cs` (`ConstruireFin` et `MontrerFin`).
- Tests : `SuiviPartieTests.cs` et `ContenuProgressionTests.cs`.

**Interfaces produites :**

```csharp
public enum EtatGains { Aucun, Calcul, Recus, HorsLigne }
public sealed class SuiviPartie : MonoBehaviour
{
    public static EtatGains Etat { get; }  public static GainsPartie Derniers { get; }  public static event Action Change;
    public static EtatGains EtatFin(string numero, GainsPartie reponse); // pur : pas de numéro → HorsLigne ; réponse nulle → HorsLigne ; sinon Recus
}
public static class ContenuProgression
{
    public static string Barre(int xpDansNiveau, int palier);            // "320 / 600 XP"
    public static string Niveau(int niveau);                             // "Niveau 4"
    public static string TexteQuete(FicheQuete f, QueteEnCours q);       // "{n}" et "{espece}" remplacés ; espèce par son nom affiché (ContenuEspeces)
    public static string ProchaineQuete(TimeSpan avant, int nombre, int max); // "Nouvelle quête dans 9 h (3 au plus)" ; à 3 : ""
    public static List<string> LignesGains(GainsPartie g);               // l'écran de fin, dans l'ordre du design
    public const string HorsLigneAccueil = "Hors ligne : les parties ne rapportent rien";
    public const string HorsLigneFin = "Hors ligne : cette partie ne rapporte rien";
    public const string Calcul = "Calcul des gains…";
    public const string NonComptee = "Partie non comptée";
}
```

**Ce que fait `SuiviPartie` :**
- À `PartieCommencee`, il demande un numéro.
- Pendant la partie, il compte les `CookieSacre` dont l'auteur est la Froggy de cette machine, c'est-à-dire celle dont le
  `PlayerInput` est allumé.
- À `PartieFinie`, il construit le résumé et appelle `FinirPartie`.
  - Les scores, le joueur local et le gagnant se lisent dans l'état photographié par `HudPartie` : la même source que
    le HUD, en solo comme en ligne.
  - Le mode vient de `Modes.Choisi`, et vaut `QuatreJoueurs` s'il est nul.
  - Le nombre de bots vient de `BotsPartie`, et l'espèce de `ChoixEspece.Locale`.
  - En ligne, chez un « Miroir », vérifier que `CookieSacre` arrive. Sinon, compter à partir de `CookieSacreReseau`
    (design, section 8).
- « Rejouer » remet `Etat` à `Aucun`.

- [ ] **Étape 1 : tests.**
  - `SansNumero_EtatHorsLigne` : `EtatFin(null, null) == HorsLigne`.
  - `ReponseNulle_EtatHorsLigne`.
  - `Reponse_EtatRecus`.
  - `LignesGains_PremierAvecTout` : les gains de `Premier_A4_SansBots`, une quête finie et un niveau passé donnent les
    lignes « +200 XP », « Niveau 4 → 5 ! », « +8 gagnés », « +5 partie », « +10 victoire », « +50 1ʳᵉ du jour » et
    « Gagne 20 cookies ✔ +50 ».
  - `LignesGains_NonComptee` : `NonComptee`.
  - `Barre` et `ProchaineQuete`.
- [ ] **Étapes 2 à 4 :** échec, code, succès.
- [ ] **Étape 5 :** dans `VueHud`, ajouter un panneau des gains sous le titre de fin.
  - Il affiche `Calcul`, `HorsLigneFin` ou `LignesGains` selon `SuiviPartie.Etat`.
  - « Rejouer » garde le focus et sa place.
  - Le style est celui de `FabriqueMenu`.
- [ ] **Étape 6 :** relancer `HudPartieTests` et `PartieJardinTests`. Attendu : tout passe. Commit « Progression :
      suivi de partie et gains sur l'écran de fin ».

### Tâche 12 : l'accueil et l'écran des quêtes

**Fichiers :**
- Modifier : `Assets/Froggy/Scripts/Interface/EcranMenu.cs`, pour ajouter `Ecran.Quetes` **à la fin** de l'énum.
- Modifier : `MenuPrincipal.cs` (l'en-tête de l'accueil, `ConstruireEcrans`, `Afficher`, `ProfilJoueur.Rafraichir`
  au retour au menu).
- Créer : `Assets/Froggy/Scripts/Interface/EcranQuetes.cs`.
- Test : `MenusTests.cs` (ajouts).

**Ce qui est attendu** (design, section 5 ; textes de `ContenuProgression`) :
- **L'en-tête :**
  - en ligne, il affiche le niveau, la barre d'XP, le solde de cookies (avec l'icône du cookie de l'arène) et le
    bouton « Quêtes (N) » ;
  - hors ligne, il n'affiche que `HorsLigneAccueil`.
- **`EcranQuetes` :**
  - trois sections : Bienvenue (cachée quand il n'y en a plus), Du jour, De la semaine ;
  - un bouton « Changer » par quête du jour, éteint une fois le changement du jour utilisé ;
  - le temps restant avant la prochaine quête ;
  - la souris comme la manette, avec un `PremierFocus` ;
  - `Retour()` ramène à l'accueil.

- [ ] **Étape 1 : tests.**
  - `EcranQuetes_SeConstruit_AvecPremierFocus`, sur le modèle des tests d'écran existants de `MenusTests`.
  - `EnTete_HorsLigne_AfficheLeMessage` : avec `ProfilJoueur.Actuel == null`.
  - `Ecran_QuetesEnDernier` : la valeur de `Ecran.Quetes` est la plus grande de l'énum.
- [ ] **Étapes 2 à 4 :** échec, code, succès. Commit « Progression : en-tête de l'accueil et écran des quêtes ».

### Tâche 13 : les espèces à débloquer

**Fichiers :**
- Créer : `Assets/Froggy/Scripts/Progression/AccesEspeces.cs` et `Assets/Froggy/Scripts/Progression/VersionProgression.cs`
  (sur le modèle de `VersionEspeces`).
- Créer : `Assets/Froggy/Editor/MenuProgression.cs`, pour le menu **Froggy ▸ Progression ▸ Espèces libres**.
- Modifier : `EcranEspeces.cs`, pour le cadenas, le prix et « Débloquer » avec une confirmation.
- Modifier : `EcranSalleAttente.cs`, pour qu'on ne puisse pas choisir une espèce verrouillée.
- Test : `AccesEspecesTests.cs`.

**Interfaces produites :**

```csharp
public static class VersionProgression
{   public static bool EspecesLibres { get; set; }   // EditorPrefs, vrai par défaut dans l'éditeur ; toujours faux dans un build
    public static bool EspecesLibresSession { get; set; } // menu de debug, pour la session ; n'écrit rien
    public static event Action Change; }
public static class AccesEspeces
{
    public static bool Possede(Espece e, Profil p, bool libres); // libres, ou Froggy, ou dans p.Especes
    public static bool Possede(Espece e);                        // avec ProfilJoueur.Actuel et les deux bascules ; hors ligne, seulement Froggy
}
```

- [ ] **Étape 1 : tests.**
  - `Froggy_ToujoursPossedee`.
  - `EspeceAchetee_Possedee`.
  - `Libres_ToutPossede`.
  - `SansProfil_SeulementFroggy`.
  - `Bots_NeSontPasConcernes` : `BotsPartie` tire toujours parmi les 4 espèces, il suffit de vérifier qu'il n'appelle
    pas `AccesEspeces`.
- [ ] **Étapes 2 à 4 :** échec, code, succès.
- [ ] **Étape 5 :** relancer `EspecesTests` et `MenusTests`. Attendu : tout passe. Commit « Progression : espèces à
      débloquer, espèces libres commutables ».

### Tâche 14 : la section « Progression » du menu de debug

**Fichier :** `Assets/Froggy/Scripts/Cameras/MenuCamera.cs`, une section de plus après « Boîtes à objets ».
Test : `MenuCameraTests.cs` (ajout).

**Ce que contient la section :**
- la case « Espèces libres (session) », reliée à `VersionProgression.EspecesLibresSession` ;
- les boutons « +2000 cookies », « Profil à zéro », « Jour suivant » et « Semaine suivante », qui appellent
  `ClientProgression.OutilsDev` puis `ProfilJoueur.Recevoir`. Ces boutons ne s'affichent que si
  `ServicesFroggy.Environnement == "development"`.

- [ ] **Étape 1 : test.** `SectionProgression_PresenteDansLeDebug`, sur le modèle des tests des autres sections.
- [ ] **Étapes 2 à 4 :** échec, code, succès. Commit « Progression : outils d'essai dans le menu de debug ».

### Tâche 15 : le mode d'emploi, AGENTS.md et la suite complète

**Fichiers :**
- Créer : `Docs/Services/PROGRESSION.md`. Il explique :
  - ce qu'un humain fait chez Unity (créer `development`, activer Cloud Save, Cloud Code et Remote Config) ;
  - comment déployer par **Services ▸ Deployment** (le `.rc` et le `.ccmr`) ;
  - comment changer un chiffre ;
  - le **piège du `.rc`** : une valeur changée dans le tableau de bord est écrasée au prochain déploiement ;
  - comment ajouter une quête (une fiche de plus dans le `.rc`, sans nouvelle version, si le genre existe) ;
  - les outils d'essai.
- Modifier : `AGENTS.md`, un paragraphe « Progression » dans « La technique », au même format que les autres :
  - où sont les règles ;
  - les règles partagées sans `UnityEngine` ;
  - qui écrit le profil ;
  - les environnements ;
  - « un nouveau genre de quête s'ajoute à `ReglesQuetes.Compte` et au design » ;
  - « une espèce nouvelle s'ajoute à `ReglesBoutique.Especes` ».

- [ ] **Étape 1 :** lancer toute la suite EditMode. Attendu : 0 échec, et le nombre de tests est en hausse.
- [ ] **Étape 2 :** reconstruire le module (tâche 8, étapes 1 et 2). Attendu : réussite.
- [ ] **Étape 3 :** commit « Progression : mode d'emploi et AGENTS.md ».

### Tâche 16 : l'essai en ligne, avec un humain

Rien à coder. Cette tâche se fait **après l'accord de Florent**, par quelqu'un qui a accès au projet Unity Cloud.

- [ ] **Étape 1 :**
  - créer l'environnement `development` ;
  - activer Cloud Save, Cloud Code et Remote Config ;
  - déployer le `.rc` et le `.ccmr` vers `development` par la fenêtre *Deployment*.
- [ ] **Étape 2 :** dans l'éditeur, jouer une partie solo jusqu'à la fin. Attendu :
  - l'écran de fin passe de « Calcul des gains… » aux gains ;
  - l'en-tête de l'accueil est à jour ;
  - le tableau de bord (Cloud Save ▸ Player data) montre le profil en Protected.
  - Si l'écriture Protected est refusée avec `ServiceToken`, c'est la première chose à corriger (tâche 8).
- [ ] **Étape 3 :**
  - « +2000 cookies » (debug), puis débloquer une espèce ;
  - fermer Unity, le rouvrir, et retrouver le même profil ;
  - « Jour suivant » doit ajouter une quête.
- [ ] **Étape 4 :** essai à deux fenêtres (skill `test-multijoueur-local`) : une partie en ligne, et chaque joueur reçoit
      ses propres gains. Si le compte des cookies sacrés est faux chez le joueur qui n'est pas l'hôte, corriger
      (tâche 11).
- [ ] **Étape 5 : le compte rendu à Florent.**
  - Ce qui a été vu.
  - Ce qui reste à juger par un humain : le rythme ressenti, la lisibilité de l'écran de fin, et le style des écrans,
    à faire valider par Julien.
  - L'état de la mémoire de la session.
