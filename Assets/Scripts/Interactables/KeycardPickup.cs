using UnityEngine;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Player;

namespace FrecuenciaKynx.Interactables
{
    /// <summary>
    /// Tarjeta de acceso coleccionable (Misión 1).
    /// </summary>
    public class KeycardPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string keycardId = "keycard_seguridad";
        [SerializeField] private string promptText = "[E] Recoger tarjeta de acceso";

        [Header("Objetivo opcional")]
        [SerializeField] private string objectiveIdToComplete = "tarjeta_acceso";

        public string GetInteractionPrompt()
        {
            return promptText;
        }

        public void Interact(GameObject interactor)
        {
            PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory != null)
            {
                inventory.AddKeycard(keycardId);
            }

            if (!string.IsNullOrEmpty(objectiveIdToComplete) && ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.CompleteObjective(objectiveIdToComplete);
            }

            Destroy(gameObject);
        }
    }
}
