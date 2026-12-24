using UnityEngine;

namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Comprobación compartida por los enemigos: el objetivo está en rango y sin paredes en medio.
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
    }
}
