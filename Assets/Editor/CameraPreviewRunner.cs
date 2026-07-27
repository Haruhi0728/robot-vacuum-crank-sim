using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Quick dev tool: renders a few seconds in, then saves a screenshot from each
/// camera so framing can be checked without waiting for a full video recording.</summary>
[InitializeOnLoad]
public static class CameraPreviewRunner
{
    const string ScenePath = "Assets/Scenes/SimulationScene.unity";
    const string ActiveKey = "CameraPreviewRunner_Active";
    const string StartTimeKey = "CameraPreviewRunner_StartRealTime";

    static CameraPreviewRunner()
    {
        if (SessionState.GetBool(ActiveKey, false))
            EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Preview Camera Frame")]
    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(ActiveKey, true);
        SessionState.SetFloat(StartTimeKey, (float)EditorApplication.timeSinceStartup);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (Time.time < 8f) return; // let the robot move a bit into frame

        string outDir = Path.Combine(Application.dataPath, "..", "SimResults");
        Directory.CreateDirectory(outDir);

        foreach (var cam in Object.FindObjectsOfType<Camera>())
        {
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(outDir, $"preview_{cam.name}.png"), png);
            Debug.Log($"[CameraPreviewRunner] Saved preview for {cam.name}");
        }

        EditorApplication.update -= Tick;
        SessionState.SetBool(ActiveKey, false);
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }
}
