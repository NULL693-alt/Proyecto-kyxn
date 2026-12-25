using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Enemies;

namespace FrecuenciaKynx.Combat
{
    [Serializable]
    public struct WeaponStats
    {
        public float damage;
        public float fireRate;
        public float noiseRadius;
        public int magazineSize;
        public int reserveAmmo;
        public float reloadTime;
        public AudioClip shootClip;
        public AudioClip reloadClip;
    }

    /// <summary>
    /// Arma principal con detección de impacto por Raycast, recarga y control de munición.
    /// </summary>
    public class WeaponRaycast : MonoBehaviour
    {
        [Header("Referencia de cámara")]
        [SerializeField] private Camera playerCamera;

        [Header("Modelo del arma")]
        [Tooltip("Hueso de la mano del que cuelga el arma.")]
        [SerializeField] private Transform weaponHolder;

        [Header("Daño y alcance")]
        [SerializeField] private float damage = 25f;
        [SerializeField] private float range = 60f;
        [SerializeField] private float fireRate = 6f;
        [Tooltip("Metros a los que los zombies oyen cada disparo.")]
        [SerializeField] private float noiseRadius = 20f;

        [Header("Munición y recarga")]
        [SerializeField] private int magazineSize = 20;
        [SerializeField] private int currentAmmo = 20;
        [SerializeField] private int reserveAmmo = 80;
        [SerializeField] private float reloadTime = 1.5f;
        [SerializeField] private Key reloadKey = Key.R;

        [Header("Efectos y audio (opcionales)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip shootClip;
        [SerializeField] private AudioClip reloadClip;
        [SerializeField] private ParticleSystem muzzleFlash;

        public int CurrentAmmo => currentAmmo;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading => isReloading;

        public event Action<int, int, bool> OnAmmoChanged;

        private float nextFireTime = 0f;
        private bool isReloading = false;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInParent<Camera>();
                if (playerCamera == null)
                    playerCamera = Camera.main;
            }
        }

        private void Start()
        {
            NotifyAmmoUI();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (isReloading) return;

            if (GameInput.Pressed(reloadKey, GamepadButton.West) && currentAmmo < magazineSize && reserveAmmo > 0)
            {
                StartCoroutine(ReloadCoroutine());
                return;
            }

            bool firing = GameSettings.UseGamepad ? Gamepad.current.rightTrigger.isPressed : Mouse.current?.leftButton.isPressed == true;
            if (firing && Time.time >= nextFireTime)
            {
                if (currentAmmo > 0)
                {
                    Shoot();
                    nextFireTime = Time.time + 1f / fireRate;
                }
                else if (reserveAmmo > 0)
                {
                    StartCoroutine(ReloadCoroutine());
                }
            }
        }

        private void Shoot()
        {
            currentAmmo--;
            NotifyAmmoUI();

            if (muzzleFlash != null) muzzleFlash.Play();
            if (audioSource != null && shootClip != null) audioSource.PlayOneShot(shootClip, GameSettings.EffectsVolume);

            ZombieAI.MakeNoise(transform.position, noiseRadius);

            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (LineOfSight.Aim(ray, range, transform.root, out RaycastHit hit))
            {
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    target.TakeDamage(damage);
                }
            }
        }

        private IEnumerator ReloadCoroutine()
        {
            isReloading = true;
            NotifyAmmoUI();

            if (audioSource != null && reloadClip != null)
                audioSource.PlayOneShot(reloadClip, GameSettings.EffectsVolume);

            yield return new WaitForSeconds(reloadTime);

            int needed = magazineSize - currentAmmo;
            int toLoad = Mathf.Min(needed, reserveAmmo);
            currentAmmo += toLoad;
            reserveAmmo -= toLoad;

            isReloading = false;
            NotifyAmmoUI();
        }

        public void AddReserveAmmo(int amount)
        {
            if (amount <= 0) return;
            reserveAmmo += amount;
            NotifyAmmoUI();
        }

        /// <summary>
        /// Cambia el arma actual por otra. Las balas que quedaban pasan a la reserva.
        /// </summary>
        public void Equip(WeaponStats stats, Transform model, Vector3 holdPosition, Quaternion holdRotation)
        {
            StopAllCoroutines();
            isReloading = false;
            nextFireTime = 0f;

            damage = stats.damage;
            fireRate = stats.fireRate;
            noiseRadius = stats.noiseRadius;
            reloadTime = stats.reloadTime;
            if (stats.shootClip != null) shootClip = stats.shootClip;
            if (stats.reloadClip != null) reloadClip = stats.reloadClip;
            reserveAmmo += currentAmmo + stats.reserveAmmo;
            magazineSize = stats.magazineSize;
            currentAmmo = magazineSize;

            // Solo se oculta el modelo anterior: la linterna cuelga de él y debe seguir funcionando.
            foreach (Renderer oldModel in weaponHolder.GetComponentsInChildren<Renderer>())
            {
                oldModel.enabled = false;
            }

            model.SetParent(weaponHolder, true);
            model.SetLocalPositionAndRotation(holdPosition, holdRotation);
            NotifyAmmoUI();
        }

        private void NotifyAmmoUI()
        {
            OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo, isReloading);
        }
    }
}
