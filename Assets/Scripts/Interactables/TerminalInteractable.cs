using UnityEngine;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Enemies;

namespace FrecuenciaKynx.Interactables
{
    /// <summary>
    /// Sirve para computadoras, grabaciones científicas, archivos secretos, botones y sistema de emergencia.
    /// </summary>
    public class TerminalInteractable : MonoBehaviour, IInteractable
    {
        [Header("Interacción")]
        [SerializeField] private string promptText = "[E] Activar terminal";
        [SerializeField] private bool oneTimeUse = true;

        [Header("Requisito opcional")]
        [Tooltip("No se puede usar hasta completar este objetivo.")]
        [SerializeField] private string requiredObjectiveId = "";
        [SerializeField] private string lockedPromptText = "No disponible todavía";

        [Header("Objetivo opcional")]
        [SerializeField] private string objectiveIdToComplete = "";

        [Header("Acciones opcionales")]
        [SerializeField] private DoorController doorToUnlock;
        [SerializeField] private TurretAI turretToDisable;
        [SerializeField] private GameObject objectToActivate;

        [Header("Audio opcional (grabación / sonido)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip recordingClip;

        private bool used = false;

        private bool IsLocked => !string.IsNullOrEmpty(requiredObjectiveId)
                                 && ObjectiveManager.Instance != null
                                 && !ObjectiveManager.Instance.IsObjectiveCompleted(requiredObjectiveId);

        public string GetInteractionPrompt()
        {
            if (IsLocked) return lockedPromptText;
            if (oneTimeUse && used) return "Terminal ya activada";
            return promptText;
        }

        public void Interact(GameObject interactor)
        {
            if (IsLocked || (oneTimeUse && used)) return;
            used = true;

            if (audioSource != null && recordingClip != null)
            {
                audioSource.PlayOneShot(recordingClip, GameSettings.EffectsVolume);
            }

            if (doorToUnlock != null)
            {
                doorToUnlock.UnlockDoor();
            }

            if (turretToDisable != null)
            {
                turretToDisable.DisablePermanently();
            }

            if (objectToActivate != null)
            {
                objectToActivate.SetActive(true);
            }

            if (!string.IsNullOrEmpty(objectiveIdToComplete) && ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.CompleteObjective(objectiveIdToComplete);
            }
        }
    }
}
