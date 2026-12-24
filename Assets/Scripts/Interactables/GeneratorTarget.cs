using UnityEngine;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Interactables
{
    /// <summary>
    /// Generador destructible para la Misión 3 (destruir los 3 generadores de energía).
    /// </summary>
    public class GeneratorTarget : MonoBehaviour, IDamageable
    {
        [Header("Salud del generador")]
        [SerializeField] private float maxHealth = 150f;
        [SerializeField] private float currentHealth;

        [Header("Objetivo que se completa al destruirlo")]
        [SerializeField] private string objectiveIdOnDestroy = "generador_1";

        [Header("Efecto opcional al destruirse")]
        [SerializeField] private GameObject explosionEffect;
        [SerializeField] private AudioClip explosionClip;

        private bool isDestroyed = false;

        private void Start()
        {
            currentHealth = maxHealth;
        }

        public void TakeDamage(float amount)
        {
            if (isDestroyed || amount <= 0f) return;

            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                DestroyGenerator();
            }
        }

        private void DestroyGenerator()
        {
            isDestroyed = true;

            if (explosionEffect != null)
            {
                Instantiate(explosionEffect, transform.position, Quaternion.identity);
            }

            if (explosionClip != null)
            {
                // En un objeto aparte: este se desactiva abajo y cortaría el sonido.
                AudioSource.PlayClipAtPoint(explosionClip, transform.position);
            }

            if (!string.IsNullOrEmpty(objectiveIdOnDestroy) && ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.CompleteObjective(objectiveIdOnDestroy);
            }

            gameObject.SetActive(false);
        }
    }
}
