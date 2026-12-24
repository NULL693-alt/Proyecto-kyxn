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

        [Header("Objetivo opcional")]
        [SerializeField] private string objectiveIdToComplete = "";

        [Header("Acciones opcionales")]
        [SerializeField] private DoorController doorToUnlock;
        [SerializeField] private TurretAI turretToDisable;

        [Header("Audio opcional (grabación / sonido)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip recordingClip;

        private bool used = false;

        public string GetInteractionPrompt()
        {
            if (oneTimeUse && used) return "Terminal ya activada";
            return promptText;
        }

        public void Interact(GameObject interactor)
        {
            if (oneTimeUse && used) return;
            used = true;

            if (audioSource != null && recordingClip != null)
            {
                audioSource.PlayOneShot(recordingClip);
            }

            if (doorToUnlock != null)
            {
                doorToUnlock.UnlockDoor();
            }

            if (turretToDisable != null)
            {
                turretToDisable.DisablePermanently();
            }

            if (!string.IsNullOrEmpty(objectiveIdToComplete) && ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.CompleteObjective(objectiveIdToComplete);
            }
        }
    }
}
