using UnityEngine;
using UnityEngine.AI;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Enemies
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        Attack,
        DisabledEMP,
        Dead
    }

    /// <summary>
    /// IA de los robots de seguridad con Máquina de Estados Finitos (FSM) y NavMeshAgent.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAI : MonoBehaviour, IEmpTarget
    {
        [Header("Estado actual (solo lectura)")]
        [SerializeField] private EnemyState currentState = EnemyState.Patrol;

        [Header("Patrulla")]
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float patrolWaitTime = 1.5f;

        [Header("Detección y ataque")]
        [SerializeField] private float detectionRange = 14f;
        [SerializeField] private float attackRange = 8f;
        [SerializeField] private float damagePerShot = 12f;
        [SerializeField] private float attackCooldown = 1.2f;

        [Header("Audio opcional")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip attackClip;

        private NavMeshAgent agent;
        private EnemyHealth health;
        private Transform player;
        private Collider playerCollider;

        private int currentPatrolIndex = 0;
        private float waitTimer = 0f;
        private float attackTimer = 0f;
        private float empTimer = 0f;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<EnemyHealth>();
            health.OnDied += HandleDeath;
        }

        private void Start()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
                playerCollider = playerObj.GetComponentInChildren<Collider>();
            }
            GoToNextPatrolPoint();
        }

        private void Update()
        {
            if (currentState == EnemyState.Dead) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            switch (currentState)
            {
                case EnemyState.Patrol:
                    UpdatePatrol();
                    break;
                case EnemyState.Chase:
                    UpdateChase();
                    break;
                case EnemyState.Attack:
                    UpdateAttack();
                    break;
                case EnemyState.DisabledEMP:
                    UpdateDisabledEMP();
                    break;
            }
        }

        private void UpdatePatrol()
        {
            if (CanSeePlayer())
            {
                currentState = EnemyState.Chase;
                return;
            }

            if (patrolPoints == null || patrolPoints.Length == 0) return;

            if (!agent.pathPending && agent.remainingDistance <= 0.5f)
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= patrolWaitTime)
                {
                    waitTimer = 0f;
                    GoToNextPatrolPoint();
                }
            }
        }

        private void UpdateChase()
        {
            if (player == null)
            {
                currentState = EnemyState.Patrol;
                return;
            }

            float distance = Vector3.Distance(transform.position, player.position);

            if (distance > detectionRange * 1.4f)
            {
                currentState = EnemyState.Patrol;
                GoToNextPatrolPoint();
                return;
            }

            if (distance <= attackRange && CanSeePlayer())
            {
                agent.isStopped = true;
                currentState = EnemyState.Attack;
                return;
            }

            agent.isStopped = false;
            agent.SetDestination(player.position);
        }

        private void UpdateAttack()
        {
            if (player == null)
            {
                currentState = EnemyState.Patrol;
                return;
            }

            float distance = Vector3.Distance(transform.position, player.position);
            if (distance > attackRange * 1.15f || !CanSeePlayer())
            {
                agent.isStopped = false;
                currentState = EnemyState.Chase;
                return;
            }

            Vector3 lookPos = new Vector3(player.position.x, transform.position.y, player.position.z);
            transform.LookAt(lookPos);

            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                PerformAttack();
            }
        }

        private void UpdateDisabledEMP()
        {
            empTimer -= Time.deltaTime;
            if (empTimer <= 0f)
            {
                agent.isStopped = false;
                currentState = CanSeePlayer() ? EnemyState.Chase : EnemyState.Patrol;
            }
        }

        private void PerformAttack()
        {
            if (audioSource != null && attackClip != null)
                audioSource.PlayOneShot(attackClip, GameSettings.EffectsVolume);

            // UpdateAttack ya comprobó en este frame que hay línea de visión.
            playerCollider.GetComponentInParent<IDamageable>()?.TakeDamage(damagePerShot);
        }

        private bool CanSeePlayer()
        {
            return LineOfSight.CanSee(transform.position + Vector3.up * 1.3f, playerCollider, detectionRange);
        }

        private void GoToNextPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0 || !agent.isOnNavMesh) return;

            agent.isStopped = false;
            agent.SetDestination(patrolPoints[currentPatrolIndex].position);
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        }

        public void DisableByEMP(float duration)
        {
            if (currentState == EnemyState.Dead) return;

            empTimer = duration;
            if (agent.isOnNavMesh) agent.isStopped = true;
            currentState = EnemyState.DisabledEMP;
        }

        private void HandleDeath()
        {
            currentState = EnemyState.Dead;
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnDied -= HandleDeath;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
