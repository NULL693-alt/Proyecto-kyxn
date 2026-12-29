using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace FrecuenciaKynx.Core
{
    public enum GameState
    {
        Playing,
        Paused,
        MissionComplete,
        Defeat
    }

    /// <summary>
    /// Controla el estado general de la partida (Máquina de Estados), pausas, derrota y cambio de misiones.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Estado actual (solo lectura)")]
        [SerializeField] private GameState currentState = GameState.Playing;
        public GameState CurrentState => currentState;

        [Header("Paneles de UI")]
        [SerializeField] private GameObject pausePanel;
        [Tooltip("Se abre desde la pausa y se cierra al reanudar.")]
        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private GameObject missionCompletePanel;

        [Header("Navegación entre escenas")]
        [Tooltip("Nombre exacto de la siguiente escena en Build Settings (déjalo vacío si es la última misión).")]
        [SerializeField] private string nextMissionSceneName = "";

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
            SetState(GameState.Playing);
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true || GameInput.Pressed(Key.Escape, GamepadButton.Start))
            {
                if (currentState == GameState.Playing)
                {
                    SetState(GameState.Paused);
                }
                else if (currentState == GameState.Paused)
                {
                    SetState(GameState.Playing);
                }
            }

            // Las opciones tapan la pausa: sin ocultarla, el mando podría pasar a sus botones.
            if (currentState == GameState.Paused && pausePanel != null && optionsPanel != null)
            {
                pausePanel.SetActive(!optionsPanel.activeSelf);
            }
        }

        public void SetState(GameState newState)
        {
            currentState = newState;

            if (pausePanel != null) pausePanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (defeatPanel != null) defeatPanel.SetActive(false);
            if (missionCompletePanel != null) missionCompletePanel.SetActive(false);

            switch (currentState)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    break;

                case GameState.Paused:
                    Time.timeScale = 0f;
                    if (pausePanel != null) pausePanel.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;

                case GameState.MissionComplete:
                    Time.timeScale = 0f;
                    if (missionCompletePanel != null) missionCompletePanel.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;

                case GameState.Defeat:
                    Time.timeScale = 0f;
                    if (defeatPanel != null) defeatPanel.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;
            }
        }

        public void TriggerDefeat()
        {
            if (currentState == GameState.Playing)
            {
                SetState(GameState.Defeat);
            }
        }

        public void TriggerMissionComplete()
        {
            if (currentState == GameState.Playing)
            {
                SetState(GameState.MissionComplete);
            }
        }

        public void ResumeGame()
        {
            if (currentState == GameState.Paused) StartCoroutine(ResumeNextFrame());
        }

        private IEnumerator ResumeNextFrame()
        {
            // Con el mando, el mismo botón que pulsa "Continuar" haría saltar al jugador.
            yield return null;
            if (currentState == GameState.Paused) SetState(GameState.Playing);
        }

        public void RestartMission()
        {
            Time.timeScale = 1f;
            Scene currentScene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(currentScene.name);
        }

        public void LoadNextMission()
        {
            if (!string.IsNullOrEmpty(nextMissionSceneName))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(nextMissionSceneName);
            }
            else
            {
                Debug.LogWarning("GameManager: No hay siguiente misión configurada en 'Next Mission Scene Name'.");
            }
        }

        public void LoadSceneByName(string sceneName)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(sceneName);
            }
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}
