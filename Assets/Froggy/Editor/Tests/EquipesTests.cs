using System.Collections.Generic;
using Froggy.Regles;
using NUnit.Framework;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Les équipes (MODES-MATCHMAKING.md, étape 1) : qui est allié de qui en 2v2 et en chacun pour soi, les équipes de la
    /// partie en cours (jamais vides), et leur copie d'une machine à l'autre.
    /// </summary>
    public class EquipesTests
    {
        [TearDown]
        public void Ranger()
        {
            Modes.Choisi = null;
            ReglesEquipes.Actuelles = null;
        }

        [Test]
        public void En2v2LesNumeros12Contre34()
        {
            var e = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);
            Assert.That(e.ParEquipes, Is.True);
            Assert.That(e.Allies(1, 2), Is.True);
            Assert.That(e.Allies(3, 4), Is.True);
            Assert.That(e.Allies(2, 3), Is.False);
            Assert.That(e.Equipe(4), Is.EqualTo(2));
        }

        [Test]
        public void ChacunPourSoiNAllieQueSoiMeme()
        {
            var e = ReglesEquipes.Former(ModeDeJeu.QuatreJoueurs);
            Assert.That(e.ParEquipes, Is.False);
            Assert.That(e.Allies(1, 1), Is.True);
            Assert.That(e.Allies(1, 2), Is.False);
            Assert.That(e.Equipe(1), Is.EqualTo(ReglesEquipes.Aucune));
        }

        [Test]
        public void UnNumeroInconnuNEstAllieDePersonne()
        {
            var e = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);
            Assert.That(e.Allies(0, 1), Is.False);
            Assert.That(e.Allies(0, 0), Is.True, "soi-même reste soi-même");
            Assert.That(e.Allies(5, 6), Is.False);
        }

        [Test]
        public void ActuellesNEstJamaisVide()
        {
            ReglesEquipes.Actuelles = null;
            Assert.That(ReglesEquipes.Actuelles, Is.SameAs(ReglesEquipes.ChacunPourSoi));
            Modes.Choisi = ModeDeJeu.DeuxContreDeux;
            ReglesEquipes.Actuelles = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);
            Modes.Oublier();
            Assert.That(ReglesEquipes.Actuelles.ParEquipes, Is.False, "le retour au menu oublie les équipes");
        }

        [Test]
        public void LesPairesRefontLesMemesEquipes()
        {
            var e = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);
            var copie = new ReglesEquipes(e.Paires);
            Assert.That(copie.MemesQue(e), Is.True);
            Assert.That(copie.MemesQue(ReglesEquipes.ChacunPourSoi), Is.False);
        }

        // ---------------------------------------------------------------- Fin de partie par équipes (tâche 3)

        private static readonly ReglesEquipes DeuxContreDeux = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);

        private static (int, int)[] S(params (int, int)[] s) => s;

        [Test]
        public void LaSommeDeLEquipeBatLeMeilleurJoueur()
        {
            int g = ReglesPartie.EnTete(S((1, 3), (2, 3), (3, 5), (4, 0)), ReglesPartie.Personne, 0, DeuxContreDeux, out bool eg);
            Assert.That(eg, Is.False);
            Assert.That(DeuxContreDeux.Equipe(g), Is.EqualTo(1), "6 contre 5");
            Assert.That(g, Is.EqualTo(1), "à égalité dans l'équipe : le plus petit numéro");
        }

        [Test]
        public void LeCookieSacreFaitGagnerSonEquipe()
        {
            int g = ReglesPartie.EnTete(S((1, 9), (2, 9), (3, 0), (4, 0)), 4, 0, DeuxContreDeux, out _);
            Assert.That(g, Is.EqualTo(4));
        }

        [Test]
        public void LaValeurDuSacreCompteDansLaSommeDeLEquipe()
        {
            Assert.That(ReglesPartie.PointsEquipe(S((1, 1), (2, 1), (3, 2), (4, 1)), 2, 5, DeuxContreDeux, 1), Is.EqualTo(7));
        }

        [Test]
        public void DeuxEquipesAEgaliteProlongentPuisLaPremiereDevantGagne()
        {
            var r = new ReglesPartie(0f, 1f, 0, DeuxContreDeux);
            r.Lancer();
            r.Pas(0.02f, S(), ReglesPartie.Personne);
            r.Pas(2f, S((1, 2), (2, 1), (3, 3), (4, 0)), ReglesPartie.Personne);
            Assert.That(r.Phase, Is.EqualTo(Phase.Prolongation));
            r.Pas(0.02f, S((1, 2), (2, 2), (3, 3), (4, 0)), ReglesPartie.Personne);
            Assert.That(r.Phase, Is.EqualTo(Phase.Finie));
            Assert.That(DeuxContreDeux.Equipe(r.Gagnant), Is.EqualTo(1));
        }

        [Test]
        public void SansEquipesRienNeChange()
        {
            var r = new ReglesPartie(0f, 1f);
            Assert.That(r.Equipes, Is.SameAs(ReglesEquipes.ChacunPourSoi));
        }

        [Test]
        public void LeDeroulementPrendLeModeChoisi()
        {
            Modes.Choisi = ModeDeJeu.DeuxContreDeux;
            var go = new GameObject("Déroulement");
            var d = go.AddComponent<DeroulementPartie>();
            try
            {
                d.Preparer();
                Assert.That(d.Regles.Equipes.ParEquipes, Is.True);
                Assert.That(ReglesEquipes.Actuelles.MemesQue(d.Regles.Equipes), Is.True);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void RejouerGardeLesEquipes()
        {
            Modes.Choisi = ModeDeJeu.DeuxContreDeux;
            var go = new GameObject("Déroulement");
            var d = go.AddComponent<DeroulementPartie>();
            try
            {
                d.Preparer();
                d.Rejouer();
                Assert.That(ReglesEquipes.Actuelles.ParEquipes, Is.True);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---------------------------------------------------------------- En ligne (tâche 7)

        [Test]
        public void LesPairesRecuesRefontLesMemesEquipes()   // point à surveiller 5
        {
            var hote = ReglesEquipes.Former(ModeDeJeu.DeuxContreDeux);
            var recues = new List<(int, int)>();
            foreach (var (j, eq) in hote.Paires) recues.Add((j, eq));   // ce que ScoreReseau transporte
            var client = new ReglesEquipes(recues);
            Assert.That(client.MemesQue(hote), Is.True);
            Assert.That(new ReglesEquipes(new List<(int, int)>()).MemesQue(ReglesEquipes.ChacunPourSoi), Is.True,
                "avant la première copie : chacun pour soi");
        }
    }
}
