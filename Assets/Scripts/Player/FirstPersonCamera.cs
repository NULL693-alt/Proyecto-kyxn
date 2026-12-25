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

            transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

            if (playerBody != null)
            {
                playerBody.Rotate(Vector3.up * look.x);
            }
        }
    }
}
