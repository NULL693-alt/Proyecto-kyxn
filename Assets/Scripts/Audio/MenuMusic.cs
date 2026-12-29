using UnityEngine;
using UnityEngine.UI;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.Audio
{
    /// <summary>
    /// Música del menú principal. Vive en la escena del menú, así que se corta sola al empezar la partida.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MenuMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip music;
        [Tooltip("Casilla que activa o silencia la música.")]
        [SerializeField] private Toggle musicToggle;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            musicToggle.SetIsOnWithoutNotify(GameSettings.MenuMusic);
            musicToggle.onValueChanged.AddListener(isOn => GameSettings.MenuMusic = isOn);
            Refresh();
            source.clip = music;
            source.loop = true;
            source.Play();
        }

        private void Update() => Refresh();

        private void Refresh()
        {
            source.mute = !GameSettings.MenuMusic;
            source.volume = volume * GameSettings.MusicVolume;
        }
    }
}
