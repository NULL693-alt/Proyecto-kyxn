using UnityEngine;
using UnityEngine.AI;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Enemies
{
    /// <summary>
    /// Trae refuerzos al morir el primer zombie y enfurece a todos al completar un objetivo (la radio).
    /// </summary>
    public class HordeController : MonoBehaviour
    {
        [Header("Refuerzos tras la primera muerte")]
        [SerializeField] private ZombieAI zombiePrefab;
        [SerializeField] private int reinforcements = 4;
        [SerializeField] private float minDistance = 15f;
        [SerializeField] private float maxDistance = 28f;

        [Header("Furia")]
        [SerializeField] private string enrageObjectiveId = "radio";

        private bool firstDeathSeen;
        private bool enraged;

        private void Start()
        {
            foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include))
            {
                enemy.OnDied += HandleDeath;
            }
            ObjectiveManager.Instance.OnObjectivesUpdated += HandleObjectives;
        }

        private void HandleObjectives(string text)
        {
            if (enraged || !ObjectiveManager.Instance.IsObjectiveCompleted(enrageObjectiveId)) return;
            enraged = true;
            ZombieAI.EnrageAll();
        }

        private void HandleDeath()
        {
            if (firstDeathSeen) return;
            firstDeathSeen = true;

            Transform view = Camera.main.transform;
            Vector3 player = GameObject.FindGameObjectWithTag("Player").transform.position;
            if (NavMesh.SamplePosition(player, out NavMeshHit ground, 3f, NavMesh.AllAreas)) player = ground.position;
            NavMeshPath path = new NavMeshPath();
            int spawned = 0;
            for (int attempt = 0; attempt < 200 && spawned < reinforcements; attempt++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized * Random.Range(minDistance, maxDistance);
                Vector3 point = player + new Vector3(direction.x, 0f, direction.y);
                if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
                    || IsInView(view, hit.position + Vector3.up * 1.2f)
                    || !NavMesh.CalculatePath(hit.position, player, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) continue;

                ZombieAI zombie = Instantiate(zombiePrefab, hit.position,
                    Quaternion.LookRotation(new Vector3(-direction.x, 0f, -direction.y)));
                if (enraged) zombie.Enrage();
                else zombie.HearNoise(player);
                spawned++;
            }
        }

        private static bool IsInView(Transform view, Vector3 point)
        {
            return Vector3.Angle(view.forward, point - view.position) < 60f
                   && !Physics.Linecast(view.position + view.forward * 0.6f, point);
        }
    }
}
