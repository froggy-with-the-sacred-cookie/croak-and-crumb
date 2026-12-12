using System;
using System.IO;
using System.Linq;
using Froggy.Cameras;
using Froggy.Progression;
using NUnit.Framework;

namespace Froggy.Outils.Tests
{
    /// <summary>
    /// Menu de debug de la caméra (#99) : son cadre ne dépasse jamais le bas de l'écran. Un menu plus haut que la fenêtre
    /// s'arrête à la marge et défile ; un menu qui tient garde sa hauteur.
    /// </summary>
    public class MenuCameraTests
    {
        [Test]
        public void UnMenuQuiTientGardeSaHauteur()
        {
            Assert.That(MenuCamera.HauteurVisible(585f, 900f, 16f), Is.EqualTo(585f));
        }

        [TestCase(1001f, 900f)]   // le menu complet d'une vitrine dans une fenêtre de 900 px
        [TestCase(1001f, 600f)]
        [TestCase(1001f, 480f)]
        public void UnMenuTropHautSArreteAuBasDeLEcran(float menu, float ecran)
        {
            float visible = MenuCamera.HauteurVisible(menu, ecran, 16f);
            Assert.That(visible, Is.LessThan(menu), "il doit défiler");
            Assert.That(16f + visible, Is.LessThanOrEqualTo(ecran - 16f + 0.001f), "le cadre sort de l'écran");
        }

        [Test]
        public void MemeDansUneFenetreMinusculeIlResteUnCadre()
        {
            Assert.That(MenuCamera.HauteurVisible(1001f, 60f, 16f), Is.EqualTo(120f));
        }

        // ---------------------------------------------------------------- Progression (PROGRESSION-PLAN, tâche 14)

        [Test]
        public void SectionProgression_PresenteDansLeDebug()
        {
            CollectionAssert.AreEqual(new[] { "+2000 cookies", "+1000 froggycoins", "Profil à zéro", "Jour suivant", "Semaine suivante" },
                MenuCamera.OutilsProgression.Select(o => o.Libelle));
            // les boutons qui écrivent dans le profil : en développement seulement (le serveur refuse ailleurs)
            Assert.That(MenuCamera.OutilsProgressionVisibles("development"), Is.True);
            Assert.That(MenuCamera.OutilsProgressionVisibles("production"), Is.False);
            Assert.That(MenuCamera.OutilsProgressionVisibles(null), Is.False);
        }

        [Test]
        public void SectionProgression_LeServeurConnaitChaqueOutil()
        {
            // sur un faux stockage : aucun appel aux services de Unity
            var v = ValeursProgression.DepuisRc(File.ReadAllText("Assets/Froggy/Services/Progression.rc"));
            foreach (var o in MenuCamera.OutilsProgression)
            {
                var s = new ServiceProgression(new ServiceProgressionTests.FauxStockage(), v,
                    () => new DateTime(2026, 12, 10, 19, 0, 0, DateTimeKind.Utc), "development", new Random(1));
                ReponseProfil r = s.OutilsDev(o.Action, o.Valeur).GetAwaiter().GetResult();
                Assert.That(r.Erreur, Is.Null, o.Libelle);
            }
        }
    }
}
