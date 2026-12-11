using System;
using System.Collections.Generic;
using Froggy.Interface;
using Froggy.Objets;
using Froggy.Personnages;
using Froggy.Regles;
using Froggy.Socle;
using UnityEngine;
using UnityEngine.Audio;

namespace Froggy.Audio
{
    /// <summary>
    /// Lecture locale des effets avec des voix spatialisées et une limite par événement. En jeu, le préfabriqué
    /// Resources/Sons_Froggy est posé tout seul s'il manque (EquipeurSons, #157). Le volume suit Paramètres ▸ Effets.
    /// Deux catalogues : les effets ElevenLabs (Froggy_Sons_ElevenLabs, choisis par Florent en décembre 2026) et ceux
    /// d'avant, faits par Pauline avec Sound Forge (Froggy_Sons), rappelés par le menu Froggy ▸ Sons d'avant (VersionSons).
    /// La torgnole sonne au contact de la main et le cookie lâché à son arrivée au sol (11 décembre 2026, ReglesImpact) :
    /// un son qui part avant ce qu'on voit casse l'impact. Ces deux-là sont programmés à l'échantillon (PlayScheduled).
    /// </summary>
    public sealed class SonsPartie : MonoBehaviour
    {
        /// <summary>Le préfabriqué du lecteur, sous un dossier Resources.</summary>
        public const string Chemin = "Sons_Froggy";

        [SerializeField] private CatalogueSons catalogue;
        [Tooltip("Les effets d'avant (Sound Forge), joués quand Froggy ▸ Sons d'avant ▸ Effets est coché.")]
        [SerializeField] private CatalogueSons catalogueAvant;
        [SerializeField] private AudioMixerGroup sortie;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;

        private const int MaxVoix = 24;

        /// <summary>En ligne, l'écart toléré entre la position reçue et la Froggy montrée ici (retard de la copie), en m.</summary>
        private const float EcartTorgnole = .75f, EcartCookieSacre = 1f;

        private sealed class Etat
        {
            public CatalogueSons.Evenement Reglages;
            public AudioClip[] Clips;
            public VariantesSansRepetition Variantes;
            public double DerniereLecture = double.NegativeInfinity;
        }

        private sealed class Voix
        {
            public AudioSource Source;
            public IdSon Son;
            public double Debut;
            public double Fin;
        }

        private readonly Dictionary<IdSon, Etat> etats = new();
        private readonly List<Voix> voix = new();
        private readonly System.Random hasard = new();
        private readonly List<(IdSon son, Vector3 ou)> aJouer = new();
        private DeroulementPartie deroulement;

        public static SonsPartie Actif { get; private set; }
        public float Volume { get => volume; set => volume = Mathf.Clamp01(value); }
        /// <summary>Le catalogue joué : celui d'avant si VersionSons.EffetsAvant (et s'il est posé), sinon le nouveau.</summary>
        public CatalogueSons Catalogue => VersionSons.EffetsAvant && catalogueAvant != null ? catalogueAvant : catalogue;

        // sans rechargement du domaine à l'entrée en mode Play, le lecteur de la partie d'avant resterait nommé
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Vider() => Actif = null;

        private void OnEnable()
        {
            if (Actif != null && Actif != this) return;
            Actif = this;
            Recharger();
            EvenementsPartie.Emis += Reagir;
        }

        /// <summary>Relit le catalogue joué (au démarrage, et quand on change de version en cours de partie).</summary>
        public void Recharger()
        {
            etats.Clear();
            var actuel = Catalogue;
            if (actuel == null) return;
            foreach (var evenement in actuel.Evenements)
            {
                if (evenement == null || evenement.variantes == null) continue;
                var clips = Array.FindAll(evenement.variantes, clip => clip != null);
                if (clips.Length == 0) continue;
                etats.TryAdd(evenement.id, new Etat {
                    Reglages = evenement, Clips = clips,
                    Variantes = new VariantesSansRepetition(clips.Length, hasard)
                });
            }
        }

        private void OnDisable()
        {
            if (Actif != this) return;
            EvenementsPartie.Emis -= Reagir;
            foreach (var v in voix)
            {
                v.Source.Stop();
                v.Fin = double.NegativeInfinity;
            }
            Actif = null;
        }

        private void Reagir(EvenementPartie evenement)
        {
            bool miroir = false;
            IReadOnlyList<PorteurCookies> joueurs = Array.Empty<PorteurCookies>();
            if (evenement.Type == TypeEvenement.CoupDonne && evenement.Objet == null)
            {
                if (deroulement == null) deroulement = FindAnyObjectByType<DeroulementPartie>();
                miroir = deroulement != null && deroulement.Miroir;
                if (miroir) joueurs = FindObjectsByType<PorteurCookies>();
            }
            aJouer.Clear();
            SonsDe(evenement, miroir, joueurs, aJouer);
            foreach (var (son, ou) in aJouer) Jouer(son, ou, 1f, Delai(evenement, son, ReglesImpact.Avant));
        }

        /// <summary>
        /// Quand ce son doit partir après l'événement, en s : l'impact d'une torgnole au contact de la main, le cookie
        /// lâché quand il touche le sol (après le contact du coup qui le fait tomber, s'il y en a un en route). Le reste,
        /// tout de suite ; tout, avec la torgnole d'avant.
        /// </summary>
        public static float Delai(in EvenementPartie e, IdSon son, bool avant)
        {
            if (avant) return 0f;
            if (son == IdSon.TorgnoleImpact && e.Type == TypeEvenement.CoupDonne) return ReglesImpact.Contact(false);
            if (son == IdSon.CookieLache && e.Type == TypeEvenement.CookieLache && e.Auteur != null
                && e.Auteur.GetComponent<FroggyApparence>() != null)   // une Froggy : son cookie tombe de sa tête
                return Impacts.AvantCoup(e.Auteur) + ReglesImpact.Vol(false);
            return 0f;
        }

        /// <summary>
        /// Les sons d'un événement de partie, et où les jouer (#157). En ligne, chez un joueur qui n'est pas l'hôte
        /// (« miroir »), l'événement relayé n'a pas d'« Objet » : la cible d'une torgnole se retrouve parmi « joueurs »
        /// à la position reçue, et le cookie sacré est ramassé si cette position est au-dessus de son porteur (lâché, il
        /// tombe à côté de lui). Les deux sont des approximations : un cookie sacré lâché contre un mur sonne comme ramassé.
        /// </summary>
        public static void SonsDe(in EvenementPartie e, bool miroir, IReadOnlyList<PorteurCookies> joueurs,
            List<(IdSon son, Vector3 ou)> sons)
        {
            switch (e.Type)
            {
                case TypeEvenement.CookieRamasse: sons.Add((IdSon.CookieRamasse, e.Position)); break;
                case TypeEvenement.CookieLache: sons.Add((IdSon.CookieLache, e.Position)); break;
                case TypeEvenement.ObjetUtilise:
                    // l'événement ne porte pas d'objet : la fiche utilisée se lit sur la Froggy qui l'a utilisée
                    if (e.Objet != null && e.Objet.TryGetComponent<SonObjet>(out var sonObjet))
                        sons.Add((sonObjet.Utilisation, e.Position));
                    else if (e.Auteur != null && e.Auteur.TryGetComponent<PorteurObjet>(out var porteur)
                             && SonDeLObjet(porteur.DernierUtilise) is IdSon utilisation)
                        sons.Add((utilisation, e.Position));
                    break;
                case TypeEvenement.CoupDonne:
                    sons.Add((IdSon.TorgnoleElan, e.Auteur != null ? e.Auteur.transform.position : e.Position));
                    GameObject cible = e.Objet != null ? e.Objet : miroir ? JoueurA(e.Position, e.Auteur, joueurs) : null;
                    if (cible != null && !(cible.TryGetComponent<PorteurCookies>(out var touche) && touche.Intouchable))
                        sons.Add((IdSon.TorgnoleImpact, e.Position));
                    break;
                case TypeEvenement.CookieSacre:
                    if (e.Auteur == null || !e.Auteur.TryGetComponent<PorteurCookies>(out _))
                        sons.Add((IdSon.GobelinArrivee, e.Position));   // l'auteur est le gobelin (hôte) ou personne (relayé)
                    else
                        sons.Add((CookieSacrePorte(e) ? IdSon.CookieSacreRamasse : IdSon.CookieLache, e.Position));
                    break;
            }
        }

        /// <summary>
        /// Le son d'utilisation d'un objet : l'IdSon qui porte le nom de sa fiche (fiche « GelEclair », son
        /// IdSon.GelEclair), ou null. Un nouvel objet a son son en ajoutant au catalogue un IdSon du nom de sa fiche.
        /// </summary>
        public static IdSon? SonDeLObjet(FicheObjet fiche) =>
            fiche != null && Enum.TryParse(fiche.name, out IdSon id) && Enum.IsDefined(typeof(IdSon), id) ? id : (IdSon?)null;

        private static bool CookieSacrePorte(in EvenementPartie e)
        {
            if (e.Objet != null) return e.Objet.transform.IsChildOf(e.Auteur.transform);   // chez l'hôte : accroché à lui
            Vector3 ecart = e.Position - e.Auteur.transform.position;
            ecart.y = 0f;
            return ecart.sqrMagnitude < EcartCookieSacre * EcartCookieSacre;
        }

        private static GameObject JoueurA(Vector3 position, GameObject auteur, IReadOnlyList<PorteurCookies> joueurs)
        {
            GameObject plusProche = null;
            float meilleur = EcartTorgnole * EcartTorgnole;
            foreach (var j in joueurs)
            {
                if (j == null || j.gameObject == auteur) continue;
                float d = (j.transform.position - position).sqrMagnitude;
                if (d <= meilleur) { meilleur = d; plusProche = j.gameObject; }
            }
            return plusProche;
        }

        /// <summary>Joue un son à « position », tout de suite ou dans « delai » secondes (programmé à l'échantillon).</summary>
        public bool Jouer(IdSon son, Vector3 position, float intensite = 1f, float delai = 0f)
        {
            if (volume <= 0f || intensite <= 0f || !etats.TryGetValue(son, out var etat)) return false;
            float effets = ReglagesJoueur.Actuels.volumeEffets;   // Paramètres ▸ Effets, lu au moment où le son part
            if (effets <= 0f) return false;
            double maintenant = AudioSettings.dspTime;
            double depart = maintenant + Math.Max(0f, delai);
            var reglage = etat.Reglages;
            if (depart - etat.DerniereLecture < reglage.intervalleMinimal) return false;
            var v = ChoisirVoix(son, reglage.maxVoix, reglage.priorite, maintenant);
            if (v == null) return false;

            var source = v.Source;
            source.Stop();
            source.transform.position = position;
            source.clip = etat.Clips[etat.Variantes.Suivante()];
            source.pitch = 1f + (float)(2d * hasard.NextDouble() - 1d) * reglage.variationHauteur;
            source.spatialBlend = reglage.spatialisation;
            source.priority = reglage.priorite;
            source.volume = volume * effets * reglage.volume * Mathf.Clamp01(intensite);
            if (depart > maintenant) source.PlayScheduled(depart);
            else source.Play();
            v.Son = son;
            v.Debut = depart;
            v.Fin = depart + source.clip.length / source.pitch;
            etat.DerniereLecture = depart;
            return true;
        }

        private Voix ChoisirVoix(IdSon son, int maxPourLeSon, int priorite, double maintenant)
        {
            Voix libre = null, ancienneDuSon = null, remplacable = null;
            int nombre = 0;
            foreach (var v in voix)
            {
                if (v.Fin <= maintenant)
                {
                    libre ??= v;
                    continue;
                }
                if (v.Son == son)
                {
                    nombre++;
                    if (ancienneDuSon == null || v.Debut < ancienneDuSon.Debut) ancienneDuSon = v;
                }
                if (v.Source.priority >= priorite && (remplacable == null ||
                    v.Source.priority > remplacable.Source.priority ||
                    (v.Source.priority == remplacable.Source.priority && v.Debut < remplacable.Debut)))
                    remplacable = v;
            }
            if (nombre >= Mathf.Max(1, maxPourLeSon)) return ancienneDuSon;
            if (libre != null) return libre;
            if (voix.Count >= MaxVoix) return remplacable;

            var enfant = new GameObject("Voix " + (voix.Count + 1));
            enfant.transform.SetParent(transform, false);
            var source = enfant.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.minDistance = 2f;
            source.maxDistance = 22f;
            source.outputAudioMixerGroup = sortie;
            var nouvelle = new Voix { Source = source };
            voix.Add(nouvelle);
            return nouvelle;
        }
    }

    /// <summary>Joue toutes les variantes dans un ordre mélangé, en évitant la répétition entre deux tours.</summary>
    public sealed class VariantesSansRepetition
    {
        private readonly System.Random hasard;
        private readonly int[] ordre;
        private int prochain;
        private int precedent = -1;

        public VariantesSansRepetition(int nombre, System.Random hasard)
        {
            if (nombre < 1) throw new ArgumentOutOfRangeException(nameof(nombre));
            this.hasard = hasard ?? throw new ArgumentNullException(nameof(hasard));
            ordre = new int[nombre];
            prochain = nombre;
        }

        public int Suivante()
        {
            if (prochain == ordre.Length)
            {
                for (int i = 0; i < ordre.Length; i++) ordre[i] = i;
                for (int i = ordre.Length - 1; i > 0; i--)
                {
                    int j = hasard.Next(i + 1);
                    (ordre[i], ordre[j]) = (ordre[j], ordre[i]);
                }
                if (ordre.Length > 1 && ordre[0] == precedent)
                {
                    int j = hasard.Next(1, ordre.Length);
                    (ordre[0], ordre[j]) = (ordre[j], ordre[0]);
                }
                prochain = 0;
            }
            return precedent = ordre[prochain++];
        }
    }
}
