using Froggy.Interface;
using Froggy.Regles;
using Froggy.Reseau;
using UnityEngine;

namespace Froggy.Audio
{
    /// <summary>
    /// La musique du jeu (P6-08) : un seul propriétaire, installé tout seul au lancement et gardé d'une scène à l'autre,
    /// comme le HUD. Le thème au menu ; en partie, la musique du jardin dosée selon la partie (ReglesMusique) ; un jingle
    /// à la fin. En ligne, il lit la partie que l'hôte envoie (PartieReseau), comme le HUD : chaque machine joue sa
    /// musique, rien ne passe par le réseau.
    /// Deux versions (VersionSons) : en morceaux (ElevenLabs, par défaut), chaque morceau joue son intro puis sa boucle,
    /// et celui de la dernière minute prend la place de celui de la partie sur une barre de mesure ; en couches (Sound
    /// Forge, menu Froggy ▸ Sons d'avant ▸ Musique), les quatre couches du jardin lues ensemble, la tension ajoutée.
    /// Le volume suit « Musique » des Paramètres (ReglagesJoueur.volumeMusique), relu à chaque image.
    /// Menu Froggy ▸ Musique pour la couper dans l'éditeur.
    /// </summary>
    public sealed class MusiqueJeu : MonoBehaviour
    {
        private const string CleActive = "Froggy.Musique.active";
        private const float Recherche = .5f;       // tant qu'il manque une partie, on la cherche toutes les 0,5 s
        private const float FonduDepart = .05f;    // au « Partez ! », la musique entre d'un coup
        private const double Avance = .1;          // les couches partent 0,1 s après la demande, toutes au même échantillon

        public static MusiqueJeu Actuelle { get; private set; }

        /// <summary>Vrai si la musique joue dans l'éditeur (EditorPrefs, gardé d'une session à l'autre) ; un build la joue.</summary>
        public static bool Active
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(CleActive, true);
#else
                return true;
#endif
            }
            set
            {
#if UNITY_EDITOR
                UnityEditor.EditorPrefs.SetBool(CleActive, value);
#endif
                if (Actuelle != null) Actuelle.enabled = value;
            }
        }

        // sans rechargement du domaine à l'entrée en mode Play, la musique de la partie d'avant resterait
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider() => Actuelle = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installer()
        {
            if (Actuelle != null || FindAnyObjectByType<MusiqueJeu>(FindObjectsInactive.Include) != null) return;
            var reglages = ReglagesMusique.Charger(VersionSons.MusiqueAvant);
            if (reglages == null) return;
            var go = new GameObject("Musique");
            go.SetActive(false);
            DontDestroyOnLoad(go);
            var musique = go.AddComponent<MusiqueJeu>();
            musique.Regler(reglages);
            musique.enabled = Active;
            go.SetActive(true);
        }

        [SerializeField] private ReglagesMusique reglages;

        private ReglesMusique regles;
        private readonly MelangeurMusique melangeur = new MelangeurMusique();
        private AudioSource sourceMenu, sourceJingle, sourceMonteeXp, sourceNiveau;
        private readonly AudioSource[] couches = new AudioSource[4];
        private LecteurMorceau lecteurMenu, lecteurPartie, lecteurDerniereMinute;
        private static readonly Couche[] VoixDesMorceaux = { Couche.Menu, Couche.MorceauPartie, Couche.MorceauDerniereMinute };
        [System.NonSerialized] private bool couchesEnMarche;
        [System.NonSerialized] private double debutCouches;

        private DeroulementPartie deroulement;
        private PartieCookies cookies;
        [System.NonSerialized] private float prochaineRecherche;

        /// <summary>Ce que joue la musique.</summary>
        public EtatMusique Etat => regles != null ? regles.Etat : EtatMusique.Silence;

        /// <summary>Les réglages à jouer (l'installation, ou un test).</summary>
        public void Regler(ReglagesMusique r)
        {
            reglages = r;
            regles = r != null ? new ReglesMusique(r.seuilDerniereMinute, r.margeSortie) : null;
        }

        private void Awake()
        {
            if (Actuelle != null && Actuelle != this) { Destroy(this); return; }
            Actuelle = this;
            sourceMenu = NouvelleSource("Menu", true);
            for (int i = 0; i < couches.Length; i++) couches[i] = NouvelleSource(((Couche)(i + 1)).ToString(), true);
            sourceJingle = NouvelleSource("Jingle", false);
            sourceMonteeXp = NouvelleSource("Montée d'XP", true);
            sourceNiveau = NouvelleSource("Niveau gagné", false);
            lecteurMenu = new LecteurMorceau(NouvelleSource("Menu (intro)", false), NouvelleSource("Menu (boucle)", true));
            lecteurPartie = new LecteurMorceau(NouvelleSource("Partie (intro)", false), NouvelleSource("Partie (boucle)", true));
            lecteurDerniereMinute = new LecteurMorceau(NouvelleSource("Dernière minute (intro)", false),
                NouvelleSource("Dernière minute (boucle)", true));
            if (regles == null && reglages != null) Regler(reglages);
        }

        private void OnDestroy()
        {
            if (Actuelle == this) Actuelle = null;
        }

        private void OnEnable() => VueHud.Xp += EntendreXp;

        private void OnDisable()
        {
            // coupée (menu Froggy ▸ Musique) : tout se tait ; rallumée, elle reprend l'état de la partie
            VueHud.Xp -= EntendreXp;
            if (sourceMenu != null) sourceMenu.Stop();
            if (sourceJingle != null) sourceJingle.Stop();
            if (sourceMonteeXp != null) sourceMonteeXp.Stop();
            if (sourceNiveau != null) sourceNiveau.Stop();
            ArreterCouches();
            lecteurMenu?.Arreter();
            lecteurPartie?.Arreter();
            lecteurDerniereMinute?.Arreter();
            if (reglages != null) Regler(reglages);
            melangeur.Viser(default, 0d, 0d, 0f, 0f);
            melangeur.Avancer(0d, 0f);
        }

        /// <summary>Passe à la version demandée par VersionSons (menu Froggy ▸ Sons d'avant), tout de suite.</summary>
        public void ChangerDeVersion()
        {
            var r = ReglagesMusique.Charger(VersionSons.MusiqueAvant);
            if (r == null || r == reglages) return;
            bool active = enabled;
            enabled = false;          // tout se tait (OnDisable)
            Regler(r);
            enabled = active;         // l'image suivante reprend l'état de la partie avec la nouvelle version
        }

        private AudioSource NouvelleSource(string nom, bool boucle)
        {
            var enfant = new GameObject(nom);
            enfant.transform.SetParent(transform, false);
            var s = enfant.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = boucle;
            s.spatialBlend = 0f;
            s.priority = 0;                 // la musique ne se fait jamais voler sa voix
            s.bypassReverbZones = true;
            s.dopplerLevel = 0f;
            s.volume = 0f;
            return s;
        }

        private void Update()
        {
            if (reglages == null || regles == null) return;
            Chercher();
            var photo = Photographier();
            EtatMusique avant = regles.Etat;
            EtatMusique apres = regles.Decider(photo);
            double maintenant = AudioSettings.dspTime;
            if (apres != avant) Changer(avant, apres, maintenant);
            melangeur.Avancer(maintenant, Time.unscaledDeltaTime);
            Appliquer();
        }

        // ---------------------------------------------------------------- Trouver et lire la partie

        private void Chercher()
        {
            if (Time.unscaledTime < prochaineRecherche) return;
            prochaineRecherche = Time.unscaledTime + Recherche;
            var reseau = PartieReseau.Actuelle;
            if (reseau != null && reseau.Deroulement != null)
            {
                deroulement = reseau.Deroulement;
                cookies = reseau.Cookies;
            }
            if (deroulement == null) deroulement = FindAnyObjectByType<DeroulementPartie>();
            if (cookies == null && deroulement != null)
                cookies = deroulement.TryGetComponent(out PartieCookies voisin) ? voisin : FindAnyObjectByType<PartieCookies>();
        }

        private PhotoMusique Photographier()
        {
            var p = new PhotoMusique
            {
                MenuVisible = MenuPrincipal.MenuVisible(),
                PartieConnue = deroulement != null && deroulement.Regles != null,
                Gagnant = ReglesPartie.Personne,
                Local = ReglesPartie.Personne,
                Equipes = ReglesEquipes.Actuelles,   // 2v2 : l'allié du gagnant entend la victoire
                AttendreLeDepart = VersionAnnonceur.Depart,
            };
            if (!p.PartieConnue) return p;
            ReglesPartie r = deroulement.Regles;
            p.Phase = r.Phase;
            p.Reste = r.Reste;
            p.Gagnant = r.Gagnant;
            if (r.Phase == Phase.Finie) p.Local = JoueurLocal();
            return p;
        }

        /// <summary>Le joueur de cette machine : la même règle que le HUD (HudPartie.JoueurLocal).</summary>
        private int JoueurLocal()
        {
            var salon = Salon.Local;
            if (PartieReseau.Actuelle != null && salon != null && salon.Connecte)
            {
                MembreSalon? moi = salon.Moi;
                if (moi.HasValue) return moi.Value.Numero;
            }
            if (cookies != null)
                foreach (var porteur in cookies.Porteurs)
                    if (HudPartie.EstJoueurLocal(porteur)) return porteur.Joueur;
            return ReglesPartie.Personne;
        }

        // ---------------------------------------------------------------- Jouer

        private void Changer(EtatMusique avant, EtatMusique apres, double maintenant)
        {
            if (reglages.EnMorceaux)
            {
                ChangerMorceaux(avant, apres, maintenant);
                return;
            }
            Dosage dosage = ReglesMusique.DosageDe(apres);
            if (dosage.Menu > 0f && !sourceMenu.isPlaying && reglages.menu != null)
            {
                sourceMenu.clip = reglages.menu;
                sourceMenu.volume = 0f;
                sourceMenu.Play();
            }
            if (dosage.Jardin && !couchesEnMarche) DemarrerCouches(maintenant);

            double debut = maintenant;
            if (couchesEnMarche && ReglesMusique.AttendLaMesure(avant, apres))
                debut = ReglesMusique.ProchaineMesure(debutCouches, maintenant, reglages.DureeMesure);
            float montee = apres == EtatMusique.DerniereMinute ? reglages.fonduTension
                : AuDepart(avant, apres) ? FonduDepart : reglages.fonduEntree;
            float descente = ReglesMusique.JoueUnJingle(apres) ? reglages.fonduFin : reglages.fonduSortie;
            melangeur.Viser(dosage, debut, maintenant, montee, descente);
            Jingle(apres);
        }

        private static bool AuDepart(EtatMusique avant, EtatMusique apres) =>
            avant == EtatMusique.Silence && apres == EtatMusique.Partie;

        private void Jingle(EtatMusique apres)
        {
            if (ReglesMusique.JoueUnJingle(apres))
            {
                sourceJingle.clip = apres == EtatMusique.Victoire ? reglages.victoire : reglages.defaite;
                if (sourceJingle.clip != null) sourceJingle.Play();
            }
            else if (sourceJingle.isPlaying) sourceJingle.Stop();   // « Rejouer » pendant le jingle
        }

        /// <summary>
        /// En morceaux : un seul morceau du jardin sonne à la fois. Celui qui entre pendant que l'autre joue attend la
        /// barre de mesure de l'autre ; il y sonne pleinement dès sa première barre (sa levée part juste avant) et l'autre
        /// s'efface en fonduBascule. Sinon il part tout de suite, en fondu d'entrée. La fin n'attend jamais.
        /// </summary>
        private void ChangerMorceaux(EtatMusique avant, EtatMusique apres, double maintenant)
        {
            Dosage dosage = ReglesMusique.DosageDe(apres, enMorceaux: true);
            if (dosage.Menu > 0f) DemarrerMenu(maintenant);

            double debut = maintenant;
            bool bascule = false;
            Couche? entrante = dosage.MorceauPartie > 0f ? Couche.MorceauPartie
                : dosage.MorceauDerniereMinute > 0f ? Couche.MorceauDerniereMinute : (Couche?)null;
            if (entrante.HasValue && !Lecteur(entrante.Value).EnMarche)
            {
                Couche c = entrante.Value;
                ReglagesMusique.Morceau m = reglages.MorceauDe(c);
                LecteurMorceau autre = Lecteur(c == Couche.MorceauPartie ? Couche.MorceauDerniereMinute : Couche.MorceauPartie);
                double barre = maintenant + Avance + m.premiereMesure;
                if (autre.EnMarche && ReglesMusique.AttendLaMesure(avant, apres))
                {
                    barre = autre.ProchaineMesure(barre);
                    debut = barre;
                    bascule = true;
                }
                if (m.Rempli) Lecteur(c).Demarrer(m, barre);
                melangeur.Forcer(c, bascule ? 1f : 0f);
            }
            float montee = bascule ? 0f : AuDepart(avant, apres) ? FonduDepart : reglages.fonduEntree;
            float descente = ReglesMusique.JoueUnJingle(apres) ? reglages.fonduFin
                : bascule ? reglages.fonduBascule : reglages.fonduSortie;
            melangeur.Viser(dosage, debut, maintenant, montee, descente);
            Jingle(apres);
        }

        private void DemarrerMenu(double maintenant)
        {
            var m = reglages.morceauMenu;
            if (m != null && m.Rempli)
            {
                if (lecteurMenu.EnMarche) return;
                lecteurMenu.Demarrer(m, maintenant + Avance + m.premiereMesure);
                melangeur.Forcer(Couche.Menu, 0f);
            }
            else if (!sourceMenu.isPlaying && reglages.menu != null)
            {
                sourceMenu.clip = reglages.menu;
                sourceMenu.volume = 0f;
                sourceMenu.Play();
            }
        }

        private LecteurMorceau Lecteur(Couche c) => c switch
        {
            Couche.Menu => lecteurMenu,
            Couche.MorceauPartie => lecteurPartie,
            _ => lecteurDerniereMinute,
        };

        private void DemarrerCouches(double maintenant)
        {
            melangeur.CouperJardin();
            debutCouches = maintenant + Avance;
            for (int i = 0; i < couches.Length; i++)
            {
                var s = couches[i];
                s.clip = reglages.Clip((Couche)(i + 1));
                s.volume = 0f;
                if (s.clip != null) s.PlayScheduled(debutCouches);
            }
            couchesEnMarche = true;
        }

        private void ArreterCouches()
        {
            foreach (var s in couches)
                if (s != null) s.Stop();
            couchesEnMarche = false;
        }

        private void Appliquer()
        {
            float jingle = reglages.volume * ReglagesJoueur.Actuels.volumeMusique;
            float general = jingle * Annonceur.Baisse;   // elle s'efface sous une phrase du commentateur
            foreach (var c in VoixDesMorceaux)
            {
                var lecteur = Lecteur(c);
                lecteur.Volume = melangeur.Volume(c) * general;
                if (lecteur.EnMarche && melangeur.Muette(c)) lecteur.Arreter();
            }
            sourceMenu.volume = melangeur.Volume(Couche.Menu) * general;
            if (sourceMenu.isPlaying && melangeur.Volume(Couche.Menu) <= 0f && melangeur.Cible(Couche.Menu) <= 0f)
                sourceMenu.Stop();
            for (int i = 0; i < couches.Length; i++) couches[i].volume = melangeur.Volume((Couche)(i + 1)) * general;
            if (couchesEnMarche && melangeur.JardinMuet) ArreterCouches();
            sourceJingle.volume = jingle;
            sourceMonteeXp.volume = jingle;
            sourceNiveau.volume = jingle;
        }

        // la barre d'XP de l'écran de fin (VueHud) : une boucle pendant qu'elle monte, un effet à chaque niveau passé
        private void EntendreXp(EvenementXp e)
        {
            if (reglages == null || sourceMonteeXp == null) return;
            switch (e)
            {
                case EvenementXp.Debut:
                    if (reglages.monteeXp == null) break;
                    sourceMonteeXp.clip = reglages.monteeXp;
                    sourceMonteeXp.Play();
                    break;
                case EvenementXp.Niveau:
                    if (reglages.niveauGagne != null) sourceNiveau.PlayOneShot(reglages.niveauGagne);
                    break;
                default:
                    sourceMonteeXp.Stop();
                    break;
            }
        }

        /// <summary>
        /// Joue un morceau : l'intro, puis la boucle enchaînée à l'échantillon près (PlayScheduled sur le temps audio).
        /// Les deux sources gardent le même volume.
        /// </summary>
        private sealed class LecteurMorceau
        {
            private readonly AudioSource intro, boucle;
            private ReglagesMusique.Morceau morceau;

            public LecteurMorceau(AudioSource intro, AudioSource boucle)
            {
                this.intro = intro;
                this.boucle = boucle;
            }

            public bool EnMarche { get; private set; }

            /// <summary>L'instant (temps audio) de sa première barre de mesure.</summary>
            public double PremiereMesure { get; private set; }

            public float Volume
            {
                set
                {
                    intro.volume = value;
                    boucle.volume = value;
                }
            }

            /// <summary>Lance le morceau pour que sa première barre tombe à « barre » (sa levée part avant).</summary>
            public void Demarrer(ReglagesMusique.Morceau m, double barre)
            {
                Arreter();
                morceau = m;
                PremiereMesure = barre;
                double debut = barre - m.premiereMesure;
                boucle.clip = m.boucle;
                if (m.intro != null)
                {
                    intro.clip = m.intro;
                    intro.PlayScheduled(debut);
                    boucle.PlayScheduled(debut + (double)m.intro.samples / m.intro.frequency);
                }
                else boucle.PlayScheduled(debut);
                EnMarche = true;
            }

            public void Arreter()
            {
                intro.Stop();
                boucle.Stop();
                EnMarche = false;
            }

            /// <summary>La prochaine barre de mesure à partir de « t » (temps audio).</summary>
            public double ProchaineMesure(double t) =>
                morceau == null ? t : ReglesMusique.ProchaineMesure(PremiereMesure, t, morceau.DureeMesure);
        }
    }
}
