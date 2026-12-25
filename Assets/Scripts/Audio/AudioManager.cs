using UnityEngine;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Audio
{
    /// <summary>
    /// Reproductor centralizado sencillo para efectos de sonido y ambiente.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Fuentes de audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource ambientSource;
        [Tooltip("Sonido de fondo que suena en bucle desde que empieza la partida.")]
        [SerializeField] private AudioClip startAmbient;

        private float ambientVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            PlayAmbient(startAmbient);
        }

        private void Update()
        {
            // El volumen de música se puede cambiar en plena partida, desde la pausa.
            if (ambientSource != null) ambientSource.volume = ambientVolume * GameSettings.MusicVolume;
        }

        public void PlaySFX(AudioClip clip, float volume = 1f)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume * GameSettings.EffectsVolume);
            }
        }

        public void PlayAmbient(AudioClip clip, float volume = 0.4f)
        {
            if (ambientSource == null || clip == null) return;
            ambientSource.clip = clip;
            ambientVolume = volume;
            ambientSource.loop = true;
            ambientSource.Play();
        }

        public void StopAmbient()
        {
            if (ambientSource != null)
            {
                ambientSource.Stop();
            }
        }
    }
}
