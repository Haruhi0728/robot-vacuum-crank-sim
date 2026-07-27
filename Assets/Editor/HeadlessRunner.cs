using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Dev-only utility: runs the simulation in Play mode from the command line
/// (no human interaction) until it finishes or is invalidated, then exits the
/// editor process. Used to iterate quickly on controller tuning without opening
/// the Editor UI each time. Not part of the graded deliverable itself.
///
/// Entering Play Mode triggers a domain reload, which wipes plain delegate
/// subscriptions made beforehand - so the "please monitor and exit" intent is
/// persisted via SessionState (survives domain reload) and the [InitializeOnLoad]
/// static constructor re-subscribes Tick every time scripts reload.
/// </summary>
[InitializeOnLoad]
public static class HeadlessRunner
{
    const string ScenePath = "Assets/Scenes/SimulationScene.unity";
    const double TimeoutRealSeconds = 45;
    const string ActiveKey = "HeadlessRunner_Active";
    const string StartTimeKey = "HeadlessRunner_StartRealTime";

    static HeadlessRunner()
    {
        if (SessionState.GetBool(ActiveKey, false))
            EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Run Headless Simulation Test")]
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
                Debug.LogError("[HeadlessRunner] TIMEOUT waiting for finish/invalidate");

            Debug.Log($"[HeadlessRunner] RESULT finished={timer.HasFinished} invalid={timer.Invalidated} reason={timer.InvalidReason} elapsed={timer.ElapsedTime:F3}");

            EditorApplication.update -= Tick;
            SessionState.SetBool(ActiveKey, false);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit((timer.HasFinished && !timer.Invalidated) ? 0 : 1);
        }
    }
}
