using UnityEngine;
using UnityEngine.UI;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Player;
using FrecuenciaKynx.Combat;

namespace FrecuenciaKynx.UI
{
    /// <summary>
    /// Conecta los datos del jugador, arma, EMP y objetivos con la interfaz en pantalla (HUD).
    /// Usa UnityEngine.UI.Text y Slider para no depender de paquetes extra.
    /// </summary>
    public class HUDManager : MonoBehaviour
    {
        [Header("Referencias de sistemas (si están vacías, las busca en la escena)")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private WeaponRaycast weapon;
        [SerializeField] private EMPDevice empDevice;
        [SerializeField] private PlayerInteractor playerInteractor;

        [Header("Elementos de UI")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text healthText;
        [SerializeField] private Slider staminaSlider;
        [SerializeField] private Text ammoText;
        [SerializeField] private Slider empCooldownSlider;
        [SerializeField] private Text empText;
        [SerializeField] private Text interactionPromptText;
        [SerializeField] private Text objectivesText;

        private void Awake()
        {
            if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealth>();
            if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
            if (weapon == null) weapon = FindAnyObjectByType<WeaponRaycast>();
            if (empDevice == null) empDevice = FindAnyObjectByType<EMPDevice>();
            if (playerInteractor == null) playerInteractor = FindAnyObjectByType<PlayerInteractor>();
        }

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.OnHealthChanged += UpdateHealth;
            if (playerController != null) playerController.OnStaminaChanged += UpdateStamina;
            if (weapon != null) weapon.OnAmmoChanged += UpdateAmmo;
            if (empDevice != null) empDevice.OnCooldownChanged += UpdateEMP;
            if (playerInteractor != null) playerInteractor.OnPromptChanged += UpdatePrompt;
            if (ObjectiveManager.Instance != null) ObjectiveManager.Instance.OnObjectivesUpdated += UpdateObjectives;
        }

        private void Start()
        {
            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.OnObjectivesUpdated -= UpdateObjectives;
                ObjectiveManager.Instance.OnObjectivesUpdated += UpdateObjectives;
                UpdateObjectives(ObjectiveManager.Instance.GetFormattedObjectivesText());
            }
            UpdatePrompt("");
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.OnHealthChanged -= UpdateHealth;
            if (playerController != null) playerController.OnStaminaChanged -= UpdateStamina;
            if (weapon != null) weapon.OnAmmoChanged -= UpdateAmmo;
            if (empDevice != null) empDevice.OnCooldownChanged -= UpdateEMP;
            if (playerInteractor != null) playerInteractor.OnPromptChanged -= UpdatePrompt;
            if (ObjectiveManager.Instance != null) ObjectiveManager.Instance.OnObjectivesUpdated -= UpdateObjectives;
        }

        private void UpdateHealth(float current, float max)
        {
            if (healthSlider != null)
            {
                healthSlider.maxValue = max;
                healthSlider.value = current;
            }
            if (healthText != null)
            {
                healthText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
            }
        }

        private void UpdateStamina(float current, float max)
        {
            if (staminaSlider != null) staminaSlider.value = current / max;
        }

        private void UpdateAmmo(int current, int reserve, bool isReloading)
        {
            if (ammoText == null) return;
            ammoText.text = isReloading ? "RECARGANDO..." : current + " / " + reserve;
        }

        private void UpdateEMP(float readyProgress, float remainingSeconds)
        {
            if (empCooldownSlider != null)
            {
                empCooldownSlider.minValue = 0f;
                empCooldownSlider.maxValue = 1f;
                empCooldownSlider.value = readyProgress;
            }
            if (empText != null)
            {
                empText.text = !empDevice.IsUnlocked ? "" : remainingSeconds <= 0f ? "EMP [Q] LISTO" : "EMP: " + Mathf.CeilToInt(remainingSeconds) + "s";
            }
        }

        private void UpdatePrompt(string prompt)
        {
            if (interactionPromptText != null)
            {
                interactionPromptText.text = GameSettings.UseGamepad ? prompt.Replace("[E]", "[Y]") : prompt;
            }
        }

        private void UpdateObjectives(string formattedObjectives)
        {
            if (objectivesText != null)
            {
                objectivesText.text = formattedObjectives;
            }
        }
    }
}
