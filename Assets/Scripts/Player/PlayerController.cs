using System;
using UnityEngine;
using UnityEngine.InputSystem;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Player
{
    /// <summary>
    /// Movimiento en primera persona (caminar, correr, saltar y agacharse) usando CharacterController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Velocidades")]
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8.5f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [Tooltip("Stamina por segundo que gasta al correr.")]
        [SerializeField] private float staminaDrain = 16f;
        [SerializeField] private float staminaRegen = 20f;
        [Tooltip("Segundos sin correr hasta que empieza a recuperarse.")]
        [SerializeField] private float staminaRegenDelay = 1f;
        [Tooltip("Si se agota, no puede volver a correr hasta recuperar esta cantidad.")]
        [SerializeField] private float exhaustedUntil = 30f;

        [Header("Salto y gravedad")]
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -18f;

        [Header("Agacharse (mantener C)")]
        [SerializeField] private float crouchSpeed = 2.5f;
        [SerializeField] private float crouchHeight = 1.3f;
        [Tooltip("Metros por segundo a los que baja y sube la cámara.")]
        [SerializeField] private float crouchCameraSpeed = 3f;

        [Header("Audio de pasos (opcional)")]
        [SerializeField] private AudioSource footstepSource;
        [Tooltip("Suena uno al azar en cada paso.")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private float walkStepInterval = 0.5f;
        [SerializeField] private float sprintStepInterval = 0.35f;

        /// <summary>Velocidad horizontal respecto al jugador (x = derecha, y = adelante).</summary>
        public Vector2 MoveVelocity { get; private set; }
        public bool IsJumping { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        /// <summary>Stamina actual y máxima.</summary>
        public event Action<float, float> OnStaminaChanged;

        private CharacterController controller;
        private Vector3 velocity;
        private float stepTimer;
        private float stamina;
        private float staminaRegenAt;
        private bool exhausted;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private Transform cameraTransform;
        private float standingHeight;
        private float standingCameraHeight;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            // Acciones del proyecto: Assets/InputSystem_Actions.inputactions
            moveAction = InputSystem.actions["Player/Move"];
            jumpAction = InputSystem.actions["Player/Jump"];
            sprintAction = InputSystem.actions["Player/Sprint"];
            crouchAction = InputSystem.actions["Player/Crouch"];

            stamina = maxStamina;
            standingHeight = controller.height;
            cameraTransform = GetComponentInChildren<Camera>().transform;
            standingCameraHeight = cameraTransform.localPosition.y;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            bool isGrounded = controller.isGrounded;
            if (isGrounded && velocity.y < 0f)
            {
                velocity.y = -2f;
                IsJumping = false;
            }

            UpdateCrouch();

            Vector2 move = moveAction.ReadValue<Vector2>();
            bool isSprinting = sprintAction.IsPressed() && move.y > 0.1f && !IsCrouching && !exhausted;
            IsSprinting = isSprinting;
            UpdateStamina(isSprinting);

            float currentSpeed = IsCrouching ? crouchSpeed : isSprinting ? sprintSpeed : walkSpeed;
            MoveVelocity = Vector2.ClampMagnitude(move, 1f) * currentSpeed;
            Vector3 moveDirection = transform.right * move.x + transform.forward * move.y;
            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            controller.Move(moveDirection * (currentSpeed * Time.deltaTime));

            if (jumpAction.WasPressedThisFrame() && isGrounded && !IsCrouching)
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                IsJumping = true;
            }

            velocity.y += gravity * Time.deltaTime;
            CollisionFlags hit = controller.Move(velocity * Time.deltaTime);
            // Al dar con el techo deja de subir; si no, se quedaría pegado a él.
            if ((hit & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f;

            HandleFootsteps(isGrounded, moveDirection.magnitude, isSprinting);
        }

        private void UpdateStamina(bool isSprinting)
        {
            float previous = stamina;
            if (isSprinting)
            {
                stamina = Mathf.Max(0f, stamina - staminaDrain * Time.deltaTime);
                staminaRegenAt = Time.time + staminaRegenDelay;
                if (stamina <= 0f) exhausted = true;
            }
            else if (Time.time >= staminaRegenAt)
            {
                stamina = Mathf.Min(maxStamina, stamina + staminaRegen * Time.deltaTime);
                if (stamina >= exhaustedUntil) exhausted = false;
            }
            if (stamina != previous) OnStaminaChanged?.Invoke(stamina, maxStamina);
        }

        private void UpdateCrouch()
        {
            bool wantsCrouch = crouchAction.IsPressed();
            if (wantsCrouch != IsCrouching && (wantsCrouch || HasRoomToStand()))
            {
                IsCrouching = wantsCrouch;
                float height = IsCrouching ? crouchHeight : standingHeight;
                // Mueve el centro la mitad del cambio para que los pies no se despeguen del suelo.
                controller.center += Vector3.up * ((height - controller.height) * 0.5f);
                controller.height = height;
            }

            float cameraHeight = standingCameraHeight - (IsCrouching ? standingHeight - crouchHeight : 0f);
            Vector3 cameraPosition = cameraTransform.localPosition;
            cameraPosition.y = Mathf.MoveTowards(cameraPosition.y, cameraHeight, crouchCameraSpeed * Time.deltaTime);
            cameraTransform.localPosition = cameraPosition;
        }

        private bool HasRoomToStand()
        {
            // Sale desde dentro de la cápsula del jugador, así que no choca con ella.
            float radius = controller.radius * 0.9f;
            Vector3 origin = transform.TransformPoint(controller.center)
                             + Vector3.up * (controller.height * 0.5f - controller.radius);
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, standingHeight - controller.height + 0.05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void HandleFootsteps(bool isGrounded, float moveMagnitude, bool isSprinting)
        {
            if (footstepSource == null || footstepClips.Length == 0) return;

            if (isGrounded && moveMagnitude > 0.2f)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    footstepSource.PlayOneShot(footstepClips[UnityEngine.Random.Range(0, footstepClips.Length)], GameSettings.EffectsVolume);
                    stepTimer = isSprinting ? sprintStepInterval : walkStepInterval;
                }
            }
            else
            {
                stepTimer = 0.1f;
            }
        }
    }
}
