using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Lee una acción del dispositivo elegido en las opciones.
    /// </summary>
    public static class GameInput
    {
        public static bool Pressed(Key key, GamepadButton button)
        {
            return GameSettings.UseGamepad
                ? Gamepad.current[button].wasPressedThisFrame
                : Keyboard.current?[key].wasPressedThisFrame == true;
        }
    }
}
