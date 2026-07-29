using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Creates the empty V2 bootstrap scene (everything is built at runtime by BootstrapV2).</summary>
public static class SceneSetupV2
{
    const string ScenePath = "Assets/Scenes/SimulationSceneV2.unity";

    [MenuItem("Tools/V2/Regenerate Empty Simulation Scene V2")]
    public static void CreateEmptyScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
    }
}
