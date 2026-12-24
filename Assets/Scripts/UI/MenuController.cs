using UnityEngine;
using UnityEngine.SceneManagement;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.UI
{
    /// <summary>
    /// Conecta los botones de los menús (Pausa, Derrota, Misión Completada y Menú Principal).
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        public void OnResumeClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
        }

        public void OnRestartClicked()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.RestartMission();
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void OnNextMissionClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.LoadNextMission();
        }

        public void OnLoadSceneClicked(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public void OnQuitClicked()
        {
            Application.Quit();
        }
    }
}
