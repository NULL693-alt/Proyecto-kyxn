using UnityEngine;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Enemies
{
    public enum TurretState
    {
        Scanning,
        Attacking,
        DisabledEMP,
        Destroyed
    }

    /// <summary>
    /// Torreta automática (Misión 2) con Máquina de Estados.
    /// Puede desactivarse temporalmente con el EMP o desde una terminal.
    /// </summary>
    public class TurretAI : MonoBehaviour, IEmpTarget, IDamageable
    {
        [Header("Estado actual (solo lectura)")]
        [SerializeField] private TurretState currentState = TurretState.Scanning;

        [Header("Configuración de combate")]
        [SerializeField] private Transform turretHead;
        [SerializeField] private float range = 16f;
        [SerializeField] private float damagePerShot = 10f;
        [SerializeField] private float fireInterval = 0.8f;
        [SerializeField] private float maxHealth = 80f;

        [Header("Objetivo opcional al desactivar/destruir")]
        [SerializeField] private string objectiveIdOnDisable = "";

        [Header("Audio opcional")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip shootClip;

        private Transform player;
        private Collider playerCollider;
        private float currentHealth;
        private float fireTimer = 0f;
        private float empTimer = 0f;

        private void Start()
        {
            currentHealth = maxHealth;
            if (turretHead == null) turretHead = transform;

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
                playerCollider = playerObj.GetComponentInChildren<Collider>();
            }
        }

        private void Update()
        {
            if (currentState == TurretState.Destroyed) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            switch (currentState)
            {
                case TurretState.Scanning:
                    turretHead.Rotate(Vector3.up, 35f * Time.deltaTime);
                    if (PlayerInRange())
                    {
                        currentState = TurretState.Attacking;
                    }
                    break;

                case TurretState.Attacking:
                    if (!PlayerInRange())
                    {
                        currentState = TurretState.Scanning;
                        return;
                    }

                    Vector3 targetPos = new Vector3(player.position.x, turretHead.position.y, player.position.z);
                    turretHead.LookAt(targetPos);

                    fireTimer -= Time.deltaTime;
                    if (fireTimer <= 0f)
                    {
                        fireTimer = fireInterval;
                        FireAtPlayer();
                    }
                    break;

                case TurretState.DisabledEMP:
                    empTimer -= Time.deltaTime;
                    if (empTimer <= 0f)
                    {
                        currentState = TurretState.Scanning;
                    }
                    break;
            }
        }

        private bool PlayerInRange()
        {
            return LineOfSight.CanSee(turretHead.position, playerCollider, range);
        }

        private void FireAtPlayer()
        {
            if (audioSource != null && shootClip != null)
                audioSource.PlayOneShot(shootClip, GameSettings.EffectsVolume);

            // Update ya comprobó en este frame que hay línea de visión.
            playerCollider.GetComponentInParent<IDamageable>()?.TakeDamage(damagePerShot);
        }

        public void DisableByEMP(float duration)
        {
            if (currentState == TurretState.Destroyed) return;
            empTimer = duration;
            currentState = TurretState.DisabledEMP;
            CompleteObjectiveIfSet();
        }

        public void DisablePermanently()
        {
            currentState = TurretState.Destroyed;
            CompleteObjectiveIfSet();
        }

        public void TakeDamage(float amount)
        {
            if (currentState == TurretState.Destroyed || amount <= 0f) return;

            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                currentState = TurretState.Destroyed;
                CompleteObjectiveIfSet();
                Destroy(gameObject, 1f);
            }
        }

        private void CompleteObjectiveIfSet()
        {
            if (!string.IsNullOrEmpty(objectiveIdOnDisable) && ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.CompleteObjective(objectiveIdOnDisable);
            }
        }
    }
}
