using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Enemies;

namespace FrecuenciaKynx.Combat
{
    /// <summary>
    /// Arma principal con detección de impacto por Raycast, recarga y control de munición.
    /// </summary>
    public class WeaponRaycast : MonoBehaviour
    {
        [Header("Referencia de cámara")]
        [SerializeField] private Camera playerCamera;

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

            if (Keyboard.current?[reloadKey].wasPressedThisFrame == true && currentAmmo < magazineSize && reserveAmmo > 0)
            {
                StartCoroutine(ReloadCoroutine());
                return;
            }

            if (Mouse.current?.leftButton.isPressed == true && Time.time >= nextFireTime)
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
            if (audioSource != null && shootClip != null) audioSource.PlayOneShot(shootClip);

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
                audioSource.PlayOneShot(reloadClip);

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

        private void NotifyAmmoUI()
        {
            OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo, isReloading);
        }
    }
}
