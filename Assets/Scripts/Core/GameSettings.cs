using UnityEngine;
using UnityEngine.InputSystem;

namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Opciones del jugador. Se guardan en PlayerPrefs y se conservan al cerrar el juego.
    /// </summary>
    public static class GameSettings
    {
        // Mismo orden que las listas desplegables del menú "Pantalla".
        private static readonly FullScreenMode[] ScreenModes =
            { FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow };
        private static readonly int[] FrameRates = { -1, 90, 60, 30 }; // -1 = ilimitado

        public static float MasterVolume { get => PlayerPrefs.GetFloat("VolumenGeneral", 1f); set => PlayerPrefs.SetFloat("VolumenGeneral", value); }
        public static float MusicVolume { get => PlayerPrefs.GetFloat("VolumenMusica", 1f); set => PlayerPrefs.SetFloat("VolumenMusica", value); }
        public static bool MenuMusic { get => PlayerPrefs.GetInt("MusicaMenu", 1) == 1; set => PlayerPrefs.SetInt("MusicaMenu", value ? 1 : 0); }
        public static float EffectsVolume { get => PlayerPrefs.GetFloat("VolumenEfectos", 1f); set => PlayerPrefs.SetFloat("VolumenEfectos", value); }

        public static int ScreenModeIndex { get => PlayerPrefs.GetInt("ModoPantalla", 2); set => PlayerPrefs.SetInt("ModoPantalla", value); }
        public static int FrameRateIndex { get => PlayerPrefs.GetInt("FPS", 0); set => PlayerPrefs.SetInt("FPS", value); }
        public static bool VSync { get => PlayerPrefs.GetInt("VSync", 0) == 1; set => PlayerPrefs.SetInt("VSync", value ? 1 : 0); }

        /// <summary>Multiplica la sensibilidad base de la cámara.</summary>
        public static float Sensitivity { get => PlayerPrefs.GetFloat("Sensibilidad", 1f); set => PlayerPrefs.SetFloat("Sensibilidad", value); }
        public static bool InvertY { get => PlayerPrefs.GetInt("InvertirY", 0) == 1; set => PlayerPrefs.SetInt("InvertirY", value ? 1 : 0); }
        public static int DeviceIndex { get => PlayerPrefs.GetInt("Dispositivo", 0); set => PlayerPrefs.SetInt("Dispositivo", value); }

        /// <summary>Si el mando elegido no está conectado, se sigue jugando con teclado y ratón.</summary>
        public static bool UseGamepad => DeviceIndex == 1 && Gamepad.current != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            // Con V-Sync activo, Unity ignora targetFrameRate.
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FrameRates[FrameRateIndex];
        }

        /// <summary>Unity ya recuerda el modo de pantalla entre partidas: solo hace falta al cambiarlo.</summary>
        public static void ApplyScreenMode()
        {
            FullScreenMode mode = ScreenModes[ScreenModeIndex];
            if (Screen.fullScreenMode == mode) return;
            if (mode == FullScreenMode.Windowed) Screen.SetResolution(1280, 720, mode);
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, mode);
        }
    }
}
