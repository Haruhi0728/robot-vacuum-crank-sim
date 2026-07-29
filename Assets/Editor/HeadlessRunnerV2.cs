using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Same command-line headless test-and-exit tool as HeadlessRunner, pointed at
/// the V2 experiment scene instead.</summary>
[InitializeOnLoad]
public static class HeadlessRunnerV2
{
    const string ScenePath = "Assets/Scenes/SimulationSceneV2.unity";
    const double TimeoutRealSeconds = 200;
    const string ActiveKey = "HeadlessRunnerV2_Active";
    const string StartTimeKey = "HeadlessRunnerV2_StartRealTime";

    static double startRealTime;

    static HeadlessRunnerV2()
    {
        if (SessionState.GetBool(ActiveKey, false))
            EditorApplication.update += Tick;
    }

    [MenuItem("Tools/V2/Run Headless Simulation Test V2")]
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

        var timer = Object.FindObjectOfType<RaceTimer>();
        if (timer == null) return;

        bool done = timer.HasFinished || timer.Invalidated;
        double start = SessionState.GetFloat(StartTimeKey, (float)EditorApplication.timeSinceStartup);
        bool timeout = EditorApplication.timeSinceStartup - start > TimeoutRealSeconds;

        if (done || timeout)
        {
            if (timeout && !done)
                Debug.LogError("[HeadlessRunnerV2] TIMEOUT waiting for finish/invalidate");

            Debug.Log($"[HeadlessRunnerV2] RESULT finished={timer.HasFinished} invalid={timer.Invalidated} reason={timer.InvalidReason} elapsed={timer.ElapsedTime:F3}");

            EditorApplication.update -= Tick;
            SessionState.SetBool(ActiveKey, false);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit((timer.HasFinished && !timer.Invalidated) ? 0 : 1);
        }
    }
}
