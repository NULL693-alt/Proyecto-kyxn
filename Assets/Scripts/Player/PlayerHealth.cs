using System;
using UnityEngine;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Player
{
    /// <summary>
    /// Administra los puntos de vida del protagonista y dispara la pantalla de derrota al llegar a 0.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Salud del jugador")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;

        public event Action<float, float> OnHealthChanged;

        private void Start()
        {
            currentHealth = maxHealth;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || currentHealth <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TriggerDefeat();
                }
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || currentHealth <= 0f) return;

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }
    }
}
