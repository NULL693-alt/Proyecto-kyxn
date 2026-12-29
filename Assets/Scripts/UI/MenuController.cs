using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FrecuenciaKynx.Core;

namespace FrecuenciaKynx.UI
{
    /// <summary>
    /// Conecta los botones de los menús (Pausa, Derrota, Misión Completada y Menú Principal).
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        private void Update()
        {
            EventSystem events = EventSystem.current;
            if (events == null) return;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                events.SetSelectedGameObject(null);
                return;
            }

            GameObject current = events.currentSelectedGameObject;
            if (Gamepad.current == null || (current != null && current.activeInHierarchy)) return;

            // Con el ratón no se marca nada hasta que se mueva el mando.
            bool moved = Gamepad.current.leftStick.ReadValue().magnitude > 0.5f || Gamepad.current.dpad.ReadValue() != Vector2.zero;
            if (!GameSettings.UseGamepad && !moved) return;

            // El mando solo navega si ya hay algo seleccionado: se empieza por el control de más arriba.
            Selectable first = Selectable.allSelectablesArray
                .Where(control => control.IsInteractable() && control.navigation.mode != Navigation.Mode.None)
                .OrderByDescending(control => control.transform.position.y)
                .FirstOrDefault();
            // AxisEventData: así MenuButtonAnimation sabe que no viene del ratón y lo ilumina.
            if (first != null) events.SetSelectedGameObject(first.gameObject, new AxisEventData(events));
        }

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
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // Application.Quit no hace nada dentro del editor.
#else
            Application.Quit();
#endif
        }
    }
}
