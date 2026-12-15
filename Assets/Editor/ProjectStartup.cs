using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ProjectStartup
{
    private const string GameScene = "Assets/SyntyStudios/PolygonAdventure/Scenes/Demo.unity";
    private const string FirstOpenMarker = "Library/InitialGameSceneOpened";

    static ProjectStartup()
    {
        if (!Application.isBatchMode && !File.Exists(FirstOpenMarker))
            EditorApplication.delayCall += OpenOnFirstImport;
    }

    private static void OpenOnFirstImport()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += OpenOnFirstImport;
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(FirstOpenMarker))
            return;

        var current = SceneManager.GetActiveScene();
        if (!current.IsValid() || !current.isLoaded)
        {
            EditorApplication.delayCall += OpenOnFirstImport;
            return;
        }

        // Preserve the user's open work if Unity has already restored a scene.
        if (SceneManager.sceneCount == 1 && string.IsNullOrEmpty(current.path) && !current.isDirty)
            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);

        File.WriteAllText(FirstOpenMarker, GameScene);
    }

    [MenuItem("Game/Open Main Scene")]
    public static void OpenGameScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
        int missing = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);

        Debug.Log($"Opened {scene.path} | roots={scene.rootCount} | missing scripts={missing}");
        if (Application.isBatchMode && (!scene.isLoaded || scene.rootCount == 0 || missing != 0))
            throw new System.InvalidOperationException("The main scene failed validation.");
    }
}
