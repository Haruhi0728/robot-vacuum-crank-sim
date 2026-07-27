using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Records the simulation run to an MP4 using the Recorder package, entirely from the
/// command line: enters Play mode, records the Game View from the moment Play starts
/// until the run finishes/invalidates (plus a short tail), then saves and exits. Mirrors
/// HeadlessRunner's domain-reload-survival trick (SessionState + [InitializeOnLoad]).
/// </summary>
[InitializeOnLoad]
public static class VideoRecorderRunner
{
    const string ScenePath = "Assets/Scenes/SimulationScene.unity";
    const double TimeoutRealSeconds = 1800;
    const double TailSeconds = 2.0;
    const string ActiveKey = "VideoRecorderRunner_Active";
    const string StartTimeKey = "VideoRecorderRunner_StartRealTime";
    const string DoneTimeKey = "VideoRecorderRunner_DoneRealTime";
    const string OutputNameKey = "VideoRecorderRunner_OutputName";

    static RecorderController controller;
    static bool recordingStarted;

    static VideoRecorderRunner()
    {
        if (SessionState.GetBool(ActiveKey, false))
            EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Record Simulation Video (2D Top-Down)")]
    public static void Run2D()
    {
        PlayerPrefs.SetInt(Bootstrap.Use3DCameraPrefKey, 0);
        PlayerPrefs.Save();
        RunInternal("simulation_video");
    }

    [MenuItem("Tools/Record Simulation Video (3D Perspective)")]
    public static void Run3D()
    {
        PlayerPrefs.SetInt(Bootstrap.Use3DCameraPrefKey, 1);
        PlayerPrefs.Save();
        RunInternal("simulation_video_3d");
    }

    static void RunInternal(string outputFileName)
    {
        SessionState.SetString(OutputNameKey, outputFileName);
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(ActiveKey, true);
        SessionState.SetFloat(StartTimeKey, (float)EditorApplication.timeSinceStartup);
        SessionState.SetFloat(DoneTimeKey, -1f);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static RecorderController BuildController()
    {
        var controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        var movieSettings = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movieSettings.name = "SimulationRecorder";
        movieSettings.Enabled = true;
        movieSettings.OutputFormat = MovieRecorderSettings.VideoRecorderOutputFormat.MP4;
        // GameViewInputSettings requires an actual on-screen Game View, which does not
        // exist in -batchmode. CameraInputSettings captures straight from the tagged
        // Main Camera via a render texture, which works headlessly.
        movieSettings.ImageInputSettings = new CameraInputSettings
        {
            Source = ImageSource.MainCamera,
            OutputWidth = 1280,
            OutputHeight = 720,
        };
        movieSettings.AudioInputSettings.PreserveAudio = false;

        string outDir = Path.Combine(Application.dataPath, "..", "SimResults");
        Directory.CreateDirectory(outDir);
        string outputName = SessionState.GetString(OutputNameKey, "simulation_video");
        movieSettings.OutputFile = Path.Combine(outDir, outputName);

        controllerSettings.AddRecorderSettings(movieSettings);
        controllerSettings.SetRecordModeToManual();
        controllerSettings.FrameRate = 30f;
        controllerSettings.CapFrameRate = true;
        return new RecorderController(controllerSettings);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;

        if (!recordingStarted)
        {
            controller = BuildController();
            controller.PrepareRecording();
            controller.StartRecording();
            recordingStarted = true;
            Debug.Log("[VideoRecorderRunner] Recording started.");
        }

        var timer = Object.FindObjectOfType<RaceTimer>();
        if (timer == null) return;

        double now = EditorApplication.timeSinceStartup;
        double start = SessionState.GetFloat(StartTimeKey, (float)now);
        float doneAt = SessionState.GetFloat(DoneTimeKey, -1f);

        bool justFinished = (timer.HasFinished || timer.Invalidated) && doneAt < 0f;
        if (justFinished)
        {
            SessionState.SetFloat(DoneTimeKey, (float)now);
            doneAt = (float)now;
        }

        bool tailElapsed = doneAt >= 0f && (now - doneAt) > TailSeconds;
        bool timedOut = (now - start) > TimeoutRealSeconds;

        if (Time.frameCount % 60 == 0)
            Debug.Log($"[VideoRecorderRunner] tick now={now:F2} start={start:F2} doneAt={doneAt:F2} tailElapsed={tailElapsed} timedOut={timedOut} simTime={Time.time:F2}");

        if (tailElapsed || timedOut)
        {
            Debug.Log($"[VideoRecorderRunner] RESULT finished={timer.HasFinished} invalid={timer.Invalidated} elapsed={timer.ElapsedTime:F3}");
            controller.StopRecording();
            EditorApplication.update -= Tick;
            SessionState.SetBool(ActiveKey, false);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
    }
}
