using UnityEngine;

namespace FrecuenciaKynx.Player
{
    /// <summary>
    /// Mueve el cuerpo del soldado según el PlayerController.
    /// Los nombres de animación son los estados de Jugador.controller.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimator : MonoBehaviour
    {
        private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");

        [SerializeField] private Animator animator;
        [SerializeField] private Transform hips;

        [Header("Velocidad original de cada animación (m/s)")]
        [SerializeField] private float runClipSpeed = 3.2f;
        [SerializeField] private float backwardClipSpeed = 1.5f;
        [SerializeField] private float strafeClipSpeed = 2.2f;

        [Tooltip("Segundo de la animación de salto en que despega.")]
        [SerializeField] private float jumpStartTime = 0.8f;

        private PlayerController controller;
        private float standingHipHeight;
        private string currentAnimation;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            standingHipHeight = hips.localPosition.y;
        }

        private void Update()
        {
            Vector2 velocity = controller.MoveVelocity;

            if (controller.IsJumping)
            {
                Play("Jump", 1f, jumpStartTime);
            }
            else if (controller.IsCrouching)
            {
                Play("Crouch", 1f);
            }
            else if (velocity.sqrMagnitude < 0.01f)
            {
                Play("Idle", 1f);
            }
            else if (Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y))
            {
                // La animación va hacia la izquierda; hacia la derecha se reproduce al revés.
                Play("Strafe", -velocity.x / strafeClipSpeed);
            }
            else if (velocity.y > 0f)
            {
                Play("Run", velocity.magnitude / runClipSpeed);
            }
            else
            {
                Play("Backward", velocity.magnitude / backwardClipSpeed);
            }
        }

        private void LateUpdate()
        {
            // Las animaciones desplazan la cadera, pero quien mueve al jugador es el CharacterController.
            hips.localPosition = new Vector3(0f, Mathf.Min(hips.localPosition.y, standingHipHeight), 0f);
        }

        private void Play(string animation, float speed, float startTime = 0f)
        {
            animator.SetFloat(MoveSpeed, speed);
            if (currentAnimation == animation) return;
            currentAnimation = animation;
            animator.CrossFadeInFixedTime(animation, 0.15f, 0, startTime);
        }
    }
}
