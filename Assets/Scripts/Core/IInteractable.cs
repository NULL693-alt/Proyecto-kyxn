using UnityEngine;

namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Interfaz para cualquier objeto con el que el jugador pueda interactuar (tecla E).
    /// </summary>
    public interface IInteractable
    {
        string GetInteractionPrompt();
        void Interact(GameObject interactor);
    }
}
