using System;
using UnityEngine;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Enemies
{
    /// <summary>
    /// Salud de los robots y enemigos. Permite crear enemigos más resistentes cambiando Max Health en el Inspector.
    /// </summary>
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Header("Salud del enemigo")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth;
        [Tooltip("Segundos hasta desaparecer tras morir (deja tiempo a la animación).")]
        [SerializeField] private float destroyDelay = 2f;

        [Header("Objetivo opcional al morir")]
        [SerializeField] private string objectiveIdOnDeath = "";

        public bool IsDead { get; private set; }
        public event Action OnDied;
        public event Action OnDamaged;

        private void Start()
        {
            currentHealth = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                OnDamaged?.Invoke();
            }
        }

        private void Die()
        {
            IsDead = true;
            currentHealth = 0f;

            if (!string.IsNullOrEmpty(objectiveIdOnDeath) && ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.CompleteObjective(objectiveIdOnDeath);
            }

            OnDied?.Invoke();
            Destroy(gameObject, destroyDelay);
        }
    }
}
