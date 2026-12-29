using UnityEngine;
using UnityEngine.InputSystem;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Player
{
    /// <summary>
    /// Controla la rotación de la cámara en primera persona con el ratón o el mando.
    /// Coloca este script en la Main Camera (hija del objeto Player).
    /// </summary>
    public class FirstPersonCamera : MonoBehaviour
    {
        [Header("Referencia al cuerpo del jugador")]
        [SerializeField] private Transform playerBody;

        [Header("Sensibilidad y límites")]
        [SerializeField] private float mouseSensitivity = 2.2f;
        [Tooltip("Grados por segundo con el stick derecho a fondo.")]
        [SerializeField] private float gamepadSpeed = 180f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Retroceso")]
        [Tooltip("Rapidez con la que sube la vista al disparar.")]
        [SerializeField] private float recoilSnap = 30f;
        [Tooltip("Rapidez con la que vuelve a su sitio.")]
        [SerializeField] private float recoilRecovery = 4f;

        [Header("Temblor")]
        [Tooltip("Rapidez con la que se calma.")]
        [SerializeField] private float shakeRecovery = 5f;
        [SerializeField] private float shakeFrequency = 22f;

        /// <summary>Grados que el retroceso levanta (x) y ladea (y) la vista ahora mismo.</summary>
        public Vector2 Recoil { get; private set; }

        private Vector2 recoilTarget;
        private float shake;
        private float xRotation = 0f;

        private void Start()
        {
            if (playerBody == null && transform.parent != null)
            {
                playerBody = transform.parent;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void AddRecoil(float degrees)
        {
            recoilTarget += new Vector2(degrees, Random.Range(-0.35f, 0.35f) * degrees);
        }

        /// <summary>Hace temblar la vista esos grados; se calma sola.</summary>
        public void Shake(float degrees)
        {
            shake = Mathf.Max(shake, degrees);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            Vector2 look;
            if (GameSettings.UseGamepad)
            {
                look = Gamepad.current.rightStick.ReadValue() * (gamepadSpeed * Time.deltaTime);
            }
            else
            {
                if (Mouse.current == null) return;
                // 0.05 equivale a la escala de los ejes "Mouse X/Y" del Input antiguo.
                look = Mouse.current.delta.ReadValue() * (0.05f * mouseSensitivity);
            }
            look *= GameSettings.Sensitivity;
            if (GameSettings.InvertY) look.y = -look.y;

            xRotation -= look.y;
            xRotation = Mathf.Clamp(xRotation, minPitch, maxPitch);

            recoilTarget *= Mathf.Exp(-recoilRecovery * Time.deltaTime);
            Recoil = Vector2.Lerp(Recoil, recoilTarget, 1f - Mathf.Exp(-recoilSnap * Time.deltaTime));
            shake *= Mathf.Exp(-shakeRecovery * Time.deltaTime);
            float noiseTime = Time.time * shakeFrequency;
            Vector3 tremor = new Vector3(Mathf.PerlinNoise(noiseTime, 0f) - 0.5f, Mathf.PerlinNoise(noiseTime, 10f) - 0.5f,
                Mathf.PerlinNoise(noiseTime, 20f) - 0.5f) * (2f * shake);
            transform.localRotation = Quaternion.Euler(Mathf.Max(xRotation - Recoil.x, minPitch) + tremor.x, Recoil.y + tremor.y, tremor.z);

            if (playerBody != null)
            {
                playerBody.Rotate(Vector3.up * look.x);
            }
        }
    }
}
