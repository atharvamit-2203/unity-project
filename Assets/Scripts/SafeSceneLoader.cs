using UnityEngine.SceneManagement;

public static class SafeSceneLoader
{
    public static void Load(string sceneName)
    {
#if UNITY_EDITOR
        // Avoid stale inspector references when selected objects are destroyed during scene switches.
        UnityEditor.Selection.activeObject = null;
#endif
        SceneManager.LoadScene(sceneName);
    }
}