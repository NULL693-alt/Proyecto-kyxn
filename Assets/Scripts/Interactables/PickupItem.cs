using UnityEngine;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Player;
using FrecuenciaKynx.Combat;

namespace FrecuenciaKynx.Interactables
{
    public enum PickupType
    {
        Health,
        Ammo,
        EMP
    }

    /// <summary>
    /// Botiquín, caja de munición o dispositivo EMP que el jugador recoge con la tecla E.
    /// </summary>
    public class PickupItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private PickupType pickupType = PickupType.Health;
        [SerializeField] private float value = 30f;

        public string GetInteractionPrompt()
        {
            if (pickupType == PickupType.EMP) return "[E] Recoger dispositivo EMP";

            return pickupType == PickupType.Health
                ? "[E] Recoger botiquín (+" + value + " vida)"
                : "[E] Recoger munición (+" + Mathf.RoundToInt(value) + ")";
        }

        public void Interact(GameObject interactor)
        {
            if (pickupType == PickupType.Health)
            {
                PlayerHealth health = interactor.GetComponent<PlayerHealth>();
                if (health == null || health.CurrentHealth >= health.MaxHealth) return; // Con la vida llena no se gasta.
                health.Heal(value);
            }
            else if (pickupType == PickupType.EMP)
            {
                EMPDevice emp = interactor.GetComponentInChildren<EMPDevice>();
                if (emp != null) emp.UnlockEMP();
            }
            else
            {
                WeaponRaycast weapon = interactor.GetComponentInChildren<WeaponRaycast>();
                if (weapon != null) weapon.AddReserveAmmo(Mathf.RoundToInt(value));
            }

            Destroy(gameObject);
        }
    }
}
