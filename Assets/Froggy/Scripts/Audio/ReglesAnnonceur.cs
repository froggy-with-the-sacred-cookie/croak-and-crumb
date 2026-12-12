using System;
using System.Collections.Generic;
using Froggy.Regles;

namespace Froggy.Audio
{
    /// <summary>Ce que l'annonceur fait entendre.</summary>
    public enum SignalAnnonceur
    {
        /// <summary>Une note du compte à rebours (3, 2, 1).</summary>
        Note,
        /// <summary>La note du départ, plus haute et plus longue.</summary>
        Partez,
        /// <summary>Une phrase : la météo qui arrive (« Evenement » dit laquelle).</summary>
        Meteo,
        /// <summary>Une phrase : la dernière minute et le gobelin, qui arrivent ensemble.</summary>
        Gobelin,
        /// <summary>Une phrase : égalité, on prolonge.</summary>
        Prolongation,
    }

    /// <summary>Ce que l'annonceur lit de la partie à chaque image.</summary>
    public struct PhotoAnnonceur
    {
        public bool PartieConnue;
        public Phase Phase;
        /// <summary>Le temps qui reste dans la phase en cours, en s (ReglesPartie.Reste).</summary>
        public float Reste;
        /// <summary>L'événement météo annoncé ou en cours (sa fiche), ou null.</summary>
        public object Meteo;
        /// <summary>Le gobelin court avec le cookie sacré.</summary>
        public bool Gobelin;
    }

    /// <summary>
    /// Quand l'annonceur parle (12 décembre 2026), en C# pur : trois notes sur 3, 2, 1, une autre au départ, et une phrase par
    /// événement. Chaque machine le fait tourner sur la partie qu'elle voit (en ligne, celle de l'hôte) : rien ne passe par
    /// le réseau et il ne décide rien du jeu. Une seule phrase à la fois, jamais coupée par une autre : celle qui attend
    /// trop longtemps est oubliée (une annonce en retard trompe), et le gobelin passe avant la météo.
    /// </summary>
    public sealed class ReglesAnnonceur
    {
        /// <summary>Le nombre de notes avant le départ.</summary>
        public const int Notes = 3;
        /// <summary>Une phrase laisse d'abord sonner le bruitage de son événement (gouttes, arrivée du gobelin), en s.</summary>
        public const float Retard = .5f;
        /// <summary>Au-delà, une phrase qui attend son tour n'est plus dite, en s.</summary>
        public const float AttenteMax = 3f;
        /// <summary>En ligne, le temps reçu arrive par paliers (0,1 s) : en dessous de cet écart, on suit notre horloge, en s.</summary>
        public const float EcartHorloge = .15f;

        private struct Phrase { public SignalAnnonceur Signal; public object Evenement; public float Age; }

        private readonly List<Phrase> file = new List<Phrase>();
        private bool connue, gobelinVu;
        private Phase avant = Phase.Attente;
        private object meteoVue;
        private float horloge;
        private int derniereNote;

        /// <summary>
        /// Une image. « parle » : une phrase est en train de sonner. Ce qui doit sonner maintenant s'ajoute à « sorties ».
        /// </summary>
        public void Pas(in PhotoAnnonceur p, float dt, bool parle, List<(SignalAnnonceur signal, object evenement)> sorties)
        {
            if (!p.PartieConnue)
            {
                Oublier();
                connue = false;
                return;
            }
            // une partie rejointe en route : ce qui est déjà là n'est pas une nouvelle
            Phase precedente = connue ? avant : p.Phase;
            if (!connue) { meteoVue = p.Meteo; gobelinVu = p.Gobelin; }
            bool arrivee = !connue;
            connue = true;
            avant = p.Phase;

            if (p.Phase == Phase.Attente || p.Phase == Phase.Decompte || p.Phase == Phase.Finie) Oublier();
            if (p.Phase == Phase.Decompte) Decompter(p.Reste, dt, precedente != Phase.Decompte || arrivee, sorties);
            if (precedente == Phase.Decompte && (p.Phase == Phase.EnJeu || p.Phase == Phase.Prolongation))
                sorties.Add((SignalAnnonceur.Partez, null));
            if (p.Phase != Phase.EnJeu && p.Phase != Phase.Prolongation) return;

            for (int i = file.Count - 1; i >= 0; i--)
            {
                var f = file[i];
                f.Age += dt;
                if (f.Age > AttenteMax) file.RemoveAt(i);
                else file[i] = f;
            }
            if (p.Phase == Phase.Prolongation && precedente == Phase.EnJeu) Ajouter(SignalAnnonceur.Prolongation, null);
            if (p.Gobelin && !gobelinVu) { gobelinVu = true; Ajouter(SignalAnnonceur.Gobelin, null); }
            if (!Equals(p.Meteo, meteoVue))
            {
                meteoVue = p.Meteo;
                file.RemoveAll(f => f.Signal == SignalAnnonceur.Meteo);   // une météo chasse l'autre
                if (p.Meteo != null) Ajouter(SignalAnnonceur.Meteo, p.Meteo);
            }
            if (!parle) Dire(sorties);
        }

        private void Decompter(float reste, float dt, bool debut, List<(SignalAnnonceur, object)> sorties)
        {
            horloge = debut ? reste : horloge - dt;
            if (Math.Abs(horloge - reste) > EcartHorloge) horloge = reste;
            if (debut) derniereNote = Notes + 1;
            int chiffre = (int)Math.Ceiling(horloge);
            if (chiffre < 1 || chiffre >= derniereNote) return;
            derniereNote = chiffre;
            sorties.Add((SignalAnnonceur.Note, null));
        }

        private void Ajouter(SignalAnnonceur signal, object evenement) =>
            file.Add(new Phrase { Signal = signal, Evenement = evenement });

        // la plus importante de celles qui sont prêtes ; à importance égale, la plus ancienne
        private void Dire(List<(SignalAnnonceur, object)> sorties)
        {
            int choix = -1;
            for (int i = 0; i < file.Count; i++)
                if (file[i].Age >= Retard && (choix < 0 || file[i].Signal > file[choix].Signal)) choix = i;
            if (choix < 0) return;
            sorties.Add((file[choix].Signal, file[choix].Evenement));
            file.RemoveAt(choix);
        }

        private void Oublier()
        {
            file.Clear();
            meteoVue = null;
            gobelinVu = false;
        }
    }
}
