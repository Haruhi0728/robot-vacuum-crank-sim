using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// One-time / repeatable utility that creates the empty bootstrap scene used by the
/// simulation. Everything visible in the scene is generated at runtime by Bootstrap.cs,
/// so this scene intentionally has zero GameObjects.
/// </summary>
public static class SceneSetup
{
    const string ScenePath = "Assets/Scenes/SimulationScene.unity";

    [MenuItem("Tools/Regenerate Empty Simulation Scene")]
    public static void CreateEmptyScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
