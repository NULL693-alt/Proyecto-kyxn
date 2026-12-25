using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Player
{
    /// <summary>
    /// Enciende y apaga la linterna del arma. Va en el mismo objeto que la luz.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class Flashlight : MonoBehaviour
    {
        [SerializeField] private Key toggleKey = Key.F;

        private Light flashlight;

        private void Awake()
        {
            flashlight = GetComponent<Light>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (GameInput.Pressed(toggleKey, GamepadButton.DpadUp))
            {
                flashlight.enabled = !flashlight.enabled;
            }
        }
    }
}
