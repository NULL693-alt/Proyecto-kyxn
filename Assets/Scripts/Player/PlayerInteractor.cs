using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Player
{
    /// <summary>
    /// Detecta objetos interactuables frente a la cámara y los activa con la tecla E.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Configuración del Raycast")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float interactRange = 3.2f;
        [SerializeField] private Key interactKey = Key.E;

        public event Action<string> OnPromptChanged;

        private IInteractable currentInteractable;
        private string lastPrompt = "";

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                UpdatePrompt("");
                return;
            }

            CheckForInteractable();

            if (currentInteractable != null && GameInput.Pressed(interactKey, GamepadButton.North))
            {
                currentInteractable.Interact(gameObject);
            }
        }

        private void CheckForInteractable()
        {
            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (LineOfSight.Aim(ray, interactRange, transform, QueryTriggerInteraction.Collide, out RaycastHit hit))
            {
                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    currentInteractable = interactable;
                    UpdatePrompt(interactable.GetInteractionPrompt());
                    return;
                }
            }

            currentInteractable = null;
            UpdatePrompt("");
        }

        private void UpdatePrompt(string newPrompt)
        {
            if (newPrompt != lastPrompt)
            {
                lastPrompt = newPrompt;
                OnPromptChanged?.Invoke(newPrompt);
            }
        }
    }
}
