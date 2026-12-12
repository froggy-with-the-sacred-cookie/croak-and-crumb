using System.Collections.Generic;
using System.Linq;
using Froggy.Audio;
using Froggy.Interface;
using Froggy.Meteo;
using Froggy.Regles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Froggy.Outils.Tests
{
    /// <summary>L'annonceur (12 décembre 2026) : quand sonne le départ, quand il parle, et ses fichiers.</summary>
    public sealed class AnnonceurTests
    {
        private const float Dt = .02f;
        private readonly List<(SignalAnnonceur signal, object evenement)> sorties = new List<(SignalAnnonceur, object)>();

        [SetUp] public void Vider() => sorties.Clear();

        private static PhotoAnnonceur Photo(Phase phase, float reste, object meteo = null, bool gobelin = false) =>
            new PhotoAnnonceur { PartieConnue = true, Phase = phase, Reste = reste, Meteo = meteo, Gobelin = gobelin };

        private void Passer(ReglesAnnonceur r, PhotoAnnonceur p, float secondes, bool parle = false)
        {
            for (int i = 0; i < Mathf.RoundToInt(secondes / Dt); i++) r.Pas(p, Dt, parle, sorties);
        }

        private SignalAnnonceur[] Signaux => sorties.Select(s => s.signal).ToArray();

        private static ReglesAnnonceur EnPartie()
        {
            var r = new ReglesAnnonceur();
            r.Pas(Photo(Phase.EnJeu, 170f), Dt, false, new List<(SignalAnnonceur, object)>());
            return r;
        }

        // ---------------------------------------------------------------- le départ

        [Test]
        public void TroisNotesPuisLeDepart()
        {
            var r = new ReglesAnnonceur();
            var instants = new List<float>();
            r.Pas(Photo(Phase.Attente, 0f), Dt, false, sorties);
            for (int i = 1; i < 150; i++)
            {
                int avant = sorties.Count;
                r.Pas(Photo(Phase.Decompte, 3f - i * Dt), Dt, false, sorties);
                if (sorties.Count > avant) instants.Add(3f - i * Dt);
            }
            r.Pas(Photo(Phase.EnJeu, 180f), Dt, false, sorties);
            Assert.That(Signaux, Is.EqualTo(new[] { SignalAnnonceur.Note, SignalAnnonceur.Note, SignalAnnonceur.Note, SignalAnnonceur.Partez }));
            Assert.That(instants[0], Is.EqualTo(3f).Within(.05f));
            Assert.That(instants[1], Is.EqualTo(2f).Within(.05f), "avec le chiffre 2");
            Assert.That(instants[2], Is.EqualTo(1f).Within(.05f), "avec le chiffre 1");
        }

        [Test]
        public void EnLigneLeTempsParPaliersGardeLeRythme()
        {
            var r = new ReglesAnnonceur();
            var instants = new List<float>();
            for (int i = 0; i < 150; i++)
            {
                float t = i * Dt;
                int avant = sorties.Count;
                r.Pas(Photo(Phase.Decompte, 3f - Mathf.Floor(t * 10f) / 10f), Dt, false, sorties);   // reçu toutes les 0,1 s
                if (sorties.Count > avant) instants.Add(t);
            }
            Assert.That(instants.Count, Is.EqualTo(3));
            Assert.That(instants[2] - instants[1], Is.EqualTo(instants[1] - instants[0]).Within(.11f));
        }

        [Test]
        public void UnDecompteLongNeSonneQueSurLesTroisDernieres()
        {
            var r = new ReglesAnnonceur();
            for (int i = 0; i < 250; i++) r.Pas(Photo(Phase.Decompte, 5f - i * Dt), Dt, false, sorties);
            Assert.That(sorties.Count, Is.EqualTo(3));
        }

        [Test]
        public void RejouerRefaitLeDepart()
        {
            var r = new ReglesAnnonceur();
            for (int tour = 0; tour < 2; tour++)
            {
                for (int i = 0; i < 150; i++) r.Pas(Photo(Phase.Decompte, 3f - i * Dt), Dt, false, sorties);
                r.Pas(Photo(Phase.EnJeu, 180f), Dt, false, sorties);
                r.Pas(Photo(Phase.Finie, 0f), Dt, false, sorties);
            }
            Assert.That(Signaux.Count(s => s == SignalAnnonceur.Note), Is.EqualTo(6));
            Assert.That(Signaux.Count(s => s == SignalAnnonceur.Partez), Is.EqualTo(2));
        }

        [Test]
        public void RejoindreUnePartieEnCoursNeSonnePas()
        {
            var r = new ReglesAnnonceur();
            Passer(r, Photo(Phase.EnJeu, 40f, "pluie", gobelin: true), 2f);
            Assert.That(sorties, Is.Empty);
        }

        // ---------------------------------------------------------------- les phrases

        [Test]
        public void LaMeteoSAnnonceUneFoisApresSonBruitage()
        {
            var r = EnPartie();
            Passer(r, Photo(Phase.EnJeu, 150f, "pluie"), ReglesAnnonceur.Retard - .1f);
            Assert.That(sorties, Is.Empty, "le bruitage d'abord");
            Passer(r, Photo(Phase.EnJeu, 150f, "pluie"), 20f);
            Assert.That(sorties, Is.EqualTo(new[] { (SignalAnnonceur.Meteo, (object)"pluie") }), "une seule fois, annonce et averse comprises");
        }

        [Test]
        public void LeGobelinPasseAvantLaMeteoEtNeCoupePersonne()
        {
            var r = EnPartie();
            Passer(r, Photo(Phase.EnJeu, 60f, "neige", gobelin: true), 1f, parle: true);
            Assert.That(sorties, Is.Empty, "quelqu'un parle déjà");
            Passer(r, Photo(Phase.EnJeu, 59f, "neige", gobelin: true), Dt);
            Assert.That(Signaux, Is.EqualTo(new[] { SignalAnnonceur.Gobelin }));
            Passer(r, Photo(Phase.EnJeu, 58f, "neige", gobelin: true), Dt);
            Assert.That(Signaux, Is.EqualTo(new[] { SignalAnnonceur.Gobelin, SignalAnnonceur.Meteo }));
        }

        [Test]
        public void UneAnnonceEnRetardEstOubliee()
        {
            var r = EnPartie();
            Passer(r, Photo(Phase.EnJeu, 100f, "orage"), ReglesAnnonceur.AttenteMax + .5f, parle: true);
            Passer(r, Photo(Phase.EnJeu, 96f, "orage"), 1f);
            Assert.That(sorties, Is.Empty);
        }

        [Test]
        public void LaProlongationSAnnonceEtLaFinFaitTaire()
        {
            var r = EnPartie();
            Passer(r, Photo(Phase.Prolongation, 0f), 1f);
            Assert.That(Signaux, Is.EqualTo(new[] { SignalAnnonceur.Prolongation }));
            r = EnPartie();
            sorties.Clear();
            Passer(r, Photo(Phase.EnJeu, 1f, "pluie"), .2f);
            Passer(r, Photo(Phase.Finie, 0f, "pluie"), 2f);
            Assert.That(sorties, Is.Empty, "ni victoire ni défaite, et la météo en attente est oubliée");
        }

        // ---------------------------------------------------------------- l'écran et la musique

        [Test]
        public void PartezSEcritAuDepartPuisSEfface()
        {
            EtatHud Etat(Phase phase, float reste) => new EtatHud { PartieConnue = true, Phase = phase, Reste = reste, Duree = 180f };
            Assert.That(ContenuHud.Decompte(Etat(Phase.Decompte, 1.2f)), Is.EqualTo("2"));
            Assert.That(ContenuHud.Decompte(Etat(Phase.EnJeu, 179.9f)), Is.EqualTo("Partez !"));
            Assert.That(ContenuHud.Decompte(Etat(Phase.EnJeu, 180f - ContenuHud.DureePartez - .1f)), Is.Empty);
            Assert.That(ContenuHud.Decompte(new EtatHud { PartieConnue = true, Phase = Phase.EnJeu, Reste = 50f }), Is.Empty, "durée inconnue");
        }

        [Test]
        public void LaMusiqueAttendLeDepartQuandLeSignalSonne()
        {
            var r = new ReglesMusique(60f, 5f);
            var p = new PhotoMusique { PartieConnue = true, Phase = Phase.Decompte, Reste = 3f, AttendreLeDepart = true };
            Assert.That(r.Decider(p), Is.EqualTo(EtatMusique.Silence));
            p.Phase = Phase.EnJeu;
            p.Reste = 180f;
            Assert.That(r.Decider(p), Is.EqualTo(EtatMusique.Partie));
        }

        // ---------------------------------------------------------------- les fichiers

        [Test]
        public void ChaqueEvenementDuJardinASaPhrase()
        {
            var r = Resources.Load<ReglagesAnnonceur>(ReglagesAnnonceur.Chemin);
            Assert.That(r, Is.Not.Null, "Resources/" + ReglagesAnnonceur.Chemin);
            foreach (var c in new[] { r.note, r.partez, r.gobelin, r.prolongation }) Assert.That(c, Is.Not.Null);
            Assert.That(r.partez.length, Is.GreaterThan(r.note.length * 2f), "le départ tient plus longtemps que les notes");
            var jardin = new SerializedObject(AssetDatabase.LoadAssetAtPath<ReglagesMeteo>(
                "Assets/Froggy/Postes/5_MeteoEvenements/ReglagesMeteo_Jardin.asset"));
            int vus = 0;
            for (var it = jardin.GetIterator(); it.Next(true);)
                if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue is DefinitionEvenement e)
                {
                    vus++;
                    Assert.That(r.Meteo(e), Is.Not.Null, $"« {e.nom} » n'a pas de phrase (Tools/sons/genere_voix.py)");
                }
            Assert.That(vus, Is.GreaterThan(0));
        }

        [Test]
        public void UnePhraseFinitAvantQueLaMeteoCommence()
        {
            var r = Resources.Load<ReglagesAnnonceur>(ReglagesAnnonceur.Chemin);
            foreach (var p in r.meteo)
                Assert.That(p.clip.length + ReglesAnnonceur.Retard, Is.LessThan(5f), p.evenement.nom + " : 5 s d'annonce dans le jardin");
        }
    }
}
