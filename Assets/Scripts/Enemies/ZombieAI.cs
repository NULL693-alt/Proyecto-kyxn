using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Enemies
{
    /// <summary>
    /// IA del zombie: espera, persigue al jugador si lo ve, si oye sus disparos o si le dispara, y golpea de cerca.
    /// Los nombres de animación son los estados de Zombie.controller.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyHealth))]
    public class ZombieAI : MonoBehaviour
    {
        [Header("Detección y movimiento")]
        [SerializeField] private float detectionRange = 14f;
        [SerializeField] private float chaseSpeed = 3f;
        [Tooltip("Velocidad al ir al último lugar donde vio al jugador.")]
        [SerializeField] private float searchSpeed = 1f;
        [Tooltip("Persigue al jugador desde que aparece, aunque no lo vea (oleadas).")]
        [SerializeField] private bool alwaysHunts = false;
        [Tooltip("Cuánto corre de más al enfurecerse.")]
        [SerializeField] private float enragedSpeedMultiplier = 1.6f;

        [Header("Ataque")]
        [Tooltip("Distancia del pecho del zombie al cuerpo del jugador.")]
        [SerializeField] private float attackRange = 0.8f;
        [SerializeField] private float damage = 15f;

        [Header("Tiempos (deben coincidir con las animaciones)")]
        [SerializeField] private float attackDuration = 1.6f;
        [SerializeField] private float attackHitTime = 0.75f;
        [SerializeField] private float hitDuration = 1f;
        [Tooltip("Tiempo mínimo entre reacciones a disparos, para que no quede inmóvil.")]
        [SerializeField] private float hitReactionCooldown = 3f;

        private static readonly List<ZombieAI> active = new List<ZombieAI>();

        private NavMeshAgent agent;
        private EnemyHealth health;
        private Animator animator;
        private Transform player;
        private Collider playerCollider;

        private string currentAnimation;
        private bool isSearching;
        private bool heardNoise;
        private float runMultiplier = 1f;
        private bool attackPending;
        private float attackHitAt;
        private float busyUntil;
        private float nextHitReaction;

        private Vector3 Chest => transform.position + Vector3.up * 1.2f;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<EnemyHealth>();
            animator = GetComponentInChildren<Animator>();
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDeath;
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        /// <summary>Los zombies que estén a esa distancia corren hacia el ruido.</summary>
        public static void MakeNoise(Vector3 position, float radius)
        {
            foreach (ZombieAI zombie in active)
            {
                if (Vector3.Distance(zombie.transform.position, position) <= radius) zombie.HearNoise(position);
            }
        }

        public static void EnrageAll()
        {
            foreach (ZombieAI zombie in active) zombie.Enrage();
        }

        /// <summary>Corre más y persigue al jugador hasta el final, aunque no lo vea.</summary>
        public void Enrage()
        {
            alwaysHunts = true;
            runMultiplier = enragedSpeedMultiplier;
        }

        public void HearNoise(Vector3 position)
        {
            if (health.IsDead || !agent.isOnNavMesh) return;
            isSearching = true;
            heardNoise = true;
            if (!agent.pathPending) agent.SetDestination(position);
        }

        private void Start()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
                playerCollider = playerObj.GetComponentInChildren<Collider>();
            }

            if (!agent.isOnNavMesh)
            {
                Debug.LogWarning("ZombieAI: el zombie no está sobre un NavMesh y no podrá moverse.", this);
            }
            Play("Idle");
        }

        private void Update()
        {
            if (health.IsDead || !agent.isOnNavMesh) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (attackPending && Time.time >= attackHitAt)
            {
                attackPending = false;
                // Margen extra: el brazo avanza durante el golpe.
                if (CanReachPlayer(attackRange + 0.3f))
                {
                    playerCollider.GetComponentInParent<IDamageable>()?.TakeDamage(damage);
                }
            }

            if (Time.time < busyUntil) return;

            if (CanReachPlayer(attackRange))
            {
                StartAttack();
            }
            else if (player != null && (alwaysHunts || CanSeePlayer()))
            {
                ChasePlayer();
            }
            else if (isSearching && (agent.pathPending || agent.remainingDistance > agent.stoppingDistance))
            {
                agent.isStopped = false;
                agent.speed = heardNoise ? chaseSpeed * runMultiplier : searchSpeed;
                Play(heardNoise ? "Run" : "Walk");
            }
            else
            {
                isSearching = false;
                heardNoise = false;
                agent.isStopped = true;
                Play("Idle");
            }
        }

        private void ChasePlayer()
        {
            isSearching = true;
            heardNoise = false;
            agent.isStopped = false;
            agent.speed = chaseSpeed * runMultiplier;
            // Sin esperar, una ruta larga se reiniciaría cada frame y nunca terminaría de calcularse.
            if (!agent.pathPending) agent.SetDestination(player.position);
            Play("Run");
        }

        private void StartAttack()
        {
            StopFor(attackDuration);
            attackPending = true;
            attackHitAt = Time.time + attackHitTime;
            transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
            Play("Attack", true);
        }

        private void StopFor(float seconds)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            busyUntil = Time.time + seconds;
        }

        private bool CanSeePlayer()
        {
            return LineOfSight.CanSee(Chest, playerCollider, detectionRange);
        }

        private bool CanReachPlayer(float reach)
        {
            return CanSeePlayer()
                   && Vector3.Distance(Chest, playerCollider.bounds.ClosestPoint(Chest)) <= reach;
        }

        private void HandleDamaged()
        {
            if (player == null || !agent.isOnNavMesh) return;

            // Un disparo delata al jugador aunque esté lejos o detrás.
            isSearching = true;
            agent.SetDestination(player.position);

            if (Time.time < nextHitReaction) return;
            nextHitReaction = Time.time + hitReactionCooldown;
            attackPending = false;
            StopFor(hitDuration);
            Play("Hit", true);
        }

        private void HandleDeath()
        {
            agent.enabled = false;
            foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;
            Play("Death");
        }

        private void Play(string animation, bool restart = false)
        {
            if (animator == null || (currentAnimation == animation && !restart)) return;
            currentAnimation = animation;
            // Solo se acelera la carrera: los golpes dependen de la duración original.
            animator.speed = animation == "Run" ? runMultiplier : 1f;
            animator.CrossFadeInFixedTime(animation, 0.15f, 0, 0f);
        }

        private void OnDestroy()
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDeath;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(Chest, attackRange);
        }
    }
}
