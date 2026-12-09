using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Froggy.Bots;
using Froggy.Equilibrage;
using UnityEngine;

/// <summary>
/// Fait tourner les séries d'équilibrage sans ouvrir Unity (voir Docs/Equilibrage/EQUILIBRAGE.md) :
///   dotnet run -c Release -- [série] [parties] [carte.json] [rapport.md]
///   dotnet run -c Release -- journal [graine]     (une partie, l'état des joueurs toutes les 5 s)
/// La carte vient du menu Froggy ▸ Équilibrage ▸ Exporter la carte de l'arène.
/// </summary>
static class Programme
{
    static string projet;

    static int Main(string[] args)
    {
        projet = Racine();
        string serie = args.Length > 0 ? args[0] : "diagnostic";
        string arene = args.Length > 2 ? args[2] : Path.Combine(projet, "Tools/equilibrage/arene_jardin.json");
        var bot = ChargerBot(false);
        var adroit = ChargerBot(true);

        if (serie == "journal")
        {
            int graine = args.Length > 1 ? int.Parse(args[1]) : CampagneEquilibrage.Graine(0);
            var sim = new SimulationPartie(Lire(arene), new VarianteEquilibrage(), bot, adroit, graine) { Journal = Console.WriteLine };
            var r = sim.Jouer();
            Console.WriteLine($"gagnant {r.gagnant} ({r.raison}), cookies {string.Join("-", r.scores)}, torgnoles {r.torgnoles}, plus petit écart {r.plusPetitEcart:0.00} m");
            return 0;
        }
        if (Array.IndexOf(SeriesEquilibrage.Noms, serie) < 0)
        {
            Console.Error.WriteLine($"Série inconnue « {serie} ». Séries : {string.Join(", ", SeriesEquilibrage.Noms)}, ou « journal ».");
            return 1;
        }

        int parties = args.Length > 1 ? int.Parse(args[1]) : 600;
        string sortie = args.Length > 3 ? args[3] : null;
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        var bilans = CampagneEquilibrage.Jouer(SeriesEquilibrage.Serie(serie), () => Lire(arene), bot, adroit, parties,
            nom => Console.Error.WriteLine($"{nom} : fait ({chrono.Elapsed.TotalSeconds:0.0} s)"));
        string rapport = CampagneEquilibrage.Rapport(serie, bilans, parties, Path.GetFileName(arene),
            DateTime.Now.ToString("d MMMM yyyy", new CultureInfo("fr-FR")));
        Console.WriteLine(rapport);
        if (sortie != null) File.WriteAllText(sortie, rapport);
        return 0;
    }

    // la racine du projet : le dossier qui contient Assets/Froggy, en remontant depuis le dossier courant
    static string Racine()
    {
        foreach (var depart in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            for (var d = new DirectoryInfo(depart); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Assets/Froggy"))) return d.FullName;
        throw new Exception("Projet introuvable : lancer depuis Tools/equilibrage.");
    }

    static CarteSimulee Lire(string chemin)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(chemin));
        var g = doc.RootElement.GetProperty("grille");
        var c = new CarteSimulee(g.GetProperty("minx").GetSingle(), g.GetProperty("minz").GetSingle(), g.GetProperty("pas").GetSingle(),
            g.GetProperty("nx").GetInt32(), g.GetProperty("nz").GetInt32(), g.GetProperty("cases").GetString());
        foreach (var r in doc.RootElement.GetProperty("reperes").EnumerateArray())
        {
            var p = new Vector3(r.GetProperty("x").GetSingle(), 0f, r.GetProperty("z").GetSingle());
            switch (r.GetProperty("sorte").GetString())
            {
                case "Cookie": c.cookies.Add(p); break;
                case "Boite": c.boites.Add(p); break;
                case "Joueur": c.joueurs[r.GetProperty("joueur").GetInt32()] = p; break;
                case "Gobelin": c.gobelin = p; break;
                case "Centre": c.centre = p; break;
            }
        }
        return c;
    }

    /// <summary>
    /// Un ReglagesBot hors de Unity : le constructeur d'un ScriptableObject ne marche pas sans le moteur, donc l'objet
    /// est créé sans lui, reçoit les valeurs par défaut écrites dans ReglagesBot.cs, puis celles de la fiche du poste 3.
    /// </summary>
    static ReglagesBot ChargerBot(bool adroit)
    {
        var r = (ReglagesBot)RuntimeHelpers.GetUninitializedObject(typeof(ReglagesBot));
        var valeurs = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(projet, "Assets/Froggy/Scripts/Bots/ReglagesBot.cs")),
                     @"public (?:float|int|bool) (\w+) = ([^;]+);"))
            valeurs[m.Groups[1].Value] = m.Groups[2].Value.TrimEnd('f');
        foreach (var ligne in File.ReadAllLines(Path.Combine(projet, "Assets/Froggy/Postes/3_ReglesBots/ReglagesBot.asset")))
        {
            var m = Regex.Match(ligne, @"^  (\w+): (.+)$");
            if (m.Success) valeurs[m.Groups[1].Value] = m.Groups[2].Value;
        }
        foreach (var f in typeof(ReglagesBot).GetFields())
        {
            if (!valeurs.TryGetValue(f.Name, out var s)) continue;
            s = s.Trim();
            if (f.FieldType == typeof(float)) f.SetValue(r, float.Parse(s, CultureInfo.InvariantCulture));
            else if (f.FieldType == typeof(int)) f.SetValue(r, int.Parse(s));
            else if (f.FieldType == typeof(bool)) f.SetValue(r, s == "1" || s == "true");
        }
        if (adroit) VarianteEquilibrage.RendreAdroit(r);
        return r;
    }
}
