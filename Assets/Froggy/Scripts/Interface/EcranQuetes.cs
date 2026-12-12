using System.Collections.Generic;
using System.Text;
using Froggy.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>
    /// « Quêtes » (PROGRESSION.md, section 5), ouvert par le bouton « Quêtes (N) » de l'en-tête de l'accueil :
    /// Bienvenue dans la mare (tant qu'il en reste), Du jour (un « Changer » par quête, éteint une fois le changement du
    /// jour utilisé, et le temps avant la prochaine quête) et De la semaine (les jours qui lui restent). Il montre la
    /// réponse du serveur (ProfilJoueur) ; « Changer » demande au serveur. À la manette : le focus part sur le premier
    /// « Changer » actif, sinon sur « Retour ».
    /// </summary>
    public sealed class EcranQuetes : EcranMenu
    {
        private float ligne = 50f, section = 48f;   // « La peau » : plus hautes quand il y a peu de quêtes

        private RectTransform lignes;
        private Button retour;
        private Text message;
        private readonly List<Button> changer = new List<Button>();
        private readonly List<Text> textes = new List<Text>();
        private bool bienvenue, enCours;
        private string prochaine = "";

        public override Selectable PremierFocus
        {
            get
            {
                foreach (var b in changer)
                    if (b != null && b.interactable) return b;
                return retour;
            }
        }

        /// <summary>La section « Bienvenue dans la mare » est montrée (il reste des quêtes de bienvenue).</summary>
        public bool BienvenueVisible => bienvenue;

        /// <summary>Les « Changer », un par quête du jour, dans l'ordre.</summary>
        public IReadOnlyList<Button> BoutonsChanger => changer;

        /// <summary>Tous les textes des quêtes, une ligne chacun.</summary>
        public string TexteQuetes
        {
            get
            {
                var sb = new StringBuilder();
                foreach (var t in textes)
                    if (t != null) sb.Append(t.text).Append('\n');
                return sb.ToString();
            }
        }

        /// <summary>« Nouvelle quête dans 9 h (3 au plus) », ou vide.</summary>
        public string TexteProchaine => prochaine;

        public override bool Retour()
        {
            Revenir();
            return true;
        }

        private void Revenir()
        {
            if (Menu != null) Menu.Afficher(Ecran.Accueil);
        }

        protected override void Construire()
        {
            FabriqueMenu f = Fabrique;
            // « La peau » : l'onglet ouvert dit déjà le nom de l'écran
            if (!ThemePeau.Actif) f.Titre("Quêtes", transform, new Vector2(0f, 440f));
            RectTransform panneau = FabriqueMenu.Panneau("Panneau", transform, new Vector2(0f, -55f),
                new Vector2(1500f, 830f), FabriqueMenu.Nuit, FabriqueMenu.Turquoise);
            lignes = FabriqueMenu.Zone("Quêtes", panneau, new Vector2(0f, 40f), new Vector2(1400f, 700f));
            retour = f.Pilule("Retour", panneau, new Vector2(-560f, -350f), new Vector2(300f, 80f), Revenir);
            message = f.Texte("", panneau, 26, FabriqueMenu.Corail, TextAnchor.MiddleCenter, new Vector2(150f, -350f), new Vector2(900f, 40f));
            Montrer(null);
        }

        private void OnEnable()
        {
            ProfilJoueur.Change += Suivre;
            if (retour != null) Montrer(ProfilJoueur.Actuel);
            if (Application.isPlaying) _ = ProfilJoueur.Rafraichir();   // l'heure et les quêtes du moment
        }

        private void OnDisable() => ProfilJoueur.Change -= Suivre;

        private void Suivre() => Montrer(ProfilJoueur.Actuel);

        /// <summary>Montre les quêtes de ce profil ; null (hors ligne, ou pas encore de réponse) : le message hors ligne.</summary>
        public void Montrer(ReponseProfil r)
        {
            GameObject avant = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool focusPerdu = isActiveAndEnabled && (avant == null || avant.transform.IsChildOf(lignes));
            Vider();

            Profil p = r?.Profil;
            if (ThemePeau.Actif) Aerer(p);
            float y = ThemePeau.Actif ? 315f : 330f;
            if (p == null)
            {
                bienvenue = false;
                prochaine = "";
                Ecrire(ContenuProgression.HorsLigneAccueil, FabriqueMenu.Ivoire, ref y);
            }
            else
            {
                string jour = ReglesCalendrier.Jour(r.MaintenantUtc, r.HeureRemiseUtc);
                string semaine = ReglesCalendrier.Semaine(r.MaintenantUtc, r.HeureRemiseUtc);
                bool changerPermis = p.ChangementDuJour != jour && !enCours;

                bienvenue = p.Bienvenue != null && p.Bienvenue.Count > 0;
                if (bienvenue)
                {
                    TitreSection("Bienvenue dans la mare", ref y);
                    foreach (var q in p.Bienvenue) Quete(r, q, ref y);
                }

                TitreSection("Du jour", ref y);
                int jourCount = p.Jour?.Count ?? 0;
                for (int i = 0; i < jourCount; i++)
                {
                    int index = i;
                    Quete(r, p.Jour[i], ref y, () => Changer(index), changerPermis);
                }
                prochaine = ContenuProgression.ProchaineQuete(
                    ReglesCalendrier.AvantProchainJour(r.MaintenantUtc, r.HeureRemiseUtc), jourCount, r.QuetesJourMax);
                if (prochaine != "") Ecrire(prochaine, FabriqueMenu.Brume, ref y);

                TitreSection("De la semaine", ref y);
                if (p.Semaine != null) Quete(r, p.Semaine, ref y, reste: ContenuProgression.ResteSemaine(semaine, jour));
                else Ecrire("Faite ! La prochaine arrive lundi", FabriqueMenu.Brume, ref y);
            }

            Relier();
            if (focusPerdu && EventSystem.current != null && PremierFocus != null) PremierFocus.Select();
        }

        // les lignes se partagent la hauteur du panneau : trois sections et dix quêtes y tiennent, deux ou trois respirent
        private void Aerer(Profil p)
        {
            int n = 4 + (p?.Jour?.Count ?? 0);   // deux titres, la semaine, « Nouvelle quête dans… »
            if (p?.Bienvenue != null && p.Bienvenue.Count > 0) n += 1 + p.Bienvenue.Count;
            ligne = section = Mathf.Clamp(620f / n, 48f, 78f);
        }

        // une quête : son texte, où elle en est, ce qu'elle rapporte, puis « Changer » (du jour) ou ce qui lui reste (semaine)
        private void Quete(ReponseProfil r, QueteEnCours q, ref float y, UnityEngine.Events.UnityAction changerAction = null,
            bool changerPermis = false, string reste = null)
        {
            FicheQuete f = Fiche(r, q.Id);
            FabriqueMenu fab = Fabrique;
            string texte = f != null ? ContenuProgression.TexteQuete(f, q) : q.Id;
            if (ThemePeau.Actif)
            {
                Text t = fab.Texte(texte, lignes, 32, FabriqueMenu.Ivoire, TextAnchor.MiddleLeft, new Vector2(-370f, y), new Vector2(620f, 46f));
                t.resizeTextForBestFit = true;
                t.resizeTextMaxSize = 32;
                t.resizeTextMinSize = 22;
                textes.Add(t);
                if (f != null)
                {
                    Especes.Habit h = ThemePeau.Habit;
                    DecorPeau.Remplir(DecorPeau.Barre(lignes, DecorPeau.Centre, 920f, 540f - y - 9f, 220f, 18f, ThemePeau.Creux(h, .2f), h.Nuit),
                        q.Progres / (float)Mathf.Max(1, f.Objectif));
                }
            }
            else textes.Add(fab.Texte(texte, lignes, 30, FabriqueMenu.Ivoire, TextAnchor.MiddleLeft, new Vector2(-310f, y), new Vector2(740f, 44f)));
            if (f != null)
            {
                textes.Add(fab.Texte($"{q.Progres} / {f.Objectif}", lignes, 30, FabriqueMenu.Ivoire, TextAnchor.MiddleRight,
                    new Vector2(ThemePeau.Actif ? 260f : 150f, y), new Vector2(160f, 44f)));
                textes.Add(fab.Texte($"+{f.Recompense}", lignes, 30, FabriqueMenu.Anis, TextAnchor.MiddleRight,
                    new Vector2(ThemePeau.Actif ? 395f : 300f, y), new Vector2(110f, 44f)));
                Cookie(new Vector2(ThemePeau.Actif ? 476f : 380f, y));
            }
            if (changerAction != null)
            {
                Button b = fab.Pilule("Changer", lignes, new Vector2(ThemePeau.Actif ? 610f : 560f, y),
                    ThemePeau.Actif ? new Vector2(176f, Mathf.Min(60f, ligne - 8f)) : new Vector2(200f, 46f), changerAction);
                FabriqueMenu.Activer(b, changerPermis);
                changer.Add(b);
            }
            else if (!string.IsNullOrEmpty(reste))
                textes.Add(fab.Texte(reste, lignes, 28, FabriqueMenu.Brume, TextAnchor.MiddleCenter, new Vector2(ThemePeau.Actif ? 602f : 560f, y), new Vector2(200f, 44f)));
            y -= ligne;
        }

        private void TitreSection(string titre, ref float y)
        {
            if (y < (ThemePeau.Actif ? 315f : 330f)) y -= 8f;   // un peu d'air avant une nouvelle section
            bool peau = ThemePeau.Actif;
            Text t = Fabrique.Texte(titre, lignes, peau ? 34 : 32, FabriqueMenu.Turquoise, TextAnchor.MiddleLeft, new Vector2(peau ? -310f : -330f, y), new Vector2(740f, peau ? 50f : 44f));
            if (peau) t.font = Fabrique.PoliceTitre;
            textes.Add(t);
            y -= section;
        }

        private void Ecrire(string texte, Color couleur, ref float y)
        {
            textes.Add(Fabrique.Texte(texte, lignes, 28, couleur, TextAnchor.MiddleLeft, new Vector2(ThemePeau.Actif ? -180f : -310f, y), new Vector2(1000f, 44f)));
            y -= ligne;
        }

        private void Cookie(Vector2 position)
        {
            var objet = new GameObject("Cookie", typeof(RectTransform), typeof(Image));
            objet.transform.SetParent(lignes, false);
            var icone = objet.GetComponent<Image>();
            icone.sprite = Resources.Load<Sprite>(VueHud.DossierIcones + "cookie");
            icone.preserveAspect = true;
            icone.raycastTarget = false;
            if (icone.sprite == null) icone.color = FabriqueMenu.Anis;
            FabriqueMenu.Placer(icone.rectTransform, position, new Vector2(38f, 38f));
        }

        private static FicheQuete Fiche(ReponseProfil r, string id)
        {
            if (r?.Fiches != null)
                foreach (var f in r.Fiches)
                    if (f != null && f.Id == id) return f;
            return null;
        }

        // « Changer » : le serveur tire une autre quête à la place ; la réponse revient par ProfilJoueur
        private async void Changer(int index)
        {
            if (enCours) return;
            enCours = true;
            foreach (var b in changer) FabriqueMenu.Activer(b, false);
            message.text = "";
            ReponseProfil r = await ClientProgression.ChangerQuete(index);
            enCours = false;
            if (this == null) return;   // l'écran est parti pendant l'attente
            message.text = r == null ? ContenuProgression.HorsLigneAccueil : r.Erreur ?? "";
            ProfilJoueur.Recevoir(r);
            Montrer(ProfilJoueur.Actuel);
        }

        // la manette : les « Changer » actifs de haut en bas, puis « Retour »
        private void Relier()
        {
            var chaine = new List<Selectable>();
            foreach (var b in changer)
                if (b.interactable) chaine.Add(b);
            chaine.Add(retour);
            for (int i = 0; i < chaine.Count; i++)
                chaine[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? chaine[i - 1] : Menu != null ? Menu.OngletActif : null,
                    selectOnDown = i < chaine.Count - 1 ? chaine[i + 1] : null,
                };
        }

        private void Vider()
        {
            changer.Clear();
            textes.Clear();
            for (int i = lignes.childCount - 1; i >= 0; i--)
            {
                GameObject enfant = lignes.GetChild(i).gameObject;
                enfant.SetActive(false);
                if (Application.isPlaying) Destroy(enfant);
                else DestroyImmediate(enfant);
            }
        }
    }
}
