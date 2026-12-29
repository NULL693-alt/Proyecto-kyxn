using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.UI
{
    /// <summary>
    /// Cambia entre las pantallas del menú (el principal o las opciones de la pausa) y aplica las opciones en cuanto se cambian.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Tooltip("La primera es la que se ve al abrir.")]
        [SerializeField] private GameObject[] screens;

        [Header("Sonido")]
        [SerializeField] private Slider masterVolume;
        [SerializeField] private Slider musicVolume;
        [SerializeField] private Slider effectsVolume;

        [Header("Pantalla")]
        [SerializeField] private TMP_Dropdown screenMode;
        [SerializeField] private TMP_Dropdown frameRate;
        [SerializeField] private Toggle vSync;

        [Header("Controles")]
        [SerializeField] private TMP_Dropdown device;
        [SerializeField] private Slider sensitivity;
        [SerializeField] private Toggle invertY;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Show(screens[0]);

            foreach (Slider slider in new[] { masterVolume, musicVolume, effectsVolume, sensitivity })
                slider.onValueChanged.AddListener(_ => Apply());
            foreach (TMP_Dropdown dropdown in new[] { screenMode, frameRate, device })
                dropdown.onValueChanged.AddListener(_ => Apply());
            foreach (Toggle toggle in new[] { vSync, invertY })
                toggle.onValueChanged.AddListener(_ => Apply());

            // Con el mando hay que ver qué control está seleccionado.
            foreach (Selectable control in new Selectable[]
                { masterVolume, musicVolume, effectsVolume, sensitivity, screenMode, frameRate, device, vSync, invertY })
            {
                ColorBlock colors = control.colors;
                colors.selectedColor = new Color(1f, 0.75f, 0.25f);
                control.colors = colors;
            }
        }

        private void OnDisable()
        {
            PlayerPrefs.Save();
        }

        public void Show(GameObject screen)
        {
            foreach (GameObject other in screens) other.SetActive(other == screen);

            // Sin avisar: si no, cada control guardaría los demás antes de cargarlos.
            masterVolume.SetValueWithoutNotify(GameSettings.MasterVolume);
            musicVolume.SetValueWithoutNotify(GameSettings.MusicVolume);
            effectsVolume.SetValueWithoutNotify(GameSettings.EffectsVolume);
            screenMode.SetValueWithoutNotify(GameSettings.ScreenModeIndex);
            frameRate.SetValueWithoutNotify(GameSettings.FrameRateIndex);
            vSync.SetIsOnWithoutNotify(GameSettings.VSync);
            device.SetValueWithoutNotify(GameSettings.DeviceIndex);
            sensitivity.SetValueWithoutNotify(GameSettings.Sensitivity);
            invertY.SetIsOnWithoutNotify(GameSettings.InvertY);
        }

        public void Apply()
        {
            GameSettings.MasterVolume = masterVolume.value;
            GameSettings.MusicVolume = musicVolume.value;
            GameSettings.EffectsVolume = effectsVolume.value;
            GameSettings.ScreenModeIndex = screenMode.value;
            GameSettings.FrameRateIndex = frameRate.value;
            GameSettings.VSync = vSync.isOn;
            GameSettings.DeviceIndex = device.value;
            GameSettings.Sensitivity = sensitivity.value;
            GameSettings.InvertY = invertY.isOn;

            GameSettings.Apply();
            GameSettings.ApplyScreenMode();
        }
    }
}
