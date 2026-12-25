using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace FrecuenciaKynx.EditorTools
{
    /// <summary>
    /// Al dar a Play con SampleScene abierta, empieza en el menú. Las demás escenas arrancan tal cual.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromMenu
    {
        static PlayFromMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.ExitingEditMode) return;
                bool isGame = SceneManager.GetActiveScene().name == "SampleScene";
                EditorSceneManager.playModeStartScene =
                    isGame ? AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Menu.unity") : null;
            };
        }
    }
}
