using UnityEditor;
using UnityEditor.SceneManagement;

namespace StudentGrowthEditor
{
    internal static class PlayModeCurrentSceneConfigurator
    {
        [MenuItem("Tools/Student Growth/Play Mode/Use Current Scene")]
        private static void UseCurrentScene()
        {
            if (EditorSceneManager.playModeStartScene != null)
            {
                EditorSceneManager.playModeStartScene = null;
            }
        }
    }
}
