using UnityEngine;

namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Raycasts compartidos: visión de los enemigos y puntería del jugador.
    /// </summary>
    public static class LineOfSight
    {
        public static bool CanSee(Vector3 origin, Collider target, float range)
        {
            if (target == null) return false;

            Vector3 toTarget = target.bounds.center - origin;
            if (toTarget.magnitude > range) return false;

            return Physics.Raycast(origin, toTarget, out RaycastHit hit, range,
                       Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   && hit.collider.transform.IsChildOf(target.transform);
        }

        /// <summary>
        /// Lo primero que hay delante, sin contar a quien mira: al mirar abajo, el rayo choca con su propio cuerpo.
        /// </summary>
        public static bool Aim(Ray ray, float range, Transform self, QueryTriggerInteraction triggers, out RaycastHit closest)
        {
            closest = default;
            bool found = false;
            foreach (RaycastHit hit in Physics.RaycastAll(ray, range, Physics.DefaultRaycastLayers, triggers))
            {
                if (hit.collider.transform.IsChildOf(self) || (found && hit.distance >= closest.distance)) continue;
                closest = hit;
                found = true;
            }
            return found;
        }
    }
}
