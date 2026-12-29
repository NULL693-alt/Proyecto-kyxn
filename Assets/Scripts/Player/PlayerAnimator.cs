using UnityEngine;
using FrecuenciaKynx.Combat;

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
        private static readonly int ReloadProgress = Animator.StringToHash("ReloadProgress");

        [SerializeField] private Animator animator;
        [SerializeField] private Transform hips;
        [Tooltip("Huesos que giran con la cámara para que los brazos y el arma apunten a donde se mira.")]
        [SerializeField] private Transform[] aimBones;

        [Tooltip("Metros que el arma va hacia atrás por cada grado de retroceso.")]
        [SerializeField] private float recoilKick = 0.02f;

        [Header("Velocidad original de cada animación (m/s)")]
        [SerializeField] private float runClipSpeed = 3.2f;
        [SerializeField] private float backwardClipSpeed = 1.5f;
        [SerializeField] private float strafeClipSpeed = 2.2f;

        [Tooltip("Segundo de la animación de salto en que despega.")]
        [SerializeField] private float jumpStartTime = 0.8f;

        private PlayerController controller;
        private WeaponRaycast weapon;
        private FirstPersonCamera playerCamera;
        private Transform cameraTransform;
        private Pose[] animatedPoses;
        private float standingHipHeight;
        private string currentAnimation;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            weapon = GetComponentInChildren<WeaponRaycast>();
            standingHipHeight = hips.localPosition.y;
            playerCamera = GetComponentInChildren<FirstPersonCamera>();
            cameraTransform = playerCamera.transform;
            animatedPoses = new Pose[aimBones.Length];
            SaveAnimatedPoses();
        }

        private void Update()
        {
            // Las animaciones no escriben la posición de estos huesos: sin esto el giro se acumularía.
            for (int i = 0; i < aimBones.Length; i++)
            {
                aimBones[i].SetLocalPositionAndRotation(animatedPoses[i].position, animatedPoses[i].rotation);
            }

            Vector2 velocity = controller.MoveVelocity;

            if (weapon.IsReloading)
            {
                // El avance manda sobre la animación: dura lo que tarda cada arma y no se reinicia al cambiar de postura.
                animator.SetFloat(ReloadProgress, weapon.ReloadProgress);
                Play(ReloadAnimation(velocity), 1f);
            }
            else if (controller.IsJumping)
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

        private string ReloadAnimation(Vector2 velocity)
        {
            if (controller.IsCrouching) return "ReloadCrouch";
            if (velocity.sqrMagnitude < 0.01f) return "ReloadIdle";
            return controller.IsSprinting ? "ReloadRun" : "ReloadWalk";
        }

        private void LateUpdate()
        {
            // Las animaciones desplazan la cadera, pero quien mueve al jugador es el CharacterController.
            hips.localPosition = new Vector3(0f, Mathf.Min(hips.localPosition.y, standingHipHeight), 0f);

            SaveAnimatedPoses();
            Vector3 pivot = cameraTransform.position;
            Vector3 kick = -cameraTransform.forward * (playerCamera.Recoil.x * recoilKick);
            Quaternion pitch = cameraTransform.rotation * Quaternion.Inverse(transform.rotation);
            foreach (Transform bone in aimBones)
            {
                bone.SetPositionAndRotation(pivot + kick + pitch * (bone.position - pivot), pitch * bone.rotation);
            }
        }

        private void SaveAnimatedPoses()
        {
            for (int i = 0; i < aimBones.Length; i++)
            {
                aimBones[i].GetLocalPositionAndRotation(out animatedPoses[i].position, out animatedPoses[i].rotation);
            }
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
