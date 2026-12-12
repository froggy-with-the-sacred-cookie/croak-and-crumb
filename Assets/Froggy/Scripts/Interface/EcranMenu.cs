using UnityEngine;
using UnityEngine.UI;

namespace Froggy.Interface
{
    /// <summary>Les écrans du menu (P6-03), dans l'ordre où on les traverse.</summary>
    public enum Ecran
    {
        Accueil,
        Parametres,
        Salons,
        SalleAttente,
        /// <summary>« Choisis ta grenouille » : avant le solo, ou depuis la salle d'attente.</summary>
        Especes,
        /// <summary>« Solo » : le mode de la partie contre les bots (1v1, 2v2, 3 ou 4 joueurs), avant l'espèce.</summary>
        Solo,
        /// <summary>« Quêtes » (progression) : bienvenue, du jour, de la semaine ; depuis l'en-tête de l'accueil.</summary>
        Quetes,
        /// <summary>La boutique de skins (interface « La peau » seulement).</summary>
        Boutique,
        /// <summary>Le profil du joueur (interface « La peau » seulement).</summary>
        Profil,
    }

    /// <summary>
    /// Un écran du menu posé sur l'étang de Julien : MenuPrincipal en montre un seul à la fois et donne le focus à
    /// <see cref="PremierFocus"/>, pour que la manette sache toujours où elle est.
    /// </summary>
    public abstract class EcranMenu : MonoBehaviour
    {
        protected MenuPrincipal Menu { get; private set; }
        protected FabriqueMenu Fabrique { get; private set; }

        /// <summary>Ce qui reçoit le focus à l'ouverture de l'écran.</summary>
        public abstract Selectable PremierFocus { get; }

        /// <summary>Une question est ouverte par-dessus l'écran : les onglets attendent.</summary>
        public virtual bool Modal => false;

        /// <summary>Ce que l'écran vient de dire au joueur (achat, refus) ; gardé quand l'interface se repeint.</summary>
        public virtual string Message { get => ""; set { } }

        /// <summary>Échap ou bouton B : vrai si l'écran a géré le retour.</summary>
        public virtual bool Retour() => false;

        /// <summary>Crée l'écran, étiré sur tout le parent, caché.</summary>
        public static T Creer<T>(string nom, Transform parent, MenuPrincipal menu, FabriqueMenu fabrique)
            where T : EcranMenu
        {
            var objet = new GameObject(nom, typeof(RectTransform));
            objet.transform.SetParent(parent, false);
            FabriqueMenu.Etirer((RectTransform)objet.transform);
            objet.SetActive(false);
            var ecran = objet.AddComponent<T>();
            ecran.Menu = menu;
            ecran.Fabrique = fabrique;
            ecran.Construire();
            return ecran;
        }

        protected abstract void Construire();
    }
}
