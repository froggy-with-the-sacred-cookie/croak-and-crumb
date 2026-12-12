using System.Collections.Generic;

namespace Froggy.Equilibrage
{
    /// <summary>
    /// Les séries de variantes à comparer, par nom : le menu Froggy ▸ Équilibrage et le programme
    /// Tools/equilibrage les lisent ici. Une série commence en général par le jeu actuel, pour comparer.
    /// Pour essayer une idée : ajouter une série (ou une ligne), relancer, lire le tableau.
    /// </summary>
    public static class SeriesEquilibrage
    {
        public static readonly string[] Noms = { "diagnostic", "sacre", "leviers", "combos", "equipes", "course", "torgnole", "verglas" };

        public static string Description(string nom)
        {
            switch (nom)
            {
                case "diagnostic": return "Le jeu actuel : à 4, sans gobelin, à 3, à 2";
                case "sacre": return "Ce que vaut le cookie sacré : gagne d'office, 3, 5, 8 cookies, pas de gobelin";
                case "leviers": return "Un levier à la fois, à partir du cookie sacré à 5 cookies";
                case "combos": return "Les combinaisons retenues le 8 décembre 2026";
                case "course": return "La course (11 décembre 2026) : la pile pèse sur le dash, l'élan, l'aspiration, le poids des cookies";
                case "torgnole": return "Le raté de près (11 décembre 2026) : recharge courte après un coup raté au contact d'une rivale";
                case "verglas": return "Le verglas (12 décembre 2026) : sans plaque, celles du jeu, plus, plus glissantes";
                case "equipes": return "Le 2v2 (MODES-MATCHMAKING) : 4 joueurs chacun pour soi contre 2v2, gagne d'office puis sacré à 5 cookies";
                default: return "";
            }
        }

        private static VarianteEquilibrage Avec(VarianteEquilibrage b, string nom, System.Action<VarianteEquilibrage> changer)
        {
            var v = b.Copier(nom);
            changer(v);
            return v;
        }

        public static List<VarianteEquilibrage> Serie(string nom)
        {
            var jeu = new VarianteEquilibrage();
            var l = new List<VarianteEquilibrage>();
            switch (nom)
            {
                case "diagnostic":
                    l.Add(jeu);
                    l.Add(Avec(jeu, "Sans gobelin", v => v.sacre = RegleSacre.Aucun));
                    l.Add(Avec(jeu, "À 3", v => v.joueurs = 3));
                    l.Add(Avec(jeu, "À 2", v => v.joueurs = 2));
                    break;
                case "sacre":
                    l.Add(jeu);
                    l.Add(Avec(jeu, "Sacré = 3", v => { v.sacre = RegleSacre.Bonus; v.valeurSacre = 3; }));
                    l.Add(Avec(jeu, "Sacré = 5", v => { v.sacre = RegleSacre.Bonus; v.valeurSacre = 5; }));
                    l.Add(Avec(jeu, "Sacré = 8", v => { v.sacre = RegleSacre.Bonus; v.valeurSacre = 8; }));
                    l.Add(Avec(jeu, "Sans gobelin", v => v.sacre = RegleSacre.Aucun));
                    break;
                case "leviers":
                {
                    var b = Avec(jeu, "Sacré = 5", v => { v.sacre = RegleSacre.Bonus; v.valeurSacre = 5; });
                    l.Add(b);
                    l.Add(Avec(b, "+ porteur −5 %/cookie", v => v.ralentissementParCookie = 0.05f));
                    l.Add(Avec(b, "+ lâcher vers le frappeur", v => v.lacherVersFrappeur = true));
                    l.Add(Avec(b, "+ lâcher 2", v => v.lacherParCoup = 2));
                    l.Add(Avec(b, "+ torgnole 8 s", v => v.torgnoleRecharge = 8f));
                    l.Add(Avec(b, "+ torgnole 3 s", v => v.torgnoleRecharge = 3f));
                    l.Add(Avec(b, "+ 10 cookies en jeu", v => v.cookiesEnJeu = 10));
                    l.Add(Avec(b, "+ cookies au centre (25 m)", v => v.rayonCookies = 25f));
                    l.Add(Avec(b, "+ nage à 60 %", v => v.facteurEau = 0.6f));
                    l.Add(Avec(b, "+ sans dash", v => v.dash = false));
                    l.Add(Avec(b, "+ sans objets", v => v.objets = false));
                    l.Add(Avec(b, "+ coup de pouce aux derniers", v => v.coupDePouce = true));
                    l.Add(Avec(b, "+ porteur du sacré à 85 %", v => v.facteurPorteurSacre = 0.85f));
                    break;
                }
                case "course":
                {
                    // 11 décembre 2026 : « on ne rattrape jamais celle qu'on poursuit » (TODOLIST, section 1). Le jeu a
                    // depuis l'élan 15 % et la pile 20 % ; « Avant » est la course d'avant.
                    var avant = Avec(jeu, "Avant (11 déc.)", v => { v.elan = false; v.dashRechargeParCookie = 0f; });
                    l.Add(avant);
                    l.Add(Avec(avant, "Pile sur le dash 10 %", v => v.dashRechargeParCookie = 0.1f));
                    l.Add(Avec(avant, "Pile sur le dash 20 %", v => v.dashRechargeParCookie = 0.2f));
                    l.Add(Avec(avant, "Élan 15 %", v => v.elan = true));
                    l.Add(Avec(avant, "Élan 15 % + pile 10 %", v => { v.elan = true; v.dashRechargeParCookie = 0.1f; }));
                    l.Add(Avec(jeu, "Élan 15 % + pile 20 % (le jeu)", v => { }));
                    l.Add(Avec(avant, "Élan 25 % + pile 10 %", v => { v.elan = true; v.elanBonus = 0.25f; v.dashRechargeParCookie = 0.1f; }));
                    l.Add(Avec(avant, "Aspiration 15 %", v => v.aspiration = true));
                    l.Add(Avec(avant, "Poids −5 %/cookie (écarté)", v => v.ralentissementParCookie = 0.05f));
                    break;
                }
                case "torgnole":
                {
                    // 11 décembre 2026, Florent : « si on est proche d'un joueur et qu'on loupe la torgnole, elle doit se
                    // recharger plus vite ». « Avant » : 5 s même raté de près.
                    var avant = Avec(jeu, "Avant (5 s toujours)", v => v.torgnoleDistanceRate = 0f);
                    l.Add(avant);
                    l.Add(Avec(avant, "Raté à 3 m : 3 s", v => { v.torgnoleDistanceRate = 3f; v.torgnoleRechargeRate = 3f; }));
                    l.Add(Avec(avant, "Raté à 3 m : 2 s (le jeu)", v => { v.torgnoleDistanceRate = 3f; v.torgnoleRechargeRate = 2f; }));
                    l.Add(Avec(avant, "Raté à 3 m : 1 s", v => { v.torgnoleDistanceRate = 3f; v.torgnoleRechargeRate = 1f; }));
                    l.Add(Avec(avant, "Raté à 2 m : 2 s", v => { v.torgnoleDistanceRate = 2f; v.torgnoleRechargeRate = 2f; }));
                    l.Add(Avec(avant, "Raté à 5 m : 2 s", v => { v.torgnoleDistanceRate = 5f; v.torgnoleRechargeRate = 2f; }));
                    l.Add(Avec(avant, "Torgnole 3 s toujours", v => v.torgnoleRecharge = 3f));
                    break;
                }
                case "verglas":
                {
                    // 12 décembre 2026, Florent : « des zones de verglas où l'on peut glisser ». Le même tirage de météo partout.
                    l.Add(Avec(jeu, "Sans plaque (neige seule)", v => v.verglasPlaques = 0));
                    l.Add(Avec(jeu, "10 plaques, adhérence 6 % (le jeu)", v => { }));
                    l.Add(Avec(jeu, "16 plaques", v => v.verglasPlaques = 16));
                    l.Add(Avec(jeu, "Adhérence 3 %", v => v.verglasAdherence = 0.03f));
                    l.Add(Avec(jeu, "Adhérence 12 %", v => v.verglasAdherence = 0.12f));
                    break;
                }
                case "combos":
                {
                    l.Add(jeu);
                    var b = Avec(jeu, "S5 + 10 cookies + vers frappeur", v =>
                    {
                        v.sacre = RegleSacre.Bonus; v.valeurSacre = 5; v.cookiesEnJeu = 10; v.lacherVersFrappeur = true;
                    });
                    l.Add(b);
                    l.Add(Avec(b, "idem, sacré = 4", v => v.valeurSacre = 4));
                    l.Add(Avec(b, "idem, sacré = 6", v => v.valeurSacre = 6));
                    l.Add(Avec(b, "idem + porteur −4 %", v => v.ralentissementParCookie = 0.04f));
                    l.Add(Avec(b, "idem + 12 cookies", v => v.cookiesEnJeu = 12));
                    l.Add(Avec(b, "idem + gobelin à 45 s", v => v.sacreMoment = 45f));
                    break;
                }
                case "equipes":
                {
                    l.Add(jeu);
                    var deux = Avec(jeu, "2v2", v => v.deuxContreDeux = true);
                    l.Add(deux);
                    l.Add(Avec(jeu, "4 joueurs, sacré = 5", v => { v.sacre = RegleSacre.Bonus; v.valeurSacre = 5; }));
                    var deuxCinq = Avec(deux, "2v2, sacré = 5", v => { v.sacre = RegleSacre.Bonus; v.valeurSacre = 5; });
                    l.Add(deuxCinq);
                    // le coup de pouce suit le retard de l'équipe (10 décembre 2026)
                    l.Add(Avec(deuxCinq, "2v2, sacré = 5, + coup de pouce", v => v.coupDePouce = true));
                    break;
                }
                default:
                    l.Add(jeu);
                    break;
            }
            return l;
        }
    }
}
