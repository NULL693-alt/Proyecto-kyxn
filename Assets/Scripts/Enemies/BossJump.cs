using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Player;

namespace FrecuenciaKynx.Enemies
{
    /// <summary>
    /// Salto del jefe: cae cerca del jugador y levanta una onda expansiva que hace daño al alcanzarlo.
    /// </summary>
    [RequireComponent(typeof(ZombieAI))]
    [RequireComponent(typeof(CapsuleCollider))]
    public class BossJump : MonoBehaviour
    {
        [Header("Cuándo salta")]
        [SerializeField] private float minDistance = 6f;
        [SerializeField] private float maxDistance = 18f;
        [SerializeField] private float cooldown = 9f;

        [Header("Tiempos (deben coincidir con la animación)")]
        [SerializeField] private float takeoffTime = 0.5f;
        [SerializeField] private float landTime = 1.55f;
        [SerializeField] private float duration = 2.6f;

        [Header("Vuelo")]
        [Tooltip("A cuántos metros del jugador intenta caer.")]
        [SerializeField] private float landingGap = 4f;
        [Tooltip("La zona de impacto sube con este hueso mientras está en el aire.")]
        [SerializeField] private Transform hips;

        [Header("Onda expansiva")]
        [SerializeField] private float waveRadius = 7f;
        [SerializeField] private float waveSpeed = 14f;
        [SerializeField] private float waveDamage = 25f;
        [SerializeField] private ParticleSystem landingEffect;

        [Header("Temblor de la cámara")]
        [Tooltip("Grados que tiembla la vista si cae al lado.")]
        [SerializeField] private float shake = 4f;
        [Tooltip("A partir de esta distancia ya no se nota.")]
        [SerializeField] private float shakeRange = 30f;

        private ZombieAI ai;
        private EnemyHealth health;
        private NavMeshAgent agent;
        private CapsuleCollider body;
        private Transform player;
        private Collider playerCollider;
        private float nextJump;

        private void Awake()
        {
            ai = GetComponent<ZombieAI>();
            health = GetComponent<EnemyHealth>();
            agent = GetComponent<NavMeshAgent>();
            body = GetComponent<CapsuleCollider>();
        }

        private void Start()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null) return;
            player = playerObj.transform;
            playerCollider = playerObj.GetComponentInChildren<Collider>();
        }

        private void Update()
        {
            if (player == null || Time.time < nextJump) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            float distance = Vector3.Distance(transform.position, player.position);
            if (distance < minDistance || distance > maxDistance || !ai.CanSeePlayer()) return;
            if (!ai.TryAction("Jump", duration)) return;

            nextJump = Time.time + cooldown;
            StartCoroutine(Jump());
        }

        private IEnumerator Jump()
        {
            float start = Time.time;
            while (Time.time < start + takeoffTime)
            {
                transform.LookAt(new Vector3(player.position.x, transform.position.y, player.position.z));
                yield return null;
            }

            Vector3 flight = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
            Vector3 velocity = flight.normalized * (Mathf.Max(0f, flight.magnitude - landingGap) / (landTime - takeoffTime));
            Vector3 restCenter = body.center;
            float restHips = hips.position.y - transform.position.y;
            while (Time.time < start + landTime && !health.IsDead)
            {
                // agent.Move no sale del NavMesh: no atraviesa paredes aunque el jugador esté detrás.
                agent.Move(velocity * Time.deltaTime);
                body.center = restCenter + Vector3.up * Mathf.Max(0f, hips.position.y - transform.position.y - restHips);
                yield return null;
            }
            body.center = restCenter;
            if (health.IsDead) yield break;

            landingEffect.Play();
            FirstPersonCamera view = player.GetComponentInChildren<FirstPersonCamera>();
            if (view != null)
            {
                view.Shake(shake * Mathf.Clamp01(1f - Vector3.Distance(transform.position, player.position) / shakeRange));
            }

            Vector3 center = transform.position;
            for (float radius = 0f; radius < waveRadius; radius += waveSpeed * Time.deltaTime)
            {
                Vector3 reach = Vector3.ProjectOnPlane(player.position - center, Vector3.up);
                if (reach.magnitude <= radius)
                {
                    if (!IsBehindWall(center + Vector3.up))
                    {
                        playerCollider.GetComponentInParent<IDamageable>()?.TakeDamage(waveDamage);
                    }
                    yield break;
                }
                yield return null;
            }
        }

        private bool IsBehindWall(Vector3 origin)
        {
            Vector3 toPlayer = playerCollider.bounds.center - origin;
            foreach (RaycastHit hit in Physics.RaycastAll(origin, toPlayer, toPlayer.magnitude,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // Otros zombies no paran la onda; una pared sí.
                if (hit.collider.GetComponentInParent<IDamageable>() == null) return true;
            }
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, waveRadius);
        }
    }
}
