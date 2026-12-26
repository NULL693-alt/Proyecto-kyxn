using UnityEngine;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Combat;

namespace FrecuenciaKynx.Interactables
{
    /// <summary>
    /// Arma que el jugador recoge con la tecla E y que sustituye a la que lleva en la mano.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WeaponPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string weaponName = "Vandal";
        [SerializeField] private WeaponStats stats = new WeaponStats
        {
            damage = 40f,
            fireRate = 9.75f,
            noiseRadius = 30f,
            magazineSize = 25,
            reserveAmmo = 50,
            reloadTime = 2.5f,
            recoil = 1.1f
        };

        [Header("Colocación respecto a la mano")]
        [SerializeField] private Vector3 holdPosition;
        [SerializeField] private Quaternion holdRotation = Quaternion.identity;

        public string GetInteractionPrompt()
        {
            return "[E] Recoger " + weaponName;
        }

        public void Interact(GameObject interactor)
        {
            WeaponRaycast weapon = interactor.GetComponentInChildren<WeaponRaycast>();
            if (weapon == null) return;

            GetComponent<Collider>().enabled = false;
            weapon.Equip(stats, transform, holdPosition, holdRotation);
        }
    }
}
