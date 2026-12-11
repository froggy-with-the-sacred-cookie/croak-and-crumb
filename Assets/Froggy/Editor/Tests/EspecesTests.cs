using System.Collections.Generic;
using System.Linq;
using Froggy.Especes;
using Froggy.Interface;
using Froggy.Personnages;
using Froggy.Reseau;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Espèces (RETENTION.md, section 4), sans scène ni réseau : le catalogue et ses textes, le choix du joueur, le
    /// choix dans le salon (plusieurs joueurs peuvent prendre la même), l'apparence provisoire (Froggy P reteinte), le
    /// modèle de chaque espèce (Meshy armé, humanoïde, ses propres gestes et ceux de P pour comparer) et un portrait par
    /// espèce pour l'écran « Choisis ta grenouille ».
    /// </summary>
    public class EspecesTests
    {
        [TearDown]
        public void Remettre() => ChoixEspece.Locale = Espece.Froggy;

        // ---------------------------------------------------------------- Catalogue

        [Test]
        public void LesQuatreEspecesDuDesignDansLOrdreDeLEcran()
        {
            FicheEspece[] fiches = ContenuEspeces.Toutes;
            Assert.That(fiches.Length, Is.EqualTo(4));
            Assert.That(fiches[0].Espece, Is.EqualTo(Espece.Froggy), "tout le monde commence avec Froggy");
            Assert.That(fiches[1].Nom, Is.EqualTo("Ouaouaron"));
            Assert.That(fiches[2].Nom, Is.EqualTo("Rainette du Japon"));
            Assert.That(fiches[3].Nom, Is.EqualTo("Dendrobate"));
            for (int i = 0; i < fiches.Length; i++)
                Assert.That((int)fiches[i].Espece, Is.EqualTo(i), "la valeur de l'énumération est la place dans la liste");
        }

        [Test]
        public void ChaqueEspeceASesTextesEtUnNomUnique()
        {
            var noms = new HashSet<string>();
            foreach (FicheEspece f in ContenuEspeces.Toutes)
            {
                Assert.That(noms.Add(f.Nom), Is.True, f.Nom);
                Assert.That(f.Role, Is.Not.Empty, f.Nom);
                Assert.That(f.Don, Is.Not.Empty, f.Nom);
                Assert.That(f.Geste, Is.Not.Empty, f.Nom);
                Assert.That(f.Defaut, Is.Not.Empty, f.Nom);
                Assert.That(f.SeReconnait, Is.Not.Empty, f.Nom);
            }
        }

        [Test]
        public void LesTaillesSuiventLeDesign()
        {
            float froggy = ContenuEspeces.De(Espece.Froggy).Taille;
            Assert.That(froggy, Is.EqualTo(1f));
            Assert.That(ContenuEspeces.De(Espece.Ouaouaron).Taille, Is.GreaterThan(froggy), "grosse");
            Assert.That(ContenuEspeces.De(Espece.Dendrobate).Taille, Is.LessThan(froggy), "petite");
        }

        [Test]
        public void UneValeurInconnueDonneFroggy()
        {
            Assert.That(ContenuEspeces.Existe((Espece)99), Is.False);
            Assert.That(ContenuEspeces.De((Espece)99).Espece, Is.EqualTo(Espece.Froggy));
        }

        [Test]
        public void LesVoisinesTournentEnBoucle()
        {
            Assert.That(ContenuEspeces.Voisine(Espece.Froggy, 1), Is.EqualTo(Espece.Ouaouaron));
            Assert.That(ContenuEspeces.Voisine(Espece.Dendrobate, 1), Is.EqualTo(Espece.Froggy));
            Assert.That(ContenuEspeces.Voisine(Espece.Froggy, -1), Is.EqualTo(Espece.Dendrobate));
        }

        [Test]
        public void LeHasardDesBotsDonneToutesLesEspeces()
        {
            var hasard = new System.Random(7);
            var vues = new HashSet<Espece>();
            for (int i = 0; i < 200; i++)
            {
                Espece e = ContenuEspeces.AuHasard(hasard);
                Assert.That(ContenuEspeces.Existe(e), Is.True);
                vues.Add(e);
            }
            Assert.That(vues.Count, Is.EqualTo(ContenuEspeces.Nombre));
        }

        [Test]
        public void ChaqueEspeceASonPortrait()
        {
            foreach (FicheEspece f in ContenuEspeces.Toutes)
                Assert.That(Resources.Load<Texture2D>(f.Portrait), Is.Not.Null,
                    $"portrait manquant : Interface/Resources/{f.Portrait}.png");
        }

        // ---------------------------------------------------------------- Choix du joueur

        [Test]
        public void LeChoixDuJoueurPrevientEtRefuseUneValeurInconnue()
        {
            int appels = 0;
            System.Action compter = () => appels++;
            ChoixEspece.Change += compter;
            try
            {
                ChoixEspece.Locale = Espece.RainetteDuJapon;
                ChoixEspece.Locale = Espece.RainetteDuJapon;
                ChoixEspece.Locale = (Espece)99;
            }
            finally
            {
                ChoixEspece.Change -= compter;
            }
            Assert.That(ChoixEspece.Locale, Is.EqualTo(Espece.RainetteDuJapon));
            Assert.That(appels, Is.EqualTo(1), "un seul vrai changement");
        }

        // ---------------------------------------------------------------- Salon

        private static EtatSalon SalonAvec(params int[] invites)
        {
            var etat = new EtatSalon("KRBF", 6);
            etat.Accueillir(0, hote: true);
            foreach (int id in invites) etat.Accueillir(id, hote: false);
            return etat;
        }

        private static Espece EspeceDe(EtatSalon etat, int clientId) => etat.Membres[etat.Trouver(clientId)].Espece;

        [Test]
        public void OnArriveDansLeSalonEnFroggy()
        {
            EtatSalon etat = SalonAvec(5);
            Assert.That(EspeceDe(etat, 0), Is.EqualTo(Espece.Froggy));
            Assert.That(EspeceDe(etat, 5), Is.EqualTo(Espece.Froggy));
        }

        [Test]
        public void DeuxJoueursPeuventPrendreLaMemeEspece()
        {
            EtatSalon etat = SalonAvec(5);
            Assert.That(etat.ChoisirEspece(0, Espece.Ouaouaron), Is.True);
            Assert.That(etat.ChoisirEspece(5, Espece.Ouaouaron), Is.True);
            Assert.That(EspeceDe(etat, 0), Is.EqualTo(Espece.Ouaouaron));
            Assert.That(EspeceDe(etat, 5), Is.EqualTo(Espece.Ouaouaron));
        }

        [Test]
        public void LeSalonRefuseUneEspeceInconnueUnInconnuEtUnePartieEnCours()
        {
            EtatSalon etat = SalonAvec(5);
            Assert.That(etat.ChoisirEspece(5, (Espece)99), Is.False);
            Assert.That(etat.ChoisirEspece(42, Espece.Dendrobate), Is.False);

            etat.SeDirePret(5, true);
            Assert.That(etat.Lancer(), Is.True);
            Assert.That(etat.ChoisirEspece(5, Espece.Dendrobate), Is.False, "on ne change pas d'espèce en pleine partie");
            Assert.That(EspeceDe(etat, 5), Is.EqualTo(Espece.Froggy));
        }

        [Test]
        public void LEspeceResteApresLaPartie()
        {
            EtatSalon etat = SalonAvec(5);
            etat.ChoisirEspece(5, Espece.RainetteDuJapon);
            etat.SeDirePret(5, true);
            etat.Lancer();
            etat.RevenirAuSalon();
            Assert.That(EspeceDe(etat, 5), Is.EqualTo(Espece.RainetteDuJapon));
        }

        [Test]
        public void LaSalleDAttenteMontreLEspeceDeChacun()
        {
            var membres = new List<MembreSalon>
            {
                new MembreSalon { ClientId = 0, Numero = 1, Hote = true, Espece = Espece.Dendrobate },
                new MembreSalon { ClientId = 5, Numero = 2, Espece = Espece.Ouaouaron },
            };
            PlaceSalle[] places = ContenuSalle.Places(membres, 5);
            Assert.That(places[0].TexteEspece, Is.EqualTo("Dendrobate"));
            Assert.That(places[1].TexteEspece, Is.EqualTo("Ouaouaron"));
            Assert.That(places[2].TexteEspece, Is.Empty, "une place libre n'a pas d'espèce");
        }

        // ---------------------------------------------------------------- Apparence provisoire

        [Test]
        public void FroggyGardeSesCouleursEtLesAutresEspecesReteignentPeauVentreEtJoues()
        {
            FicheEspece froggy = ContenuEspeces.De(Espece.Froggy);
            Assert.That(FroggyApparence.CouleurVoulue("Froggy_Peau", froggy, out _), Is.False);

            FicheEspece ouaouaron = ContenuEspeces.De(Espece.Ouaouaron);
            Assert.That(FroggyApparence.CouleurVoulue("Froggy_Peau", ouaouaron, out Color peau), Is.True);
            Assert.That(peau, Is.EqualTo(ouaouaron.Peau));
            Assert.That(FroggyApparence.CouleurVoulue("Froggy_Ventre (Instance)", ouaouaron, out Color ventre), Is.True);
            Assert.That(ventre, Is.EqualTo(ouaouaron.Ventre));
            Assert.That(FroggyApparence.CouleurVoulue("Froggy_Joue", ouaouaron, out Color joues), Is.True);
            Assert.That(joues, Is.EqualTo(ouaouaron.Joues));
            Assert.That(FroggyApparence.CouleurVoulue("Froggy_Noir", ouaouaron, out _), Is.False, "yeux et contour gardés");
            Assert.That(FroggyApparence.CouleurVoulue("Froggy_Contour", ouaouaron, out _), Is.False);
        }

        [Test]
        public void LesMateriauxDeFroggyPPortentLesNomsAttendus()
        {
            // la teinte provisoire repère les matériaux de P par leur nom : un renommage la casserait sans bruit
            var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Froggy/Personnages/FroggyP/Froggy_P_Repos.fbx");
            Assert.That(p, Is.Not.Null);
            var noms = new HashSet<string>();
            foreach (Renderer r in p.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                    if (m != null) noms.Add(m.name);
            Assert.That(noms, Does.Contain("Froggy_Peau").And.Contain("Froggy_Ventre").And.Contain("Froggy_Joue"));
        }

        // ---------------------------------------------------------------- Modèles des espèces (Meshy armés)

        // le geste propre à chaque espèce (RETENTION.md § 4), fait par Tools/blender/especes_animations.py
        private static readonly Dictionary<Espece, string> GesteDEspece = new Dictionary<Espece, string>
        {
            { Espece.Froggy, "BondCharge" }, { Espece.Ouaouaron, "CroassementTaureau" },
            { Espece.RainetteDuJapon, "Fondu" }, { Espece.Dendrobate, "PeauToxique" },
        };

        [Test]
        public void ChaqueEspeceASesGestesEtGardeCeuxDeP()
        {
            // 11 décembre 2026 : le caractère de chaque espèce (Docs/Design/CARACTERES.md) ; P revient par le menu
            var fiche = UnityEditor.AssetDatabase.LoadAssetAtPath<ModelesEspeces>(MenuEspeces.Fiche);
            var gestesDeP = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(MenuEspeces.ControleurP);
            var etatsDeP = gestesDeP.layers[0].stateMachine.states.Select(e => e.state.name).ToList();
            foreach (FicheEspece f in ContenuEspeces.Toutes)
            {
                ModelesEspeces.Modele m = fiche.Pour(f.Espece);
                Assert.That(m, Is.Not.Null, f.Nom + " : pas de modèle");
                Assert.That(m.gestesP, Is.EqualTo(gestesDeP), f.Nom + " : les gestes de P, pour comparer");
                var ac = m.animateur as UnityEditor.Animations.AnimatorController;
                Assert.That(ac, Is.Not.Null.And.Not.EqualTo(gestesDeP), f.Nom + " : ses propres gestes");
                Assert.That(UnityEditor.AssetDatabase.GetAssetPath(ac), Is.EqualTo(MenuEspeces.CheminControleur(f.Espece)));
                foreach (var clip in ac.animationClips)
                    Assert.That(UnityEditor.AssetDatabase.GetAssetPath(clip), Does.StartWith(MenuEspeces.CheminGestes(f.Espece)),
                        $"{f.Nom} : « {clip.name} » vient d'un autre personnage");
                var etats = ac.layers[0].stateMachine.states.Select(e => e.state).ToDictionary(e => e.name);
                foreach (string nom in etatsDeP)
                    Assert.That(etats.ContainsKey(nom), Is.True, $"{f.Nom} : pas d'état « {nom} » (Froggy P l'a)");
                Assert.That(etats.ContainsKey(GesteDEspece[f.Espece]), Is.True, f.Nom + " : son geste d'espèce");
                Assert.That(etats.ContainsKey(ReglesGestes.Attente), Is.True, f.Nom + " : son geste d'attente");
                Assert.That(etats[ReglesGestes.Attente].transitions.Any(t => !t.hasExitTime
                    && t.conditions.Any(c => c.parameter == "Vitesse")), Is.True, f.Nom + " : bouger coupe l'attente");
                Assert.That(ac.layers.Any(l => l.name == ReglesGestes.CoucheHautDuCorps), Is.True, f.Nom + " : porter la pile");
            }
        }

        [Test]
        public void LeModeleAfficheGonfleSaGorgeEtLeOuaouaronEnRiant()
        {
            var fiche = UnityEditor.AssetDatabase.LoadAssetAtPath<ModelesEspeces>(MenuEspeces.Fiche);
            foreach (FicheEspece f in ContenuEspeces.Toutes)
            {
                var corps = fiche.Pour(f.Espece).modele.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(r => r.name != ModelesEspeces.NomContour).ToList();
                Assert.That(corps.Any(r => r.sharedMesh.GetBlendShapeIndex("Gorge") >= 0), Is.True, f.Nom + " : forme « Gorge »");
            }
            // la victoire du ouaouaron rit du ventre, gorge gonflée : le clip porte la courbe de la forme
            var victoire = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(MenuEspeces.CheminGestes(Espece.Ouaouaron)
                + "/Froggy_Ouaouaron_Victoire.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
            Assert.That(UnityEditor.AnimationUtility.GetCurveBindings(victoire).Any(b => b.propertyName == "blendShape.Gorge"),
                Is.True, "la gorge du ouaouaron dans sa victoire");
        }

        [Test]
        public void LesPiedsDuModeleTouchentLeSol()
        {
            // Florent, 11 décembre 2026 : « Froggy ne touche pas le sol ». Le modèle se pose par ses pieds (Pieds), pas par
            // la boîte de son rendu, qui descendait de 9 à 19 cm plus bas que la peau et le soulevait d'autant.
            var fiche = UnityEditor.AssetDatabase.LoadAssetAtPath<ModelesEspeces>(MenuEspeces.Fiche);
            foreach (FicheEspece f in ContenuEspeces.Toutes)
            {
                var go = Object.Instantiate(fiche.Pour(f.Espece).modele);
                try
                {
                    go.transform.localScale = Vector3.one * 0.9f;
                    float peau = float.PositiveInfinity;
                    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var cuit = new Mesh();
                        r.BakeMesh(cuit, true);
                        foreach (Vector3 v in cuit.vertices) peau = Mathf.Min(peau, r.transform.TransformPoint(v).y);
                        Object.DestroyImmediate(cuit);
                    }
                    Assert.That(FroggyApparence.Pieds(go), Is.EqualTo(peau).Within(0.03f), f.Nom + " : pieds à plus de 3 cm de la peau");
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void ChaqueEspeceASonModeleHumanoide()
        {
            var fiche = UnityEditor.AssetDatabase.LoadAssetAtPath<ModelesEspeces>(MenuEspeces.Fiche);
            Assert.That(fiche, Is.Not.Null, "fiche absente : menu Froggy ▸ Espèces ▸ Brancher les modèles");
            Assert.That(Resources.Load<ModelesEspeces>(ModelesEspeces.Chemin), Is.EqualTo(fiche), "lue en jeu par Resources");
            var gestesDeP = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MenuEspeces.ControleurP);
            Assert.That(gestesDeP, Is.Not.Null);
            // Froggy comprise depuis le 11 décembre 2026 (refaite dans le style des espèces ; P revient par le menu)
            foreach (FicheEspece f in ContenuEspeces.Toutes)
            {
                ModelesEspeces.Modele m = fiche.Pour(f.Espece);
                Assert.That(m, Is.Not.Null, f.Nom + " : pas de modèle");
                Avatar avatar = null;
                foreach (Object o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(UnityEditor.AssetDatabase.GetAssetPath(m.modele)))
                    if (o is Avatar a) avatar = a;
                Assert.That(avatar != null && avatar.isHuman && avatar.isValid, Is.True,
                    f.Nom + " : avatar humanoïde valide (sinon les gestes de P ne s'y rejouent pas)");
                bool peau = false, contour = false;
                foreach (var r in m.modele.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r.name == ModelesEspeces.NomContour) { contour = true; continue; }
                    foreach (Material mat in r.sharedMaterials)
                        if (mat != null && mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) peau = true;
                }
                Assert.That(peau, Is.True, f.Nom + " : texture de la peau branchée");
                Assert.That(contour, Is.True, f.Nom + " : contour (objet « Contour »)");
            }
        }
    }
}
