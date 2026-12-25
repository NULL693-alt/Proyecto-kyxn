using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Combat
{
    /// <summary>
    /// Dispositivo EMP (introducido en la Misión 2).
    /// Desactiva temporalmente torretas, robots o puertas electrónicas dentro de un radio, con tiempo de recarga.
    /// </summary>
    public class EMPDevice : MonoBehaviour
    {
        [Header("Configuración del pulso EMP")]
        [Tooltip("Actívalo en las misiones donde el jugador ya tiene el EMP; si no, se desbloquea con un PickupItem de tipo EMP.")]
        [SerializeField] private bool isUnlocked = false;
        [SerializeField] private Key activateKey = Key.Q;
        [SerializeField] private float radius = 10f;
        [SerializeField] private float disableDuration = 6f;
        [SerializeField] private float cooldown = 12f;

        [Header("Efectos opcionales")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip empPulseClip;
        [SerializeField] private ParticleSystem empEffect;

        public bool IsUnlocked => isUnlocked;
        public event Action<float, float> OnCooldownChanged;

        private float cooldownTimer = 0f;

        private void Start()
        {
            NotifyUI();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (cooldownTimer > 0f)
            {
                cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
                NotifyUI();
            }

            if (isUnlocked && cooldownTimer <= 0f && GameInput.Pressed(activateKey, GamepadButton.RightShoulder))
            {
                ActivatePulse();
            }
        }

        public void UnlockEMP()
        {
            isUnlocked = true;
            NotifyUI();
        }

        private void ActivatePulse()
        {
            cooldownTimer = cooldown;
            NotifyUI();

            if (empEffect != null) empEffect.Play();
            if (audioSource != null && empPulseClip != null) audioSource.PlayOneShot(empPulseClip, GameSettings.EffectsVolume);

            Collider[] hits = Physics.OverlapSphere(transform.position, radius);
            foreach (Collider col in hits)
            {
                IEmpTarget target = col.GetComponentInParent<IEmpTarget>();
                if (target != null)
                {
                    target.DisableByEMP(disableDuration);
                }
            }
        }

        private void NotifyUI()
        {
            float readyProgress = cooldown <= 0f ? 1f : 1f - (cooldownTimer / cooldown);
            OnCooldownChanged?.Invoke(readyProgress, cooldownTimer);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
