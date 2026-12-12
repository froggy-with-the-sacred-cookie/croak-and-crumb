using UnityEngine;

namespace Froggy.Personnages
{
    /// <summary>
    /// Le temps et le poids d'une torgnole qui touche, en C# pur (11 décembre 2026, recherche
    /// Docs/Recherches/torgnole-impact-2026-12-11.md). Toutes les valeurs sont PROVISOIRES, à juger en jeu.
    /// - Le coup se décide à l'appui (règles inchangées : ReglesTorgnole), mais tout ce qui se voit et s'entend sur la
    ///   cible part au contact de la main, 6 images après le départ du geste (0,2 s à 30 images par seconde) : un son ou
    ///   un éclat qui arrive avant la main casse l'impact (Lin et al., le décalage image-son).
    ///   ContactTorgnole doit valoir CONTACT_TORGNOLE de Tools/blender/especes_caracteres.py (un test le vérifie).
    /// - Au contact : gel d'image des deux Froggy (un coup appuyé de l'échelle du skill impact-feedback, 0,06 à 0,07 s),
    ///   éclair blanc sur la cible, éclat dans son corps, secousse et vibration pour le frappeur et le frappé seulement.
    /// - Le recul part à la fin du gel : la cible reste collée à la main le temps du gel, puis elle est chassée.
    /// - Le cookie lâché part du sommet de la pile au contact et retombe en cloche à son point de chute (sur la parabole
    ///   d'un objet lancé : avance régulière, hauteur en parabole), en tournant sur lui-même.
    /// VersionGestes.TorgnoleAvant (menu Froggy ▸ Personnages ▸ Torgnole (avant)) remet le geste et le temps d'avant :
    /// tout au moment de l'appui, sans gel, sans éclat, sans vol.
    /// </summary>
    public static class ReglesImpact
    {
        /// <summary>Du départ du geste au contact de la main, en s (la 6e image du clip, à 30 images par seconde).</summary>
        public const float ContactTorgnole = 6f / 30f;

        /// <summary>Gel d'image au contact, en s (le frappeur et le frappé ; un effet d'affichage, jamais la simulation).</summary>
        public const float GelTorgnole = 0.07f;

        /// <summary>L'éclair blanc sur la cible : durée en s, opacité au départ (puis il s'éteint en douceur).</summary>
        public const float DureeFlash = 0.12f, FlashMax = 0.85f;

        /// <summary>Secousse de la caméra, en m : le coup reçu secoue plus que le coup donné (échelle du skill).</summary>
        public const float SecousseRecue = 0.18f, SecousseDonnee = 0.07f, DureeSecousse = 0.3f, FrequenceSecousse = 14f;

        /// <summary>Vibration de la manette, de 0 à 1, et sa durée en s.</summary>
        public const float VibrationRecue = 0.8f, VibrationDonnee = 0.35f, DureeVibration = 0.18f;

        /// <summary>Le vol du cookie lâché : durée en s, bosse au-dessus de la ligne droite en m, tours sur lui-même.</summary>
        public const float VolCookie = 0.45f, HauteurVol = 0.5f, ToursCookie = 1.5f;

        /// <summary>
        /// Le poids d'un coup qui arrive (skill impact-feedback § 1) : le gel d'image des deux Froggy, la secousse et la
        /// vibration de celle qui le reçoit puis de celle qui le donne, et combien de temps les étoiles tournent au-dessus
        /// de la tête de la cible (0 : pas d'étoiles).
        /// </summary>
        public readonly struct PoidsCoup
        {
            public readonly float Gel, SecousseRecue, VibrationRecue, SecousseDonnee, VibrationDonnee, Etourdi;

            public PoidsCoup(float gel, float secousseRecue, float vibrationRecue, float secousseDonnee, float vibrationDonnee,
                float etourdi)
            {
                Gel = gel;
                SecousseRecue = secousseRecue;
                VibrationRecue = vibrationRecue;
                SecousseDonnee = secousseDonnee;
                VibrationDonnee = vibrationDonnee;
                Etourdi = etourdi;
            }
        }

        /// <summary>La torgnole : un coup appuyé, qui fait lâcher un cookie.</summary>
        public static readonly PoidsCoup Torgnole =
            new PoidsCoup(GelTorgnole, SecousseRecue, VibrationRecue, SecousseDonnee, VibrationDonnee, DureeEtourdi);

        /// <summary>
        /// La bousculade d'un dash (11 décembre 2026, PROVISOIRE) : un petit coup de l'échelle (gel 0,05 s), sous la
        /// torgnole puisqu'elle ne fait rien lâcher ; pas d'étoiles au-dessus de la tête (la cible n'est pas sonnée).
        /// </summary>
        public static readonly PoidsCoup Bousculade = new PoidsCoup(0.05f, 0.11f, 0.5f, 0.05f, 0.25f, 0f);

        /// <summary>
        /// Deux dashs qui se rencontrent (11 décembre 2026, PROVISOIRE) : le poids de la torgnole au plus (rien n'est lâché),
        /// et les étoiles tournent tout le temps de l'assommement, au-dessus des deux têtes.
        /// </summary>
        public static PoidsCoup Assommement(float dureeAssomme) =>
            new PoidsCoup(GelTorgnole, 0.16f, 0.7f, 0f, 0f, Mathf.Max(0f, dureeAssomme));

        /// <summary>Le geste et le temps d'avant le 11 décembre 2026 (tout à l'appui), coché dans le menu.</summary>
        public static bool Avant => VersionGestes.TorgnoleAvant;

        /// <summary>Du coup (l'événement « coup donné ») au contact, en s.</summary>
        public static float Contact(bool avant) => avant ? 0f : ContactTorgnole;

        /// <summary>Du coup au recul de la cible, en s : le contact, puis le gel.</summary>
        public static float Recul(bool avant) => avant ? 0f : ContactTorgnole + GelTorgnole;

        /// <summary>La durée du vol du cookie lâché, en s (0 : il apparaît au sol, comme avant).</summary>
        public static float Vol(bool avant) => avant ? 0f : VolCookie;

        /// <summary>Une valeur dosée par un réglage du joueur (0 coupe, 1 tel quel).</summary>
        public static float Dose(float valeur, float reglage) =>
            float.IsNaN(reglage) ? valeur : valeur * Mathf.Clamp01(reglage);

        /// <summary>L'éclair au temps t depuis le contact, de 0 à 1 : plein tout de suite, puis il s'éteint en douceur.</summary>
        public static float Flash(float t, float duree)
        {
            if (t < 0f || duree <= 0f || t >= duree) return 0f;
            float u = 1f - t / duree;
            return u * u;
        }

        /// <summary>La bosse du vol au-dessus de la ligne droite, à la fraction u du vol (une parabole, 0 aux deux bouts).</summary>
        public static float Bosse(float u, float hauteur)
        {
            u = Mathf.Clamp01(u);
            return 4f * hauteur * u * (1f - u);
        }

        /// <summary>Le point du vol à la fraction u, du sommet de la pile au point de chute.</summary>
        public static Vector3 PointDuVol(Vector3 depart, Vector3 arrivee, float u, float hauteur) =>
            Vector3.Lerp(depart, arrivee, Mathf.Clamp01(u)) + Vector3.up * Bosse(u, hauteur);

        // ── les éléments cartoon (11 décembre 2026, demandés par Florent ; TODOLIST § 2) ──
        // Tous PROVISOIRES, à juger en jeu. Chacun se coupe dans Froggy ▸ Personnages ▸ Torgnole cartoon (VersionCartoon).
        // Les tailles sont en part de la hauteur de la Froggy : tout suit la taille de l'espèce.

        /// <summary>
        /// L'étoile d'impact, à la place de l'anneau : sa durée en s, sa taille, et de combien elle avance vers la caméra
        /// (née dans le buste, elle serait cachée par le corps qu'elle désigne). Deux dessins, jamais le même deux fois de
        /// suite (8 et 7 branches).
        /// </summary>
        public const float DureeEtoile = 0.18f, TailleEtoile = 0.52f, AvanceEtoile = 0.2f;

        /// <summary>Les branches et le creux (rayon des creux, le bout valant 1) des deux étoiles d'impact.</summary>
        public static readonly (int branches, float creux)[] EtoilesImpact = { (8, 0.5f), (7, 0.44f) };

        /// <summary>
        /// Les étoiles qui tournent au-dessus de la tête de la cible : combien, combien de temps (un deuxième coup relance,
        /// il n'empile pas), le rayon du tour, la taille d'une étoile, les tours par seconde, et leur dessin (5 branches).
        /// </summary>
        public const int EtoilesEtourdi = 3;
        public const float DureeEtourdi = 1f, RayonEtourdi = 0.22f, TailleEtourdi = 0.13f, ToursEtourdi = 1.4f;
        public const int BranchesEtourdi = 5;
        public const float CreuxEtourdi = 0.48f;

        /// <summary>
        /// Les traits de vitesse sur le bras du frappeur : depuis le départ du geste, quand ils partent (la fin de l'armée,
        /// 0,1 s) et combien de temps après le contact ils s'arrêtent, en s ; la vie d'un point de la traînée ; sa largeur.
        /// </summary>
        public const float DebutTraits = 0.1f, ApresContactTraits = 0.03f, VieTraits = 0.12f, LargeurTraits = 0.07f;

        /// <summary>
        /// La poussière sous les pieds de la cible quand elle recule (au moment de Recul) : nombre de bouffées (de, à),
        /// leur vie en s, leur vitesse (hauteurs par seconde) et leur taille.
        /// </summary>
        public const int BouffeesMin = 5, BouffeesMax = 7;
        public const float ViePoussiere = 0.5f, VitessePoussiere = 0.9f, TaillePoussiere = 0.2f;

        /// <summary>L'onomatopée qui saute de l'impact (en option, coupée par défaut) : durée en s, hauteur des lettres, et les mots.</summary>
        public const float DureeMot = 0.6f, HauteurMot = 0.22f;
        public static readonly string[] Mots = { "PAF !", "BAM !", "VLAN !", "TCHAK !" };

        /// <summary>Ce que l'éclat montre en plus de ses traits : rien (« flashs » à 0), l'anneau d'avant, ou l'étoile.</summary>
        public enum FormeEclat { Aucune, Anneau, Etoile }

        /// <summary>La forme de l'éclat et son opacité, dosée par le réglage « flashs » du joueur (0 coupe).</summary>
        public static (FormeEclat forme, float alpha) Eclat(bool etoile, float flashs)
        {
            float a = Dose(etoile ? 1f : 0.85f, flashs);
            if (a <= 0f) return (FormeEclat.Aucune, 0f);
            return (etoile ? FormeEclat.Etoile : FormeEclat.Anneau, a);
        }

        /// <summary>
        /// Le bord d'une étoile dans la direction « angle » (radians), le bout valant 1 : une branche sur deux un peu plus
        /// courte (0,86), pour le trait dessiné à la main d'une bande dessinée ; « reguliere » : toutes égales.
        /// </summary>
        public static float BordEtoile(float angle, int branches, float creux, bool reguliere = false)
        {
            float tours = angle / (2f * Mathf.PI) * branches;
            float s = tours - Mathf.Floor(tours);                  // 0 et 1 : un bout ; 0,5 : un creux
            int bout = Mathf.FloorToInt(tours + 0.5f);
            bout = ((bout % branches) + branches) % branches;
            float longueur = reguliere || bout % 2 == 0 || branches % 2 == 1 && bout == branches - 1 ? 1f : 0.86f;
            float vers = Mathf.Abs(2f * s - 1f);                   // 1 au bout, 0 au creux
            return creux + (longueur - creux) * vers;
        }

        /// <summary>Le point (x, y), entre -1 et 1, est-il dans l'étoile ?</summary>
        public static bool DansEtoile(float x, float y, int branches, float creux, bool reguliere = false) =>
            Mathf.Sqrt(x * x + y * y) < BordEtoile(Mathf.Atan2(y, x), branches, creux, reguliere);

        /// <summary>
        /// L'étoile i (sur n) qui tourne au-dessus de la tête, t secondes après le coup : un cercle de rayon 1 autour de la
        /// tête, plus une petite houle en hauteur (0,18), décalé par « phase » (tirée au coup).
        /// </summary>
        public static Vector3 Etourdi(int i, int n, float t, float phase)
        {
            float a = phase + 2f * Mathf.PI * ((float)i / Mathf.Max(1, n) + t * ToursEtourdi);
            return new Vector3(Mathf.Cos(a), 0.18f * Mathf.Sin(2f * a + phase), Mathf.Sin(a));
        }

        /// <summary>La taille des étoiles qui tournent, t secondes après le coup : elles jaillissent, puis rapetissent à la fin.</summary>
        public static float EchelleEtourdi(float t) => EchelleEtourdi(t, DureeEtourdi);

        /// <summary>Comme EchelleEtourdi(t), pour des étoiles qui tournent « duree » secondes (l'assommement du dash).</summary>
        public static float EchelleEtourdi(float t, float duree) => Jaillir(t, 0.12f) * Sortie(t, duree, 0.25f);

        /// <summary>La taille de l'onomatopée : elle jaillit, puis tient.</summary>
        public static float EchelleMot(float t) => Jaillir(t, 0.12f);

        /// <summary>L'opacité de l'onomatopée : pleine, puis elle s'efface sur la fin.</summary>
        public static float OpaciteMot(float t) => Sortie(t, DureeMot, 0.2f);

        /// <summary>Les traits de vitesse sont-ils tracés, t secondes après le départ du geste ?</summary>
        public static bool Traits(float t, float contact) => t >= DebutTraits && t <= contact + ApresContactTraits;

        /// <summary>Le mot suivant (son rang dans Mots), jamais le même que le précédent (-1 : aucun avant).</summary>
        public static int Mot(int precedent, System.Random hasard)
        {
            int n = Mots.Length;
            if (precedent < 0 || precedent >= n) return hasard.Next(n);
            int i = hasard.Next(n - 1);
            return i >= precedent ? i + 1 : i;
        }

        /// <summary>De 0 à 1 en « entree » secondes, en dépassant un peu avant de se poser (sortie en arrière).</summary>
        public static float Jaillir(float t, float entree)
        {
            if (t <= 0f) return 0f;
            if (entree <= 0f || t >= entree) return 1f;
            const float c = 1.70158f;
            float u = t / entree - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }

        /// <summary>1 jusqu'aux « fondu » dernières secondes de « duree », puis jusqu'à 0, en douceur.</summary>
        public static float Sortie(float t, float duree, float fondu)
        {
            if (t >= duree) return 0f;
            if (fondu <= 0f || t <= duree - fondu) return 1f;
            float u = (duree - t) / fondu;
            return u * u * (3f - 2f * u);
        }
    }
}
