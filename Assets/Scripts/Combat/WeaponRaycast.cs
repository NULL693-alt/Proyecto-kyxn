using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using FrecuenciaKynx.Core;
using FrecuenciaKynx.Enemies;
using FrecuenciaKynx.Player;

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
        [Tooltip("Grados que sube la vista con cada disparo.")]
        public float recoil;
        [Tooltip("Punta del cañón, de donde sale la bala.")]
        public Transform muzzle;
        public AudioClip shootClip;
        public AudioClip reloadClip;
    }

    /// <summary>
    /// Arma principal con detección de impacto por Raycast, recarga y control de munición.
    /// </summary>
    [DefaultExecutionOrder(10)] // Dibuja el disparo después de que PlayerAnimator coloque los brazos.
    public class WeaponRaycast : MonoBehaviour
    {
        [Header("Referencia de cámara")]
        [SerializeField] private Camera playerCamera;

        [Header("Modelo del arma")]
        [Tooltip("Hueso de la mano del que cuelga el arma.")]
        [SerializeField] private Transform weaponHolder;
        [Tooltip("Punta del cañón, de donde sale la bala.")]
        [SerializeField] private Transform muzzle;

        [Header("Daño y alcance")]
        [SerializeField] private float damage = 25f;
        [SerializeField] private float range = 60f;
        [SerializeField] private float fireRate = 6f;
        [Tooltip("Grados que sube la vista con cada disparo.")]
        [SerializeField] private float recoil = 2.2f;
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
        [Tooltip("Estela de la bala. El daño es instantáneo; esto solo se ve.")]
        [SerializeField] private ParticleSystem tracer;
        [SerializeField] private float tracerSpeed = 120f;
        [Tooltip("Metros que mide la estela.")]
        [SerializeField] private float tracerLength = 3f;
        [SerializeField] private ParticleSystem impact;
        [SerializeField] private Color impactColor = new Color(1f, 0.75f, 0.35f);
        [SerializeField] private Color enemyImpactColor = new Color(0.14f, 0.008f, 0.006f);

        public int CurrentAmmo => currentAmmo;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading => isReloading;
        /// <summary>Avance de la recarga, de 0 a 1.</summary>
        public float ReloadProgress => Mathf.Clamp01((Time.time - reloadStartTime) / reloadTime);

        public event Action<int, int, bool> OnAmmoChanged;

        private float nextFireTime = 0f;
        private bool isReloading = false;
        private float reloadStartTime;
        private FirstPersonCamera view;
        private Vector3? shotEnd;

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInParent<Camera>();
                if (playerCamera == null)
                    playerCamera = Camera.main;
            }
            view = playerCamera.GetComponent<FirstPersonCamera>();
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

            if (audioSource != null && shootClip != null) audioSource.PlayOneShot(shootClip, GameSettings.EffectsVolume);

            ZombieAI.MakeNoise(transform.position, noiseRadius);

            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            Vector3 end = ray.GetPoint(range);
            // Sin triggers: si no, los objetos por recoger pararían las balas.
            if (LineOfSight.Aim(ray, range, transform.root, QueryTriggerInteraction.Ignore, out RaycastHit hit))
            {
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    target.TakeDamage(damage);
                }

                end = hit.point;
                impact.transform.SetPositionAndRotation(hit.point, Quaternion.LookRotation(hit.normal));
                impact.Emit(new ParticleSystem.EmitParams { startColor = target != null ? enemyImpactColor : impactColor }, 12);
            }

            shotEnd = end;
            if (view != null) view.AddRecoil(recoil);
        }

        private void LateUpdate()
        {
            if (shotEnd == null) return;
            Vector3 end = shotEnd.Value;
            shotEnd = null;

            Vector3 start = muzzle.position;
            muzzleFlash.transform.position = start;
            muzzleFlash.Play();

            // La estela queda detrás de la partícula: empieza adelantada para no salir por detrás del arma.
            Vector3 path = end - start;
            float distance = path.magnitude - tracerLength;
            if (distance <= 0f) return;
            Vector3 direction = path.normalized;
            tracer.Emit(new ParticleSystem.EmitParams
            {
                position = start + direction * tracerLength,
                velocity = direction * tracerSpeed,
                startLifetime = distance / tracerSpeed
            }, 1);
        }

        private IEnumerator ReloadCoroutine()
        {
            isReloading = true;
            reloadStartTime = Time.time;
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
            recoil = stats.recoil;
            muzzle = stats.muzzle;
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
