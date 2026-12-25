using UnityEngine;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Player;

namespace FrecuenciaKynx.Interactables
{
    public enum DoorState
    {
        Locked,
        Closed,
        Open,
        DisabledEMP
    }

    /// <summary>
    /// Puerta electrónica con Máquina de Estados. Puede requerir tarjeta de acceso o abrirse con E.
    /// </summary>
    public class DoorController : MonoBehaviour, IInteractable, IEmpTarget
    {
        [Header("Estado inicial")]
        [SerializeField] private DoorState currentState = DoorState.Closed;

        [Header("Configuración de bloqueo")]
        [SerializeField] private bool requiresKeycard = false;
        [SerializeField] private string requiredKeycardId = "keycard_seguridad";

        [Header("Objetivo opcional al abrirla con tarjeta")]
        [SerializeField] private string objectiveIdOnUnlock = "";

        [Header("Movimiento de la puerta")]
        [SerializeField] private Transform doorLeaf;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 3.2f, 0f);
        [SerializeField] private float moveSpeed = 3f;

        [Header("Audio opcional")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip doorMoveClip;
        [SerializeField] private AudioClip lockedClip;

        private Vector3 closedPos;
        private Vector3 openPos;
        private float empTimer = 0f;
        private DoorState stateBeforeEMP;

        private void Awake()
        {
            if (doorLeaf == null) doorLeaf = transform;
            closedPos = doorLeaf.localPosition;
            openPos = closedPos + openOffset;

            if (requiresKeycard)
            {
                currentState = DoorState.Locked;
            }
        }

        private void Update()
        {
            if (currentState == DoorState.DisabledEMP)
            {
                empTimer -= Time.deltaTime;
                if (empTimer <= 0f)
                {
                    currentState = stateBeforeEMP;
                }
                return;
            }

            Vector3 target = (currentState == DoorState.Open) ? openPos : closedPos;
            doorLeaf.localPosition = Vector3.MoveTowards(doorLeaf.localPosition, target, moveSpeed * Time.deltaTime);
        }

        public string GetInteractionPrompt()
        {
            switch (currentState)
            {
                case DoorState.Locked:
                    return "[E] Puerta bloqueada: requiere tarjeta";
                case DoorState.Closed:
                    return "[E] Abrir puerta";
                case DoorState.Open:
                    return "[E] Cerrar puerta";
                case DoorState.DisabledEMP:
                    return "Sistema de puerta sin energía (EMP)";
                default:
                    return "";
            }
        }

        public void Interact(GameObject interactor)
        {
            if (currentState == DoorState.DisabledEMP) return;

            if (currentState == DoorState.Locked)
            {
                PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
                if (inventory != null && inventory.HasKeycard(requiredKeycardId))
                {
                    currentState = DoorState.Open;
                    PlayClip(doorMoveClip);
                    if (ObjectiveManager.Instance != null)
                    {
                        ObjectiveManager.Instance.CompleteObjective(objectiveIdOnUnlock);
                    }
                }
                else
                {
                    PlayClip(lockedClip);
                }
                return;
            }

            currentState = (currentState == DoorState.Open) ? DoorState.Closed : DoorState.Open;
            PlayClip(doorMoveClip);
        }

        public void UnlockDoor()
        {
            if (currentState == DoorState.Locked)
            {
                currentState = DoorState.Closed;
            }
        }

        public void DisableByEMP(float duration)
        {
            if (currentState != DoorState.DisabledEMP)
            {
                stateBeforeEMP = currentState;
            }
            empTimer = duration;
            currentState = DoorState.DisabledEMP;
        }

        private void PlayClip(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, GameSettings.EffectsVolume);
            }
        }
    }
}
